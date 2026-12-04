# EarFul

*(also released under the name **blun0w** — same project, both names are ours)*

Cross-platform (Windows / macOS / Linux) companion app for **Apple AirPods** and **Samsung Galaxy Buds** — one consistent UI to control the earbuds that normally only have a full companion app on their "home" OS.

> **Honest scope.** Apple and Samsung keep their best features closed. This project **cannot** magically give you Spatial Audio / Adaptive EQ (Apple) or the full Scalable-Codec experience (Samsung) outside their ecosystems, and it **cannot** stream one pair of buds to several computers at once (Bluetooth audio is point-to-point). What it *can* do is give you **the same controls and a consistent sound profile across all three operating systems**, using the community-reverse-engineered protocols.

## What it does (goal)

| Feature | AirPods | Galaxy Buds |
|---|---|---|
| Battery per earbud + case | ✅ | ✅ |
| Noise control (ANC / Transparency / Off) | ✅ | ✅ |
| Software EQ profiles (approximate "intended" sound) | ✅ | ✅ |
| Prefer best codec (AAC over SBC) | platform-dependent | platform-dependent |
| Gesture / tap configuration | where protocol allows | ✅ |

## Status

🚧 Early but working. Galaxy Buds connect over RFCOMM/SPP on every OS (battery + noise control + EQ). AirPods use L2CAP, which **Windows does not expose to apps** — so on Windows EarFul shows AirPods **battery only** (read from the Bluetooth LE advertisement), with noise control/EQ disabled and clearly marked. The app also auto-detects a nearby case-open over BLE and offers to connect, like the native ecosystems.

## Download

Grab the latest installers from the [**Releases**](https://github.com/gpsn0w/earful/releases) page:

- **Windows** — `EarFul-<version>-win-x64.exe` (self-contained, no .NET needed)
- **Linux** — `EarFul-<version>-linux-x64.deb` / `.rpm`
- **macOS** — `EarFul-<version>-osx-x64.dmg` (Intel build; runs on Apple Silicon via Rosetta)

## Prior art we build on / credit

- [GalaxyBudsClient](https://github.com/timschneeb/GalaxyBudsClient) — cross-platform Galaxy Buds control (Avalonia/.NET). Primary reference for the Samsung side.
- AirPods community work (AAP — Apple Accessory Protocol over Bluetooth L2CAP): LibrePods / OpenPods / AirStatus and similar. Primary reference for the Apple side.

*(These are referenced for protocol knowledge only; check each project's license before reusing code.)*

## Tech stack

- **.NET 8** + **Avalonia UI** (single codebase, runs on Win/macOS/Linux)
- Bluetooth: platform backends behind one `IBluetoothBackend` abstraction (BlueZ/D-Bus on Linux, WinRT on Windows, CoreBluetooth/IOBluetooth on macOS)

## Build

Requires the .NET 8 SDK (`brew install --cask dotnet-sdk` on macOS, or https://dotnet.microsoft.com/download).

```bash
dotnet restore
dotnet build
dotnet run --project src/EarFul.App
```

## Layout

```
src/
  EarFul.Core/        # device models, protocol logic, EQ — no UI, no platform code
  EarFul.App/         # Avalonia UI (views + viewmodels)
docs/
  ARCHITECTURE.md
  PROTOCOLS.md             # notes on AAP + Galaxy Buds protocol
```

## License

MIT — see [LICENSE](LICENSE).
