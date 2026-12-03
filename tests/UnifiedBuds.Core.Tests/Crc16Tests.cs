using System.Text;
using UnifiedBuds.Core.Protocols.GalaxyBuds;
using Xunit;

namespace UnifiedBuds.Core.Tests;

public class Crc16Tests
{
    [Fact]
    public void KnownAnswer_123456789()
    {
        // CRC-16/CCITT (XMODEM) check value for ASCII "123456789" is 0x31C3.
        var data = Encoding.ASCII.GetBytes("123456789");
        Assert.Equal(0x31C3, Crc16.Compute(data));
    }

    [Fact]
    public void Empty_IsZero()
    {
        Assert.Equal(0, Crc16.Compute(ReadOnlySpan<byte>.Empty));
    }

    [Fact]
    public void IsDeterministic()
    {
        var data = new byte[] { 0x01, 0x02, 0x03, 0xAA, 0xFF };
        Assert.Equal(Crc16.Compute(data), Crc16.Compute(data));
    }
}
