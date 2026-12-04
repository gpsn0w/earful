using System.Runtime.Versioning;
using UnifiedBuds.Core.Bluetooth.Ble;

namespace UnifiedBuds.Core.Bluetooth.MacOS;

/// <summary>
/// macOS BLE scanning would use CoreBluetooth (CBCentralManager). That needs a native binding we
/// have not written yet, so this is an honest placeholder: it compiles everywhere (plain net8.0)
/// but refuses at runtime rather than pretending to scan. On macOS the app falls back to no
/// auto-connect until CoreBluetooth support lands.
/// </summary>
[SupportedOSPlatform("macos")]
public sealed class MacOSBleAdvertisementWatcher : IBleAdvertisementWatcher
{
    // Required by the interface; never raised until CoreBluetooth support is implemented.
#pragma warning disable CS0067
    public event EventHandler<BleAdvertisement>? Received;
#pragma warning restore CS0067

    public Task StartAsync(CancellationToken ct = default)
        => throw new PlatformNotSupportedException(
            "BLE advertisement scanning on macOS requires a CoreBluetooth (CBCentralManager) " +
            "binding, which is not implemented yet.");

    public Task StopAsync(CancellationToken ct = default) => Task.CompletedTask;
}
