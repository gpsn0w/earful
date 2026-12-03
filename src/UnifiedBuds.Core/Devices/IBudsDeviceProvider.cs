namespace UnifiedBuds.Core.Devices;

/// <summary>
/// Supplies the currently available earbud devices. The real implementation will scan
/// Bluetooth; <see cref="MockBudsDeviceProvider"/> returns sample devices for the UI.
/// </summary>
public interface IBudsDeviceProvider
{
    Task<IReadOnlyList<IBudsDevice>> GetDevicesAsync(CancellationToken ct = default);
}
