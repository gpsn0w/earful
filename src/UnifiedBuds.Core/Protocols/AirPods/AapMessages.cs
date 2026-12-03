using UnifiedBuds.Core.Devices;

namespace UnifiedBuds.Core.Protocols.AirPods;

/// <summary>
/// Apple Accessory Protocol (AAP) messages.
///
/// Transport: Bluetooth L2CAP, PSM 0x1001. After the channel opens, send <see cref="Handshake"/>,
/// then <see cref="SetNotifications"/> to start receiving battery/status packets.
///
/// Verification status — all CONFIRMED against LibrePods `docs/AAP Definitions.md` (+ `linux/battery.hpp`):
///   Handshake 00 00 04 00 01 00 02 00 …; SetNotifications 04 00 04 00 0F 00 FF FF FE FF;
///   noise-control 04 00 04 00 09 00 0D [mode] 00 00 00 with Off=1/ANC=2/Transparency=3/Adaptive=4;
///   and the battery-notification layout (see TryParseBattery).
/// PSM 0x1001 is the widely-documented AAP L2CAP PSM (OpenPods).
/// </summary>
public static class AapMessages
{
    /// <summary>L2CAP PSM used by AirPods for the accessory protocol.</summary>
    public const int L2capPsm = 0x1001;

    /// <summary>Prefix identifying a battery-status notification (CONFIRMED).</summary>
    public static readonly byte[] BatteryStatusPrefix = { 0x04, 0x00, 0x04, 0x00, 0x04, 0x00 };

    // Component type bytes inside a battery entry (CONFIRMED, LibrePods).
    private const byte ComponentHeadset = 0x01; // AirPods Max (single battery)
    private const byte ComponentRight = 0x02;
    private const byte ComponentLeft = 0x04;
    private const byte ComponentCase = 0x08;

    /// <summary>Sent immediately after the L2CAP channel opens.</summary>
    public static readonly byte[] Handshake =
    {
        0x00, 0x00, 0x04, 0x00, 0x01, 0x00, 0x02, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    };

    /// <summary>Asks the AirPods to begin emitting battery/status notifications. VERIFY.</summary>
    public static readonly byte[] SetNotifications =
        { 0x04, 0x00, 0x04, 0x00, 0x0F, 0x00, 0xFF, 0xFF, 0xFE, 0xFF };

    // Noise-control control packet prefix. VERIFY.
    private static readonly byte[] NoiseControlPrefix =
        { 0x04, 0x00, 0x04, 0x00, 0x09, 0x00, 0x0D };

    /// <summary>
    /// Builds the AAP noise-control packet. CONFIRMED format (LibrePods / rithvikvibhu AAP docs):
    ///   04 00 04 00 09 00 0D [mode] 00 00 00   — 11 bytes, mode immediately after 0x0D.
    /// </summary>
    public static byte[] BuildSetNoiseControl(NoiseControlMode mode)
    {
        var packet = new byte[NoiseControlPrefix.Length + 4]; // 7 prefix + mode(1) + 3 trailing 0x00 = 11
        NoiseControlPrefix.CopyTo(packet, 0);
        packet[NoiseControlPrefix.Length] = MapMode(mode);
        // remaining three bytes stay 0x00
        return packet;
    }

    /// <summary>Maps a unified mode to the AAP wire value (VERIFY per model).</summary>
    public static byte MapMode(NoiseControlMode mode) => mode switch
    {
        NoiseControlMode.Off => 1,
        NoiseControlMode.NoiseCancelling => 2,
        NoiseControlMode.Transparency => 3,
        NoiseControlMode.Adaptive => 4,
        _ => 1,
    };

    /// <summary>
    /// Reads the current noise-control mode from an incoming AAP notification. AirPods send the
    /// SAME 11-byte packet as the set command (04 00 04 00 09 00 0D [mode] 00 00 00) when the mode
    /// changes (via the stem or the connected device). CONFIRMED (LibrePods AAP docs).
    /// </summary>
    public static bool TryParseNoiseControl(ReadOnlySpan<byte> packet, out NoiseControlMode mode)
    {
        mode = NoiseControlMode.Off;
        if (packet.Length != NoiseControlPrefix.Length + 4) return false; // 11 bytes
        if (!packet.StartsWith(NoiseControlPrefix)) return false;
        mode = ParseMode(packet[NoiseControlPrefix.Length]);
        return true;
    }

    /// <summary>Maps an AAP wire value back to a unified mode.</summary>
    public static NoiseControlMode ParseMode(byte value) => value switch
    {
        1 => NoiseControlMode.Off,
        2 => NoiseControlMode.NoiseCancelling,
        3 => NoiseControlMode.Transparency,
        4 => NoiseControlMode.Adaptive,
        _ => NoiseControlMode.Off,
    };

    /// <summary>
    /// Parses an AAP battery-status notification. CONFIRMED layout (LibrePods):
    ///   04 00 04 00 04 00 | count | count × ( type | 0x01 | level | status | 0x01 )
    /// type: Headset=0x01, Right=0x02, Left=0x04, Case=0x08; level is 0–100 percent.
    /// </summary>
    public static bool TryParseBattery(ReadOnlySpan<byte> packet, out BatteryStatus battery)
    {
        battery = BatteryStatus.Empty;

        if (!packet.StartsWith(BatteryStatusPrefix)) return false;
        if (packet.Length < 7) return false;

        int count = packet[6];
        if (count > 3 || packet.Length != 7 + 5 * count) return false;

        int? left = null, right = null, caseLevel = null;
        for (var i = 0; i < count; i++)
        {
            var offset = 7 + 5 * i;
            if (packet[offset + 1] != 0x01 || packet[offset + 4] != 0x01)
                return false; // spacer/end bytes must both be 0x01

            var level = packet[offset + 2];
            if (level > 100) continue; // unknown/invalid level — skip this component

            switch (packet[offset])
            {
                case ComponentLeft: left = level; break;
                case ComponentRight: right = level; break;
                case ComponentCase: caseLevel = level; break;
                case ComponentHeadset: left = level; right = level; break; // AirPods Max
            }
        }

        battery = new BatteryStatus(left, right, caseLevel);
        return true;
    }
}
