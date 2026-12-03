# Architecture

```
┌─────────────────────────────┐
│       UnifiedBuds.App        │   Avalonia UI (views + viewmodels)
│   (Win / macOS / Linux)      │
└──────────────┬──────────────┘
               │ depends on interfaces only
┌──────────────▼──────────────┐
│      UnifiedBuds.Core        │   platform-agnostic
│  Devices/   IBudsDevice      │     unified device model
│  Audio/     EqualizerProfile │     EQ
│  Bluetooth/ IBluetoothBackend│     BT abstraction (no OS code here)
│  Protocols/ AirPods, Galaxy  │     message encode/decode
└──────────────┬──────────────┘
               │ implemented by
┌──────────────▼──────────────┐
│   Platform Bluetooth backends │
│   Linux: BlueZ / D-Bus        │
│   Windows: WinRT              │
│   macOS: CoreBluetooth        │
└───────────────────────────────┘
```

## Principles

1. **Core has no OS or UI dependencies.** Everything platform-specific sits behind
   `IBluetoothBackend` / `IBudsDevice`.
2. **One unified model.** AirPods and Galaxy Buds both surface as `IBudsDevice`, so the
   UI never branches on vendor.
3. **EQ is best-effort.** Where the OS/device can't take an EQ over the air, we apply a
   system-level EQ instead and say so in the UI.

## Why we can't do "everything"

- Bluetooth A2DP is point-to-point → no simultaneous multi-PC streaming.
- Spatial Audio / Adaptive EQ (Apple) and full Scalable Codec (Samsung) are closed and
  tied to first-party OSes/SoCs. We approximate sound with software EQ, not reproduce it.
