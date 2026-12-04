using UnifiedBuds.Core.Audio;
using UnifiedBuds.Core.Devices;
using Xunit;

namespace UnifiedBuds.Core.Tests;

public class BleBatteryBudsDeviceTests
{
    private static BleBatteryBudsDevice Make() => new(
        BudsKind.AirPods, "AirPods Pro", "AA:BB:CC:DD:EE:FF",
        new BatteryStatus(Left: 70, Right: 80, Case: 90));

    [Fact]
    public void Exposes_Battery_From_Advert()
    {
        var d = Make();
        Assert.Equal(70, d.Battery.Left);
        Assert.Equal(80, d.Battery.Right);
        Assert.Equal(90, d.Battery.Case);
    }

    [Fact]
    public void Is_Not_Controllable()
    {
        var d = Make();
        Assert.False(d.SupportsControl);
        Assert.Equal(NoiseControlMode.Off, d.NoiseControl);
    }

    [Fact]
    public async Task Control_Calls_Are_NoOps_And_Do_Not_Throw()
    {
        var d = Make();
        await d.SetNoiseControlAsync(NoiseControlMode.NoiseCancelling);
        await d.ApplyEqualizerAsync(EqualizerProfile.Flat);
        await d.RefreshAsync();
        // Battery is unchanged by control attempts.
        Assert.Equal(70, d.Battery.Left);
    }
}
