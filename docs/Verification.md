# TAVR Vest 1.0.2 · Verification

**Status — Windows preview.** The final build passed 13 of 13 simulated UDP-to-Player scenarios. Physical actuation, Unity startup under exclusion and a live VR session are outstanding. The test count describes this run only.

## Changes tested in 1.0.2

**Connection timing.** The original startup pause delayed the two shoulder taps, and the heartbeat followed the weapon swap setting. The updated test starts paused with swapped sides, requires both taps before READY, rejects a heartbeat before verification, requires three before a delayed LIVE and a single longer fourth despite duplicate LIVE. The harness checks all six frames.

**Injury audio and visuals.** Synthetic 48 kHz samples exercised paired low thumps, sustained bass, high tones, isolated sounds and marked impacts. Combined input tests covered red onset, sustained bilateral color, brief flashes, sound alone, visual input alone and recovery. A mock Player verified five motor frames for a double beat with a silent gap, left chest only, and no duplicate on a second event 110 ms later. WAV structure and intensity were checked separately. No real gameplay validation or physical listening test was performed.

## Additional checks

- **Clean build passed.** A copy of the distribution source rebuilt with Visual Studio 2022 x64 Build Tools and the .NET Framework compiler. The WinForms smoke test rendered 12 pages and exercised buttons, profiles, limits and invalid data.
- **Override mechanism passed in isolation.** A temporary copy of the project's DLL failed to load with Windows sharing error 32 under the read-only lock. After release it loaded successfully. Live plug-in exclusion and physical vest response still need validation.
- **OpenXR discovery passed.** The installed game loader enumerated XR_APILAYER_LOCAL_tav_v150 using an isolated process path. Registry ownership and cleanup passed with a fake registry. Live registration and Unity bindings still require a session.
- **Other automated checks passed.** Process-specific audio selection and PCM handling, synthetic mirror flashes, WebSocket status, reconnect and simultaneous submissions, pause, hand-only mode, motor bounds and profile round trips.
- **Timing scope.** The transport log measures mock local packet delivery. It excludes headset tracking, audio classification, Bluetooth and motor latency. Classification accuracy on live Tactical Assault VR audio is unmeasured.

## Reproduce from the source ZIP

From Source run Rebuild.cmd, then Built\TAVR Vest.exe --self-test, Built\TAVR Vest.exe --test-override and Built\TAVR Vest.exe --smoke. Smoke writes PNG previews in the working directory. Run Audio\AudioTest.exe, Tests\Unit.cmd and Native\Test.ps1 in PowerShell. Run node Tests/Suite.js with Node.js 24 and free loopback ports 49331 and 50883. Native tests use a separate temporary mock and port 48231.

## Live acceptance checklist

1. In solo play, confirm normal startup, OpenXR ready and custom output active. Stop if Unity reports errors. Confirm a single response per event with the vest visualizer.
2. Compare left and right calibration with single shots. Hold aim for one second and verify one directional chest cue. Check that a low pocket draw stays below the chest.
3. Confirm that controller gain changes feel distinct at 0%, 50% and 100%. Test the grip, repeat hold and charging motion with each hand. Confirm normal game rumble returns on pause.
4. Exit and relaunch normally. Verify native effects return and the bridge closes. Record any missed or doubled events with Diagnostics before relying on this build.



