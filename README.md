# GeronimoVest

[Project website](https://geronimovest.github.io/GeronimoVest/) | [All releases](https://github.com/GeronimoVest/GeronimoVest/releases)

**Windows PC VR feedback for GERONIMO and the bHaptics TactSuit X40 or Pro.** Feel shoulder recoil, a door kick across your lower chest and a blast rising up your vest. Tune each effect and save separate setups.

**[Download v1.4.0](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.4.0/GeronimoVest-1.4.0.zip)** · [Installation](docs/Installation.txt) · [First session](docs/How-to-Launch-Mod.txt) · [What's new](CHANGELOG.md)

![Dashboard showing connection checks, master strength and the Steam launcher](docs/images/dashboard.png)

## Downloads

| File | What you get |
| --- | --- |
| [Standalone ZIP](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.4.0/GeronimoVest-1.4.0.zip) | Recommended for play. Windows bridge, audio helper, OpenXR layer, guides, source and optional Lua adapter. |
| [Complete ZIP](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.4.0/GeronimoVest-1.4.0-Complete.zip) | Bridge package plus Club Cut and Crossfire. Magic Club is a separate download. |
| [Source ZIP](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.4.0/GeronimoVest-1.4.0-Source.zip) | For developers. See [build instructions](CONTRIBUTING.md). |
| [SHA256SUMS.txt](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.4.0/SHA256SUMS.txt) | Download checksums. See [security and local data](SECURITY.md). |

This unsigned community build requires the Steam game and bHaptics Player separately. The standard bridge runs without UE4SS.

## First session

Use **64-bit Windows**, the Steam edition of GERONIMO, a working OpenXR setup and .NET Framework 4.8. Game audio detection requires Windows build 20348 or newer, including Windows 11. The Pro relies on Player to translate the 40-position commands to 32 motors.

1. Close GERONIMO and any older bridge. Extract the entire ZIP. Keep `GeronimoVest.exe`, `GeronimoAudio.exe` and the `OpenXR` folder together.
2. Pair one vest in bHaptics Player. Disable Player Audio-to-Haptics and other rumble translators for comparison. Player intensity also affects the result.
3. Open `GeronimoVest.exe` as your normal Windows user. Strength starts at **25%** and restores your saved level on subsequent launches. Expect a left tap followed by a right tap. Use **Swap sides** if reversed.
4. Click **Start Geronimo** to launch Steam app 2019620 or launch normally through SteamVR. Keep the bridge open. Three upper-left beats signal OpenXR connection. A longer fourth beat marks VR startup.
5. Try solo play first. **Test buttons send real pulses.** Pause stops new feedback. Exit the game before clicking **Close bridge** to remove the temporary OpenXR registration.

## What triggers feedback

| Input | Capabilities and limits |
| --- | --- |
| OpenXR | Controller vibration. Optional Grip assist estimates grab, hold and release from supported squeeze actions, including unrelated objects or empty space. |
| Game audio | The helper listens to the game process tree for shots, kicks, optic clicks and explosions. Nearby gunfire can trigger recoil. Loudness cannot establish distance. |
| Flash assist | Estimates a hit from red screen edges near a shot. Requires audio and a visible foreground game mirror. Cannot confirm damage or direction. |
| [Experimental adapter](adapter/README.md) | A separate compatible UE4SS runtime enables available game callbacks. These can identify weapons, damage, object contact, pickups, aiming, bullet passes and nearby explosions. Availability varies by game build. |

**A passing round and a hit are different cues.** WHIZ indicates an approximate sound location. Only an adapter HIT represents a game damage callback, which can include non-bullet damage. Without Flash assist or the adapter, the bridge does not infer wounds.

Use the matching Lua adapter only where mods are allowed. Follow [adapter installation](adapter/README.md) and install one copy. READY indicates activity. Look for each specific event in `%LOCALAPPDATA%\Geronimo\Saved\GeronimoVest.events`.

## Tune the seven tabs

| Tab | Starting point |
| --- | --- |
| Connection | Game audio on. Check Player, vest, OpenXR, game and direct-event status. Master strength adjusts from 10% to 85% in five-point steps. |
| Weapons | Auto uses available weapon data or Rifle. Choose Pistol, SMG, Rifle, Shotgun, Precision or Suppressed. Shoulder mode, right stock and 125% Shotgun boost are defaults. Through sends gunfire from chest to back even without damage. Raise Rapid response to shorten repeat filtering. |
| Damage | Direction and Hit echo on, Flash assist off. Tune incoming hits, opposite-panel strength and bullet whiz separately. Hit sectors are estimates. |
| Interactions | Handling starts at Light and Grip assist off. Adjust kick, grab, handling, optic, target and pickup. Target estimates weapon alignment. Struggle estimates movement. Neither measures intent or finger pressure. |
| Explosions | Tune full and nearby waves separately. Raise decay for a longer wave. Lower the audio threshold for quieter blasts. |
| Diagnostics | Read newest first. Sent means submission to Player. Delay measures bridge processing to submission and excludes physical motor latency. |
| Profiles | Save a named baseline before experimenting. Changes persist automatically. Reset keeps named snapshots. Pause resets on startup. |

Strength sliders range from 0–150% of the normal effect level. Rapid response, decay and threshold range from 50–150%. All start at 100% except Shotgun. Back up `%LOCALAPPDATA%\GeronimoVest\1.4.0` while the bridge is closed to preserve `current.ini` and `Profiles`.

Open the [offline review](docs/GeronimoVest-1.4.0-Review.html) from the extracted package in a browser for screenshots and the replay checklist.

## Troubleshooting

| Symptom | First check |
| --- | --- |
| Missing shoulder taps | Pair one vest, resume feedback, check master strength and compare a Test pulse with Player's visualizer. |
| Game detected without startup beats | Exit GERONIMO, leave the bridge open and relaunch. Check OpenXR and both layer files. |
| No audio cues | Confirm Audio ON, your Windows build and the helper beside the bridge. The bridge starts it automatically. Look for Signal detected during action. |
| Missed or doubled effect | Isolate one input. Check Diagnostics for repeat, overlap, disabled or expired events. No entry can mean no signal arrived. |
| Adapter inactive | Expected without UE4SS. Otherwise check the active Mods folder, UE4SS.log and recent READY records. |
| Forced exit | Follow [recovery instructions](docs/Installation.txt) before moving or deleting the folder. Keep unrelated OpenXR entries intact. |

## Gameplay videos

**[Watch Magic Club on the website](https://geronimovest.github.io/GeronimoVest/#videos)** · [Download the second edit in 1080p60](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.4.0/GeronimoVest-Magic-Club-v2.mp4)

The new 50-second cut pairs each gunshot with the firing sequence. The original vest indicators appear at upper left. Lower diagrams simulate v1.4.0 feedback. Contains loud gunfire and flashes.

[![Magic Club gameplay](docs/images/magic-club.jpg)](https://geronimovest.github.io/GeronimoVest/#videos)

| [Club Cut MP4](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.4.0/Geronimo-bHaptics-v1.4.0-Club-Cut.mp4) | [Crossfire MP4](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.4.0/Geronimo-bHaptics-v1.4.0-Crossfire.mp4) |
| --- | --- |
| ![Club Cut preview](docs/images/club.jpg) | ![Crossfire preview](docs/images/crossfire.jpg) |

## Verification

The [technical record](docs/Technical-Verification.txt) covers isolated tests, simulated actors and recorded audio. SteamVR startup, controller bindings, UE4SS callbacks, multiplayer, physical vest intensity and end-to-end latency remain unverified on live hardware.

[Source](Source/) · [Contributing](CONTRIBUTING.md) · [Release notes](RELEASE-NOTES.md) · [Security](SECURITY.md)

## License

The [MIT License](LICENSE) applies only to the original GeronimoVest code. It excludes gameplay footage, the game itself, artwork, music and third-party assets. Those materials remain subject to their respective owners’ terms.
