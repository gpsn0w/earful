namespace UnifiedBuds.Core.Bluetooth.Ble;

/// <summary>What we can honestly read from a Samsung earbuds advertisement: that it exists.</summary>
public readonly record struct SamsungProximity(byte[] RawPayload);

/// <summary>
/// Detects Samsung Galaxy Buds BLE advertisements (manufacturer company id 0x0075).
///
/// Unlike Apple's proximity message, Samsung's payload is PROPRIETARY and OBFUSCATED: community
/// work (e.g. the "seuil" project) describes a header, a rotating checksum, an account XOR seed
/// and an obfuscated LTV block, with no published byte-level decode for battery or lid state.
/// We therefore do NOT fabricate battery/lid parsing — we only confirm that a Samsung earbuds
/// advertisement is present nearby, which is enough to trigger the auto-connect prompt. Decoding
/// the obfuscated fields is left as future work, pending a verified source or on-device capture.
/// </summary>
public static class SamsungProximityParser
{
    public const ushort SamsungCompanyId = 0x0075;

    public static bool TryParse(ReadOnlySpan<byte> payload, out SamsungProximity result)
    {
        result = default;
        if (payload.Length == 0)
            return false;

        result = new SamsungProximity(payload.ToArray());
        return true;
    }

    public static bool TryParse(IReadOnlyDictionary<ushort, byte[]> manufacturerData, out SamsungProximity result)
    {
        result = default;
        return manufacturerData.TryGetValue(SamsungCompanyId, out var payload)
               && TryParse(payload, out result);
    }
}
