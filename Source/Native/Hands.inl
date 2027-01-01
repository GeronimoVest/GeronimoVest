// Read a small local ASCII/UTF-8 setting only on feedback, at most twice a second.
std::atomic<ULONGLONG> nextPoll{0};
std::atomic<int> strength{100};
float handScale(){
    auto now=GetTickCount64(), due=nextPoll.load();
    if(now>=due && nextPoll.compare_exchange_strong(due,now+500)){
        wchar_t path[2048]{};
        auto len=GetEnvironmentVariableW(L"LOCALAPPDATA",path,2000);
        int value=100;
        if(len && len<2000 && !wcscat_s(path,L"\\TAVVest\\hands.txt")){
            HANDLE file=CreateFileW(path,GENERIC_READ,FILE_SHARE_READ|FILE_SHARE_WRITE|FILE_SHARE_DELETE,
                nullptr,OPEN_EXISTING,FILE_ATTRIBUTE_NORMAL,nullptr);
            if(file!=INVALID_HANDLE_VALUE){
                char buf[64]={};
                DWORD n=0;
                if(ReadFile(file,buf,63,&n,nullptr) && n){
                    auto start=buf+(memcmp(buf,"\xef\xbb\xbf",3)==0?3:0);
                    char *end=nullptr;
                    auto parsed=strtol(start,&end,10);
                    if(end!=start && parsed>=-1 && parsed<=200 && (!*end || strchr(" \r\n\t",*end)))
                        value=int(parsed);
                }
                CloseHandle(file);
            }
        }
        strength.store(value);
    }
    return strength.load()/100.f;
}
struct Output { Handle session; Action action; ULONGLONG busy; };
struct Pull { Handle session,base,space,other; ULONGLONG tick; Vector3 anchor; float radius; };
Output outputs[2]{};
Pull pulls[2]{};
Destroy destroyAction,destroySet;
void resetHands(){
    for(auto &o:outputs)o={};
    for(auto &p:pulls)p={};
}
Result forgetAction(Handle h,Destroy fn){
    auto res=fn(h);
    if(!res){
        AcquireSRWLockExclusive(&bindings);
        resetHands();
        ReleaseSRWLockExclusive(&bindings);
    }
    return res;
}
Result onDropAction(Handle h){return forgetAction(h,destroyAction);}
Result onDropSet(Handle h){return forgetAction(h,destroySet);}
float distance3(Vector3 a,Vector3 b){
    float x=a.x-b.x,y=a.y-b.y,z=a.z-b.z;
    return std::sqrt(x*x+y*y+z*z);
}
// The second grip may be pulling a charging handle. Estimate once on release.
// An anchored opposite hand and a short inward pull reject most normal lifts.
Output handEvent(Handle session,const char* event,bool activeInput,bool& pull){
    if(!event || strncmp(event,"TVR1 GRIP ",10) || event[10]=='U')return {};
    bool down=!strcmp(event+12,"DOWN");
    int i=event[10]=='L'?0:1;
    if(!strcmp(event+12,"HOLD")){
        auto target=outputs[i];
        return activeInput && target.session==session && GetTickCount64()>=target.busy ? target : Output{};
    }
    if(!down && strcmp(event+12,"UP"))return {};
    auto prev=pulls[i];
    pulls[i]={};
    if(!activeInput)return {};
    auto now=GetTickCount64();
    const auto &a=controllers[i],&b=controllers[1-i];
    auto tracked=[&](const Sample& s){
        return session && session==s.session && head.base && s.base==head.base &&
            s.time>0 && head.time>0 && std::abs(s.time-head.time)<=50000000 && now-s.tick<=100;
    };
    if(hands[1-i].owner && tracked(head) && tracked(a) && tracked(b)){
        float r=distance3(a.pose.position,head.pose.position);
        if(down && distance3(a.pose.position,b.pose.position)<.35f)
            pulls[i]={session,a.base,a.space,b.space,now,b.pose.position,r};
        if(!down && prev.session==session && prev.space==a.space && prev.other==b.space &&
           prev.base==a.base && now-prev.tick>=70 && now-prev.tick<=850 &&
           distance3(prev.anchor,b.pose.position)<.08f && prev.radius-r>=.09f && prev.radius-r<=.35f)
            pull=true;
    }
    auto target=outputs[i];
    return (down||pull) && target.session==session && now>=target.busy ? target : Output{};
}
void tap(Output target,bool pull,bool hold){
    if(!target.action.action)return;
    Vibration buzz{13,nullptr,pull?24000000:12000000,0,(pull?.24f:hold?.08f:.12f)*handScale()};
    // Downstream only: local taps must never be mirrored to the vest.
    if(buzz.amplitude>0)apply(target.session,&target.action,&buzz);
}
struct Steady { Handle session,base,space; ULONGLONG tick,last; Vector3 start; bool sent; };
Steady aiming[2]{};
const char* poseEvent(Handle session,const char* event){
    auto now=GetTickCount64();
    const char* msg=nullptr;
    for(int i=0;i<2;i++){
        auto& s=aiming[i];
        auto& a=controllers[i];
        if(!hands[i].owner || !session || a.session!=session || head.session!=session ||
           !head.base || head.base!=a.base || now-head.tick>100 || now-a.tick>100 ||
           a.time<=0 || head.time<=0 || std::abs(a.time-head.time)>50000000){
            s={}; continue;
        }
        auto p=a.pose.position;
        float y=p.y-head.pose.position.y;
        if(y<-.40f && y>-.88f && distance3(p,head.pose.position)<1.f &&
           event && !strcmp(event,i?"TVR1 GRIP R DOWN":"TVR1 GRIP L DOWN")){
            s={};return i?"TVR1 BELT R":"TVR1 BELT L";
        }
        if(!(y>=-.32f && y<=.16f && distance3(p,head.pose.position)>.19f)){
            s={}; continue;
        }
        if(s.session!=session || s.base!=a.base || s.space!=a.space || now-s.last>150 ||
           distance3(s.start,p)>.055f)s={session,a.base,a.space,now,now,p,false};
        s.last=now;
    }
    if(aiming[0].sent || aiming[1].sent)return nullptr;
    int first=aiming[1].session && (!aiming[0].session || aiming[1].tick<aiming[0].tick)?1:0;
    if(aiming[first].session && now-aiming[first].tick>=1000){
        aiming[first].sent=true;
        msg=first?"TVR1 STEADY R":"TVR1 STEADY L";
    }
    return msg;
}
