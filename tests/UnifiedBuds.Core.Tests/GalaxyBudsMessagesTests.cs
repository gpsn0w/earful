using UnifiedBuds.Core.Devices;
using UnifiedBuds.Core.Protocols.GalaxyBuds;
using Xunit;

namespace UnifiedBuds.Core.Tests;

public class GalaxyBudsMessagesTests
{
    [Theory]
    [InlineData(NoiseControlMode.Off, 0)]
    [InlineData(NoiseControlMode.Transparency, 1)]
    [InlineData(NoiseControlMode.NoiseCancelling, 2)]
    [InlineData(NoiseControlMode.Adaptive, 3)]
    public void BuildSetNoiseControl_ProducesDecodableFrame(NoiseControlMode mode, byte expectedValue)
    {
        var frame = GalaxyBudsMessages.BuildSetNoiseControl(mode);

        Assert.True(GalaxyBudsFrame.TryDecode(frame, out var msgId, out var payload));
        Assert.Equal(GalaxyBudsMessages.MsgIdSetNoiseControls, msgId);
        Assert.Single(payload);
        Assert.Equal(expectedValue, payload[0]);
    }
}
