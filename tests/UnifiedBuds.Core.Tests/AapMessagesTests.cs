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
    public void TryParseBattery_IsGatedOff_UntilVerified()
    {
        // We must never surface fabricated battery values; parsing stays disabled for now.
        Assert.False(AapMessages.TryParseBattery(new byte[] { 0x04, 0x00, 0x04, 0x00 }, out var battery));
        Assert.Equal(BatteryStatus.Empty, battery);
    }
}
