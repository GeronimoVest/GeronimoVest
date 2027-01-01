// Passive shoulder gesture estimate. No extra locate calls or coordinate packets.
// All access to these small, bounded caches is serialized by bindings.
CreateSpace createSpace;
Locate locateSpace;
LocateViews locateViews;
Destroy destroySpace,destroySession;
Path posePaths[4]{};
struct HandSpace { Handle space,session; int side; };
HandSpace spaces[64]{};
struct Sample { Handle session,space,base; int64_t time; ULONGLONG tick; Pose pose; };
Sample head{},controllers[2]{};

int poseMask(Path p){
    for(int i=0;i<4;i++)if(p && posePaths[i]==p)return 16<<i;
    return 0;
}
int poseSide(const ActionSpaceInfo& a){
    if(overflow || !a.action)return -1;
    int sides=0;
    for(size_t i=0;i<candidateCount;i++)if(candidates[i].action==a.action){
        int mask=candidates[i].mask;
        if(mask<16)return -1;
        sides|=(mask>>4)|(mask>>6);
    }
    sides&=3;
    if(a.hand)sides&=a.hand==left?1:a.hand==right?2:0;
    return sides==1?0:sides==2?1:-1;
}
Result onCreateSpace(Handle session,const ActionSpaceInfo* info,Handle* out){
    auto result=createSpace(session,info,out);
    if(!result && info && out && *out){
        AcquireSRWLockExclusive(&bindings);
        int index=poseSide(*info);
        if(index>=0)for(auto &s:spaces)if(!s.space){s={*out,session,index};break;}
        ReleaseSRWLockExclusive(&bindings);
    }
    return result;
}
void forgetPoses(Handle value,bool session){
    for(auto &s:spaces)if((session?s.session:s.space)==value)s={};
    auto clear=[&](Sample& p){
        if(session ? p.session==value : (p.space==value||p.base==value))p={};
    };
    clear(head);clear(controllers[0]);clear(controllers[1]);
}
Result onDestroySpace(Handle h){
    auto result=destroySpace(h);
    if(!result){
        AcquireSRWLockExclusive(&bindings);
        forgetPoses(h,false);
        ReleaseSRWLockExclusive(&bindings);
    }
    return result;
}
Result onDestroySession(Handle h){
    auto result=destroySession(h);
    if(!result){
        AcquireSRWLockExclusive(&bindings);
        forgetPoses(h,true);resetHands();
        ReleaseSRWLockExclusive(&bindings);
    }
    return result;
}
Result onLocate(Handle space,Handle base,int64_t time,SpaceLocation* out){
    auto result=locateSpace(space,base,time,out);
    AcquireSRWLockExclusive(&bindings);
    for(const auto &s:spaces)if(space && space==s.space){
        auto& p=controllers[s.side];
        // Require valid and tracked position, including on tracking loss.
        if(!result && out && (out->flags&10)==10)p={s.session,space,base,time,GetTickCount64(),out->pose};
        else p={};
        break;
    }
    ReleaseSRWLockExclusive(&bindings);
    return result;
}
Result onViews(Handle session,const ViewInfo* info,ViewState* state,uint32_t capacity,uint32_t* count,View* views){
    auto result=locateViews(session,info,state,capacity,count,views);
    if(!capacity)return result; // Enumeration only.
    AcquireSRWLockExclusive(&bindings);
    head={};
    if(!result && info && views && count && *count && *count<=capacity && state && (state->flags&15)==15){
        head={session,nullptr,info->base,info->time,GetTickCount64(),views[0].pose};
        if(*count>1){
            auto& a=head.pose.position;
            auto b=views[1].pose.position;
            a={(a.x+b.x)*.5f,(a.y+b.y)*.5f,(a.z+b.z)*.5f};
        }
    }
    ReleaseSRWLockExclusive(&bindings);
    return result;
}
const char* packEvent(Handle session,const char* event){
    bool draw=!strcmp(event,"TVR1 GRIP L DOWN")||!strcmp(event,"TVR1 GRIP R DOWN");
    if(!draw && strcmp(event,"TVR1 GRIP L UP") && strcmp(event,"TVR1 GRIP R UP"))return nullptr;
    bool isLeft=event[10]=='L';
    const auto &p=controllers[isLeft?0:1];
    auto now=GetTickCount64();
    if(!session||session!=head.session||session!=p.session||!p.base||p.base!=head.base||
       p.time<=0||head.time<=0||std::abs(p.time-head.time)>50000000||
       now-p.tick>100||now-head.tick>100)return nullptr;
    // Project headset +Z (behind) onto the floor, ignoring head pitch and roll.
    const auto& q=head.pose;
    float bx=2*(q.x*q.z+q.y*q.w), bz=1-2*(q.x*q.x+q.y*q.y);
    float len=std::sqrt(bx*bx+bz*bz);
    if(!(len>.35f))return nullptr;
    float dx=p.pose.position.x-q.position.x,dy=p.pose.position.y-q.position.y,dz=p.pose.position.z-q.position.z;
    float lateral=(dx*bz-dz*bx)/len*(isLeft?-1.f:1.f), rear=(dx*bx+dz*bz)/len;
    if(!(lateral>=.08f && lateral<=.50f && dy>=-.32f && dy<=.32f &&
         rear<=.48f && (rear>=.035f || (dy>=.04f && rear>=-.10f))))return nullptr;
    return isLeft?(draw?"TVR1 PACK L DRAW":"TVR1 PACK L STOW"):(draw?"TVR1 PACK R DRAW":"TVR1 PACK R STOW");
}
