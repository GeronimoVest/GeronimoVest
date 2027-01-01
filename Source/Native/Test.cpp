// Mock the layer below this DLL. No real game, vest or runtime required.
// Run LayerTest.exe once as itself, then a temporary copy named like the game.
#include <winsock2.h>
#include <windows.h>
#include <cstdio>
#include <cstring>
#include <cassert>
#include "Abi.h"
static int instance, action, action2, counter, queries;
static Result status;
static Vibration last{};
Result apply(Handle, const Action*, const Vibration* v) { last=*v; ++counter; return status; }
Result suggest(Handle, const Profile*) { return status; }
static int gripLeft, gripRight, gripBoth, trigger, triggerBoth, triggerR, rejected, reads;
static FloatState analog{24,&instance,1.0f,0,1234567890123LL,1};
static BooleanState digital{23,&instance,1,1,9876543210123LL,1};
Result readFloat(Handle session,const Action *info,FloatState *out) {
    assert(session==&action2 && info && info->type==58 && out->type==24);
    ++reads;
    *out=analog;
    return status;
}
Result readBoolean(Handle session,const Action *info,BooleanState *out) {
    assert(session==&action2 && info && info->type==58 && out->type==23);
    ++reads;
    *out=digital;
    return status;
}
static int begins, ends;
Result beginSession(Handle session,const void *info) {
    assert(session==&action2 && info==&instance);
    ++begins;
    return status;
}
Result destroy(Handle h) { assert(h==&instance); ++ends; return status; }
Result intern(Handle, const char *p, Path *v) {
    const char *paths[]={
        "/user/hand/left", "/user/hand/right",
        "/user/hand/left/output/haptic", "/user/hand/right/output/haptic",
        "/user/hand/left/input/squeeze/value", "/user/hand/right/input/squeeze/value",
        "/user/hand/left/input/squeeze/click", "/user/hand/right/input/squeeze/click",
        "/user/hand/left/input/trigger/value", "/user/hand/right/input/trigger/value",
        "/user/hand/left/input/trigger/click", "/user/hand/right/input/trigger/click",
        "/user/hand/left/input/grip/pose","/user/hand/right/input/grip/pose",
        "/user/hand/left/input/aim/pose","/user/hand/right/input/aim/pose"
    };
    Path id=0;
    for(auto path:paths) {
        ++id;
        if(!strcmp(p,path)) { *v=id; return 0; }
    }
    return -19;
}
int spaceL,spaceR,baseSpace,poseAction;
Result createSpace(Handle,const ActionSpaceInfo* info,Handle* out){*out=info->hand==1?&spaceL:&spaceR;return status;}
Result locateSpace(Handle,Handle,int64_t,SpaceLocation*){return status;}
Result locateViews(Handle,const ViewInfo*,ViewState*,uint32_t,uint32_t*,View*){return status;}
Result drop(Handle){return status;}
Result get(Handle,const char *key,Proc *out) {
    ++queries;
    if(!strcmp(key,"xrApplyHapticFeedback")) *out=reinterpret_cast<Proc>(apply);
    else if(!strcmp(key,"xrGetInstanceProcAddr")) *out=reinterpret_cast<Proc>(get);
    else if(!strcmp(key,"xrDestroyInstance")) *out=reinterpret_cast<Proc>(destroy);
    else if(!strcmp(key,"xrBeginSession")) *out=reinterpret_cast<Proc>(beginSession);
    else if(!strcmp(key,"xrGetActionStateFloat")) *out=reinterpret_cast<Proc>(readFloat);
    else if(!strcmp(key,"xrGetActionStateBoolean")) *out=reinterpret_cast<Proc>(readBoolean);
    else if(!strcmp(key,"xrSuggestInteractionProfileBindings")) *out=reinterpret_cast<Proc>(suggest);
    else if(!strcmp(key,"xrStringToPath")) *out=reinterpret_cast<Proc>(intern);
    else if(!strcmp(key,"xrCreateActionSpace")) *out=reinterpret_cast<Proc>(createSpace);
    else if(!strcmp(key,"xrLocateSpace")) *out=reinterpret_cast<Proc>(locateSpace);
    else if(!strcmp(key,"xrLocateViews")) *out=reinterpret_cast<Proc>(locateViews);
    else if(!strcmp(key,"xrDestroySpace")||!strcmp(key,"xrDestroySession")) *out=reinterpret_cast<Proc>(drop);
    else return -7;
    return 0;
}
Result create(const void*,const Chain *chain,Handle *h) {
    assert(!chain->next);
    *h=&instance;
    return 0;
}
SOCKET s;
void expect(const char *msg) {
    char buf[200]={};
    int n=recv(s,buf,sizeof(buf)-1,0);
    if(!msg) { assert(n==-1 && WSAGetLastError()==WSAETIMEDOUT); return; }
    assert(n>0 && size_t(n)==strlen(msg) && !strcmp(msg,buf));
    puts(buf);
}
void testGrip(const Request &r,Handle h,bool recreated) {
    Proc p=nullptr;
    assert(!r.get(h,"xrGetActionStateFloat",&p));
    auto getFloat=reinterpret_cast<ReadFloat>(p);
    assert(getFloat!=readFloat);
    assert(!r.get(h,"xrGetActionStateBoolean",&p));
    auto getBoolean=reinterpret_cast<ReadBoolean>(p);
    assert(getBoolean!=readBoolean);
    assert(!r.get(h,"xrSuggestInteractionProfileBindings",&p));
    auto bindActions=reinterpret_cast<Suggest>(p);
    auto sampleFloat=[&](Handle id,Path hand,float value) {
        const int before=reads;
        const Action info{58,nullptr,id,hand};
        FloatState out{24,&instance};
        analog.current=value;
        assert(getFloat(&action2,&info,&out)==status && reads==before+1);
        assert(out.type==24 && out.next==analog.next && out.current==value &&
            out.changed==analog.changed && out.lastChange==analog.lastChange && out.active==analog.active);
    };
    auto sampleBoolean=[&](Handle id,Path hand,uint32_t value) {
        const int before=reads;
        const Action info{58,nullptr,id,hand};
        BooleanState out{23,&instance};
        digital.current=value;
        assert(getBoolean(&action2,&info,&out)==status && reads==before+1);
        assert(out.type==23 && out.next==digital.next && out.current==value &&
            out.changed==digital.changed && out.lastChange==digital.lastChange && out.active==digital.active);
    };

    Pair pairs[]={{&gripLeft,5},{&gripRight,8},{&gripBoth,7},{&gripBoth,6},{&trigger,9},
                  {&triggerBoth,9},{&triggerBoth,10},{&triggerR,12}};
    Profile profile{51,nullptr,43,8,pairs};
    if(recreated) {
        // Reusing the same handles must not retain bindings or a pressed state.
        sampleFloat(&gripLeft,1,1);
        expect(nullptr);
        assert(!bindActions(h,&profile));
        sampleFloat(&gripLeft,1,1);
        expect("TVR1 GRIP L DOWN");
        return;
    }
    assert(!bindActions(h,&profile));
    Pair invalid{&rejected,5};
    Profile failed{51,nullptr,44,1,&invalid};
    status=-1;
    assert(bindActions(h,&failed)==-1);
    sampleBoolean(&gripRight,2,1);
    status=3;
    sampleFloat(&gripLeft,1,1);
    status=0;
    sampleFloat(&rejected,1,1);
    sampleFloat(&trigger,2,1); // wrong hand
    sampleFloat(&triggerBoth,0,1); // unknown hand on a shared trigger
    sampleFloat(&trigger,1,0.5f);
    sampleBoolean(&triggerR,1,1);
    status=-7;
    sampleFloat(&trigger,1,1);
    status=0;
    sampleFloat(&action,1,1); // Haptics output only
    sampleFloat(&gripLeft,2,1);
    sampleFloat(&gripLeft,99,1);
    sampleFloat(&gripLeft,1,1.2f);
    sampleBoolean(&gripRight,1,1);
    analog.active=0;
    sampleFloat(&gripLeft,1,1);
    analog.active=1;
    sampleFloat(&gripLeft,1,0.5f);
    expect(nullptr);

    sampleFloat(&trigger,0,0.8f);
    sampleBoolean(&triggerR,2,1);
    expect("TVR1 TRIGGER L DOWN");
    expect("TVR1 TRIGGER R DOWN");
    sampleFloat(&triggerBoth,1,0);
    sampleFloat(&trigger,1,0.5f);
    expect(nullptr);
    sampleFloat(&trigger,1,1);
    sampleBoolean(&triggerR,2,1);
    expect("TVR1 TRIGGER L HOLD");
    expect("TVR1 TRIGGER R HOLD");
    sampleFloat(&trigger,1,0.1f);
    digital.active=0;
    sampleBoolean(&triggerR,2,1);
    digital.active=1;
    expect("TVR1 TRIGGER L UP");
    expect("TVR1 TRIGGER R UP");
    sampleFloat(&triggerBoth,2,0.95f);
    sampleFloat(&triggerBoth,2,0.0f);
    sampleFloat(&triggerBoth,1,0.75f);
    sampleFloat(&triggerBoth,1,0.1f);
    expect("TVR1 TRIGGER R DOWN");
    expect("TVR1 TRIGGER R UP");
    expect("TVR1 TRIGGER L DOWN");
    expect("TVR1 TRIGGER L UP");
    sampleFloat(&gripLeft,0,0.9f);
    sampleFloat(&gripLeft,0,0); // Bounce
    sampleFloat(&gripLeft,0,0.9f);
    sampleBoolean(&gripRight,2,1);
    sampleBoolean(&gripRight,2,0);
    sampleBoolean(&gripRight,2,1);
    expect("TVR1 GRIP L DOWN");
    expect("TVR1 GRIP R DOWN");
    Sleep(65);
    sampleFloat(&gripLeft,1,0.5f); // Still pressed
    sampleBoolean(&gripBoth,1,0); // Idle second action cannot release this hand
    sampleBoolean(&gripRight,2,1);
    sampleBoolean(&gripBoth,0,1);
    expect("TVR1 GRIP U DOWN");
    expect(nullptr);
    Sleep(750); // Plus the 200 ms negative receive above
    sampleFloat(&gripLeft,1,1);
    sampleBoolean(&gripRight,2,1);
    sampleBoolean(&gripBoth,0,1);
    sampleFloat(&gripLeft,1,1);
    sampleBoolean(&gripRight,2,1);
    sampleBoolean(&gripBoth,0,1);
    expect("TVR1 GRIP L HOLD");
    expect("TVR1 GRIP R HOLD");
    expect("TVR1 GRIP U HOLD");
    expect(nullptr);
    sampleFloat(&gripLeft,1,0.1f);
    expect("TVR1 GRIP L UP");
    sampleBoolean(&gripRight,2,0);
    expect("TVR1 GRIP R UP");
    Sleep(65);
    sampleBoolean(&gripBoth,0,0);
    expect("TVR1 GRIP U UP");

    sampleFloat(&gripLeft,1,1);
    expect("TVR1 GRIP L DOWN");
    analog.active=0;
    sampleFloat(&gripLeft,1,0);
    expect("TVR1 GRIP L UP");
    analog.active=1;
    sampleFloat(&gripLeft,1,1);
    expect("TVR1 GRIP L DOWN");
    assert(!r.get(h,"xrBeginSession",&p));
    assert(!reinterpret_cast<BeginSession>(p)(&action2,h));
    expect("TVR1 LIVE");
    sampleFloat(&gripLeft,1,1);
    expect("TVR1 GRIP L DOWN");

    Pair poses[]={{&poseAction,13},{&poseAction,16}};
    Profile poseProfile{51,nullptr,54,2,poses};
    assert(!bindActions(h,&poseProfile));
    assert(!r.get(h,"xrCreateActionSpace",&p));
    auto make=reinterpret_cast<CreateSpace>(p);
    assert(!r.get(h,"xrLocateSpace",&p));
    auto locate=reinterpret_cast<Locate>(p);
    assert(!r.get(h,"xrLocateViews",&p));
    auto views=reinterpret_cast<LocateViews>(p);
    assert(!r.get(h,"xrDestroySpace",&p));
    auto removeSpace=reinterpret_cast<Destroy>(p);
    ActionSpaceInfo info{38,nullptr,&poseAction,1,{}};
    Handle a,b;
    assert(!make(&action2,&info,&a));info.hand=2;
    assert(!make(&action2,&info,&b));
    ViewInfo vi{6,nullptr,2,200000000,&baseSpace};
    ViewState vs{11,nullptr,15};
    View eyes[2]{};
    eyes[0].pose.w=eyes[1].pose.w=1;
    eyes[0].pose.position.x=-.03f;eyes[1].pose.position.x=.03f;
    uint32_t count=2;
    auto refresh=[&](Handle session,Handle space,float x,float z,int64_t dt=0,Handle base=&baseSpace,uint64_t flags=15){
        assert(!views(session,&vi,&vs,2,&count,eyes));
        SpaceLocation location{42,nullptr,flags,{0,0,0,1,{x,-.1f,z}}};
        assert(!locate(space,base,vi.time+dt,&location));
    };
    assert(!r.get(h,"xrApplyHapticFeedback",&p));
    auto sendBuzz=reinterpret_cast<Apply>(p);
    Action out{59,nullptr,&action,2};
    Vibration pulse{13,nullptr,20000000,100,.8f};
    assert(!sendBuzz(&action2,&out,&pulse));
    expect("TVR1 R 0.80 20 100");
    Sleep(60);
    int initial=counter;
    refresh(&action2,a,-.02f,-.36f);
    refresh(&action2,b,.02f,-.52f);
    sampleBoolean(&gripRight,2,1);
    expect("TVR1 GRIP R DOWN");
    assert(counter==initial+1 && last.amplitude==.12f && last.nanoseconds==12000000);
    Sleep(120);
    refresh(&action2,a,-.02f,-.36f);
    refresh(&action2,b,.02f,-.35f);
    sampleBoolean(&gripRight,2,0);
    expect("TVR1 GRIP R UP");expect("TVR1 SLIDE R");
    assert(counter==initial+2 && last.amplitude==.24f && last.nanoseconds==24000000);
    Sleep(60);
    refresh(&action2,b,.10f,-.32f);
    SpaceLocation low{42,nullptr,15,{0,0,0,1,{.1f,-.55f,-.27f}}};
    assert(!locate(b,&baseSpace,vi.time,&low));
    sampleBoolean(&gripRight,2,1);
    expect("TVR1 BELT R");expect("TVR1 GRIP R DOWN");
    Sleep(60);
    sampleBoolean(&gripRight,2,0);expect("TVR1 GRIP R UP");
    Sleep(60);
    sampleFloat(&gripLeft,1,0);expect("TVR1 GRIP L UP");
    Sleep(60);
    for(int j=0;j<24;j++){
        refresh(&action2,a,-.02f,-.36f);
        refresh(&action2,b,.02f,-.52f);
        sampleFloat(&gripLeft,1,1);
        sampleBoolean(&gripRight,2,1);
        Sleep(50);
    }
    expect("TVR1 GRIP L DOWN");expect("TVR1 GRIP R DOWN");
    expect("TVR1 GRIP L HOLD");expect("TVR1 GRIP R HOLD");expect("TVR1 STEADY L");
    assert(last.amplitude==.08f && counter==initial+5);
    expect(nullptr);
    sampleBoolean(&gripRight,2,0);expect("TVR1 GRIP R UP");
    puts("PASS taps, pull, no recursive UDP, belt and steady");
    Sleep(60);refresh(&action2,a,-.25f,.18f);
    sampleFloat(&gripLeft,1,0);expect("TVR1 GRIP L UP");expect("TVR1 PACK L STOW");
    Sleep(60);refresh(&action2,a,-.25f,.18f);
    sampleFloat(&gripLeft,1,1);expect("TVR1 GRIP L DOWN");expect("TVR1 PACK L DRAW");
    refresh(&action2,b,.25f,.18f);
    sampleBoolean(&gripRight,2,1);expect("TVR1 GRIP R DOWN");expect("TVR1 PACK R DRAW");
    Sleep(60);refresh(&action2,b,.25f,.18f);
    sampleBoolean(&gripRight,2,0);expect("TVR1 GRIP R UP");expect("TVR1 PACK R STOW");
    for(int i=0;i<8;i++){
        Sleep(60);
        refresh(i==0?h:&action2,b,i==1?-.25f:.25f,i==2?-.4f:.18f,i==3?70000000:0,i==4?h:&baseSpace,i==5?2:15);
        if(i==6)Sleep(125);
        if(i==7)assert(!removeSpace(b));
        sampleBoolean(&gripRight,2,i%2==0?1:0);
        expect(i%2==0?"TVR1 GRIP R DOWN":"TVR1 GRIP R UP");
    }
    expect(nullptr);
    puts("PASS backpack squeeze/release, left/right, session, side, front, time, base, tracking, stale and destroyed space");

    // A trigger on a different profile makes the same action ambiguous.
    // A second, squeeze-only action on that hand must still be usable.
    Pair alternate[]={{&gripLeft,9},{&rejected,7}};
    Profile other{51,nullptr,44,2,alternate};
    assert(!bindActions(h,&other));
    sampleFloat(&gripLeft,1,1);
    sampleBoolean(&rejected,1,1);
    expect("TVR1 GRIP L DOWN");
    expect(nullptr);
    // Replacing the profile removes its held action and the ambiguity.
    alternate[0]={&rejected,13}; // unrelated binding
    other.count=1;
    assert(!bindActions(h,&other));
    sampleBoolean(&rejected,1,1);
    expect(nullptr);
    sampleFloat(&gripLeft,1,1);
    expect("TVR1 GRIP L DOWN");
}
int main(int argc,char**) {
    bool game=argc>1;
    WSADATA data;
    assert(!WSAStartup(MAKEWORD(2,2),&data));
    s=socket(AF_INET,SOCK_DGRAM,IPPROTO_UDP);
    DWORD timeout=200;
    assert(!setsockopt(s,SOL_SOCKET,SO_RCVTIMEO,(char*)&timeout,sizeof timeout));
    sockaddr_in a{};
    a.sin_family=AF_INET;
    a.sin_addr.s_addr=htonl(INADDR_LOOPBACK);
    a.sin_port=htons(bridgePort);
    if(bind(s,(sockaddr*)&a,sizeof a)) {
        fprintf(stderr,"Could not bind UDP %d (Winsock %d).\n",bridgePort,WSAGetLastError());
        return 1;
    }
#ifdef TAV_ISOLATED_TEST
    HMODULE dll=LoadLibraryW(L".\\MockLayer.dll");
#else
    HMODULE dll=LoadLibraryW(L".\\TAVLayer.dll");
#endif
    assert(dll);
    auto negotiate=reinterpret_cast<Negotiate>(GetProcAddress(dll,"xrNegotiateLoaderApiLayerInterface"));
    assert(negotiate);
    Loader loader{{1,1,sizeof(Loader)},1,1,api10,api10+99};
    Request r{{2,1,sizeof(Request)}};
    assert(negotiate(&loader,"wrong",&r)<0);
    assert(!negotiate(&loader,name,&r));
    Next next{{5,1,sizeof(Next)},"",get,create,nullptr};
    Chain chain{{4,1,sizeof(Chain)},nullptr,"",&next};
    Handle h=nullptr;
    assert(!r.create(nullptr,&chain,&h) && h==&instance && chain.next==&next);
    expect(game?"TVR1 READY":nullptr);
    Proc p;
    if(!game) {
        assert(queries==0);
        const char *functions[]={"xrGetInstanceProcAddr","xrApplyHapticFeedback",
            "xrGetActionStateFloat","xrGetActionStateBoolean",
            "xrDestroyInstance","xrBeginSession","xrSuggestInteractionProfileBindings","xrStringToPath"};
        for(auto fn:functions) {
            Proc original=nullptr;
            assert(!get(h,fn,&original));
            assert(!r.get(h,fn,&p) && p==original);
        }
        assert(queries==16);
    }
    assert(r.get(h,"no",&p)==-7);
    assert(!r.get(h,"xrBeginSession",&p));
    auto start=reinterpret_cast<BeginSession>(p);
    assert((start!=beginSession)==game);
    status=-1;
    assert(start(&action2,h)==-1);
    status=3;
    assert(start(&action2,h)==3);
    expect(nullptr);
    status=0;
    assert(!start(&action2,h) && begins==3);
    expect(game?"TVR1 LIVE":nullptr);
    assert(!r.get(h,"xrApplyHapticFeedback",&p));
    auto emit=reinterpret_cast<Apply>(p);
    assert((emit!=apply)==game);
    Action info{59,nullptr,&action,1};
    Vibration v{13,nullptr,30000000,150,0.80f};
    assert(!emit(h,&info,&v));
    expect(game?"TVR1 L 0.80 30 150":nullptr);
    if(game) {
        assert(!r.get(h,"xrSuggestInteractionProfileBindings",&p));
        Pair pair{&action,4};
        Profile profile{51,nullptr,42,1,&pair};
        auto bindActions=reinterpret_cast<Suggest>(p);
        assert(!bindActions(h,&profile));
        info.hand=0;
        v.nanoseconds=-1;
        assert(!emit(h,&info,&v));
        expect("TVR1 R 0.80 0 150");
        pair.binding=3;
        assert(!bindActions(h,&profile));
        assert(!emit(h,&info,&v));
        expect("TVR1 U 0.80 0 150");
        info.action=&action2;
        info.hand=2;
        v.amplitude=1;
        v.nanoseconds=1100000;
        assert(!emit(h,&info,&v));
        expect("TVR1 R 1.00 2 150");
        status=-1;
        assert(emit(h,&info,&v)==-1);
        status=8;
        assert(emit(h,&info,&v)==8);
        status=0;
        v.type=1000;
        assert(!emit(h,&info,&v));
        v.type=13;
        v.amplitude=0;
        assert(!emit(h,&info,&v));
        expect(nullptr);
        assert(counter==8);
        testGrip(r,h,false);
        wchar_t settings[2048]{};
        if(GetEnvironmentVariableW(L"TAV_TEST_SETTINGS",settings,2048)){
            auto check=[&](int gain,float expected){
                FILE* fp=nullptr;
                assert(!_wfopen_s(&fp,settings,L"w") && fp);
                fprintf(fp,"%d\n",gain);
                fclose(fp);
                Sleep(550);
                v.amplitude=.8f;
                assert(!emit(h,&info,&v));
                assert(last.amplitude==expected && v.amplitude==.8f);
                expect("TVR1 R 0.80 2 150");
            };
            check(50,.4f);check(200,1);check(0,0);check(-1,.8f);check(300,.8f);
            puts("PASS hands gain, clamp, mute, pause, invalid and original vest amplitudes");
        }
    }
    assert(!r.get(h,"xrDestroyInstance",&p));
    auto finish=reinterpret_cast<Destroy>(p);
    status=-1;
    assert(finish(h)==-1);
    expect(nullptr);
    status=0;
    assert(!finish(h) && ends==2);
    expect(game?"TVR1 END":nullptr);
    if(game) {
        assert(!r.create(nullptr,&chain,&h));
        expect("TVR1 READY");
        assert(!r.get(h,"xrBeginSession",&p));
        assert(!reinterpret_cast<BeginSession>(p)(&action2,h) && begins==5);
        expect("TVR1 LIVE");
        testGrip(r,h,true);
        assert(!r.get(h,"xrDestroyInstance",&p));
        assert(!reinterpret_cast<Destroy>(p)(h) && ends==3);
        expect("TVR1 END");
    }
    FreeLibrary(dll);
    closesocket(s);
    WSACleanup();
    puts("PASS");
}
