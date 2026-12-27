# Changelog

## 1.5.5 · Pulse Check

- **Left-primary recoil.** With both grips steady, a late audio shot follows the last unambiguous trigger release for up to 230 ms. The primary shoulder keeps the full pattern and the support shoulder has a smaller footprint. Manual hand locks still take priority.
- **Backpack.** Grip above or behind the same shoulder for a rising four-step rumble. Release there for a descending rumble. This estimates motion without identifying the item.
- **Injury pulse.** Repeated red swells trigger an accelerating double beat from the upper-left chest toward the outside of the ribs. The independent near-miss control adds three fading beats for a brief pale blur.
- **Event haptics.** Filter 25 controls by category, tune the yellow sliders and test effects. Use Pulse & pack for separate left/right previews. All nine earlier pages remain.
- **Upgrade.** The bridge imports the active 1.5.4 profile. It still waits for the game and closes after Geronimo exits. Test at low strength before playing.

## 1.5.4 · Close Quarters

- **Burst guard** starts on in Interactions. With Dynamic blasts enabled, lower-power full blasts detected from audio use 45% of their usual power after rapid fire or a door kick. An actual explosion in this window may also feel softer. Switch the guard off to compare.
- **Door kicks** now run independently of stock, grab and equipment cues. Those cues can overlap the kick instead of replacing its follow-through.
- **Diagnostics → Save on exit** is optional and off by default. Capture up to 5,000 recent text events locally, including guarded blasts, before the bridge automatically closes. No audio or images are stored.
- **Upgrade** imports the active 1.5.3 profile. Automatic exit, Snap assist and Firm stock remain available. Other saved slots stay in the earlier version folder.

## 1.5.3 · High Ground

- **Automatic exit.** Start the bridge before SteamVR as usual. After the first game detection, three consecutive checks without Geronimo close the bridge. A short process restart cancels the countdown. Dropping the vest or ending an OpenXR session alone does not close it.
- **Holster thump.** Equipment adds a two-stage front chest test at 110% of master. Optional Holster assist estimates stowing from game audio. It starts off because magazine handling can feel identical. The experimental adapter also accepts a local holster sound.
- **Flybys.** A supported WHIZ event brushes the upper shoulder in two steps, independently of handling. Tune Bullet whiz in Damage. This requires the optional adapter.
- **Close explosions.** Dynamic blasts give more force to high-energy full blasts. The adapter can report a close grenade or breach within 200 game units. The output cap stays at 85.
- **Profiles.** The first launch imports your active v1.5.2 configuration without resetting saved preferences. Snap assist and Firm stock still default to On.

## 1.5.2

- **Snap assist and Firm stock default to On** for X40 and Pro. First launch imports your active 1.5.1 configuration and enables both once. You can switch them off afterward.
- **Two hands.** A support grip can add a softer pulse on the other shoulder for pistol, rifle, SMG and suppressed profiles. Equipment → Support side starts at 35% of recoil and adjusts from 0 to 65%. One-hand pistol and rifle fire remains unilateral without a detected support grip.
- **Incoming damage.** Hit gain rises from 100% to 140% of master. Custom settings other than 100% carry over. The 85 command cap remains. Damage requires a game HIT or optional Flash assist.
- **Equipment.** Try magazine seating, slide or bolt pulls and weapon bumps. In-game cues require the updated experimental UE4SS adapter and supported callbacks.
- **Night vision.** Enable NVG face tap each session to estimate goggles down from a green transition in the foreground game mirror. Requires a vest and facial interface reported as Head. The 45 ms tap is capped at 10. Other green scenes can trigger it.

## 1.5.1

- **Snap assist** under Interactions listens for an extra two-part metallic click. Use game audio and set Stock side to the shoulder you use. Other handling sounds can trigger it.
- **Firm stock** under Weapons raises the stock tap command by 40% before rounding and the 85 cap. Both options start off and save per profile. Recoil, blast levels and startup beats keep their previous defaults.
- **Recovery during play** skips the repeated shoulder test after an already paired vest returns. The bridge discards queued effects on loss, restarts capture and reports the gap in Diagnostics. It cannot deliver shots while disconnected.
- **Front + back** and **Front then back** clarify simultaneous and sequential pistol and rifle feedback.

## 1.5.0

### Added

- A Calibration tab with live trigger and grip indicators, firing-hand locks and four left/right pistol and rifle tests. The bridge uses supported OpenXR triggers to choose a side when a shot arrives.
- Dynamic blast strength and repeat detection, separate Bang and Flashbang previews, and controls for pressure, rebound and retrigger interval.
- Optional trigger filtering for audio recoil and an option to allow raw rumble alongside other inputs.
- Independent General, X40 and Pro settings, plus text export of recent diagnostic events.

### Changed

- Pistol and rifle recoil stay on the firing side, including front-to-back travel. Rear strength starts at 45% for Rifle and 30% for Pistol.
- A blast can overlap a shot. Each motor receives the stronger command. Same-side duplicate filtering and raw rumble suppression aim to reduce double pulses.
- Pistol starts at 70%, SMG at 65%, Suppressed at 45%, Shotgun at 100% and Stock tap at 35%. Kick starts at 75%, Grab at 20%, Pickup at 30% and Hit echo at 85%. These are effect multipliers.
- Dynamic mode starts with a 120 ms blast repeat interval. Turning it off restores the 960 ms interval. Neither value describes end-to-end latency.
- The bridge keeps its settings under a separate 1.5.0 directory. First launch carries over a valid 1.4.0 master setting. Older snapshots remain untouched.
- The complete bundle links to earlier 1.4.0 gameplay videos. Video files remain separate downloads.

See the [upgrade instructions](RELEASE-NOTES.md) and [verification report](docs/Technical-Verification.txt) for setup and testing limits.

## 1.4.0

Changes from 1.3.0 in the Windows bridge.

### Added

- Seven dashboard tabs, adjustable effect levels, named profile snapshots and automatic restoration of settings. Pause resets on startup.
- Six recoil patterns and a weapon override. Auto uses available game data and falls back to Rifle. Shotgun starts at 125% of its normal level.
- Adjustable rapid response, incoming damage, echo, whiz, handling, pickup, aim, blast duration and audio threshold.
- Optional OpenXR Grip assist and experimental game adapter events for contact, movement, equipment, weapon alignment and nearby bullet sounds.
- A recent history of up to 150 diagnostic entries with source, result, filtering reason where applicable and elapsed bridge time.

### Changed

- Kicks now add a lighter back pulse after the front impact.
- Audio tuning targets short door impacts, repeated shots and quieter blasts. The [recorded sample comparison](https://github.com/GeronimoVest/GeronimoVest/blob/v1.4.0/docs/Technical-Verification.txt) describes the limits of that evidence.
- The standard bridge continues to work without a mod runtime. Use the matching 1.4.0 adapter for new game event names.

### Verification limits

Physical vest timing, live controller bindings, game callbacks and multiplayer behavior still require testing. See [release notes](https://github.com/GeronimoVest/GeronimoVest/releases/tag/v1.4.0).
