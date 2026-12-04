using System.Collections.Generic;
using UnifiedBuds.Core.Bluetooth.Ble;
using Xunit;

namespace UnifiedBuds.Core.Tests;

public class SamsungProximityParserTests
{
    [Fact]
    public void TryParse_DetectsSamsungManufacturerData()
    {
        // A real Galaxy Buds2 Pro capture (SpeastTV BLE-Payloads), company id 0x0075.
        var payload = new byte[]
        {
            0x42, 0x09, 0x81, 0x02, 0x14, 0x15, 0x03, 0x21, 0x01, 0x09,
            0xAB, 0x0C, 0x01, 0x46, 0x06, 0x3C, 0xDD, 0x0A, 0x00, 0x00, 0x00, 0x00, 0xA7, 0x00,
        };

        var md = new Dictionary<ushort, byte[]> { [SamsungProximityParser.SamsungCompanyId] = payload };
        Assert.True(SamsungProximityParser.TryParse(md, out var p));
        Assert.Equal(payload, p.RawPayload);
    }

    [Fact]
    public void TryParse_IgnoresNonSamsungOrEmpty()
    {
        var apple = new Dictionary<ushort, byte[]> { [0x004C] = new byte[] { 0x07, 0x01 } };
        Assert.False(SamsungProximityParser.TryParse(apple, out _));

        Assert.False(SamsungProximityParser.TryParse(System.ReadOnlySpan<byte>.Empty, out _));
    }
}
