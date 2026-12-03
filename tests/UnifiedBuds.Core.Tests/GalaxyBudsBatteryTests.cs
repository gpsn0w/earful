using UnifiedBuds.Core.Devices;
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

    [Fact]
    public void BasicStatus_NewerModel_ReadsCaseAtOffset6()
    {
        // [0]=Revision, [1]=L, [2]=R, [3]=coupled, [4]=mainConn, [5]=placement, [6]=case, [7]=charging
        var payload = new byte[] { 0x01, 82, 79, 0x01, 0x00, 0x00, 95, 0x00 };
        var battery = GalaxyBudsMessages.ReadBasicStatusBattery(payload);

        Assert.Equal(82, battery.Left);
        Assert.Equal(79, battery.Right);
        Assert.Equal(95, battery.Case);
    }

    [Theory]
    [InlineData((byte)0x60)] // STATUS_UPDATED
    [InlineData((byte)0x61)] // EXTENDED_STATUS_UPDATED
    public void TryParseBattery_RecognisesStatusIds(byte messageId)
    {
        var payload = new byte[] { 10, 20, 30, 40, 50, 60, 70, 80 };
        Assert.True(GalaxyBudsMessages.TryParseBattery(messageId, payload, out var battery));
        Assert.NotNull(battery.Left);
        Assert.NotNull(battery.Right);
    }

    [Fact]
    public void TryParseBattery_IgnoresUnknownId()
    {
        Assert.False(GalaxyBudsMessages.TryParseBattery(0x01, new byte[] { 1, 2, 3, 4 }, out var battery));
        Assert.Equal(BatteryStatus.Empty, battery);
    }
}
