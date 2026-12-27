-- GeronimoVest 1.5.4. Optional read-only gameplay event adapter for UE4SS.
-- No game object properties are assigned. No access to remote player state is needed.
local root = os.getenv and os.getenv("LOCALAPPDATA")
if not root or root == "" then
    print("[GeronimoVest] LOCALAPPDATA unavailable, adapter disabled.\n")
    return
end
local path = root .. "/Geronimo/Saved/GeronimoVest.events"
local seq, clock, lastReady, lastStock = 0, 0, -10, -10
local last, installed, warned = {}, {}, {}
local pawn, held, engaged, nextSearch = nil, nil, false, 0
local function warn(id)
    if not warned[id] then
        warned[id] = true
        print("[GeronimoVest] " .. id .. "\n")
    end
end
local function emit(kind, side, cooldown)
    if last[kind] and clock-last[kind] < cooldown then return end
    local f = io.open(path, "ab")
    if not f then warn("Cannot append event file under Geronimo/Saved"); return end
    seq = seq + 1
    local ok = f:write(string.format("GRV2 %d %d %s %s\n", os.time(), seq, kind, side or "U"))
    local closed = f:close()
    if not ok or not closed then warn("Event write failed"); return end
    last[kind] = clock
    if not warned[kind] then warn(kind) end
end
local function valid(o) return o and o:IsValid() end
local function localPawn(o)
    return valid(o) and o:GetFullName():find("BP_PlayerCharacter_C",1,true)
        and o:IsLocallyControlled() and o:IsPlayerControlled()
end
local function name(o) return valid(o) and o:GetFName():ToString() or "" end
local function hook(pathname, fun)
    if installed[pathname] then return end
    local ok, pre, post = pcall(RegisterHook, pathname, function(...)
        local success = pcall(fun, ...)
        if not success then warn("Callback unavailable " .. pathname) end
    end)
    if ok and (pre ~= nil or post ~= nil) then
        installed[pathname] = true
        print("[GeronimoVest] Registered " .. pathname .. "\n")
    else warn("Could not register " .. pathname) end
end
local function optional(o, method)
    local ok, v = pcall(function() return o[method](o) end)
    if ok then return v end
end
local function field(o,key)
    local ok,v=pcall(function() return o[key] end)
    if ok then return v end
end
local function exists(o)
    local ok,result=pcall(valid,o)
    return ok and result
end
local function label(o)
    if not exists(o) then return "" end
    return (optional(o,"GetFullName") or ""):lower()
end
local function contains(s,patterns)
    for _,part in ipairs(patterns) do
        if s:find(part,1,true) then return true end
    end
    return false
end
local function finite(v)
    return type(v)=="number" and v==v and math.abs(v)<1e9
end
local function xyz(v)
    local ok, x, y, z = pcall(function() return v.X,v.Y,v.Z end)
    if ok and finite(x) and finite(y) and finite(z) then return x,y,z end
end
local targets={"bp_shouldergrabpoint_c","bp_aicharacter_hostage_c","bp_aicharacter_hvt_c"}
local gear={"gunreceiver","magazine","grenade","flashbang","sidearm","breachingcharge"}
local hands, gripTick={},-1
local function profile(gun)
    local id=label(gun).." "..label(field(gun,"GunAudioDataAsset")).." "..label(field(gun,"DataAsset"))
    local muzzle=field(gun,"MuzzlePtr")
    if id:find("mp5sd",1,true) or (exists(muzzle) and field(muzzle,"bIsSuppressor")==true) then
        return "SUPPRESSED"
    end
    if contains(id,{"mp5","mp7"}) then return "SMG" end
    if contains(id,{"m110","sr25","r700","g28"}) then return "PRECISION" end
end
local function aiming(gun)
    local cam=field(pawn,"VRReplicatedCamera")
    if not exists(cam) then return false end
    local x,y,z=xyz(optional(cam,"K2_GetComponentLocation"))
    local a,b,c=xyz(optional(gun,"K2_GetActorLocation"))
    local fx,fy,fz=xyz(optional(cam,"GetForwardVector"))
    local gx,gy,gz=xyz(optional(gun,"GetActorForwardVector"))
    if not x or not a or not fx or not gx then return false end
    local dx,dy,dz=a-x,b-y,c-z
    local along=dx*fx+dy*fy+dz*fz
    return along>8 and along<95 and dx*dx+dy*dy+dz*dz-along*along<18*18
        and gx*fx+gy*fy+gz*fz>.965
end
local function scan(controller)
    local target,distance,item,gun
    local read=false
    for _,key in ipairs({"GrippedObjects","LocallyGrippedObjects"}) do
        local list=field(controller,key)
        if list then
            list:ForEach(function(_,entry)
                local grip=entry:get()
                local obj=grip.GrippedObject
                if not exists(obj) then return end
                local id=label(obj)
                local owner=optional(obj,"GetOwner")
                local ownerId=label(owner)
                if contains(id,targets) or contains(ownerId,targets) then
                    target=obj:GetAddress()
                    distance=field(grip,"GripDistance")
                elseif contains(id,gear) or contains(ownerId,gear) then
                    item=obj:GetAddress()
                    if id:find("gunreceiver",1,true) then gun=obj
                    elseif ownerId:find("gunreceiver",1,true) then gun=owner end
                end
            end)
            read=true
        end
    end
    return read,target,distance,item,gun
end
local function handTick(side,controller)
    if not exists(controller) then hands[side]=nil;return end
    local read,target,gap,item,gun=scan(controller)
    if not read then hands[side]=nil;return end
    local state=hands[side] or {}
    hands[side]=state
    if state.target~=target then
        if state.target then emit("RELEASE",side,.08) end
        if target then emit("GRAB",side,.08) end
        state.target,state.nextPulse,state.nextStrain=target,clock+.45,clock+.20
    elseif target then
        -- GripDistance is constraint error, not finger pressure or AI intent.
        if finite(gap) and finite(state.gap) and gap-state.gap>=7 and gap<60 and clock>=state.nextStrain then
            emit("STRUGGLE",side,.50)
            state.nextStrain,state.nextPulse=clock+.50,clock+.35
        elseif clock>=state.nextPulse then
            local vx,vy=xyz(optional(pawn,"GetVelocity"))
            local moving=vx and vx*vx+vy*vy>35*35
            emit(moving and "DRAG" or "HOLD",side,.24)
            state.nextPulse=clock+(moving and .34 or .75)
        end
    end
    state.gap=gap
    if item and item~=state.item and not target then emit("PICKUP",side,.12) end
    state.item,state.gun=item,gun
    local aligned=gun and not target and aiming(gun)
    if aligned and not state.aligned then emit("AIM",side,.50) end
    state.aligned=aligned
end
local function ours(gun)
    if not valid(gun) or not valid(pawn) then return false end
    for _, fn in ipairs({"GetHoldingCharacter","GetHoldingPlayer","GetOwner"}) do
        local actor = optional(gun,fn)
        if valid(actor) and actor:GetAddress() == pawn:GetAddress() then return true end
    end
    return false
end
local lastFire=-1
local mechanisms={}
local function receiverSide(id)
    local left=hands.L and exists(hands.L.gun) and hands.L.gun:GetAddress()==id
    local right=hands.R and exists(hands.R.gun) and hands.R.gun:GetAddress()==id
    if left and right then return "U" end
    if left then return "L" end
    if right then return "R" end
end
-- Sample only receivers in current local grip scans. Dropped weapons lose
-- history so picking up a loaded weapon cannot be mistaken for insertion.
local function mechanismsTick()
    local fresh={}
    for _,hand in pairs(hands) do
        local gun=hand.gun
        if exists(gun) and ours(gun) then
            local id=gun:GetAddress()
            if not fresh[id] then
                local state=mechanisms[id] or {}
                fresh[id]=state
                local mag=field(gun,"CurrentMagazine")
                local addr=exists(mag) and mag:GetAddress() or false
                if addr and state.mag~=nil and addr~=state.mag then
                    emit("RELOAD",receiverSide(id),.28)
                end
                state.mag=addr
                -- A sustained rearward stroke outside a fire cycle is a
                -- proxy for manual operation. Reject brief automatic cycles.
                local progress=optional(gun,"GetCurrentSlideProgress") or optional(gun,"GetCurrentBoltProgress")
                if not finite(progress) or progress<0 or progress>1 or
                    clock-lastFire<.24 or field(gun,"bIsFiring")==true then
                    state.armed,state.since=false,nil
                elseif progress<=.18 then
                    state.armed,state.since=true,nil
                elseif state.armed and progress>=.60 then
                    state.since=state.since or clock
                    if clock-state.since>=.05 then
                        emit("SLIDE",receiverSide(id),.30)
                        state.armed=false
                    end
                else state.since=nil end
            end
        end
    end
    mechanisms=fresh
end
local function stock()
    -- The engagement delegate is not hookable with RegisterHook. Observe stock
    -- influence on a local receiver only, without writing any of its settings.
    if not ours(held) then
        held, engaged = nil, false
        if clock < nextSearch then return end
        nextSearch = clock + 0.75
        for _, gun in ipairs(FindAllOf("GunReceiver") or {}) do
            if ours(gun) then held = gun; break end
        end
    end
    if not held then return end
    local gs = optional(held,"GetGSGun")
    if not valid(gs) or not gs.bUseVirtualStock then engaged = false; return end
    local level = gs.VirtualStockSettings.StockLerpValue
    if type(level) ~= "number" then return end
    if level < 0.25 then engaged = false end
    if not engaged and level >= 0.80 then
        engaged = true
        emit("STOCK","U",0.25)
    end
end
-- AnyDamage can arrive before or after the specific notification for the same
-- hit. Keep just the local actor address and a token, never the hook parameters.
local pending, lastSpecific = nil, -10
local function flushGeneral(token)
    if not token or token ~= pending then return end
    pending = nil
    if clock-lastSpecific >= 0.06 then emit("HIT","U",0.06) end
end
local function tick(self, dt)
    local actor = self:get()
    if not localPawn(actor) then return end
    clock = clock + math.max(0,math.min(dt:get(),0.25))
    if not valid(pawn) or pawn:GetAddress() ~= actor:GetAddress() then
        pawn,held,engaged,nextSearch,lastReady = actor,nil,false,0,-10
        hands,gripTick={},-1
        mechanisms={}
    end
    if clock-lastReady >= 5 then lastReady = clock; emit("READY","U",0) end
    if pending and pending.actor ~= actor:GetAddress() then pending = nil end
    flushGeneral(pending)
    if clock-gripTick>=.035 then
        gripTick=clock
        for side,controller in pairs({L="LeftMotionController",R="RightMotionController"}) do
            if not pcall(handTick,side,field(actor,controller)) then
                hands[side]=nil
                warn("Grip state unavailable for "..side)
            end
        end
        if not pcall(mechanismsTick) then
            mechanisms={}
            warn("Receiver mechanics unavailable")
        end
    end
    if clock-lastStock >= 0.06 then
        lastStock = clock
        if not pcall(stock) then warn("Virtual stock state unavailable") end
    end
end
local tickPath = "/Game/Gameplay/Player/BP_PlayerCharacter.BP_PlayerCharacter_C:ReceiveTick"
local function installTick() hook(tickPath,tick) end
installTick()
hook("/Script/Engine.PlayerController:ClientRestart",function() installTick() end)
local shots = {Haptic_Fire_Rifle="RIFLE",Haptic_Fire_Pistol="PISTOL",Haptic_Fire_Shotgun="SHOTGUN"}
hook("/Script/Engine.PlayerController:PlayHapticEffect",function(self, effect, hand)
    local pc = self:get()
    if not valid(pc) or not pc:IsLocalController() or clock-lastFire<.035 then return end
    local kind=shots[name(effect:get())]
    if not kind then return end
    local h = hand:get()
    local side=h == 0 and "L" or h == 1 and "R" or "U"
    -- An unspecified hand can be refined only when both recent grip
    -- scans succeeded and exactly one controller holds a valid receiver.
    -- Never substitute a guess for an explicit local haptic hand.
    if side=="U" and hands.L and hands.R and clock-gripTick<=.05 then
        if exists(hands.L.gun) and not hands.R.gun then side="L"
        elseif exists(hands.R.gun) and not hands.L.gun then side="R" end
    end
    local state=hands[side]
    if state and exists(state.gun) then
        local ok,detail=pcall(profile,state.gun)
        if ok and detail and (kind=="RIFLE" or detail=="SUPPRESSED") then kind=detail end
    end
    lastFire=clock
    emit(kind,side,0)
end)
local function vectorParam(param)
    local ok, v = pcall(function() return param:get() end)
    if ok then return xyz(v) end
end
-- Actor.ReceiveHit requires collision notifications. Accept only a real
-- impulse against a wall-like surface on a locally held receiver.
hook("/Script/Engine.Actor:ReceiveHit",function(self,component,other,otherComponent,moved,location,normal,impulse)
    if clock-gripTick>.06 or not exists(pawn) then return end
    local gun=self:get()
    if not exists(gun) then return end
    local side=receiverSide(gun:GetAddress())
    if not side or not ours(gun) or not contains(label(other:get()),{"staticmeshactor","bp_wall","bp_door"}) then return end
    local nx,ny,nz=vectorParam(normal)
    local x,y,z=vectorParam(impulse)
    if not nx or not x or math.abs(nz)>.5 or math.abs(nx*nx+ny*ny+nz*nz-1)>.1 or x*x+y*y+z*z<1 then return end
    emit("BUMP",side,.35)
end)
local function sector(actor, location, direction,maxRange,allowLateral)
    local fx,fy = xyz(optional(actor,"GetActorForwardVector"))
    local rx,ry = xyz(optional(actor,"GetActorRightVector"))
    if not fx or not rx then return "U" end
    local fl,rl = math.sqrt(fx*fx+fy*fy), math.sqrt(rx*rx+ry*ry)
    if fl<0.5 or rl<0.5 or math.abs(fx*rx+fy*ry)>0.3*fl*rl then return "U" end
    local x,y,z = vectorParam(location)
    local px,py,pz = xyz(optional(actor,"K2_GetActorLocation"))
    local dx,dy
    if x and px and (x~=0 or y~=0 or z~=0) and math.abs(z-pz)<230 then
        local d2=(x-px)^2+(y-py)^2
        if d2>=4 and d2<=(maxRange or 90)^2 then dx,dy=x-px,y-py end
    end
    if not dx then
        -- Epic describes ShotFromDirection as the direction the shot came from.
        -- Accept only a roughly unit, nonvertical vector when location is absent.
        x,y,z = vectorParam(direction)
        if not x or x*x+y*y<0.1 or math.abs(x*x+y*y+z*z-1)>0.15 then return "U" end
        dx,dy=x,y
    end
    local norm=math.sqrt(dx*dx+dy*dy)
    local front=(dx*fx+dy*fy)/(norm*fl)
    local right=(dx*rx+dy*ry)/(norm*rl)
    if math.abs(front)<0.12 then
        if allowLateral and math.abs(right)>=0.30 then return right>0 and "R" or "L" end
        return "U"
    end
    local panel=front>0 and "F" or "B"
    if math.abs(right)<0.30 then return panel end
    return panel .. (right>0 and "R" or "L")
end
-- Candidate names only. Require a local pawn or its gripped weapon as
-- context; world-level audio, draws and grip release alone cannot qualify.
local holsterIds={
    weapon_holster=true,pistol_holster=true,rifle_holster=true,
    sfx_weapon_holster=true,sfx_pistol_holster=true,sfx_rifle_holster=true
}
local function holster(context,location)
    if not context or not localPawn(pawn) then return end
    local actor=context:get()
    if not exists(actor) then return end
    local x,y,z=vectorParam(location)
    local px,py,pz=xyz(optional(pawn,"K2_GetActorLocation"))
    if not x or not px or (x==0 and y==0 and z==0)
        or (x-px)^2+(y-py)^2+(z-pz)^2>125^2 then return end
    local id=actor:GetAddress()
    local side
    for hand,state in pairs(hands) do
        local gun=state.gun
        if exists(gun) and ours(gun) and (id==pawn:GetAddress() or id==gun:GetAddress()) then
            side=side and "U" or hand
        end
    end
    if side then emit("HOLSTER",side,.30) end
end
-- Only spatial, recognized flyby sounds close to the locally controlled pawn.
local function flyby(_,context,sound,location)
    if not valid(pawn) then return end
    local id=name(sound:get()):lower()
    if holsterIds[id] then holster(context,location);return end
    if last.WHIZ and clock-last.WHIZ<.14 then return end
    if not (id:match("^outdoor_supersonic_bulletby_%d%d$") or
            id:match("^outdoor_supersonic_bulletby_whizz_%d%d$")) then return end
    local x,y,z=vectorParam(location)
    local px,py,pz=xyz(optional(pawn,"K2_GetActorLocation"))
    if not x or not px or (x-px)^2+(y-py)^2+(z-pz)^2>450^2 then return end
    emit("WHIZ",sector(pawn,location,nil,450,true),.14)
end
hook("/Script/Engine.GameplayStatics:PlaySoundAtLocation",flyby)
hook("/Script/Engine.GameplayStatics:SpawnSoundAtLocation",flyby)
local function specific()
    pending=nil
    lastSpecific=clock
end
hook("/Script/Engine.Actor:ReceivePointDamage",function(self,amount,damageType,location,normal,component,bone,direction)
    local actor=self:get()
    if not (amount:get()>0 and localPawn(actor)) then return end
    specific()
    local ok,side=pcall(sector,actor,location,direction)
    emit("HIT",ok and side or "U",0.06)
end)
hook("/Script/Engine.Actor:ReceiveAnyDamage",function(self,amount)
    local actor=self:get()
    if not (amount:get()>0 and localPawn(actor)) or clock-lastSpecific<0.06 then return end
    local token={actor=actor:GetAddress()}
    pending=token
    -- The local tick normally flushes first. Keep a backup for disabled ticks.
    if ExecuteWithDelay and ExecuteInGameThread then
        pcall(ExecuteWithDelay,40,function()
            ExecuteInGameThread(function() flushGeneral(token) end)
        end)
    end
end)
hook("/Script/Engine.Actor:ReceiveRadialDamage",function(self, amount)
    if amount:get() > 0 and localPawn(self:get()) then
        specific()
        emit("BLAST","U",0.20)
    end
end)
local function kick(owner, montage)
    if localPawn(owner) and name(montage:get()) == "Fists_Kick_Front_L_Montage" then
        emit("KICK","L",0.35)
    end
end
hook("/Script/Engine.Character:PlayAnimMontage",function(self,montage) kick(self:get(),montage) end)
hook("/Script/Engine.AnimInstance:Montage_Play",function(self,montage)
    kick(self:get():TryGetPawnOwner(),montage)
end)
local blasts = {
    NS_Explosion_Small_Grenade="NEAR", NS_Explosion_Small_DoorBreach="NEAR",
    NS_Explosion_Small_Flashbang="FLASHBANG", NS_Explosion_Small_9bang="BANG"
}
-- One observed spawn can yield at most one accent. The asset name does
-- not predict a burst count or spacing. Dedupe only very close copies.
local recentSpawns={}
hook("/Script/Niagara.NiagaraFunctionLibrary:SpawnSystemAtLocation",function(_, context, system, location)
    local kind=blasts[name(system:get())]
    if not kind or not localPawn(pawn) then return end
    local x,y,z=vectorParam(location)
    local px,py,pz=xyz(optional(pawn,"K2_GetActorLocation"))
    if not x or not px or (x-px)^2+(y-py)^2+(z-pz)^2>1200^2 then return end
    local actor=pawn:GetAddress()
    for i=#recentSpawns,1,-1 do
        local prev=recentSpawns[i]
        if actor~=prev.actor or clock-prev.time>=.08 then
            table.remove(recentSpawns,i)
        elseif prev.kind==kind and (x-prev.x)^2+(y-prev.y)^2+(z-prev.z)^2<=25^2 then
            return
        end
    end
    if #recentSpawns>=16 then table.remove(recentSpawns,1) end
    recentSpawns[#recentSpawns+1]={actor=actor,time=clock,kind=kind,x=x,y=y,z=z}
    -- Classify only after deduplication so a second spawn just across the
    -- boundary cannot produce both a regular and a close-range accent.
    if kind=="NEAR" and (x~=0 or y~=0 or z~=0) and (px~=0 or py~=0 or pz~=0)
        and (x-px)^2+(y-py)^2+(z-pz)^2<=200^2 then kind="HOTBLAST" end
    local ok,side=pcall(sector,pawn,location,nil,1200)
    emit(kind,ok and side or "U",0)
end)
