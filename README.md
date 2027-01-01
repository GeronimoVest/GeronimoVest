# TAVR Vest

**Tactical Assault VR · Windows x64 · OpenXR · bHaptics TactSuit X40 / Pro**

Tune the kick of a rifle, the weight of a shoulder draw and the double beat of an injury. TAVR Vest combines controller actions, game audio and color changes in the foreground game mirror to drive a paired vest through bHaptics Player.

[Download the Windows preview](https://raw.githubusercontent.com/GeronimoVest/GeronimoVest/tavr-vest/downloads/TAVRVest-1.0.2-Windows-x64.zip) · [Setup and recovery](docs/Setup.md) · [Test results](docs/Verification.md)

> **Experimental preview** · The automatic launcher temporarily prevents the game from loading its native vest plug-in. Unity may report an error or fail to start. Exit the bridge and relaunch normally to recover. Test in solo play where third-party layers are permitted.

![Hands and gear controls](docs/hands.png)

## First session

1. Quit the game. Extract the Windows ZIP with its OpenXR folder intact.
2. Open bHaptics Player and pair one vest. Disable Audio-to-Haptics to prevent overlapping effects.
3. Open TAVR Vest.exe at 25% master. Left and right shoulder taps indicate the vest connection.
4. Choose **Launch Tactical Assault VR / Automatic override**. Three short beats mark game connection. One longer beat over the left chest marks VR readiness.

For the original vest behavior, choose **Enable hands only** before launching. Exit and relaunch normally to restore the standard setup.

## What you can tune

- **Hands and gear** · Adjust controller vibration, grip and hold taps, estimated charging pulls, lower belt placement and stronger back feedback.
- **Steady aim** · Hold a tracked grip steady for one second for a single directional chest tap.
- **Recoil and blasts** · Choose weapon profiles, firing side, support echo, pressure and rebound.
- **Injury** · Repeated low thumps with sustained red screen edges strengthen the left-chest heartbeat. The dashboard can add an audible beat.

![Pulse and backpack controls](docs/pulse.png)

Gestures and injury are estimates. No direct Unity event provider is included. All 13 simulated transport scenarios passed. Live game compatibility, timing and physical response still need validation.

## Build and credits

Run Source/Rebuild.cmd with Visual Studio 2022 x64 C++ Build Tools, the Windows SDK and .NET Framework 4.8. See the [verification guide](docs/Verification.md) for test commands.

Adapted from [GeronimoVest 1.5.5](https://github.com/GeronimoVest/GeronimoVest/releases/tag/v1.5.5). [MIT license](LICENSE). Independent community project.

