#define AUDIO_TEST
#include "Audio.cpp"
#include <cassert>
int main() {
    assert(parsePid(L"12345")==12345);
    for(auto bad:{L"0",L"-2",L"0000",L"",L"1 ",L" 2",L"1.exe",L"4294967296"}) assert(!parsePid(bad));
    assert(targetName(L"D:\\Steam\\Tactical Assault VR.EXE"));
    assert(!targetName(L"D:\\SmokeTactical Assault VR.exe"));
    assert(!targetName(L"D:\\Tactical Assault VR.exe.bak"));
    assert(!verify(GetCurrentProcess()));
    auto p=parameters(45);
    assert(p.ActivationType==AUDIOCLIENT_ACTIVATION_TYPE_PROCESS_LOOPBACK);
    assert(p.ProcessLoopbackParams.TargetProcessId==45);
    assert(p.ProcessLoopbackParams.ProcessLoopbackMode==PROCESS_LOOPBACK_MODE_INCLUDE_TARGET_PROCESS_TREE);
    int16_t in[]={-32768,-32768,32767,32767,-1,1,20,100};
    int16_t out[4]={};
    downmix(in,out,4,false);
    assert(out[0]==-32768 && out[1]==32767 && out[2]==0 && out[3]==60);
    HANDLE reader,writer;
    assert(CreatePipe(&reader,&writer,nullptr,0));
    assert(writeAll(writer,out,4));
    unsigned char bytes[8];
    DWORD count;
    assert(ReadFile(reader,bytes,sizeof bytes,&count,nullptr) && count==8);
    assert(!memcmp(bytes,"\x00\x80\xff\x7f\x00\x00\x3c\x00",8));
    CloseHandle(reader);
    assert(!writeAll(writer,out,4));
    assert(!writeAll(writer,nullptr,0));
    CloseHandle(writer);
    downmix(nullptr,out,4,true);
    for(auto sample:out) assert(!sample);
    puts("PASS: target, PID, process-only config, PCM, silent packets, pipe closure.");
}
