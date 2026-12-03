using UnifiedBuds.Core.Protocols.GalaxyBuds;
using Xunit;

namespace UnifiedBuds.Core.Tests;

/// <summary>
/// Verifies the battery offsets confirmed from the GalaxyBudsClient spec:
///   STATUS_UPDATED          -> payload[1]=left, payload[2]=right
///   EXTENDED_STATUS_UPDATED -> payload[2]=left, payload[3]=right
/// </summary>
public class GalaxyBudsBatteryTests
{
    [Fact]
    public void BasicStatus_ReadsLeftRight_AtOffsets1And2()
    {
        // [0]=EarType, [1]=L, [2]=R, ...
        var payload = new byte[] { 0x01, 82, 79, 0x00, 0x00, 0x00 };
        var battery = GalaxyBudsMessages.ReadBasicStatusBattery(payload);

        Assert.Equal(82, battery.Left);
        Assert.Equal(79, battery.Right);
        Assert.Null(battery.Case);
    }

    [Fact]
    public void ExtendedStatus_ReadsLeftRight_AtOffsets2And3()
    {
        // [0]=VersionOfMR, [1]=EarType, [2]=L, [3]=R, ...
        var payload = new byte[] { 0x05, 0x01, 64, 66, 0x00, 0x00, 0x00 };
        var battery = GalaxyBudsMessages.ReadExtendedStatusBattery(payload);

        Assert.Equal(64, battery.Left);
        Assert.Equal(66, battery.Right);
        Assert.Null(battery.Case);
    }

    [Fact]
    public void ShortPayload_ReturnsEmpty()
    {
        Assert.Equal(BatteryStatus.Empty, GalaxyBudsMessages.ReadBasicStatusBattery(new byte[] { 0x01 }));
        Assert.Equal(BatteryStatus.Empty, GalaxyBudsMessages.ReadExtendedStatusBattery(new byte[] { 0x01, 0x02 }));
    }
}
