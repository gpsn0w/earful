using UnifiedBuds.Core.Devices;
using UnifiedBuds.Core.Protocols.GalaxyBuds;
using Xunit;

namespace UnifiedBuds.Core.Tests;

public class GalaxyBudsMessagesTests
{
    [Theory]
    [InlineData(NoiseControlMode.Off, 0)]
    [InlineData(NoiseControlMode.NoiseCancelling, 1)]
    [InlineData(NoiseControlMode.Transparency, 2)]
    [InlineData(NoiseControlMode.Adaptive, 3)]
    public void BuildSetNoiseControl_ProducesDecodableFrame(NoiseControlMode mode, byte expectedValue)
    {
        var frame = GalaxyBudsMessages.BuildSetNoiseControl(mode);

        Assert.True(GalaxyBudsFrame.TryDecode(frame, out var msgId, out var payload));
        Assert.Equal(GalaxyBudsMessages.MsgIdSetNoiseControls, msgId);
        Assert.Single(payload);
        Assert.Equal(expectedValue, payload[0]);
    }

    [Theory]
    [InlineData((byte)0, NoiseControlMode.Off)]
    [InlineData((byte)1, NoiseControlMode.NoiseCancelling)]
    [InlineData((byte)2, NoiseControlMode.Transparency)]
    [InlineData((byte)3, NoiseControlMode.Adaptive)]
    public void TryParseNoiseControl_ReadsUpdatePayload(byte value, NoiseControlMode expected)
    {
        Assert.True(GalaxyBudsMessages.TryParseNoiseControl(
            GalaxyBudsMessages.MsgIdNoiseControlsUpdate, new[] { value }, out var mode));
        Assert.Equal(expected, mode);
    }

    [Fact]
    public void TryParseNoiseControl_IgnoresOtherMessageIds()
        => Assert.False(GalaxyBudsMessages.TryParseNoiseControl(
            GalaxyBudsMessages.MsgIdStatusUpdated, new byte[] { 1 }, out _));
}
