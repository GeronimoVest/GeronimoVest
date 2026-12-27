# GeronimoVest 1.5.5 optional game event adapter

This experimental Lua mod listens for Unreal gameplay calls and sends short text records to GeronimoVest on this PC. It does not sample audio. The adapter does not install UE4SS or edit game settings. The callback logic was exercised against simulated game objects in LuaJIT. Real callbacks, multiplayer behavior and physical vest response have not been verified. A hook that registers may never fire in a given build.

## Installation

1. Close GERONIMO. Use a game-compatible UE4SS runtime only where mods are allowed. Start with solo play. The [community guide](https://github.com/Krisz223/geronimo-mods/blob/master/MODDING.md) describes the special UE 5.7 setup for GERONIMO. [GerMODimo](https://github.com/Krisz223/germodimo) is a third-party option. Its runtime is separate from this package.
2. In a compatible setup, copy the entire GeronimoVest folder under adapter into the active UE4SS Mods folder. The resulting path should end in Geronimo/Binaries/Win64/ue4ss/Mods/GeronimoVest/Scripts/main.lua. Preserve any existing version separately first.
3. Enable GeronimoVest in the mod manager or add a single line containing `GeronimoVest : 1` to the active Mods/mods.txt, preserving all other entries. If using a manager with drag-and-drop installation, use the `GeronimoVest-UE4SS-1.5.5.zip` package if provided instead of copying the mod manually.
4. Start bHaptics Player, connect your vest, start the GeronimoVest bridge and enter a solo level. A local player tick should produce a READY record about every five seconds of gameplay. READY confirms the adapter is running. Check each event separately.
5. With the game closed, disable the mod in your manager or change its line to `GeronimoVest : 0`. You may remove only the GeronimoVest mod folder and its event file. Keep any shared runtime and other mods intact.

## Verify direct events

Open PowerShell after entering a level and run the following command.

```powershell
Get-Content -LiteralPath "$env:LOCALAPPDATA\Geronimo\Saved\GeronimoVest.events" -Tail 12 -Wait
```

Ctrl+C stops monitoring. Each line contains GRV2, Unix time in seconds, sequence number, event and side. It contains no raw audio. The append-only file may be deleted between sessions. Only a matching event line confirms the corresponding cue was detected. Use the matching 1.5.5 bridge to recognize the new event names.

| Event | Source and limitations |
| --- | --- |
| PISTOL, RIFLE, SHOTGUN | Local controller PlayHapticEffect with Haptic_Fire_Pistol, Haptic_Fire_Rifle or Haptic_Fire_Shotgun. The first local fire callback in a 35 ms window wins. If its hand is unknown, both recent grip scans must be available and only one controller may hold a recognized receiver to infer a side. Otherwise the adapter leaves it unknown. Controller haptics may need to be enabled. |
| SMG, PRECISION, SUPPRESSED | Optional refinement of the local fire event using the firing hand's held receiver, exposed data asset names and muzzle metadata. MP5 and MP7 map to SMG, G28, M110, SR25 and R700 to PRECISION. An MP5SD or a muzzle explicitly reporting a suppressor takes priority. If the game exposes only generic receiver data the base fire event remains. |
| GRAB, RELEASE | A controller begins or ends a grip on BP_ShoulderGrabPoint, BP_AICharacter_Hostage or BP_AICharacter_HVT, directly or via a component's owner. Other interaction systems can bypass these grip lists. |
| HOLD, DRAG | After 450 ms of contact, the adapter reports a steady grip approximately every 750 ms, or movement approximately every 340 ms if pawn speed exceeds 35 world units per second. Movement can include walking with a cooperative target. |
| STRUGGLE | A sudden increase of at least seven world units in grip displacement during contact. This can also reflect physics or rapid hand motion. The adapter cannot measure finger pressure or determine AI intent. |
| PICKUP | A local grip begins on recognized equipment such as a gun receiver, magazine or grenade. The first observed grip can include an item already held at spawn. |
| AIM | A held receiver enters a narrow area in front of the VR camera with closely aligned forward axes. This indicates a raised weapon posture. It cannot establish which target the player is looking at. |
| HOLSTER | A candidate spatial stow sound within 125 world units while a local weapon grip is tracked. Requires a local context. |
| HOTBLAST | A recognized grenade or breach effect within 200 world units using valid, nonzero positions. Uses the enhanced full blast with Dynamic blasts on. |
| WHIZ | A recognized spatial outdoor_supersonic_bulletby or whizz sound within 450 world units of the local pawn. Sector indicates approximate sound location. Audio components, indirect sound cues and other effects can bypass the two monitored sound calls. |
| HIT | Positive point damage on the local BP_PlayerCharacter. General damage falls back to HIT U and can include non-bullet damage. |
| BLAST | Positive radial damage on that local player. |
| NEAR | A recognized grenade or door breach Niagara spawn near the local pawn. |
| FLASHBANG | A nearby NS_Explosion_Small_Flashbang spawn. |
| BANG | An observed NS_Explosion_Small_9bang spawn. One callback can produce at most one accent. A single spawn never schedules nine pulses. |
| KICK | Local Fists_Kick_Front_L_Montage playback. This means the kick animation started. It does not prove a door was struck. |
| STOCK | Observed virtual stock influence crossing 80 percent on a locally owned GunReceiver, rearmed below 25 percent or after release. This requires a compatible GetGSGun implementation and virtual stock settings. It is an estimate of shoulder engagement. |

### What the side means

For shots, grips and aiming, L and R refer to the reported or inferred hand. The bridge separately observes OpenXR trigger input when available. A trigger input alone does not confirm a shot. KICK L identifies the left kick animation. U means unknown or unspecified. For HIT, WHIZ, NEAR, FLASHBANG and BANG, F and B indicate central front or back. FL, FR, BL and BR indicate front left, front right, back left and back right from the wearer's perspective.

The three Niagara cues require a recognized spawn within 1,200 world units of the local pawn. Same-kind spawns within 25 units and 80 ms of the first are treated as duplicates, which can merge closely spaced effects. These cues describe nearby effects and may accompany a separate BLAST damage report. Direction is estimated relative to the pawn. Missing axes, side-on locations and large height differences can yield U. If the game plays an entire sequence inside one Niagara system, the adapter sees only its initial spawn. Check the event file to distinguish observed spawns from audio estimates.

Point damage uses the horizontal vector from the pawn origin to the reported world impact, projected onto the pawn's forward and right axes. A plausible offset takes precedence over the reported shot direction. The adapter uses a nearly normalized source direction as a fallback, following the [Unreal point damage event description](https://dev.epicgames.com/documentation/en-us/unreal-engine/API/Runtime/Engine/FPointDamageEvent) and [Actor callback parameter order](https://dev.epicgames.com/documentation/en-us/unreal-engine/python-api/class/Actor#unreal.Actor.receive_point_damage). Missing axes, invalid data or an ambiguous side-on impact can yield U. These are estimated sectors. A game's direction convention, collision geometry or differences between avatar and headset orientation can shift or reverse the result.

The adapter holds general damage until the next local tick, with a 40 ms backup callback when supported. Point or radial damage cancels the pending generic hit and suppresses another generic notification for 60 ms. Closely spaced impacts can merge. A missing player tick may impair cooldowns and prevents normal stock and heartbeat updates.

If the file is absent, inspect UE4SS.log for [GeronimoVest] messages. Check the active Mods directory, local player tick registration and permission to append to Geronimo/Saved. Only first occurrences are logged. A callback unavailable warning indicates an interface mismatch. Unsupported events are skipped. Calls made entirely inside native code, unimplemented Blueprint damage events, other animation paths, server-only damage and a changed game build can all prevent individual records. Absence of a record should not be interpreted as an actual in-game trigger.

The game manifest identifies the haptic, montage and explosion assets. Hook patterns follow the [UE4SS RegisterHook documentation](https://docs.ue4ss.com/lua-api/global-functions/registerhook.html) and the game-specific [ViewShake example](https://github.com/Krisz223/geronimo-mods/blob/master/mods/ViewShake/Scripts/main.lua). See the [VR Expansion stock settings](https://github.com/mordentral/VRExpansionPlugin/blob/HEAD/VRExpansionPlugin/Source/VRExpansionPlugin/Public/GripScripts/GS_GunTools.h) for the stock influence property. The compatible game build must expose these at runtime.

### Verify the grip changes

In a solo level, check READY first. Grasp a captive at the shoulder, stay still briefly, move while holding, then let go. Watch for GRAB, HOLD, DRAG and RELEASE with the correct hand. An increased grip displacement may produce STRUGGLE. If GRAB never appears, do not count a generic controller pulse as a confirmed captive grip. The game must expose the interaction in its local controller arrays.

The adapter checks the [local VR controllers and camera](https://github.com/mordentral/VRExpansionPlugin/blob/Master/VRExpansionPlugin/Source/VRExpansionPlugin/Public/VRBaseCharacter.h), [replicated and local grip arrays](https://github.com/mordentral/VRExpansionPlugin/blob/Master/VRExpansionPlugin/Source/VRExpansionPlugin/Public/GripMotionControllerComponent.h) and [grip object and distance fields](https://github.com/mordentral/VRExpansionPlugin/blob/Master/VRExpansionPlugin/Source/VRExpansionPlugin/Public/VRBPDatatypes.h) approximately every 35 ms of gameplay using [UE4SS array iteration](https://docs.ue4ss.com/lua-api/classes/tarray.html). The manifest confirms asset names, but cannot establish how this build routes each interaction. The adapter does not search for hidden targets.

For developers, run `lua adapter/test.lua` from the parent directory of adapter using a standalone interpreter. It simulates the hooks and replaces file writes with a test buffer. Keep this test outside the game's Mods folder.

## Comparing stock inputs in 1.5.5

Begin with Snap assist off. Inspect Game stock events when engaging the virtual stock. To compare the optional audio estimate, enable game audio and Snap assist, then repeat the same movements. Audio stock uses Stock side. A game event can supply a side. Both use the same 350 ms repeat filter and Firm stock setting. A filtered duplicate does not identify a second contact. The Lua event format is unchanged.


## Equipment events in 1.5.5

Update the Lua folder and bridge together. Check for READY, then verify Game rows in Diagnostics. Audio alone cannot identify these events.

| Event | Detection | Limit |
| --- | --- | --- |
| RELOAD | Magazine appears or changes on a held local receiver | Pickup establishes a baseline. Internal magazines may be missed. |
| SLIDE | Slide or bolt passes 60% for at least 50 ms after neutral | A 240 ms fire lockout suppresses cycling. Fast pulls may be missed. |
| BUMP | A local gun reports an impulse on a wall-like static surface or door | Requires a collision callback. Clipping alone is invisible. |

Support recoil uses recent OpenXR grip input independently of the adapter. Grip estimates expire after 1.15 seconds without refresh. NVG face tap uses two narrow strips of the foreground mirror and stores no frames. The adapter has no goggles-down hook.

## Checking the new cues

Inspect the event log and the bridge Diagnostics during solo play. A preview only checks the output pattern. WHIZ uses a separate channel from handling and sweeps from the outside of the shoulder toward the collar. L and R denote a sound alongside the player. An unknown direction plays symmetrically. This estimates a sound source, not the bullet path.

The experimental HOLSTER hook looks for Weapon_Holster, Rifle_Holster or Pistol_Holster with an optional SFX_ prefix. The names are test candidates. A game build may use other assets or release the grip before playback. Check for a HOLSTER row before relying on it. Use Equipment → Holster assist for a separate process-audio estimate. Magazine pouch sounds can also trigger that estimate. Compare with audio assist off first.

HOTBLAST uses the same slider and repeat filter as full explosions. Visual effect position is a proxy for proximity. Radial damage, game audio and spatial effects can arrive in different orders. An earlier cue can suppress the next one. Sound energy alone does not provide distance.

## Pulse Check inputs

The optional UE4SS adapter keeps its existing event vocabulary. No new Lua installation is needed for the pulse or pack features. The [bHaptics Alyx guide](https://github.com/bhaptics/bhaptics-half-life-alyx/blob/master/README.md) and [Mike's demonstration](https://www.youtube.com/watch?v=27Jvm_-s2iM&t=913s) informed the direction and rhythm.

The OpenXR layer observes tracked grip or aim action spaces and head views. A controller sample needs a matching session and base space, XR times within 50 ms and samples no older than 100 ms. A same-side grip edge close to or above the shoulder sends GRV1 PACK L DRAW, GRV1 PACK R STOW or the mirrored variation. Grip presses draw and releases stow. Other tracking methods, lost tracking, head turning and game-specific bindings can affect detection. This does not confirm inventory contents.

Diagnostics marks the new sources as Shoulder or Mirror. Red and pale visual cues are estimates independent of the existing HIT and WHIZ events. The game does not supply a health value to this detector.
