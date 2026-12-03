# Protocol notes & verification

Reverse-engineered, community-sourced knowledge, cross-checked against published references.
Every value is tagged **CONFIRMED** (found verbatim in a cited source) or **UNVERIFIED**
(placeholder, needs a real device or the exact source file). We never surface battery values that
come from UNVERIFIED parsing — those code paths are gated off.

## Sources consulted

- GalaxyBudsClient RFCOMM spec — `GalaxyBudsRFCommProtocol.md`
  (https://github.com/timschneeb/GalaxyBudsClient)
- Gadgetbridge Galaxy Buds notes
  (https://gadgetbridge.org/internals/specifics/galaxy-buds-protocol/)
- LibrePods AAP definitions (https://github.com/librepods-org/librepods)
- rithvikvibhu AAP packet dump
  (https://gist.github.com/rithvikvibhu/45e24bbe5ade30125f152383daf07016)
- OpenPods (L2CAP PSM for AAP)

---

## Samsung — Galaxy Buds (RFCOMM, SPP UUID 00001101-…)

### Frame — CONFIRMED
```
Preamble(0xFE) | Type(1) | Size(1) | MsgId(1) | Payload | CRC16(2, LE) | Postamble(0xEE)
```
- `Size` counts MsgId + Payload + CRC.
- Type = 0 request, 1 response.
- **Correction applied:** earlier code used Postamble `0xDC`, a 2-byte size, and no Type byte.
  All three were wrong; `GalaxyBudsFrame` now matches the spec.

### CRC — CONFIRMED (GalaxyBudsClient `Utils/Crc16.cs`)
- CRC-16/CCITT "XMODEM" (table poly 0x1021, init 0x0000, MSB-first), over MsgId + Payload,
  emitted **little-endian**. Our `Crc16` matches it (known-answer "123456789" → 0x31C3).

### Frame — not yet handled
- Newer ("extended") models use a **2-byte** Size field. We implement the 1-byte form only.

### Message IDs — CONFIRMED (GalaxyBudsClient `Message/SppMessageEnums.cs`)
- `STATUS_UPDATED` = 96 (**0x60**), `EXTENDED_STATUS_UPDATED` = 97 (**0x61**),
  `NOISE_CONTROLS` = 120 (**0x78**). `TryParseBattery` now dispatches on these.

### Noise control values — CONFIRMED (GalaxyBudsClient `NoiseControlModes`)
- Off = 0, **NoiseReduction (ANC) = 1**, **AmbientSound (Transparency) = 2**, Adaptive = 3.
- **Correction applied:** earlier code had ANC and Transparency swapped (ANC=2, Transparency=1).
- Current state arrives via `NOISE_CONTROLS_UPDATE` = 119 (**0x77**), payload `[0]` = the same mode
  value. Read by `GalaxyBudsMessages.TryParseNoiseControl` (tested).

### Battery offsets — CONFIRMED (GalaxyBudsClient status decoders)
- `STATUS_UPDATED` payload: `[1]`=BatteryLeft (0–100), `[2]`=BatteryRight; newer models also carry
  `[6]`=BatteryCase (read when the payload is long enough).
- `EXTENDED_STATUS_UPDATED` payload: `[2]`=BatteryLeft, `[3]`=BatteryRight.
- Implemented in `GalaxyBudsMessages.ReadBasicStatusBattery` / `ReadExtendedStatusBattery` (tested).

---

## Apple — AirPods (AAP over L2CAP)

### Noise control — CONFIRMED
```
04 00 04 00 09 00 0D [mode] 00 00 00     (11 bytes; mode immediately after 0x0D)
```
- Modes: Off=`0x01`, NoiseCancellation=`0x02`, Transparency=`0x03`, Adaptive=`0x04`.
- **Correction applied:** earlier code inserted a spurious `0x01` selector and produced 12 bytes.
  `AapMessages.BuildSetNoiseControl` now emits the correct 11-byte packet (tested).
- Source: rithvikvibhu gist ("set transparency" → `…0D 03 00 00 00`); LibrePods mode table.
- The AirPods send the **same 11-byte packet** as a notification when the mode changes (stem or
  phone). Read by `AapMessages.TryParseNoiseControl` (tested).

### L2CAP PSM — CONFIRMED (widely documented)
- `0x1001` (OpenPods and others).

### Handshake / notifications — CONFIRMED (LibrePods `docs/AAP Definitions.md`)
- Handshake: `00 00 04 00 01 00 02 00 00 00 00 00 00 00 00 00` (must be sent first).
- Request notifications: `04 00 04 00 0F 00 FF FF FE FF` (enables battery/status/noise events).

### Battery notification — CONFIRMED (LibrePods `docs/AAP Definitions.md` + `linux/battery.hpp`)
```
04 00 04 00 04 00 | count | count × ( type | 01 | level | status | 01 )
```
- `count` at byte `[6]` (≤ 3); total length must be `7 + 5·count`.
- type: Headset=0x01 (AirPods Max), Right=0x02, Left=0x04, Case=0x08.
- level = 0–100 percent; status: Charging=0x01, Discharging=0x02, Disconnected=0x04.
- Example `04 00 04 00 04 00 03 02 01 64 02 01 04 01 63 01 01 08 01 11 02 01`
  → Right 100%, Left 99%, Case 17%.
- Implemented and tested in `AapMessages.TryParseBattery` (no longer gated).

---

## What's left

- **Galaxy: battery + set/read noise control DONE** (confirmed & wired). Remaining: the extended
  2-byte Size field for the newest models (Buds2 Pro / Buds3).
- **AirPods: battery + set/read noise control DONE** (confirmed & wired). Remaining: the
  "set specific features" packet for Pro 2 extras; Adaptive Audio noise level (0–100).
- Both: real Bluetooth transport + device scanning are Linux-only so far (Windows/macOS backends
  pending); RFCOMM channel discovery via SDP still TODO (defaults to channel 1).
