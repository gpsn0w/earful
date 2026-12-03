namespace UnifiedBuds.Core.Devices;

/// <summary>Returns two sample devices (one AirPods, one Galaxy Buds) for UI development.</summary>
public sealed class MockBudsDeviceProvider : IBudsDeviceProvider
{
    public Task<IReadOnlyList<IBudsDevice>> GetDevicesAsync(CancellationToken ct = default)
    {
        IReadOnlyList<IBudsDevice> devices = new IBudsDevice[]
        {
            new MockBudsDevice(
                BudsKind.AirPods, "AirPods Pro 2", "00:11:22:33:44:55",
                new BatteryStatus(Left: 82, Right: 79, Case: 100),
                NoiseControlMode.NoiseCancelling),
            new MockBudsDevice(
                BudsKind.GalaxyBuds, "Galaxy Buds2 Pro", "66:77:88:99:AA:BB",
                new BatteryStatus(Left: 64, Right: 66, Case: 90),
                NoiseControlMode.Transparency),
        };

        return Task.FromResult(devices);
    }
}
