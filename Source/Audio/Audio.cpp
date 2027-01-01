// Windows process loopback. No default device fallback or file output.
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <mmdeviceapi.h>
#include <audioclient.h>
#include <audioclientactivationparams.h>
#include <wrl.h>
#include <cstdint>
#include <cstdio>
#include <cerrno>
#include <vector>
#include <thread>
#include <atomic>
#include <algorithm>
using namespace Microsoft::WRL;

struct Owned {
    HANDLE h;
    explicit Owned(HANDLE value):h(value){}
    ~Owned(){if(h && h!=INVALID_HANDLE_VALUE) CloseHandle(h);}
    Owned(const Owned&)=delete;
    Owned& operator=(const Owned&)=delete;
};
DWORD parsePid(const wchar_t *text) {
    if(!text || !*text || wcsspn(text,L"0123456789")!=wcslen(text)) return 0;
    errno=0;
    unsigned long pid=wcstoul(text,nullptr,10);
    return errno ? 0 : pid;
}
bool targetName(const wchar_t *path) {
    auto last=wcsrchr(path,L'\\');
    return last && !_wcsicmp(last+1,L"Tactical Assault VR.exe");
}
bool verify(HANDLE process) {
    wchar_t path[32768];
    DWORD size=_countof(path);
    return process && QueryFullProcessImageNameW(process,0,path,&size) &&
           targetName(path) && WaitForSingleObject(process,0)==WAIT_TIMEOUT;
}
AUDIOCLIENT_ACTIVATION_PARAMS parameters(DWORD pid) {
    AUDIOCLIENT_ACTIVATION_PARAMS result{};
    result.ActivationType=AUDIOCLIENT_ACTIVATION_TYPE_PROCESS_LOOPBACK;
    result.ProcessLoopbackParams.TargetProcessId=pid;
    result.ProcessLoopbackParams.ProcessLoopbackMode=PROCESS_LOOPBACK_MODE_INCLUDE_TARGET_PROCESS_TREE;
    return result;
}
class Completion final : public RuntimeClass<RuntimeClassFlags<ClassicCom>,
        IActivateAudioInterfaceCompletionHandler,FtmBase> {
public:
    Owned done{CreateEventW(nullptr,TRUE,FALSE,nullptr)};
    HRESULT status=E_PENDING;
    ComPtr<IAudioClient> client;
    STDMETHOD(ActivateCompleted)(IActivateAudioInterfaceAsyncOperation *operation) override {
        ComPtr<IUnknown> result;
        HRESULT hr=E_FAIL;
        status=operation->GetActivateResult(&hr,&result);
        if(SUCCEEDED(status)) status=hr;
        if(SUCCEEDED(status)) status=result ? result.As(&client) : E_POINTER;
        SetEvent(done.h);
        return S_OK;
    }
};
void downmix(const int16_t *input,int16_t *mono,UINT32 frames,bool silent) {
    if(silent) {std::fill_n(mono,frames,int16_t(0));return;}
    for(UINT32 i=0;i<frames;++i) mono[i]=int16_t((int(input[2*i])+input[2*i+1])/2);
}
bool writeAll(HANDLE output,const int16_t *data,DWORD samples) {
    DWORD remaining=samples*2;
    const BYTE *p=reinterpret_cast<const BYTE*>(data);
    do {
        DWORD written=0;
        if(!WriteFile(output,p,remaining,&written,nullptr) || (!written && remaining)) return false;
        if(!remaining) return true;
        remaining-=written;
        p+=written;
    } while(remaining);
    return true;
}
#define CHECK(call) do { HRESULT result=(call); if(FAILED(result)){     fprintf(stderr,"%s: HRESULT 0x%08lX\n",#call,static_cast<unsigned long>(result)); return 2; } } while(0)

int stream(HANDLE game,HANDLE output) {
    auto config=parameters(GetProcessId(game));
    if(!config.ProcessLoopbackParams.TargetProcessId) return 2;
    PROPVARIANT args{};
    args.vt=VT_BLOB;
    args.blob.cbSize=sizeof(config);
    args.blob.pBlobData=reinterpret_cast<BYTE*>(&config);
    auto ready=Make<Completion>();
    if(!ready || !ready->done.h) {fputs("Activation event unavailable\n",stderr);return 2;}
    ComPtr<IActivateAudioInterfaceAsyncOperation> op;
    CHECK(ActivateAudioInterfaceAsync(VIRTUAL_AUDIO_DEVICE_PROCESS_LOOPBACK,__uuidof(IAudioClient),
        &args,ready.Get(),&op));
    HANDLE waits[]={game,ready->done.h};
    DWORD activation=WaitForMultipleObjects(2,waits,FALSE,10000);
    if(activation==WAIT_OBJECT_0) return 0;
    if(activation!=WAIT_OBJECT_0+1) {fputs("WASAPI activation timed out\n",stderr);return 2;}
    CHECK(ready->status);
    auto client=ready->client;
    WAVEFORMATEX format{WAVE_FORMAT_PCM,2,48000,192000,4,16,0};
    CHECK(client->Initialize(AUDCLNT_SHAREMODE_SHARED,AUDCLNT_STREAMFLAGS_LOOPBACK |
        AUDCLNT_STREAMFLAGS_AUTOCONVERTPCM | AUDCLNT_STREAMFLAGS_EVENTCALLBACK,
        200000,0,&format,nullptr));
    Owned event{CreateEventW(nullptr,FALSE,FALSE,nullptr)};
    if(!event.h){fputs("Audio event unavailable\n",stderr);return 2;}
    CHECK(client->SetEventHandle(event.h));
    ComPtr<IAudioCaptureClient> capture;
    CHECK(client->GetService(IID_PPV_ARGS(&capture)));
    UINT32 capacity=0;
    CHECK(client->GetBufferSize(&capacity));
    std::vector<int16_t> mono(capacity);
    waits[1]=event.h;
    if(WaitForSingleObject(game,0)!=WAIT_TIMEOUT) return 0;
    CHECK(client->Start());
    struct Stop { IAudioClient *c; ~Stop(){c->Stop();} } stop{client.Get()};
    for(;;) {
        DWORD which=WaitForMultipleObjects(2,waits,FALSE,200);
        if(which==WAIT_OBJECT_0) return 0;
        if(which==WAIT_FAILED) {fputs("WASAPI wait failed\n",stderr);return 2;}
        if(which==WAIT_TIMEOUT && !writeAll(output,nullptr,0)) return 0;
        for(;;) {
            UINT32 packet=0;
            CHECK(capture->GetNextPacketSize(&packet));
            if(!packet) break;
            BYTE *data=nullptr;
            UINT32 frames=0;
            DWORD flags=0;
            HRESULT hr=capture->GetBuffer(&data,&frames,&flags,nullptr,nullptr);
            if(hr==AUDCLNT_S_BUFFER_EMPTY) break;
            CHECK(hr);
            const bool silent=(flags&AUDCLNT_BUFFERFLAGS_SILENT)!=0;
            if(frames>capacity || (!data && !silent)) {
                capture->ReleaseBuffer(frames);
                fputs("Invalid WASAPI packet\n",stderr);
                return 2;
            }
            downmix(reinterpret_cast<const int16_t*>(data),mono.data(),frames,silent);
            CHECK(capture->ReleaseBuffer(frames));
            if(WaitForSingleObject(game,0)!=WAIT_TIMEOUT || !writeAll(output,mono.data(),frames)) return 0;
        }
    }
}
#ifndef AUDIO_TEST
int wmain(int argc,wchar_t **argv) {
    DWORD pid=argc==2 ? parsePid(argv[1]) : 0;
    if(!pid) {fputs("Usage: TAVAudio.exe <TAV PID>\n",stderr);return 2;}
    Owned game{OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION|SYNCHRONIZE,FALSE,pid)};
    if(!verify(game.h)) {fputs("Expected running Tactical Assault VR.exe\n",stderr);return 2;}
    HANDLE output=GetStdHandle(STD_OUTPUT_HANDLE);
    if(GetFileType(output)!=FILE_TYPE_PIPE) {fputs("Expected a stdout pipe\n",stderr);return 2;}
    int result=2;
    try {
        std::thread worker([&] {
            HRESULT hr=CoInitializeEx(nullptr,COINIT_MULTITHREADED);
            if(FAILED(hr)){fputs("Could not initialize COM\n",stderr);return;}
            try {result=stream(game.h,output);} catch(...) {fputs("Audio capture exception\n",stderr);}
            CoUninitialize();
        });
        // A stalled reader must not hold the helper open after the game exits.
        HANDLE events[]={worker.native_handle(),game.h};
        if(WaitForMultipleObjects(2,events,FALSE,INFINITE)==WAIT_OBJECT_0+1) {
            while(WaitForSingleObject(events[0],100)==WAIT_TIMEOUT) CancelSynchronousIo(events[0]);
        }
        worker.join();
    } catch(...) { fputs("Could not start capture worker\n",stderr);return 2; }
    return result;
}
#endif

