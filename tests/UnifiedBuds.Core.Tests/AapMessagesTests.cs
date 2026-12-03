using UnifiedBuds.Core.Devices;
using UnifiedBuds.Core.Protocols.AirPods;
using Xunit;

namespace UnifiedBuds.Core.Tests;

public class AapMessagesTests
{
    [Theory]
    [InlineData(NoiseControlMode.Off, 1)]
    [InlineData(NoiseControlMode.NoiseCancelling, 2)]
    [InlineData(NoiseControlMode.Transparency, 3)]
    [InlineData(NoiseControlMode.Adaptive, 4)]
    public void MapMode_And_ParseMode_RoundTrip(NoiseControlMode mode, byte wire)
    {
        Assert.Equal(wire, AapMessages.MapMode(mode));
        Assert.Equal(mode, AapMessages.ParseMode(wire));
    }

    [Fact]
    public void BuildSetNoiseControl_Anc_HasExpectedBytes()
    {
        var packet = AapMessages.BuildSetNoiseControl(NoiseControlMode.NoiseCancelling);

        // Confirmed: 04 00 04 00 09 00 0D [mode] 00 00 00  (11 bytes), ANC mode = 0x02.
        var expected = new byte[]
        {
            0x04, 0x00, 0x04, 0x00, 0x09, 0x00, 0x0D, // prefix
            0x02,                                     // ANC mode
            0x00, 0x00, 0x00,                         // trailing
        };
        Assert.Equal(expected, packet);
        Assert.Equal(11, packet.Length);
    }

    [Fact]
    public void TryParseBattery_ParsesDocumentedExample()
    {
        // From LibrePods AAP Definitions: Right=100%, Left=99%, Case=17% (0x11).
        var packet = new byte[]
        {
            0x04, 0x00, 0x04, 0x00, 0x04, 0x00, 0x03,
            0x02, 0x01, 0x64, 0x02, 0x01, // Right 100, discharging
            0x04, 0x01, 0x63, 0x01, 0x01, // Left 99, charging
            0x08, 0x01, 0x11, 0x02, 0x01, // Case 17
        };

        Assert.True(AapMessages.TryParseBattery(packet, out var battery));
        Assert.Equal(99, battery.Left);
        Assert.Equal(100, battery.Right);
        Assert.Equal(17, battery.Case);
    }

    [Theory]
    [InlineData(NoiseControlMode.Off)]
    [InlineData(NoiseControlMode.NoiseCancelling)]
    [InlineData(NoiseControlMode.Transparency)]
    [InlineData(NoiseControlMode.Adaptive)]
    public void NoiseControl_SetThenParse_RoundTrips(NoiseControlMode mode)
    {
        // AirPods send the same packet format for the set command and the change notification.
        var packet = AapMessages.BuildSetNoiseControl(mode);
        Assert.True(AapMessages.TryParseNoiseControl(packet, out var parsed));
        Assert.Equal(mode, parsed);
    }

    [Fact]
    public void TryParseNoiseControl_RejectsBatteryPacket()
    {
        var battery = new byte[] { 0x04, 0x00, 0x04, 0x00, 0x04, 0x00, 0x01, 0x02, 0x01, 0x64, 0x02, 0x01 };
        Assert.False(AapMessages.TryParseNoiseControl(battery, out _));
    }

    [Fact]
    public void TryParseBattery_RejectsWrongPrefixOrSize()
    {
        Assert.False(AapMessages.TryParseBattery(new byte[] { 0x00, 0x01, 0x02 }, out _));
        // Correct prefix + count=1 but truncated body:
        Assert.False(AapMessages.TryParseBattery(
            new byte[] { 0x04, 0x00, 0x04, 0x00, 0x04, 0x00, 0x01, 0x02, 0x01 }, out _));
    }
}
