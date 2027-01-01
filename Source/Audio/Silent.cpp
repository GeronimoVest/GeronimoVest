#define AUDIO_TEST
#include "Audio.cpp"
#include <cassert>
// Capture only this silent test program's own output. It renders nothing.
int main() {
    assert(SUCCEEDED(CoInitializeEx(nullptr,COINIT_MULTITHREADED)));
    HANDLE reader,writer;
    assert(CreatePipe(&reader,&writer,nullptr,0));
    std::thread closer([reader]{Sleep(650);CloseHandle(reader);});
    Owned self{OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION|SYNCHRONIZE,FALSE,GetCurrentProcessId())}; assert(self.h); int code=stream(self.h,writer);
    closer.join();
    CloseHandle(writer);
    CoUninitialize();
    if(!code) puts("PASS: activated process loopback on silent self-test, then exited on reader close.");
    return code;
}

