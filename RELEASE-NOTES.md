# GeronimoVest 1.5.2

Tune two-hand recoil and stock contact, then try three equipment cues and a night-vision face tap.

**[Download the Windows bridge](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.2/GeronimoVest-1.5.2.zip)** · [Installation](https://github.com/GeronimoVest/GeronimoVest/blob/v1.5.2/docs/Installation.txt) · [Launch guide](https://github.com/GeronimoVest/GeronimoVest/blob/v1.5.2/docs/How-to-Launch-Mod.txt)

## First session after upgrading

1. Exit GERONIMO and close the old bridge. Extract the full ZIP to a separate folder. Keep your earlier build for rollback.
2. Connect one vest in bHaptics Player and disable Player Audio-to-Haptics. Open GeronimoVest.exe. A new installation starts at 25% master strength. The active 1.5.1 configuration carries over on first use. Other slots and snapshots remain in the old folder. Check strength before testing.
3. Choose your vest under **Profiles**. Open **Calibration** and test each pistol and rifle side separately. These buttons send real pulses. Use **Swap sides** under Connection if the panels feel reversed.
4. Launch through SteamVR or click **Start Geronimo**. In solo play, check whether each trigger registers. If the firing hand is ambiguous, choose **Lock left** or **Lock right**. Exit the game before closing the bridge.

## What changed

- **Snap assist and Firm stock default to On** for X40 and Pro. First launch imports your active 1.5.1 configuration and enables both once. You can switch them off afterward.
- **Two hands.** A support grip can add a softer pulse on the other shoulder for pistol, rifle, SMG and suppressed profiles. Equipment → Support side starts at 35% of recoil and adjusts from 0 to 65%. One-hand pistol and rifle fire remains unilateral without a detected support grip.
- **Incoming damage.** Hit gain rises from 100% to 140% of master. Custom settings other than 100% carry over. The 85 command cap remains. Damage requires a game HIT or optional Flash assist.
- **Equipment.** Try magazine seating, slide or bolt pulls and weapon bumps. In-game cues require the updated experimental UE4SS adapter and supported callbacks.
- **Night vision.** Enable NVG face tap each session to estimate goggles down from a green transition in the foreground game mirror. Requires a vest and facial interface reported as Head. The 45 ms tap is capped at 10. Other green scenes can trigger it.

**[Night Watch · 60 seconds](https://geronimovest.github.io/GeronimoVest/#videos)** · [1080p60 MP4](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.2/GeronimoVest-1.5.2-Night-Watch-Facade.mp4) · [Facade by prodbylxcid x trinz](https://www.youtube.com/watch?v=8dPpaV8d9yo)

The recorded indicators from v1.5.1 show what prompted this release. Contains flashes. Music and gameplay are excluded from the MIT code license.

## Other downloads and documentation

- [Complete bundle](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.2/GeronimoVest-1.5.2-Complete.zip) with runtime, adapter, source, guides, tests and demo links
- [Source archive](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.2/GeronimoVest-1.5.2-Source.zip) and [build instructions](https://github.com/GeronimoVest/GeronimoVest/blob/v1.5.2/CONTRIBUTING.md)
- [Optional Lua adapter](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.2/GeronimoVest-UE4SS-1.5.2.zip) and [direct game integration guide](https://github.com/GeronimoVest/GeronimoVest/blob/v1.5.2/docs/Direct-Game-Integration-Guide.md)
- [SHA-256 checksums](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.2/SHA256SUMS.txt) and [technical verification](https://github.com/GeronimoVest/GeronimoVest/blob/v1.5.2/docs/Technical-Verification.txt)
- [Archived gameplay videos](https://geronimovest.github.io/GeronimoVest/#videos) from earlier versions, available separately

## Known limits

The unsigned Windows bridge runs without UE4SS. Use the optional adapter only where mods are allowed, with a compatible runtime. Audio can miss shots, register nearby gunfire or merge bangs. Diagnostics measures bridge processing, excluding physical motor latency. Live controller bindings, physical vest intensity, end-to-end response time, game callbacks and multiplayer compatibility require in-game verification.

The MIT license covers original code only. Game content, videos, artwork and music are excluded.
