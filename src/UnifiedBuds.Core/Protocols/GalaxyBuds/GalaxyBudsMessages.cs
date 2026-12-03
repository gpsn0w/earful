namespace UnifiedBuds.Core.Protocols.GalaxyBuds;

/// <summary>
/// Samsung Galaxy Buds protocol helpers (RFCOMM, SPP UUID 00001101-...).
///
/// Messages are framed: [SOM][type/size][id][payload...][crc16][EOM].
/// Battery, noise-control and touch config are read/written via message IDs.
/// Placeholders to be filled from docs/PROTOCOLS.md and GalaxyBudsClient reference.
///
/// NOTE: nothing here is implemented yet — it marks the shape of the Samsung side.
/// </summary>
public static class GalaxyBudsMessages
{
    public const byte StartOfMessage = 0xFE;
    public const byte EndOfMessage = 0xDC;

    /// <summary>Serial Port Profile UUID for the Galaxy Buds RFCOMM channel.</summary>
    public const string SppUuid = "00001101-0000-1000-8000-00805f9b34fb";

    // TODO: ParseStatusUpdate(ReadOnlySpan<byte>) -> BatteryStatus + NoiseControlMode
    // TODO: BuildSetNoiseControl(NoiseControlMode) -> byte[]
    // TODO: Crc16(ReadOnlySpan<byte>) -> ushort
}
