#define WIN32_LEAN_AND_MEAN
#include <winsock2.h>
#include <windows.h>
#include <cstring>
#include <cstdio>
#include <cmath>
#include <atomic>
#include <cstdlib>
#include "Abi.h"

namespace {
// The Windows loader supports a single live instance per process.
Get getNext;
Apply apply;
ReadBoolean readBoolean;
ReadFloat readFloat;
Suggest suggest;
Destroy destroy;
BeginSession beginSession;
Handle active;
Path left, right, leftOutput, rightOutput;
Path leftValue, rightValue, leftClick, rightClick;
Path leftTrigger, rightTrigger, leftTriggerClick, rightTriggerClick;
SOCKET sender = INVALID_SOCKET;
sockaddr_in endpoint{};
SRWLOCK bindings = SRWLOCK_INIT;
struct Mapping { Handle action; int mask; };
Mapping known[64]{};

// An action may be suggested for different controls across profiles. Store
// a four-bit mask: squeeze L/R = 1/2 and trigger L/R = 4/8.
// Reject unrelated and mixed controls, never guess a hand for shared triggers.
struct Candidate { Handle action; Path profile; int mask; };
Candidate candidates[2048]{};
size_t candidateCount, inputCount;
bool overflow;
Mapping inputs[64]{};
struct PressState { Handle owner; ULONGLONG edge, pulse; };
PressState triggers[2]{};
PressState hands[3]{}; // left, right, aggregate with unknown hand

void resetHands();
#include "Pack.inl"
#include "Hands.inl"

bool isGame() {
    wchar_t path[2048];
    DWORD n=GetModuleFileNameW(nullptr,path,2048);
    if (!n || n>=2048) return false;
    auto slash=wcsrchr(path,L'\\');
    return slash && !_wcsicmp(slash+1,L"Tactical Assault VR.exe");
}
void post(const char *data) {
    if(sender!=INVALID_SOCKET)
        sendto(sender,data,int(strlen(data)),0,reinterpret_cast<sockaddr*>(&endpoint),sizeof(endpoint));
}
void begin() {
    WSADATA data;
    if(WSAStartup(MAKEWORD(2,2),&data)) return;
    sender=WSASocketW(AF_INET,SOCK_DGRAM,IPPROTO_UDP,nullptr,0,WSA_FLAG_NO_HANDLE_INHERIT);
    u_long flag=1;
    if(sender==INVALID_SOCKET || ioctlsocket(sender,FIONBIO,&flag)) {
        if(sender!=INVALID_SOCKET) closesocket(sender);
        sender=INVALID_SOCKET;
        WSACleanup();
        return;
    }
    endpoint.sin_family=AF_INET;
    endpoint.sin_addr.s_addr=htonl(INADDR_LOOPBACK);
    endpoint.sin_port=htons(bridgePort);
    post("TVR1 READY");
}
Result startSession(Handle session,const void *info) {
    Result result=beginSession(session,info);
    if(result==0) {
        AcquireSRWLockExclusive(&bindings);
        head=controllers[0]=controllers[1]={};resetHands();aiming[0]=aiming[1]={};
        memset(hands,0,sizeof hands);
        memset(triggers,0,sizeof triggers);
        ReleaseSRWLockExclusive(&bindings);
        post("TVR1 LIVE");
    }
    return result;
}
Result shutdownInstance(Handle instance) {
    Result result=destroy(instance);
    if(result==0 && instance==active) {
        post("TVR1 END");
        active=nullptr;
        if(sender!=INVALID_SOCKET) {
            closesocket(sender);
            sender=INVALID_SOCKET;
            WSACleanup();
        }
        AcquireSRWLockExclusive(&bindings);
        memset(spaces,0,sizeof spaces);memset(posePaths,0,sizeof posePaths);
        head=controllers[0]=controllers[1]={};resetHands();aiming[0]=aiming[1]={};
        memset(known,0,sizeof(known));
        candidateCount=inputCount=0;
        overflow=false;
        memset(hands,0,sizeof hands);
        memset(triggers,0,sizeof triggers);
        leftValue=rightValue=leftClick=rightClick=0;
        leftTrigger=rightTrigger=leftTriggerClick=rightTriggerClick=0;
        left=right=leftOutput=rightOutput=0;
        ReleaseSRWLockExclusive(&bindings);
    }
    return result;
}
int bindingMask(Path path) {
    if(!path) return 0;
    if(poseMask(path))return poseMask(path);
    if(path==leftTrigger || path==leftTriggerClick) return 4;
    if(path==rightTrigger || path==rightTriggerClick) return 8;
    if(path==leftValue || path==leftClick) return 1;
    if(path==rightValue || path==rightClick) return 2;
    return 0;
}
int inputMask(Handle action) {
    for(size_t i=0;i<inputCount;i++) if(inputs[i].action==action) return inputs[i].mask;
    return 0;
}
void refreshInputs() {
    inputCount=0;
    // Incomplete suggestions could hide an unrelated binding. Fail closed.
    if(!overflow) for(size_t i=0;i<candidateCount && inputCount<_countof(inputs);i++) {
        const auto &c=candidates[i];
        if(!c.mask || inputMask(c.action)) continue;
        int mask=c.mask;
        for(size_t j=0;j<candidateCount;j++) if(candidates[j].action==c.action) {
            if(!candidates[j].mask) { mask=0; break; }
            mask|=candidates[j].mask;
        }
        if(mask && mask<16 && !((mask&3) && (mask&12))) inputs[inputCount++]={c.action,mask};
    }
    for(int i=0;i<2;i++) {
        auto &hand=triggers[i];
        if(hand.owner && !(inputMask(hand.owner)&(4<<i))) hand={};
    }
    for(int i=0;i<3;i++) {
        auto &hand=hands[i];
        if(hand.owner && (inputMask(hand.owner)&(i+1))!=(i+1)) hand={};
    }
}
Result remember(Handle instance,const Profile *p) {
    auto result=suggest(instance,p);
    if(result!=0 || !p || (p->count && !p->pairs)) return result;
    AcquireSRWLockExclusive(&bindings);
    for(size_t i=0;i<candidateCount;) {
        if(candidates[i].profile==p->path) candidates[i]=candidates[--candidateCount];
        else ++i;
    }
    for(uint32_t i=0;i<p->count;i++) {
        auto pair=p->pairs[i];
        if(!pair.binding || !pair.action) continue;
        int mask=pair.binding==leftOutput ? 1 : pair.binding==rightOutput ? 2 : 0;
        if(!mask) {
            if(candidateCount<_countof(candidates))
                candidates[candidateCount++]={pair.action,p->path,bindingMask(pair.binding)};
            else overflow=true;
            continue;
        }
        for(auto &m:known) if(!m.action || m.action==pair.action) {
            m.action=pair.action;
            m.mask|=mask;
            break;
        }
    }
    refreshInputs();
    ReleaseSRWLockExclusive(&bindings);
    return result;
}

// Called under bindings only after the runtime filled a successful result.
// Hold pulses follow game polling, with no extra OpenXR calls or timer thread.
template<class T> const char *inputEvent(const Action *a,const ActionState<T> *state) {
    int mask=inputMask(a->action);
    const bool trigger=(mask&12)!=0;
    if(trigger) mask>>=2;
    if(a->hand) mask&=a->hand==left ? 1 : a->hand==right ? 2 : 0;
    if(!mask || (trigger && mask==3)) return nullptr;

    static constexpr const char *messages[][3]={
        {"TVR1 GRIP L DOWN","TVR1 GRIP L UP","TVR1 GRIP L HOLD"},
        {"TVR1 GRIP R DOWN","TVR1 GRIP R UP","TVR1 GRIP R HOLD"},
        {"TVR1 GRIP U DOWN","TVR1 GRIP U UP","TVR1 GRIP U HOLD"},
        {"TVR1 TRIGGER L DOWN","TVR1 TRIGGER L UP","TVR1 TRIGGER L HOLD"},
        {"TVR1 TRIGGER R DOWN","TVR1 TRIGGER R UP","TVR1 TRIGGER R HOLD"}
    };
    const auto &event=messages[(trigger ? 3 : 0)+mask-1];
    auto &hand=trigger ? triggers[mask-1] : hands[mask-1];
    // Another binding's idle sample must not release a held control.
    if(hand.owner && hand.owner!=a->action) return nullptr;
    if(!state->active) {
        if(!hand.owner) return nullptr;
        hand={};
        return event[1];
    }
    const float value=static_cast<float>(state->current);
    if(!(value>=0 && value<=1)) return nullptr;
    const bool down=hand.owner ? value>0.35f : value>=0.65f;
    const auto now=GetTickCount64();
    if(down!=(hand.owner!=nullptr)) {
        if(!trigger && hand.edge && now-hand.edge<40) return nullptr;
        hand={down ? a->action : nullptr,now,now};
        return event[down ? 0 : 1];
    }
    if(down && now-hand.pulse>=(trigger ? 120ULL : 900ULL)) {
        hand.pulse=now;
        return event[2];
    }
    return nullptr;
}
template<class T> Result observe(Handle session,Result result,const Action *a,const ActionState<T> *state) {
    if(result!=0 || !a || !a->action || !state || sender==INVALID_SOCKET) return result;
    AcquireSRWLockExclusive(&bindings);
    const char *event=inputEvent(a,state);
    bool pull=false;
    Output target=handEvent(session,event,state->active!=0,pull);
    const char* extra=poseEvent(session,event);
    const char *pack=event && state->active ? packEvent(session,event) : nullptr;
    ReleaseSRWLockExclusive(&bindings);
    if(extra)post(extra);
    if(event) post(event);
    if(pack) post(pack);
    if(pull)post(event[10]=='L'?"TVR1 SLIDE L":"TVR1 SLIDE R");
    tap(target,pull,event && !strcmp(event+12,"HOLD"));
    return result;
}
Result onBoolean(Handle session,const Action *a,BooleanState *state) {
    return observe(session,readBoolean(session,a,state),a,state);
}
Result onFloat(Handle session,const Action *a,FloatState *state) {
    return observe(session,readFloat(session,a,state),a,state);
}
char side(const Action *a) {
    if(a->hand) return a->hand==left ? 'L' : a->hand==right ? 'R' : 'U';
    int mask=0;
    AcquireSRWLockShared(&bindings);
    for(auto &m:known) if(m.action==a->action) { mask=m.mask; break; }
    ReleaseSRWLockShared(&bindings);
    return mask==1 ? 'L' : mask==2 ? 'R' : 'U';
}
Result mirror(Handle session,const Action *a,const Vibration *v) {
    Vibration changed{};
    const Vibration* pass=v;
    if(v && v->type==13 && v->amplitude>0 && v->amplitude<=1){
        float gain=handScale();
        if(gain>=0 && gain!=1){
            changed=*v;
            changed.amplitude=fminf(1,v->amplitude*gain);
            pass=&changed;
        }
    }
    auto result=apply(session,a,pass);
    if(result!=0 || !a || !v || v->type!=13 || sender==INVALID_SOCKET) return result;
    if(!(v->amplitude>0 && v->amplitude<=1 && v->hz>=0 && v->hz<=100000)) return result;
    int amplitude=int(v->amplitude*100+0.5f);
    int ms=v->nanoseconds<=0 ? 0 : v->nanoseconds>=60000000000LL ? 60000 :
        int((v->nanoseconds+999999)/1000000);
    char label=side(a);
    if(session && a->action && !a->next && (label=='L' || label=='R')){
        AcquireSRWLockExclusive(&bindings);
        outputs[label=='L'?0:1]={session,*a,GetTickCount64()+ULONGLONG(ms>0?ms:10)};
        ReleaseSRWLockExclusive(&bindings);
    }
    char data[80];
    if(amplitude>0 && snprintf(data,sizeof data,"TVR1 %c %d.%02d %d %d",
           label,amplitude/100,amplitude%100,ms,int(v->hz+0.5f))>0) post(data);
    return result;
}
template<typename T> T resolve(Handle h,const char *key) {
    Proc p=nullptr;
    if(getNext(h,key,&p)!=0) return nullptr;
    return reinterpret_cast<T>(p);
}
Result dispatch(Handle instance,const char *key,Proc *out) {
    if(!getNext) return -7;
    auto result=getNext(instance,key,out);
    if(result==0 && active && instance==active && key && out && *out) {
        if(createSpace && locateSpace && locateViews && destroySpace && destroySession){
            if(!strcmp(key,"xrCreateActionSpace")) *out=reinterpret_cast<Proc>(onCreateSpace);
            if(!strcmp(key,"xrLocateSpace")) *out=reinterpret_cast<Proc>(onLocate);
            if(!strcmp(key,"xrLocateViews")) *out=reinterpret_cast<Proc>(onViews);
            if(!strcmp(key,"xrDestroySpace")) *out=reinterpret_cast<Proc>(onDestroySpace);
            if(!strcmp(key,"xrDestroySession")) *out=reinterpret_cast<Proc>(onDestroySession);
        }
        if(destroyAction && !strcmp(key,"xrDestroyAction"))*out=reinterpret_cast<Proc>(onDropAction);
        if(destroySet && !strcmp(key,"xrDestroyActionSet"))*out=reinterpret_cast<Proc>(onDropSet);
        if(!strcmp(key,"xrApplyHapticFeedback")) *out=reinterpret_cast<Proc>(mirror);
        if(readBoolean && !strcmp(key,"xrGetActionStateBoolean")) *out=reinterpret_cast<Proc>(onBoolean);
        if(readFloat && !strcmp(key,"xrGetActionStateFloat")) *out=reinterpret_cast<Proc>(onFloat);
        if(!strcmp(key,"xrDestroyInstance")) *out=reinterpret_cast<Proc>(shutdownInstance);
        if(beginSession && !strcmp(key,"xrBeginSession")) *out=reinterpret_cast<Proc>(startSession);
        if(suggest && !strcmp(key,"xrSuggestInteractionProfileBindings")) *out=reinterpret_cast<Proc>(remember);
        if(!strcmp(key,"xrGetInstanceProcAddr")) *out=reinterpret_cast<Proc>(dispatch);
    }
    return result;
}
// The implicit layer can be enumerated by any x64 OpenXR application.
// In other programs, pass through the original pointers without querying
// any action, touching Winsock or installing a haptics dispatch wrapper.
Result forwardGet(Handle instance,const char *key,Proc *out) {
    return getNext ? getNext(instance,key,out) : -7;
}
Result forwardCreate(const void *info,const Chain *chain,Handle *out) {
    if(!chain || !chain->next || !chain->next->create || !chain->next->get || !out) return -6;
    Next *next=chain->next;
    Chain rest=*chain;
    rest.next=next->tail;
    getNext=next->get;
    return next->create(info,&rest,out);
}
Result createInstance(const void *info,const Chain *chain,Handle *out) {
    auto result=forwardCreate(info,chain,out);
    if(result!=0) return result;
    auto h=*out;
    destroyAction=resolve<Destroy>(h,"xrDestroyAction");
    destroySet=resolve<Destroy>(h,"xrDestroyActionSet");
    destroy=resolve<Destroy>(h,"xrDestroyInstance");
    beginSession=resolve<BeginSession>(h,"xrBeginSession");
    apply=resolve<Apply>(h,"xrApplyHapticFeedback");
    readBoolean=resolve<ReadBoolean>(h,"xrGetActionStateBoolean");
    readFloat=resolve<ReadFloat>(h,"xrGetActionStateFloat");
    suggest=resolve<Suggest>(h,"xrSuggestInteractionProfileBindings");
    createSpace=resolve<CreateSpace>(h,"xrCreateActionSpace");
    locateSpace=resolve<Locate>(h,"xrLocateSpace");
    locateViews=resolve<LocateViews>(h,"xrLocateViews");
    destroySpace=resolve<Destroy>(h,"xrDestroySpace");
    destroySession=resolve<Destroy>(h,"xrDestroySession");
    auto intern=resolve<Intern>(h,"xrStringToPath");
    if(!destroy || !apply) return result;
    if(intern) {
        if(intern(h,"/user/hand/left/input/grip/pose",&posePaths[0])!=0) posePaths[0]=0;
        if(intern(h,"/user/hand/right/input/grip/pose",&posePaths[1])!=0) posePaths[1]=0;
        if(intern(h,"/user/hand/left/input/aim/pose",&posePaths[2])!=0) posePaths[2]=0;
        if(intern(h,"/user/hand/right/input/aim/pose",&posePaths[3])!=0) posePaths[3]=0;
        intern(h,"/user/hand/left",&left);
        intern(h,"/user/hand/right",&right);
        intern(h,"/user/hand/left/output/haptic",&leftOutput);
        intern(h,"/user/hand/right/output/haptic",&rightOutput);
        if(intern(h,"/user/hand/left/input/squeeze/value",&leftValue)!=0) leftValue=0;
        if(intern(h,"/user/hand/right/input/squeeze/value",&rightValue)!=0) rightValue=0;
        if(intern(h,"/user/hand/left/input/squeeze/click",&leftClick)!=0) leftClick=0;
        if(intern(h,"/user/hand/right/input/squeeze/click",&rightClick)!=0) rightClick=0;
        if(intern(h,"/user/hand/left/input/trigger/value",&leftTrigger)!=0) leftTrigger=0;
        if(intern(h,"/user/hand/right/input/trigger/value",&rightTrigger)!=0) rightTrigger=0;
        if(intern(h,"/user/hand/left/input/trigger/click",&leftTriggerClick)!=0) leftTriggerClick=0;
        if(intern(h,"/user/hand/right/input/trigger/click",&rightTriggerClick)!=0) rightTriggerClick=0;
    }
    active=h;
    begin();
    return result;
}
}
extern "C" __declspec(dllexport) Result xrNegotiateLoaderApiLayerInterface(
    const Loader *loader,const char *layer,Request *request) {
    if(!loader || !request || !layer || strcmp(layer,name) ||
       loader->tag.kind!=1 || request->tag.kind!=2 ||
       loader->tag.bytes<sizeof(Loader) || request->tag.bytes<sizeof(Request) ||
       loader->low>1 || loader->high<1 || loader->maxAPI<api10) return -6;
    request->protocol=1;
    request->api=api10;
    const bool game=isGame();
    request->get=game ? dispatch : forwardGet;
    request->create=game ? createInstance : forwardCreate;
    return 0;
}
