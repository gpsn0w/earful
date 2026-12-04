namespace UnifiedBuds.Core.Bluetooth.Ble;

/// <summary>Parsed fields of an Apple "Proximity Pairing" advertisement (AirPods).</summary>
public readonly record struct AppleProximity(
    ushort ModelId,
    string ModelName,
    int? LeftBattery,
    int? RightBattery,
    int? CaseBattery,
    byte LidOpenCounter);

/// <summary>
/// Decodes Apple's "Proximity Pairing" BLE advertisement — the broadcast AirPods emit (most
/// loudly when the case lid is opened) that drives the iOS connect pop-up.
///
/// Layout is CONFIRMED against furiousMAC/continuity (messages/proximity_pairing.md), a 27-byte
/// payload under Apple company id 0x004C, message type 0x07:
///   [0] type 0x07 | [1] length | [2] 0x01 | [3..4] device model | [5] status |
///   [6] battery (hi nibble = right, lo nibble = left; units of 10%) |
///   [7] charging flags + case battery (lo nibble, units of 10%) |
///   [8] lid-open counter | [9] color | [10] 0x00 | [11..26] encrypted payload.
///
/// We surface only values the source states plainly: the battery nibbles, the case nibble, and
/// the lid-open counter. The status/charging bit meanings and the left/right "primary pod" swap
/// are NOT decoded here — community sources disagree on them, so we do not surface them (matching
/// this project's rule of never reporting values from unverified parsing). A nibble of 0x0F means
/// "unknown" and maps to null. The lid-open counter increments on each lid opening and is what
/// <see cref="ProximityScanService"/> uses to detect "case just opened".
/// </summary>
public static class AppleProximityParser
{
    public const ushort AppleCompanyId = 0x004C;
    public const byte ProximityPairingType = 0x07;

    /// <summary>Full payload length (type byte through encrypted payload). Shorter frames exist;
    /// we only require enough bytes to reach the lid-open counter.</summary>
    public const int FullLength = 27;

    private const int MinLength = 9; // through [8] lid-open counter

    // Only AirPods Pro (0x0E20) appears verbatim in the cited source; other ids vary between
    // community tables, so unknown ids fall back to the generic family name rather than a guess.
    private const ushort AirPodsProModelId = 0x0E20;

    public static bool TryParse(ReadOnlySpan<byte> payload, out AppleProximity result)
    {
        result = default;
        if (payload.Length < MinLength || payload[0] != ProximityPairingType)
            return false;

        ushort modelId = (ushort)(payload[3] | (payload[4] << 8));
        byte battery = payload[6];
        byte caseByte = payload[7];

        result = new AppleProximity(
            ModelId: modelId,
            ModelName: NameFor(modelId),
            RightBattery: NibbleToPercent((byte)(battery >> 4)),
            LeftBattery: NibbleToPercent((byte)(battery & 0x0F)),
            CaseBattery: NibbleToPercent((byte)(caseByte & 0x0F)),
            LidOpenCounter: payload[8]);
        return true;
    }

    /// <summary>Convenience overload that first checks for Apple manufacturer data.</summary>
    public static bool TryParse(IReadOnlyDictionary<ushort, byte[]> manufacturerData, out AppleProximity result)
    {
        result = default;
        return manufacturerData.TryGetValue(AppleCompanyId, out var payload)
               && TryParse(payload, out result);
    }

    private static string NameFor(ushort modelId)
        => modelId == AirPodsProModelId ? "AirPods Pro" : "AirPods";

    private static int? NibbleToPercent(byte nibble)
        => nibble == 0x0F ? null : Math.Min(nibble * 10, 100);
}
