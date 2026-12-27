# Security and local data

## Before running a build

GeronimoVest 1.5.5 is an unsigned Windows community build. Download the archive and [checksums](https://github.com/GeronimoVest/GeronimoVest/releases/download/v1.5.5/SHA256SUMS.txt) from the same release. In PowerShell, run the following in the download folder.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath .\GeronimoVest-1.5.5.zip
```

Compare the full hash with the corresponding filename. Stop if it differs. A matching hash checks file integrity. It cannot independently establish publisher identity. Review [the source](Source/) and build locally if preferred.

## Local behavior

- Run as your normal Windows user. Keep the extracted folder somewhere you control. The bridge temporarily registers a per-user 64-bit implicit OpenXR layer. Other OpenXR applications may load the DLL while the bridge runs. It forwards controller vibration, trigger and squeeze states and inferred shoulder gestures only for `Geronimo-Win64-Shipping.exe`.
- Local UDP port 49330 accepts messages from other local applications. Treat local messages as untrusted. The bridge connects to Player at `127.0.0.1:15881`. No port forwarding is required.
- The audio helper processes game audio locally. Optional Flash assist and NVG face tap sample the visible foreground game window. The bridge does not save those images or audio.
- Settings and snapshots live under `%LOCALAPPDATA%\GeronimoVest\1.5.5`. The optional adapter appends event records to `%LOCALAPPDATA%\Geronimo\Saved\GeronimoVest.events`. These persist separately from the bridge folder. First launch imports the most recent available active profile from 1.5.4 through 1.5.0, falling back to master strength alone from 1.4.0. Optional Save on exit writes Last-session.txt in the current settings folder. The next nonempty saved session replaces it. Disabling saving does not erase a previous log. Diagnostics exports a text log to the location you choose. Review it before sharing.

Heartbeat and Near miss sample two narrow strips of the foreground
Geronimo mirror about eight times per second when enabled. Both operate
independently of Flash assist, game audio and the optional adapter.
No images are saved. The OpenXR layer briefly caches the head and hand
poses requested by Geronimo. Only side and gesture labels go to the
bridge. Backpack disables feedback but retains local pose comparison.

## Recovery and reporting

If unexpected feedback occurs, pause and close the game, then close the bridge. After forced termination follow [the recovery procedure](docs/Installation.txt). Remove only the registration belonging to this exact extracted folder. Disable the optional Lua adapter separately.

For a suspected vulnerability, use GitHub's private vulnerability reporting option if it is available on this repository. Otherwise ask the maintainer for a private contact method without disclosing sensitive details publicly. Include the version, affected component, expected behavior and minimal reproduction. Redact account names, device identifiers, unrelated game logs and private paths.
