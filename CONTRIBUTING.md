# Contributing

Thanks for wanting to help! This is an early open-source project.

## Ground rules

- **Core logic stays platform-agnostic.** Anything platform-specific (Bluetooth, OS APIs) lives behind an interface in `UnifiedBuds.Core` and is implemented per-platform.
- **Protocols are reverse-engineered.** When adding protocol knowledge, document it in `docs/PROTOCOLS.md` with a source, and never copy GPL/other-licensed code into this MIT repo without checking compatibility.
- **No proprietary claims.** We do not ship Apple/Samsung code or firmware.

## Workflow

1. Fork + branch from `main`.
2. `dotnet build` must pass.
3. Open a PR describing what you changed and on which OS you tested.

## Good first issues

- Galaxy Buds battery read on Linux (BlueZ/D-Bus).
- AirPods battery parse from AAP notification packet.
- EQ profile import/export (JSON).
