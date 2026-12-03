namespace UnifiedBuds.Core.Protocols.AirPods;

/// <summary>
/// Apple Accessory Protocol (AAP) message helpers.
///
/// AirPods expose a proprietary L2CAP channel (PSM 0x1001) over which battery,
/// noise-control and ear-detection events are exchanged. These constants/parsers
/// are placeholders to be filled from reverse-engineering notes in docs/PROTOCOLS.md.
///
/// NOTE: nothing here is implemented yet — it marks the shape of the Apple side.
/// </summary>
public static class AapMessages
{
    /// <summary>L2CAP PSM used by AirPods for the accessory protocol.</summary>
    public const int Psm = 0x1001;

    /// <summary>Handshake bytes sent after the channel opens (TODO: verify).</summary>
    public static readonly byte[] Handshake =
        { 0x00, 0x00, 0x04, 0x00, 0x01, 0x00, 0x02, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 };

    // TODO: ParseBatteryNotification(ReadOnlySpan<byte>) -> BatteryStatus
    // TODO: BuildSetNoiseControl(NoiseControlMode) -> byte[]
}
