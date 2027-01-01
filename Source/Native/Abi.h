// Windows x64 ABI subset. Layout references:
// https://github.com/KhronosGroup/OpenXR-SDK/tree/main/include/openxr
// openxr.h and openxr_loader_negotiation.h
#pragma once
#include <cstdint>
#include <cstddef>
using Handle = void*;
using Path = uint64_t;
using Result = int32_t;
using Proc = void(*)();
using Get = Result(*)(Handle, const char*, Proc*);
struct Chain;
using Create = Result(*)(const void*, const Chain*, Handle*);
struct Header { uint32_t kind, revision; size_t bytes; };
struct Next { Header tag; char name[256]; Get get; Create create; Next *tail; };
struct Chain { Header tag; void *owner; char file[512]; Next *next; };
struct Loader { Header tag; uint32_t low, high; uint64_t minAPI, maxAPI; };
struct Request { Header tag; uint32_t protocol; uint64_t api; Get get; Create create; };
// XrHapticActionInfo and XrActionStateGetInfo have identical x64 layouts.
struct Action { int type; const void *next; Handle action; Path hand; };
template<class T> struct ActionState {
    int type;
    void *next;
    T current;
    uint32_t changed;
    int64_t lastChange;
    uint32_t active;
};
using BooleanState = ActionState<uint32_t>;
using FloatState = ActionState<float>;
struct Vibration { int type; const void *next; int64_t nanoseconds; float hz, amplitude; };
struct Pair { Handle action; Path binding; };
struct Profile { int type; const void *next; Path path; uint32_t count; const Pair *pairs; };
using Apply = Result(*)(Handle, const Action*, const Vibration*);
using ReadBoolean = Result(*)(Handle, const Action*, BooleanState*);
using ReadFloat = Result(*)(Handle, const Action*, FloatState*);
using Suggest = Result(*)(Handle, const Profile*);
using Intern = Result(*)(Handle, const char*, Path*);
using Destroy = Result(*)(Handle);
using BeginSession = Result(*)(Handle,const void*);
using Negotiate = Result(*)(const Loader*, const char*, Request*);
static_assert(sizeof(Next)==296 && sizeof(Chain)==544 && sizeof(Request)==48 && sizeof(Loader)==40);
static_assert(sizeof(Action)==32 && sizeof(Vibration)==32 && sizeof(Profile)==40);
static_assert(sizeof(BooleanState)==40 && sizeof(FloatState)==40);
static_assert(offsetof(BooleanState,current)==16 && offsetof(FloatState,current)==16);
static_assert(offsetof(BooleanState,active)==32 && offsetof(FloatState,active)==32);
constexpr char name[] = "XR_APILAYER_LOCAL_tav_v150";
#ifdef TAV_ISOLATED_TEST
constexpr uint16_t bridgePort = 48231;
#else
constexpr uint16_t bridgePort = 49330;
#endif
constexpr uint64_t api10 = 1ull << 48;




// x64 subsets of XrActionSpaceCreateInfo, XrSpaceLocation and stereo views.
struct Vector3 { float x,y,z; };
struct Pose { float x,y,z,w; Vector3 position; };
struct ActionSpaceInfo { int type; const void *next; Handle action; Path hand; Pose offset; };
struct SpaceLocation { int type; void *next; uint64_t flags; Pose pose; };
struct ViewInfo { int type; const void *next; int config; int64_t time; Handle base; };
struct ViewState { int type; void *next; uint64_t flags; };
struct View { int type; void *next; Pose pose; float fov[4]; };
using CreateSpace = Result(*)(Handle,const ActionSpaceInfo*,Handle*);
using Locate = Result(*)(Handle,Handle,int64_t,SpaceLocation*);
using LocateViews = Result(*)(Handle,const ViewInfo*,ViewState*,uint32_t,uint32_t*,View*);
static_assert(sizeof(ActionSpaceInfo)==64 && offsetof(ActionSpaceInfo,offset)==32);
static_assert(sizeof(SpaceLocation)==56 && offsetof(SpaceLocation,pose)==24);
static_assert(sizeof(ViewInfo)==40 && offsetof(ViewInfo,time)==24 && sizeof(ViewState)==24);
static_assert(sizeof(View)==64 && offsetof(View,pose)==16);
