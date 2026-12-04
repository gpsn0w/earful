namespace UnifiedBuds.Core.Devices;

/// <summary>Returns two sample devices (one AirPods, one Galaxy Buds) for UI development.</summary>
public sealed class MockBudsDeviceProvider : IBudsDeviceProvider, IBudsConnector
{
    private static MockBudsDevice AirPods() => new(
        BudsKind.AirPods, "AirPods Pro 2", "00:11:22:33:44:55",
        new BatteryStatus(Left: 82, Right: 79, Case: 100),
        NoiseControlMode.NoiseCancelling);

    private static MockBudsDevice GalaxyBuds() => new(
        BudsKind.GalaxyBuds, "Galaxy Buds2 Pro", "66:77:88:99:AA:BB",
        new BatteryStatus(Left: 64, Right: 66, Case: 90),
        NoiseControlMode.Transparency);

    public Task<IReadOnlyList<IBudsDevice>> GetDevicesAsync(CancellationToken ct = default)
    {
        // Start with only Galaxy Buds connected. The demo BLE watcher then advertises an AirPods
        // "case opened" event, and pressing Connect on the pop-up actually adds the AirPods — so
        // the whole detect → prompt → connect loop is visible, not a no-op.
        IReadOnlyList<IBudsDevice> devices = new IBudsDevice[] { GalaxyBuds() };
        return Task.FromResult(devices);
    }

    public Task<IBudsDevice?> ConnectAsync(BudsKind kind, CancellationToken ct = default)
    {
        IBudsDevice? device = kind switch
        {
            BudsKind.AirPods => AirPods(),
            BudsKind.GalaxyBuds => GalaxyBuds(),
            _ => null,
        };
        return Task.FromResult(device);
    }
}
