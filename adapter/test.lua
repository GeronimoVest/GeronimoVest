-- Run from parent of adapter/ with a standalone Lua interpreter. No real event file.
local hooks, lines = {}, {}
function RegisterHook(k,f) hooks[k:match(":(.+)$")] = f; return 1,2 end
local function param(o) return {get=function()return o end} end
local function asset(n) return {IsValid=function()return true end,GetFName=function()return {ToString=function()return n end} end} end
local function player(isLocal)
    local p=asset("")
    p.GetFullName=function() return "BP_PlayerCharacter_C" end
    p.IsLocallyControlled=function()return isLocal end
    p.IsPlayerControlled=function()return true end
    p.IsLocalController=p.IsLocallyControlled
    p.GetAddress=function()return isLocal and 1 or 2 end
    p.K2_GetActorLocation=function()return {X=0,Y=0,Z=0} end
    p.GetActorForwardVector=function()return {X=1,Y=0,Z=0} end
    p.GetActorRightVector=function()return {X=0,Y=1,Z=0} end
    return p
end
local me,other=player(true),player(false)
local gs,gun=asset(""),asset("")
gs.bUseVirtualStock=true
gs.VirtualStockSettings={StockLerpValue=0}
gun.GetHoldingCharacter=function()return me end
gun.GetGSGun=function()return gs end
function FindAllOf(n) assert(n=="GunReceiver"); return {gun} end
os.getenv=function() return "TEST" end
io.open=function(path,mode)
    assert(path=="TEST/Geronimo/Saved/GeronimoVest.events" and mode=="ab")
    return {write=function(_,s)table.insert(lines,s);return true end, close=function()return true end}
end
dofile("adapter/GeronimoVest/Scripts/main.lua")
local function tick() hooks.ReceiveTick(param(me),param(0.1)) end
hooks.ReceiveTick(param(other),param(0.1))
assert(#lines==0)
tick()
hooks.PlayHapticEffect(param(other),param(asset("Haptic_Fire_Rifle")),param(0))
hooks.PlayHapticEffect(param(me),param(asset("Haptic_GripGeneral")),param(0))
assert(#lines==1)
hooks.PlayHapticEffect(param(me),param(asset("Haptic_Fire_Rifle")),param(1))
hooks.ReceiveAnyDamage(param(other),param(42))
hooks.ReceivePointDamage(param(me),param(10))
hooks.ReceiveAnyDamage(param(me),param(10))
hooks.PlayAnimMontage(param(me),param(asset("Fists_Kick_Front_L_Montage")))
local function blast(d) hooks.SpawnSystemAtLocation(nil,nil,param(asset("NS_Explosion_Small_9bang")),param({X=d,Y=0,Z=0})) end
blast(1201)
assert(#lines==4)
blast(1100)
gs.VirtualStockSettings.StockLerpValue=1
tick();tick();tick()
hooks.ReceiveRadialDamage(param(me),param(42))
for i=1,50 do tick() end
local expect={"READY U","RIFLE R","HIT U","KICK L","BANG F","STOCK U","BLAST U","READY U"}
assert(#lines==#expect,"event count "..#lines)
for i,k in ipairs(expect) do assert(lines[i]:match("^GRV2 %d+ "..i.." "..k.."\n$"),lines[i]) end
print("PASS adapter event types, local-only filters, suppression, distance, stock edge and heartbeat")
local function v(x,y,z) return {X=x,Y=y,Z=z or 0} end
local function point(actor,loc,dir,damage)
    hooks.ReceivePointDamage(param(actor),param(damage or 15),param(nil),param(loc),param(nil),param(nil),param(nil),param(dir))
end
local function any() hooks.ReceiveAnyDamage(param(me),param(15)) end
local function radial(actor) hooks.ReceiveRadialDamage(param(actor),param(15)) end
local function check(n,k)
    assert(#lines==n+1 and lines[#lines]:match(" "..k.."\n$"),"Expected "..k.." after "..n.." got "..#lines.." "..lines[#lines])
end
me.K2_GetActorLocation=function()return v(40,60,100) end
local backup
function ExecuteWithDelay(ms,fn) assert(ms==40); backup=fn end
function ExecuteInGameThread(fn) fn() end
for _,test in ipairs({
    {v(59,60,140),"F"}, {v(20,60,125),"B"},
    {v(60,40,88),"FL"}, {v(60,80,110),"FR"}, {v(20,40,90),"BL"}, {v(20,80,80),"BR"},
    {v(40,60),"U"}, {v(40,76),"U"}, {v(1e12,80),"U"}, {v(0/0,80),"U"},
    {v(40,60),"BR",v(-.8,.6)}, {nil,"FL",v(.8,-.6)},
    {nil,"U",v(0,0,1)}, {nil,"U",v(1,1)}, {v(60,60),"F",v(-1,0)}
}) do
    tick()
    local n=#lines
    any()
    assert(#lines==n)
    point(me,test[1],test[3])
    any()
    backup()
    tick()
    check(n,"HIT "..test[2])
end
me.GetActorForwardVector=function()return v(0,1) end
me.GetActorRightVector=function()return v(-1,0) end
local n=#lines
point(me,v(60,80))
check(n,"HIT FL")
tick()
me.GetActorRightVector=nil
point(me,v(60,80))
check(n+1,"HIT U")
tick()
n=#lines
point(other,v(60,80)); point(me,v(60,80),nil,0); radial(other); tick()
assert(#lines==n)
any();radial(me);any();backup();tick()
check(n,"BLAST U")
any();tick();backup()
check(n+1,"HIT U")
tick()
any();backup();tick()
check(n+2,"HIT U")
tick()
radial(me);any();tick()
check(n+3,"BLAST U")
print("PASS hit sectors, rotated pawn, missing and invalid vectors, generic fallback, point and radial deduplication in either order")

-- Simulate the two replicated grip arrays and locally controlled VR camera.
local function array(data)
    return {ForEach=function(self,f) for i,entry in ipairs(data) do f(i,param(entry)) end end}
end
local function obj(label,id)
    local o=asset(label)
    o.GetFullName=function() return label end
    o.GetAddress=function() return id end
    return o
end
local function fired(kind,hand)
    hooks.PlayHapticEffect(param(me),param(asset("Haptic_Fire_"..kind)),param(hand or 1))
end
local function event(fn,kind)
    local before=#lines; fn(); check(before,kind)
end
local function count(kind)
    local result=0
    for _,s in ipairs(lines) do if s:match(" "..kind.." [LRU]+\n$") then result=result+1 end end
    return result
end
local entries={}
local controller=asset("GripMotionControllerComponent")
controller.GrippedObjects=array(entries)
controller.LocallyGrippedObjects=array(entries)
me.LeftMotionController=controller
local captive=obj("BP_ShoulderGrabPoint_C",100)
entries[1]={GrippedObject=captive,GripDistance=0}
other.LeftMotionController=controller
n=#lines
hooks.ReceiveTick(param(other),param(.10))
assert(#lines==n)
tick()
assert(count("GRAB")==1)
for _=1,5 do tick() end
assert(count("HOLD")==1)
me.GetVelocity=function() return v(45,10) end
for _=1,8 do tick() end
assert(count("DRAG")==1)
entries[1].GripDistance=12
event(tick,"STRUGGLE L")
tick();tick()
entries[1]=nil
event(tick,"RELEASE L")
tick()
local component=obj("GripComponent",101)
component.GetOwner=function() return obj("BP_AICharacter_HVT_C",102) end
entries[1]={GrippedObject=component}
event(tick,"GRAB L")
entries[1]=nil
event(tick,"RELEASE L")
local weapon=obj("GunReceiver",103)
weapon.GunAudioDataAsset=obj("DA_GunSFX_MP5",104)
weapon.K2_GetActorLocation=function()return v(40,0,100) end
weapon.GetActorForwardVector=function()return v(1,0) end
entries[1]={GrippedObject=weapon}
event(tick,"PICKUP L")
local camera=asset("Camera")
camera.K2_GetComponentLocation=function()return v(0,0,100) end
camera.GetForwardVector=function()return v(1,0) end
me.VRReplicatedCamera=camera
event(tick,"AIM L")
tick();tick()
assert(count("AIM")==1)
event(function() fired("Rifle",0) end,"SMG L")
tick()
weapon.GunAudioDataAsset=obj("DA_KAC_M110SASS",105)
event(function() fired("Rifle",0) end,"PRECISION L")
tick()
weapon.MuzzlePtr=asset("Muzzle")
weapon.MuzzlePtr.bIsSuppressor=true
event(function() fired("Rifle",0) end,"SUPPRESSED L")
tick()
event(function() fired("Pistol") end,"PISTOL R")
tick()
event(function() fired("Shotgun") end,"SHOTGUN R")
tick()
me.GetActorForwardVector=function()return v(1,0) end
me.GetActorRightVector=function()return v(0,1) end
local function fly(x)
    hooks.PlaySoundAtLocation(nil,nil,param(asset("outdoor_supersonic_bulletby_whizz_01")),param(v(x,160,100)))
end
n=#lines
fly(900)
hooks.PlaySoundAtLocation(nil,nil,param(asset("Other")),param(v(120,160,100)))
assert(#lines==n)
fly(140); fly(140)
check(n,"WHIZ FR")
tick();tick()
event(function() fly(40) end,"WHIZ R")
tick();tick()
event(function()
    hooks.SpawnSoundAtLocation(nil,nil,param(asset("outdoor_supersonic_bulletby_02")),param(v(40,-40,100)))
end,"WHIZ L")
print("PASS shoulder and HVT grip lifecycle, movement, displacement, release, gear, aim, weapon families, flyby range, direction and deduplication")

-- Unknown fire hand needs two recent, readable grip lists and a unique receiver.
tick()
event(function() fired("Rifle",2) end,"RIFLE U")
local rightEntries={}
local rightController=asset("GripMotionControllerComponent")
rightController.GrippedObjects=array(rightEntries)
me.RightMotionController=rightController
tick()
event(function() fired("Rifle",2) end,"SUPPRESSED L")
rightEntries[1]={GrippedObject=weapon}
tick()
event(function() fired("Rifle",2) end,"RIFLE U")
entries[1]=nil
tick()
event(function() fired("Pistol",2) end,"SUPPRESSED R")
tick()
event(function() fired("Pistol",0) end,"PISTOL L")
print("PASS unknown fire hand, unique receiver left/right, shared receiver and explicit hand precedence")

local function spawn(id,loc)
    hooks.SpawnSystemAtLocation(nil,nil,param(asset("NS_Explosion_Small_"..id)),param(loc))
end
n=#lines
spawn("9bang",v(1241,60,100))
spawn("Flashbang",v(40,60,1301))
spawn("Flashbang",v(0/0,80,100))
spawn("Other",v(130,150,100))
spawn("Grenade",nil)
assert(n==#lines)
event(function() spawn("9bang",v(1240,60,100)) end,"BANG F")
spawn("9bang",v(1230,60,100))
assert(#lines==n+1)
event(function() spawn("9bang",v(240,-140,100)) end,"BANG FL")
event(function() spawn("Flashbang",v(-160,260,100)) end,"FLASHBANG BR")
event(function() spawn("Grenade",v(-160,-140,100)) end,"NEAR BL")
event(function() spawn("DoorBreach",v(40,260,100)) end,"HOTBLAST U")
n=#lines
spawn("DoorBreach",v(40,261,100))
assert(n==#lines)
tick()
event(function() spawn("DoorBreach",v(40,261,100)) end,"NEAR U")
event(function() spawn("Grenade",v(100,120,100)) end,"HOTBLAST FR")
event(function() spawn("Grenade",v(0,0,0)) end,"NEAR U")
event(function() spawn("Grenade",v(40,60,301)) end,"NEAR U")
event(function() spawn("Flashbang",v(100,120,100)) end,"FLASHBANG FR")
tick()
event(function() spawn("9bang",v(1240,60,100)) end,"BANG F")
me.GetActorRightVector=nil
event(function() spawn("Flashbang",v(140,80,100)) end,"FLASHBANG U")
local bangs=count("BANG")
for i=1,35 do tick() end
assert(count("BANG")==bangs)
print("PASS Niagara range, finite coordinates, sectors, fallback, duplicate rejection and observed accents only")

local pull=0
weapon.GetHoldingCharacter=function() return me end
weapon.GetCurrentSlideProgress=function() return pull end
weapon.CurrentMagazine=obj("GunMagazine",201)
tick()
assert(count("RELOAD")==0)
weapon.CurrentMagazine=nil
tick()
weapon.CurrentMagazine=obj("GunMagazine",202)
tick(); tick()
assert(count("RELOAD")==1)
local function contact(actor,wall,normal,force)
    hooks.ReceiveHit(param(actor),nil,param(wall),nil,nil,nil,param(normal),param(force))
end
local wall=obj("StaticMeshActor",203)
local function bump() contact(weapon,wall,v(1,0),v(15,0)) end
contact(other,wall,v(1,0),v(15,0))
contact(weapon,other,v(1,0),v(15,0))
contact(weapon,wall,v(0,0,1),v(0,0,15))
contact(weapon,wall,v(1,0),v(0,0))
assert(count("BUMP")==0)
event(bump,"BUMP R"); bump()
assert(count("BUMP")==1)
fired("Pistol",1)
pull=1
for i=1,5 do tick() end
assert(count("SLIDE")==0)
pull=0; tick(); pull=.8; tick(); pull=0; tick()
assert(count("SLIDE")==0)
pull=.85; tick(); tick(); tick()
assert(count("SLIDE")==1)
weapon.GetCurrentBoltProgress=weapon.GetCurrentSlideProgress
weapon.GetCurrentSlideProgress=nil
pull=0; tick(); pull=.9; tick(); tick(); tick()
assert(count("SLIDE")==2)
weapon.GetHoldingCharacter=function()return other end
tick(); bump()
weapon.CurrentMagazine=obj("GunMagazine",204)
tick()
assert(count("RELOAD")==1 and count("BUMP")==1)
print("PASS local receiver magazine insertion, slide/bolt hold, shot lockout, wall impulse and remote rejection")
local function stow(actor,id,pos)
    hooks.PlaySoundAtLocation(nil,param(actor),param(asset(id or "SFX_Pistol_Holster")),param(pos or v(55,70,95)))
end
n=#lines
stow(me)
weapon.GetHoldingCharacter=function()return me end
stow(other)
stow(me,"Pistol_Unholster")
stow(me,nil,v(40,60,226))
stow(me,nil,v(0,0,0))
assert(#lines==n)
event(function() stow(weapon) end,"HOLSTER R")
stow(me)
assert(count("HOLSTER")==1)
for i=1,4 do tick() end
event(function() stow(me,"Weapon_Holster") end,"HOLSTER R")
rightEntries[1]=nil
for i=1,4 do tick() end
stow(me)
assert(count("HOLSTER")==2)
print("PASS candidate holster sounds, local receiver ownership, proximity, draw rejection and deduplication")
