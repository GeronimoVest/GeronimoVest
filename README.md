# GeronimoVest

[Project website](https://geronimovest.github.io/GeronimoVest/) | [All releases](https://github.com/GeronimoVest/GeronimoVest/releases)

**Windows PC VR feedback for GERONIMO and the bHaptics TactSuit X40 or Pro.** Try a left-handed pistol shot, a right-handed rifle burst and a sequence of explosions. Calibrate the front and back response and save separate settings for each vest.

**[Download v1.5.5](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.5/GeronimoVest-1.5.5.zip)** · [Installation](docs/Installation.txt) · [First session](docs/How-to-Launch-Mod.txt) · [What's new](CHANGELOG.md)

[Watch Pulse Check](https://geronimovest.github.io/GeronimoVest/#videos) · [Download 1080p60](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.5/GeronimoVest-1.5.5-Pulse-Check.mp4)

The one-minute demo shows the original 1.5.4 indicators that informed this update. It does not drive your vest. Music from the supplied recording is credited to Mick Gordon, “SkullHacker”. Music and gameplay are outside the MIT code license. Contains flashes and simulated gunfire.

[Watch Trigger to TactSuit](https://www.youtube.com/watch?v=EaHw8M6XPGE) · [Watch Range to Contact · 39-second demo](https://www.youtube.com/watch?v=cCaTl4QVaao)

![Dashboard showing connection checks, master strength and the Steam launcher](docs/images/start155.png)

## 1.5.5 · Pulse Check

- **Left-primary recoil.** With both grips steady, a late audio shot follows the last unambiguous trigger release for up to 230 ms. The primary shoulder keeps the full pattern and the support shoulder has a smaller footprint. Manual hand locks still take priority.
- **Backpack.** Grip above or behind the same shoulder for a rising four-step rumble. Release there for a descending rumble. This estimates motion without identifying the item.
- **Injury pulse.** Repeated red swells trigger an accelerating double beat from the upper-left chest toward the outside of the ribs. The independent near-miss control adds three fading beats for a brief pale blur.
- **Event haptics.** Filter 25 controls by category, tune the yellow sliders and test effects. Use Pulse & pack for separate left/right previews. All nine earlier pages remain.
- **Upgrade.** The bridge imports the active 1.5.4 profile. It still waits for the game and closes after Geronimo exits. Test at low strength before playing.

The pale-blur detector is experimental. No confirmed white-only near miss was found in the review recording. Tracking, live callbacks and motor response need hardware validation.

![Event haptics](docs/images/ui155-10.png)

## Downloads

| File | What you get |
| --- | --- |
| [Standalone ZIP](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.5/GeronimoVest-1.5.5.zip) | Recommended for play. Windows bridge, audio helper, OpenXR layer, guides and optional Lua adapter. |
| [Complete ZIP](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.5/GeronimoVest-1.5.5-Complete.zip) | Adds source, tests and links to earlier demos. Videos are separate downloads. |
| [Optional adapter ZIP](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.5/GeronimoVest-UE4SS-1.5.5.zip) | For a compatible UE4SS installation. Follow the [direct game integration guide](docs/Direct-Game-Integration-Guide.md). |
| [Source ZIP](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.5/GeronimoVest-1.5.5-Source.zip) | For developers. See [build instructions](CONTRIBUTING.md). |
| [SHA256SUMS.txt](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.5/SHA256SUMS.txt) | Download checksums. See [security and local data](SECURITY.md). |

This unsigned community build requires the Steam game and bHaptics Player separately. The standard bridge runs without UE4SS.

## First session

Use **64-bit Windows**, the Steam edition of GERONIMO, a working OpenXR setup and .NET Framework 4.8. Game audio detection requires Windows build 20348 or newer, including Windows 11. The Pro relies on Player to translate the 40-position commands to 32 motors.

1. Close GERONIMO and any older bridge. Extract the entire ZIP. Keep `GeronimoVest.exe`, `GeronimoAudio.exe` and the `OpenXR` folder together.
2. Pair one vest in bHaptics Player. Disable Player Audio-to-Haptics and other rumble translators for comparison. Player intensity also affects the result.
3. Open `GeronimoVest.exe` as your normal Windows user. Expect a left tap followed by a right tap. A fresh install starts at **25% master**. On first use the bridge imports your active 1.5.4, 1.5.3, 1.5.2, 1.5.1 or 1.5.0 configuration if available, otherwise a valid 1.4.0 master level. Old snapshots and other vest slots stay in their previous folders. Check it before testing. Use **Swap sides** if reversed.
4. Click **Start Geronimo** to launch Steam app 2019620 or launch normally through SteamVR. Keep the bridge open. Three upper-left beats signal OpenXR connection. A longer fourth beat marks VR startup.
5. Try solo play first. **Test buttons send real pulses.** Pause stops new feedback. Quit the game. The bridge closes automatically and removes the temporary OpenXR registration.

## Calibrate the firing hand

1. In **Profiles**, choose X40 or Pro manually. In **Calibration**, try Left pistol, Right pistol, Left rifle and Right rifle one at a time. Each button sends a real test pulse on the chosen side, even when a hand lock is active.
2. Select **Auto** in Calibration. Fire a single shot in solo play. Watch the trigger and grip indicators. A trigger helps select the side of a detected shot. Squeezing the support grip does not choose the firing hand.
3. If a controller does not expose separate trigger actions, try **Lock left** or **Lock right**. Without a lock, the bridge uses a clear trigger, then an available game side, then the stock side. **Swap sides** reverses the physical mapping.
4. For recoil from nearby gunfire, try **Require trigger for audio recoil** after verifying that Auto sees your trigger. The filter can miss shots without a clear trigger. A hand lock alone does not satisfy this filter.

## What triggers feedback

| Input | Capabilities and limits |
| --- | --- |
| OpenXR | Supported trigger actions help route shots. Raw controller vibration is suppressed by default while audio or the adapter is active to reduce doubled pulses. Optional Grip assist estimates grab, hold and release from squeeze actions, including unrelated objects or empty space. |
| Game audio | The helper listens to the game process tree for shots, kicks, optic clicks and explosions. Nearby gunfire can trigger recoil. Loudness cannot establish distance. |
| Flash assist | Estimates a hit from red screen edges near a shot. Requires audio and a visible foreground game mirror. Cannot confirm damage or direction. |
| [Experimental adapter](adapter/README.md) | A separate compatible UE4SS runtime enables available game callbacks. These can identify weapons, damage, object contact, pickups, aiming, bullet passes and nearby explosions. Availability varies by game build. |

**A passing round and a hit are different cues.** WHIZ indicates an approximate sound location. Only an adapter HIT represents a game damage callback, which can include non-bullet damage. Without Flash assist or the adapter, the bridge does not infer wounds.

Use the matching Lua adapter only where mods are allowed. Follow [adapter installation](adapter/README.md) and install one copy. READY indicates activity. Look for each specific event in `%LOCALAPPDATA%\Geronimo\Saved\GeronimoVest.events`.

## Tune the nine tabs

| Tab | Starting point |
| --- | --- |
| Connection | Game audio on. Check Player, vest, OpenXR, game and direct-event status. Master strength adjusts from 10% to 85% in five-point steps. |
| Weapons | Auto uses available weapon data or Rifle. Select Pistol explicitly when testing pistol audio without weapon data. Pistol starts at 70%, SMG 65%, Suppressed 45%, Rifle, Shotgun and Precision 100%, and Stock tap 35%. Raise Rapid response to shorten repeat filtering. |
| Damage | Direction and Hit echo on, Flash assist off. Tune incoming hits, opposite-panel strength and bullet whiz separately. Hit sectors are estimates. |
| Interactions | Handling starts at Light and Grip assist off. Adjust kick, grab, handling, optic, target and pickup. Target estimates weapon alignment. Struggle estimates movement. Neither measures intent or finger pressure. |
| Explosions | Compare Full blast, Nearby blast, Bang and Flashbang. Dynamic blasts starts on. Pressure starts at 60%, rebound at 35%. Adjust the 120 ms retrigger interval from 60 to 180 ms. Turning dynamic mode off restores a 960 ms repeat filter. |
| Diagnostics | Recent events appear newest first. Export log saves them oldest first. Sent means submission to Player. Delay excludes physical motor latency. |
| Profiles | General, TactSuit X40 and TactSuit Pro each start with your current settings and save independently after first selection. Reset keeps named snapshots. Pause resets on startup. |
| Calibration | Set Auto or a hand lock. Adjust Rear strength, initially 45% for Rifle and effectively 30% for Pistol. Front then back separates the front and back pulses on the same side for these two weapons. Allow raw rumble with audio starts off. |
| Equipment | Compare the Support side test with one-hand fire. Test magazine, slide and bump cues. NVG is session only. |

Support ranges from 0–65%. Other strength sliders range from 0–150% of the normal effect level. Rapid response, decay and threshold range from 50–150%. Back up the entire `%LOCALAPPDATA%\GeronimoVest\1.5.5` folder while the bridge is closed to preserve active settings, other vest slots and named snapshots. Version 1.4.0 settings and profiles remain separate.

Open the [offline review](docs/GeronimoVest-1.5.5-Review.html) from the extracted package in a browser for a closer look at this release.

## Troubleshooting

| Symptom | First check |
| --- | --- |
| Missing shoulder taps | Pair one vest, resume feedback, check master strength and compare a Test pulse with Player's visualizer. |
| Game detected without startup beats | Exit GERONIMO, leave the bridge open and relaunch. Check OpenXR and both layer files. |
| No audio cues | Confirm Audio ON, your Windows build and the helper beside the bridge. The bridge starts it automatically. Look for Signal detected during action. |
| Missed or doubled effect | Isolate one input. Check Diagnostics for repeat, overlap, disabled or expired events. No entry can mean no signal arrived. |
| Adapter inactive | Expected without UE4SS. Otherwise check the active Mods folder, UE4SS.log and recent READY records. |
| Forced exit | Follow [recovery instructions](docs/Installation.txt) before moving or deleting the folder. Keep unrelated OpenXR entries intact. |

## Range to Contact · 1.5.0 demo

[![Watch Range to Contact with simulated vest feedback](docs/images/range-to-contact.jpg)](https://geronimovest.github.io/GeronimoVest/#videos)

**[Watch the 39-second demo](https://geronimovest.github.io/GeronimoVest/#videos)** · [Download MP4](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.0/GeronimoVest-1.5.0-Range-to-Contact.mp4) · [Music · SETBACK by DefBeats](https://www.youtube.com/watch?v=IQUuVVAIncs)

The upper-left soldiers show recorded vest indicators from before v1.5.0. The added diagrams simulate v1.5.0 firing-hand recoil and blast patterns. Playback won’t activate a vest. Contains loud gunfire and flashes.

## Gameplay videos from 1.4.0

**[Watch Magic Club on the website](https://geronimovest.github.io/GeronimoVest/#magic-club)** · [Download the second edit in 1080p60](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.4.0/GeronimoVest-Magic-Club-v2.mp4)

[Magic Club on YouTube](https://www.youtube.com/watch?v=yfM-KFJzYbI) shows the original vest indicators at upper left. Lower diagrams simulate v1.4.0 feedback. Contains loud gunfire and flashes. These videos predate the 1.5.0 changes.

[![Magic Club gameplay](docs/images/magic-club.jpg)](https://geronimovest.github.io/GeronimoVest/#magic-club)

| [Club Cut MP4](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.4.0/Geronimo-bHaptics-v1.4.0-Club-Cut.mp4) | [Crossfire MP4](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.4.0/Geronimo-bHaptics-v1.4.0-Crossfire.mp4) |
| --- | --- |
| ![Club Cut preview](docs/images/club.jpg) | ![Crossfire preview](docs/images/crossfire.jpg) |

## Verification

Read the [technical record](docs/Technical-Verification.txt) for the tests run on this build. SteamVR startup, controller bindings, UE4SS callbacks, multiplayer, physical vest intensity and end-to-end latency remain unverified on live hardware.

[Source](Source/) · [Contributing](CONTRIBUTING.md) · [Release notes](RELEASE-NOTES.md) · [Security](SECURITY.md)

## License

The [MIT License](LICENSE) applies only to the original GeronimoVest code. It excludes gameplay footage, the game itself, artwork, music and third-party assets. Those materials remain subject to their respective owners’ terms.
