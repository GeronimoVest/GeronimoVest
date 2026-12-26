# GeronimoVest 1.5.0

Choose the firing hand for pistol and rifle recoil, tune repeated blasts, and save independent setups for TactSuit X40 and Pro.

**[Download the Windows bridge](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.0/GeronimoVest-1.5.0.zip)** · [Installation](https://github.com/GeronimoVest/GeronimoVest/blob/v1.5.0/docs/Installation.txt) · [Launch guide](https://github.com/GeronimoVest/GeronimoVest/blob/v1.5.0/docs/How-to-Launch-Mod.txt)

## First session after upgrading

1. Exit GERONIMO and close the old bridge. Extract the full ZIP to a separate folder. Keep your earlier build for rollback.
2. Connect one vest in bHaptics Player and disable Player Audio-to-Haptics. Open GeronimoVest.exe. A new installation starts at 25% master strength. On first use, the bridge carries over a valid 1.4.0 master level. Check it before testing. Other 1.4.0 settings stay in their original folder.
3. Choose your vest under **Profiles**. Open **Calibration** and test each pistol and rifle side separately. These buttons send real pulses. Use **Swap sides** under Connection if the panels feel reversed.
4. Launch through SteamVR or click **Start Geronimo**. In solo play, check whether each trigger registers. If the firing hand is ambiguous, choose **Lock left** or **Lock right**. Exit the game before closing the bridge.

## What changed

- **Same-side recoil.** In Auto, the bridge uses a clear trigger signal, then the reported game side, then your stock side. Through mode moves pistol and rifle recoil from front to back on that side. Trigger input alone does not produce a shot.
- **Fewer overlapping cues.** Raw rumble defaults off while game audio or the adapter is active. If nearby gunfire causes unwanted pulses, try **Require trigger for audio recoil** after confirming trigger detection.
- **Repeated blasts.** Tune pressure, rebound and decay. The dynamic repeat interval defaults to 120 ms and adjusts from 60 to 180 ms. It controls when a new blast can register. It does not measure motor response time.
- **Overlapping actions.** A shot can arrive during an explosion. The bridge uses the stronger command at each motor instead of adding the two intensities.
- **Profiles and logs.** Switch between General, X40 and Pro. Export recent events under Diagnostics and compare single-shot behavior with and without audio.

## Other downloads and documentation

- [Complete bundle](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.0/GeronimoVest-1.5.0-Complete.zip) with runtime, adapter, source, guides, tests and demo links
- [Source archive](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.0/GeronimoVest-1.5.0-Source.zip) and [build instructions](https://github.com/GeronimoVest/GeronimoVest/blob/v1.5.0/CONTRIBUTING.md)
- [Optional Lua adapter](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.0/GeronimoVest-UE4SS-1.5.0.zip) and [direct game integration guide](https://github.com/GeronimoVest/GeronimoVest/blob/v1.5.0/docs/Direct-Game-Integration-Guide.md)
- [SHA-256 checksums](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.0/SHA256SUMS.txt) and [technical verification](https://github.com/GeronimoVest/GeronimoVest/blob/v1.5.0/docs/Technical-Verification.txt)
- [Archived gameplay videos](https://geronimovest.github.io/GeronimoVest/#videos) from 1.4.0, available separately

## Known limits

The unsigned Windows bridge runs without UE4SS. Use the optional adapter only where mods are allowed, with a compatible runtime. Audio can miss shots, register nearby gunfire or merge bangs. Diagnostics measures bridge processing, excluding physical motor latency. Live controller bindings, physical vest intensity, end-to-end response time, game callbacks and multiplayer compatibility require in-game verification.

The MIT license covers original code only. Game content, videos, artwork and music are excluded.
