using UnifiedBuds.Core.Protocols.GalaxyBuds;
using Xunit;

namespace UnifiedBuds.Core.Tests;

public class GalaxyBudsFrameTests
{
    [Fact]
    public void Encode_Then_Decode_RoundTrips()
    {
        var payload = new byte[] { 0x10, 0x20, 0x30 };
        var frame = GalaxyBudsFrame.Encode(0x42, payload);

        Assert.True(GalaxyBudsFrame.TryDecode(frame, out var msgId, out var decoded));
        Assert.Equal(0x42, msgId);
        Assert.Equal(payload, decoded);
    }

    [Fact]
    public void Encode_Has_Som_And_Eom_Markers()
    {
        var frame = GalaxyBudsFrame.Encode(0x01, new byte[] { 0xAB });
        Assert.Equal(GalaxyBudsFrame.Preamble, frame[0]);
        Assert.Equal(GalaxyBudsFrame.Postamble, frame[^1]);
    }

    [Fact]
    public void Encode_EmptyPayload_RoundTrips()
    {
        var frame = GalaxyBudsFrame.Encode(0x07, ReadOnlySpan<byte>.Empty);
        Assert.True(GalaxyBudsFrame.TryDecode(frame, out var msgId, out var decoded));
        Assert.Equal(0x07, msgId);
        Assert.Empty(decoded);
    }

    [Fact]
    public void Decode_Rejects_CorruptedCrc()
    {
        var frame = GalaxyBudsFrame.Encode(0x42, new byte[] { 0x10, 0x20 });
        frame[4] ^= 0xFF; // flip the first payload byte, leaving the stored CRC stale

        Assert.False(GalaxyBudsFrame.TryDecode(frame, out _, out _));
    }

    [Fact]
    public void Encode_UsesSpecFrameLayout()
    {
        // Preamble | Type | Size | MsgId | payload | CRC(2) | Postamble
        var frame = GalaxyBudsFrame.Encode(0x42, new byte[] { 0xAA, 0xBB });
        Assert.Equal(0xFE, frame[0]);                       // Preamble
        Assert.Equal(GalaxyBudsFrame.TypeRequest, frame[1]); // Type = request
        Assert.Equal(1 + 2 + 2, frame[2]);                  // Size = msgId + payload + crc
        Assert.Equal(0x42, frame[3]);                       // MsgId
        Assert.Equal(0xEE, frame[^1]);                      // Postamble
        Assert.Equal(2 + 2 + 2 + 2 + 1, frame.Length);      // 9 bytes total
    }

    [Fact]
    public void Decode_Rejects_WrongStartMarker()
    {
        var frame = GalaxyBudsFrame.Encode(0x42, new byte[] { 0x01 });
        frame[0] = 0x00;

        Assert.False(GalaxyBudsFrame.TryDecode(frame, out _, out _));
    }

    [Fact]
    public void TryExtractFrame_ReportsExactLength_WithTrailingBytes()
    {
        var frame = GalaxyBudsFrame.Encode(0x42, new byte[] { 0x01, 0x02 });
        var stream = new byte[frame.Length + 3];
        frame.CopyTo(stream, 0);
        stream[frame.Length] = 0xFE; // start of a second (incomplete) frame

        Assert.True(GalaxyBudsFrame.TryExtractFrame(stream, out var consumed));
        Assert.Equal(frame.Length, consumed);
    }

    [Fact]
    public void TryExtractFrame_ReturnsFalse_WhenIncomplete()
    {
        var frame = GalaxyBudsFrame.Encode(0x42, new byte[] { 0x01, 0x02, 0x03 });
        var partial = frame.AsSpan(0, frame.Length - 2).ToArray();

        Assert.False(GalaxyBudsFrame.TryExtractFrame(partial, out var consumed));
        Assert.Equal(0, consumed);
    }
}
