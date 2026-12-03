namespace UnifiedBuds.Core.Protocols.GalaxyBuds;

/// <summary>
/// Galaxy Buds message framing, per the GalaxyBudsClient spec (GalaxyBudsRFCommProtocol.md):
///
///   Preamble(0xFE) | Type(1) | Size(1) | MsgId(1) | Payload(..) | CRC16(2, LE) | Postamble(0xEE)
///
/// where <c>Size</c> counts MsgId + Payload + CRC, and the CRC (CRC-16/CCITT) is computed over
/// MsgId + Payload only. Type is 0 for a request, 1 for a response.
///
/// VERIFIED against the spec: preamble 0xFE, postamble 0xEE, the Type byte, the 1-byte Size that
/// counts msgId+payload+crc, and CRC coverage (msgId+payload).
/// NOT fully verified: newer ("extended") Buds models use a 2-BYTE Size field — this implements the
/// 1-byte form; and the spec does not state the CRC polynomial/init or byte order (we use CRC-16/
/// CCITT XMODEM, LE) — confirm against ThePBone's CRC gist before trusting on hardware.
/// </summary>
public static class GalaxyBudsFrame
{
    public const byte Preamble = 0xFE;
    public const byte Postamble = 0xEE;

    public const byte TypeRequest = 0x00;
    public const byte TypeResponse = 0x01;

    // Preamble + Type + Size + MsgId + CRC(2) + Postamble
    private const int Overhead = 1 + 1 + 1 + 1 + 2 + 1;

    public static byte[] Encode(byte messageId, ReadOnlySpan<byte> payload, byte type = TypeRequest)
    {
        var frame = new byte[Overhead + payload.Length];
        var size = 1 + payload.Length + 2; // msgId + payload + crc

        var i = 0;
        frame[i++] = Preamble;
        frame[i++] = type;
        frame[i++] = (byte)size;
        frame[i++] = messageId;
        payload.CopyTo(frame.AsSpan(i));
        i += payload.Length;

        var crc = Crc16.Compute(frame.AsSpan(3, 1 + payload.Length)); // msgId + payload
        frame[i++] = (byte)(crc & 0xFF);
        frame[i++] = (byte)((crc >> 8) & 0xFF);
        frame[i] = Postamble;

        return frame;
    }

    /// <summary>Decodes one complete frame. Returns false if malformed or the CRC fails.</summary>
    public static bool TryDecode(ReadOnlySpan<byte> frame, out byte messageId, out byte[] payload)
    {
        messageId = 0;
        payload = Array.Empty<byte>();

        if (frame.Length < Overhead) return false;
        if (frame[0] != Preamble || frame[^1] != Postamble) return false;

        var size = frame[2];
        var payloadLen = size - 1 /*msgId*/ - 2 /*crc*/;
        if (payloadLen < 0) return false;
        if (frame.Length != Overhead + payloadLen) return false;

        var body = frame.Slice(3, 1 + payloadLen); // msgId + payload
        var crcCalc = Crc16.Compute(body);
        var crcPos = 4 + payloadLen;
        var crcFrame = (ushort)(frame[crcPos] | (frame[crcPos + 1] << 8));
        if (crcCalc != crcFrame) return false;

        messageId = frame[3];
        payload = frame.Slice(4, payloadLen).ToArray();
        return true;
    }

    /// <summary>
    /// Finds whether <paramref name="buffer"/> begins with a complete frame, reporting its total
    /// length via <paramref name="consumed"/>. Used to reassemble a byte stream.
    /// </summary>
    public static bool TryExtractFrame(ReadOnlySpan<byte> buffer, out int consumed)
    {
        consumed = 0;
        if (buffer.Length < Overhead) return false;
        if (buffer[0] != Preamble) return false;

        var size = buffer[2];
        var payloadLen = size - 1 - 2;
        if (payloadLen < 0) return false;

        var total = Overhead + payloadLen;
        if (buffer.Length < total) return false;
        if (buffer[total - 1] != Postamble) return false;

        consumed = total;
        return true;
    }
}
