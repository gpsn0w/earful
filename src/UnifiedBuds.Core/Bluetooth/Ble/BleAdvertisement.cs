namespace UnifiedBuds.Core.Bluetooth.Ble;

/// <summary>
/// A single Bluetooth-LE advertisement seen by a <see cref="IBleAdvertisementWatcher"/>.
/// <paramref name="ManufacturerData"/> maps the 16-bit Bluetooth SIG company id to that
/// company's raw payload (e.g. 0x004C = Apple, 0x0075 = Samsung).
/// </summary>
public readonly record struct BleAdvertisement(
    string Address,
    string? LocalName,
    short Rssi,
    IReadOnlyDictionary<ushort, byte[]> ManufacturerData);

/// <summary>
/// Scans continuously for BLE advertisements. Implemented per-OS (Linux BlueZ discovery,
/// Windows <c>BluetoothLEAdvertisementWatcher</c>, macOS CoreBluetooth). The core only sees
/// this interface; <see cref="ProximityScanService"/> turns raw adverts into earbud events.
/// </summary>
public interface IBleAdvertisementWatcher
{
    /// <summary>Raised for every advertisement received while the watcher is running.</summary>
    event EventHandler<BleAdvertisement>? Received;

    Task StartAsync(CancellationToken ct = default);
    Task StopAsync(CancellationToken ct = default);
}
