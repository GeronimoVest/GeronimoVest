# Changelog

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
- Audio tuning targets short door impacts, repeated shots and quieter blasts. The [recorded sample comparison](docs/Technical-Verification.txt) describes the limits of that evidence.
- The standard bridge continues to work without a mod runtime. Use the matching 1.4.0 adapter for new game event names.

### Verification limits

Physical vest timing, live controller bindings, game callbacks and multiplayer behavior still require testing. See [release notes](RELEASE-NOTES.md).
