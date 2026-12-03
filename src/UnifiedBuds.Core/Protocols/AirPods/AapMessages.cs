using UnifiedBuds.Core.Devices;

namespace UnifiedBuds.Core.Protocols.AirPods;

/// <summary>
/// Apple Accessory Protocol (AAP) messages.
///
/// Transport: Bluetooth L2CAP, PSM 0x1001. After the channel opens, send <see cref="Handshake"/>,
/// then <see cref="SetNotifications"/> to start receiving battery/status packets.
///
/// WARNING: packet layouts are reverse-engineered and best-effort. Command bytes and mode values
/// below **must be verified** against a real device / the community references (LibrePods, OpenPods,
/// AirStatus) before trusting on hardware. Parsing of incoming battery packets is gated off until
/// confirmed, so we never surface fabricated values. Mode mapping is unit-tested for round-trips.
/// </summary>
public static class AapMessages
{
    /// <summary>L2CAP PSM used by AirPods for the accessory protocol.</summary>
    public const int L2capPsm = 0x1001;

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

    /// <summary>Builds the AAP packet that sets the noise-control mode.</summary>
    public static byte[] BuildSetNoiseControl(NoiseControlMode mode)
    {
        var packet = new byte[NoiseControlPrefix.Length + 5];
        NoiseControlPrefix.CopyTo(packet, 0);
        packet[NoiseControlPrefix.Length] = 0x01;
        packet[NoiseControlPrefix.Length + 1] = MapMode(mode);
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
    /// Attempts to read battery levels from an AAP notification packet.
    /// Gated off (returns false) until the packet layout is verified, so no fabricated values leak.
    /// </summary>
    public static bool TryParseBattery(ReadOnlySpan<byte> packet, out BatteryStatus battery)
    {
        battery = BatteryStatus.Empty;
        // TODO(verify): parse per-component battery (left/right/case + charging flags).
        return false;
    }
}
