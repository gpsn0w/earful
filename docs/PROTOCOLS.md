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

### Frame — UNVERIFIED
- Newer ("extended") models use a **2-byte** Size field. We implement the 1-byte form only.
- CRC-16/CCITT is named by the spec, but **polynomial, init value and byte order are not given**.
  We use XMODEM (poly 0x1021, init 0x0000), little-endian — confirm against ThePBone's CRC gist
  (https://gist.github.com/ThePBone/435b625418945592d7a0a3f04adc67b0).

### Battery offsets — CONFIRMED
- `STATUS_UPDATED` payload: `[0]`=EarType, `[1]`=BatteryLeft (0–100), `[2]`=BatteryRight.
- `EXTENDED_STATUS_UPDATED` payload: `[1]`=EarType, `[2]`=BatteryLeft, `[3]`=BatteryRight.
- Neither message carries the **case** battery; it comes in a separate message not laid out here.
- Implemented in `GalaxyBudsMessages.ReadBasicStatusBattery` / `ReadExtendedStatusBattery` (tested).

### Message IDs — UNVERIFIED
- The spec lists only symbolic names (`MSG_ID_STATUS_UPDATED`, `MSG_ID_EXTENDED_STATUS_UPDATED`,
  `MSG_ID_SET_AMBIENT_MODE`, …) with **no numeric values**. Our numeric constants are placeholders;
  pull the real values from GalaxyBudsClient's `MsgIds`. Until then, incoming status frames can't be
  recognised by ID, so `TryParseStatus` stays gated.
- Older Buds use `SET_AMBIENT_MODE` (ambient on/off); the Buds2 Pro 3-way noise control is a newer
  message not in this spec.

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

1. Galaxy: numeric message IDs from GalaxyBudsClient `MsgIds` → wire into `TryParseStatus`.
2. Galaxy: confirm CRC poly/init and the extended 2-byte size for Buds2 Pro.
3. AirPods: full AAP battery packet layout + handshake from LibrePods `AAP Definitions.md`.
