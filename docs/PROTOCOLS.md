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

### L2CAP PSM — CONFIRMED (widely documented)
- `0x1001` (OpenPods and others).

### Handshake / enable-notifications / battery — UNVERIFIED
- The exact handshake and "set specific features" packets, and the **battery notification layout**
  (reported elsewhere as 18th byte = component, 20th = level, 21st = status) were **not** obtainable
  from a fetchable source in this pass. `AapMessages.TryParseBattery` stays gated off.
- Next: read LibrePods' full `AAP Definitions.md` (repo moved; locate the current path/tag).

---

## What's left to unlock real battery readout

- **Galaxy: DONE** — message IDs, CRC, noise-control values and battery offsets are confirmed and
  wired in. Remaining: the extended 2-byte Size field for the newest models (Buds2 Pro / Buds3).
- **AirPods:** full AAP battery packet layout + handshake from LibrePods `AAP Definitions.md`
  (repo moved; locate the current path/tag). Noise control + PSM are already confirmed.
