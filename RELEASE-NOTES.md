# GeronimoVest 1.5.1

Restore shoulder contact cues and resume play faster after a vest disconnect.

**[Download the Windows bridge](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.1/GeronimoVest-1.5.1.zip)** · [Installation](https://github.com/GeronimoVest/GeronimoVest/blob/v1.5.1/docs/Installation.txt) · [Launch guide](https://github.com/GeronimoVest/GeronimoVest/blob/v1.5.1/docs/How-to-Launch-Mod.txt)

## First session after upgrading

1. Exit GERONIMO and close the old bridge. Extract the full ZIP to a separate folder. Keep your earlier build for rollback.
2. Connect one vest in bHaptics Player and disable Player Audio-to-Haptics. Open GeronimoVest.exe. A new installation starts at 25% master strength. The active 1.5.0 configuration carries over on first use. Other slots and snapshots remain in the old folder. Check strength before testing.
3. Choose your vest under **Profiles**. Open **Calibration** and test each pistol and rifle side separately. These buttons send real pulses. Use **Swap sides** under Connection if the panels feel reversed.
4. Launch through SteamVR or click **Start Geronimo**. In solo play, check whether each trigger registers. If the firing hand is ambiguous, choose **Lock left** or **Lock right**. Exit the game before closing the bridge.

## What changed

- **Snap assist** under Interactions listens for an extra two-part metallic click. Use game audio and set Stock side to the shoulder you use. Other handling sounds can trigger it.
- **Firm stock** under Weapons raises the stock tap command by 40% before rounding and the 85 cap. Both options start off and save per profile. Recoil, blast levels and startup beats keep their previous defaults.
- **Recovery during play** skips the repeated shoulder test after an already paired vest returns. The bridge discards queued effects on loss, restarts capture and reports the gap in Diagnostics. It cannot deliver shots while disconnected.
- **Front + back** and **Front then back** clarify simultaneous and sequential pistol and rifle feedback.

In the review recording, Snap assist matched 102 of 120 candidate windows versus 67 previously. These represent 12 sounds at ten timing offsets. About six extra detections per replay fell outside those windows. Compare on and off in solo play. [Open the illustrated setup guide](https://geronimovest.github.io/GeronimoVest/GeronimoVest-1.5.1-Review.html).

## Other downloads and documentation

- [Complete bundle](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.1/GeronimoVest-1.5.1-Complete.zip) with runtime, adapter, source, guides, tests and demo links
- [Source archive](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.1/GeronimoVest-1.5.1-Source.zip) and [build instructions](https://github.com/GeronimoVest/GeronimoVest/blob/v1.5.1/CONTRIBUTING.md)
- [Optional Lua adapter](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.1/GeronimoVest-UE4SS-1.5.1.zip) and [direct game integration guide](https://github.com/GeronimoVest/GeronimoVest/blob/v1.5.1/docs/Direct-Game-Integration-Guide.md)
- [SHA-256 checksums](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.1/SHA256SUMS.txt) and [technical verification](https://github.com/GeronimoVest/GeronimoVest/blob/v1.5.1/docs/Technical-Verification.txt)
- [Archived gameplay videos](https://geronimovest.github.io/GeronimoVest/#videos) from earlier versions, available separately

## Known limits

The unsigned Windows bridge runs without UE4SS. Use the optional adapter only where mods are allowed, with a compatible runtime. Audio can miss shots, register nearby gunfire or merge bangs. Diagnostics measures bridge processing, excluding physical motor latency. Live controller bindings, physical vest intensity, end-to-end response time, game callbacks and multiplayer compatibility require in-game verification.

The MIT license covers original code only. Game content, videos, artwork and music are excluded.
