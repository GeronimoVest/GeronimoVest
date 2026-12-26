# GeronimoVest 1.4.0

This release adds six recoil patterns, individually adjustable effects, saved profiles, a seven-tab dashboard and a diagnostic history. Start with **25% master strength** and try the Shotgun preset to compare its 125% boost with Rifle. Test buttons produce physical pulses when a vest is connected.

## Release files

- [Watch Magic Club](https://geronimovest.github.io/GeronimoVest/#videos) or [download the second edit](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.4.0/GeronimoVest-Magic-Club-v2.mp4) separately from the original bundle

- [Standalone bridge](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.4.0/GeronimoVest-1.4.0.zip) for ordinary play
- [Complete bundle](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.4.0/GeronimoVest-1.4.0-Complete.zip) with Club Cut and Crossfire
- [Source archive](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.4.0/GeronimoVest-1.4.0-Source.zip) for local builds
- [Club Cut](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.4.0/Geronimo-bHaptics-v1.4.0-Club-Cut.mp4) and [Crossfire](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.4.0/Geronimo-bHaptics-v1.4.0-Crossfire.mp4) as individual MP4s
- [SHA-256 checksums](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.4.0/SHA256SUMS.txt)

## Documentation

[Installation](https://github.com/GeronimoVest/GeronimoVest/blob/main/docs/Installation.txt) · [Launch instructions](https://github.com/GeronimoVest/GeronimoVest/blob/main/docs/How-to-Launch-Mod.txt) · [Direct integration](https://github.com/GeronimoVest/GeronimoVest/blob/main/adapter/README.md) · [Verification](https://github.com/GeronimoVest/GeronimoVest/blob/main/docs/Technical-Verification.txt) · [Changes](https://github.com/GeronimoVest/GeronimoVest/blob/main/CHANGELOG.md)

The [optional adapter](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.4.0/GeronimoVest-UE4SS-1.4.0.zip) requires a compatible UE4SS installation. The MIT license covers original code only. Game content, videos, artwork and music are excluded.

## Upgrade from 1.3.0

1. Exit the game and old bridge. Extract the new archive separately. Keep the earlier folder for rollback.
2. Pair one X40 or Pro in bHaptics Player, launch GeronimoVest.exe, then start GERONIMO. Check both shoulder taps and the three connection beats followed by the VR startup beat.
3. Save a baseline under Profiles. Settings now persist between launches. Check master strength each time. Pause resets at startup.
4. For direct game events, use only the matching adapter with a separate compatible UE4SS installation. Grip assist and Flash assist are optional estimates and start off.

## Known limits

An audio cue may be missed or mistaken for another action. Only the game adapter can report a damage callback. Diagnostic delays measure time inside the bridge. Hardware response, in-game controller bindings, live UE4SS behavior and multiplayer remain unverified. The Windows build is unsigned.

See the repository README for installation, security details and the isolated test record.
