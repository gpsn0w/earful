namespace UnifiedBuds.Core.Protocols.GalaxyBuds;

/// <summary>
/// CRC-16/CCITT (polynomial 0x1021, initial value 0x0000, no reflection) — the "XMODEM" variant.
///
/// Known-answer: Compute("123456789") == 0x31C3.
///
/// NOTE: the Galaxy Buds wire protocol's exact CRC parameters must be confirmed against the
/// GalaxyBudsClient reference per model before trusting this on real hardware. The framing and
/// this implementation are unit-tested for self-consistency regardless.
/// </summary>
public static class Crc16
{
    public static ushort Compute(ReadOnlySpan<byte> data)
    {
        ushort crc = 0x0000;
        foreach (var b in data)
        {
            crc ^= (ushort)(b << 8);
            for (var i = 0; i < 8; i++)
                crc = (ushort)((crc & 0x8000) != 0 ? (crc << 1) ^ 0x1021 : crc << 1);
        }
        return crc;
    }
}
