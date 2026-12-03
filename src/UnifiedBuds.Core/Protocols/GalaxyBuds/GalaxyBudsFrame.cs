namespace UnifiedBuds.Core.Protocols.GalaxyBuds;

/// <summary>
/// Galaxy Buds message framing:
///
///   SOM(0xFE) | size(uint16 LE) | msgId(1) | payload(..) | crc16(uint16 LE) | EOM(0xDC)
///
/// where <c>size</c> counts msgId + payload + crc, and crc is computed over msgId + payload.
///
/// The frame STRUCTURE here is unit-tested (encode/decode round-trip, CRC rejection). Exact
/// size-field semantics differ slightly across Buds models and must be verified against the
/// GalaxyBudsClient reference before use on hardware; this is the common case.
/// </summary>
public static class GalaxyBudsFrame
{
    public const byte StartOfMessage = 0xFE;
    public const byte EndOfMessage = 0xDC;

    private const int Overhead = 1 /*SOM*/ + 2 /*size*/ + 1 /*msgId*/ + 2 /*crc*/ + 1 /*EOM*/;

    public static byte[] Encode(byte messageId, ReadOnlySpan<byte> payload)
    {
        var frame = new byte[Overhead + payload.Length];
        var size = 1 + payload.Length + 2; // msgId + payload + crc

        var i = 0;
        frame[i++] = StartOfMessage;
        frame[i++] = (byte)(size & 0xFF);
        frame[i++] = (byte)((size >> 8) & 0xFF);
        frame[i++] = messageId;
        payload.CopyTo(frame.AsSpan(i));
        i += payload.Length;

        var crc = Crc16.Compute(frame.AsSpan(3, 1 + payload.Length)); // msgId + payload
        frame[i++] = (byte)(crc & 0xFF);
        frame[i++] = (byte)((crc >> 8) & 0xFF);
        frame[i] = EndOfMessage;

        return frame;
    }

    /// <summary>Decodes one complete frame. Returns false if the frame is malformed or the CRC fails.</summary>
    public static bool TryDecode(ReadOnlySpan<byte> frame, out byte messageId, out byte[] payload)
    {
        messageId = 0;
        payload = Array.Empty<byte>();

        if (frame.Length < Overhead) return false;
        if (frame[0] != StartOfMessage || frame[^1] != EndOfMessage) return false;

        var size = frame[1] | (frame[2] << 8);
        var payloadLen = size - 1 /*msgId*/ - 2 /*crc*/;
        if (payloadLen < 0) return false;
        if (frame.Length != Overhead + payloadLen) return false;

        var body = frame.Slice(3, 1 + payloadLen); // msgId + payload
        var crcCalc = Crc16.Compute(body);
        var crcPos = 3 + 1 + payloadLen;
        var crcFrame = (ushort)(frame[crcPos] | (frame[crcPos + 1] << 8));
        if (crcCalc != crcFrame) return false;

        messageId = frame[3];
        payload = frame.Slice(4, payloadLen).ToArray();
        return true;
    }

    /// <summary>
    /// Finds the first complete frame in <paramref name="buffer"/> (SOM..EOM with matching size),
    /// returning its total length via <paramref name="consumed"/>. Used to reassemble a byte stream.
    /// </summary>
    public static bool TryExtractFrame(ReadOnlySpan<byte> buffer, out int consumed)
    {
        consumed = 0;
        if (buffer.Length < Overhead) return false;
        if (buffer[0] != StartOfMessage) return false;

        var size = buffer[1] | (buffer[2] << 8);
        var payloadLen = size - 1 - 2;
        if (payloadLen < 0) return false;

        var total = Overhead + payloadLen;
        if (buffer.Length < total) return false;
        if (buffer[total - 1] != EndOfMessage) return false;

        consumed = total;
        return true;
    }
}
