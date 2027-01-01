# TAVR Vest 1.0.2 · Windows x64 preview

A standalone controller and vest bridge for the Steam version of Tactical Assault VR. Built from the MIT-licensed [GeronimoVest 1.5.5](https://github.com/GeronimoVest/GeronimoVest/releases/tag/v1.5.5) dashboard and bridge. This build is unsigned. Automatic override is experimental.

## First launch

1. Quit Tactical Assault VR and any other vest bridge. Extract the whole app ZIP to a writable local folder. Keep TAVR Vest.exe, TAVAudio.exe and OpenXR together.
2. Start bHaptics Player, pair one TactSuit X40 or Pro, and turn off Audio-to-Haptics to avoid a second source of effects. Player provides the hardware connection. The bridge cannot disable unrelated Player features.
3. Open **TAVR Vest.exe** before the game. Leave master at 25% for the first test. Expect a left shoulder tap followed by a right shoulder tap when the vest connects, even while gameplay is initially paused. Select **Launch Tactical Assault VR / Automatic override**. Start with a solo session.
4. Look for **Custom haptics active**. Three short left-chest beats signal a verified game connection. One longer beat follows once the VR session is live. Check Diagnostics while using each hand. Pause stops custom effects and returns controller gain to normal. Allow about half a second for the hand setting to update.
5. To return to native feedback, exit the game, close the bridge and launch normally from Steam. Alternatively select **Enable hands only** before launching from the bridge. This leaves the native vest plug-in available and adjusts controllers only.

**If launch stalls, the game reports a plug-in error, or controls misbehave**, close the game and bridge and use the native or hands-only path. Avoid updating or verifying the game through Steam during an override session. No game files need to be restored. Do not use this mode where third-party layers or modifications are disallowed.

## Connection and severe injury in 1.0.2

- **App connected** gives left and right shoulder taps of 175 ms each, about 450 ms apart. These connection cues can fire before you select hands-only mode. Explicit pause and hands-only mode silence vest output.
- **Game connected** gives three 105 ms beats about 380 ms apart over the left chest. The fourth beat lasts 185 ms and waits at least 680 ms after the third and for the live OpenXR signal. Swapping weapon sides leaves these anatomical cues unchanged. This confirms software readiness. The vest does not report physical motor movement.
- **Severe injury** combines repeated low thumps in the game's own audio with sustained red edges on both sides of the foreground game mirror. Keep the mirror visible and focused, with audio cues and Heartbeat enabled. A transition from neutral to red must persist for at least 375 ms. One red flash or bass alone is insufficient. The ordinary visual heartbeat remains available when audio evidence is missing.
- **Pulse & pack** controls the effect. Severe beats use 160% of the configured injury level, capped at 60 motor intensity, with a second softer impact after 185 ms. The dashboard briefly shows Severe injury. The optional **Added sound** control plays a quiet double thump through Windows for this session. It starts off to avoid doubling the game's own audio. **Test severe** sends a real vest pulse with the same status and optional sound while connected and resumed.
- These are estimates. A red scene with rhythmic bass can cause false positives, and different injury graphics, headsets or sound mixes can cause misses. The dashboard indicator is on the PC. There is no additional in-headset graphic.

## What automatic override does

The launcher finds Steam app 2314160 and takes an exclusive, read-only handle to the game's bhaptics_library.dll before asking Steam to start. This prevents normal loading of that file for the session. It never edits, replaces or moves the DLL. Windows releases the handle on bridge exit, including after a crash. The bridge also releases it after a failed launch or about 90 seconds without a game process.

The bridge checks the running game for the native library and waits for OpenXR and a connected vest. It pauses on a detected conflict or a failed module check. It cannot unload a plug-in from an existing game. The **Resume** button outside an override session is manual mode and can duplicate native output. Use it only with native events muted. An absent plug-in can cause Unity errors and is not proof that every other haptic source is silent.

Controller taps require the game to have already issued a valid haptic command on that hand. They skip a busy output. The slide estimate requires a second grip close to a held controller, then a 9–35 cm inward pull over 70–850 ms with the other hand nearly stationary. Tracking, action bindings and polling frequency affect detection. These are movement estimates, not inventory or weapon callbacks.

The bridge retains weapon profiles, side-aware recoil, blast envelopes, shoulder draw and stow, mirror-based injury and near-miss estimates, optional face feedback, local profiles and diagnostics. The reference game's Unreal adapter is incompatible with this Unity title. No Unity event provider ships here. Exact hit direction, item identity and other event-only effects require an external source. Preview buttons send real pulses when enabled.

## Runtime and recovery

Use 64-bit Windows, .NET Framework 4.8, OpenXR and Steam PC VR. Process audio requires Windows build 20348 or later. Game audio and optional foreground game-window estimates run locally. The OpenXR layer sends TVR1 events over loopback UDP 49330. The bridge generates its own front and back motor frames over the local bHaptics Player feedback socket on port 15881. It uses the Player transport rather than replacing the Bluetooth driver.

Settings live under %LOCALAPPDATA%\TAVVest. The bridge temporarily registers OpenXR\TAVLayer.json under the current user's Khronos OpenXR implicit layers. Normal close removes the value it created. After a crash, check HKCU\SOFTWARE\Khronos\OpenXR\1\ApiLayers\Implicit for the exact full path to this copy of TAVLayer.json. Remove only that value if left behind. Leave other layers and the shared key intact.



