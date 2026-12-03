# Protocol notes

Reverse-engineered, community-sourced knowledge. **Add a source for every claim.**
Nothing here ships Apple/Samsung code.

## Apple — AAP (Apple Accessory Protocol)

- Transport: Bluetooth **L2CAP**, PSM `0x1001`.
- After connect, send a handshake, then subscribe to notifications.
- Notifications carry: battery (left/right/case + charging), ear-detection,
  noise-control mode.
- Setting noise control: write a control packet with the target mode.
- Caveat: macOS routes some of this through the system; on Linux/Windows we open the
  L2CAP channel directly (needs BT privileges).

> TODO: paste exact packet layouts here as they are verified, with the source project/commit.

## Samsung — Galaxy Buds protocol

- Transport: Bluetooth **RFCOMM** (SPP UUID `00001101-0000-1000-8000-00805f9b34fb`).
- Framing: `SOM(0xFE) | type+size | msgId | payload | CRC16 | EOM(0xDC)`
  (frame details differ across Buds/Buds+/Buds Live/Buds2/Buds2 Pro/Buds3).
- Messages: status update (battery + ANC), set noise control, set touch actions,
  set equalizer preset.

> TODO: enumerate message IDs per model, with the source project/commit.

## References to study (verify licenses before reusing code)

- GalaxyBudsClient (Samsung).
- LibrePods / OpenPods / AirStatus (Apple AAP).
