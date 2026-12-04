using System.Runtime.Versioning;
using UnifiedBuds.Core.Bluetooth.Ble;
using UnifiedBuds.Core.Diagnostics;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Storage.Streams;

namespace UnifiedBuds.Platform.Windows;

/// <summary>
/// BLE advertisement watcher for Windows via WinRT's <see cref="BluetoothLEAdvertisementWatcher"/>.
/// Active scanning is used so scan-response data is included. Each WinRT advertisement is mapped
/// to a <see cref="BleAdvertisement"/> with its manufacturer data (company id -> payload),
/// RSSI, and local name, which <see cref="ProximityScanService"/> turns into case-open events.
/// </summary>
[SupportedOSPlatform("windows10.0.17763.0")]
public sealed class WindowsBleAdvertisementWatcher : IBleAdvertisementWatcher
{
    private readonly BluetoothLEAdvertisementWatcher _watcher = new()
    {
        ScanningMode = BluetoothLEScanningMode.Active,
    };

    public event EventHandler<BleAdvertisement>? Received;

    public WindowsBleAdvertisementWatcher() => _watcher.Received += OnReceived;

    public Task StartAsync(CancellationToken ct = default)
    {
        if (_watcher.Status != BluetoothLEAdvertisementWatcherStatus.Started)
            _watcher.Start();
        Diag.Write("Windows BLE advertisement watcher started.");
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken ct = default)
    {
        if (_watcher.Status == BluetoothLEAdvertisementWatcherStatus.Started)
            _watcher.Stop();
        return Task.CompletedTask;
    }

    private void OnReceived(BluetoothLEAdvertisementWatcher sender, BluetoothLEAdvertisementReceivedEventArgs args)
    {
        var manufacturerData = new Dictionary<ushort, byte[]>();
        foreach (var section in args.Advertisement.ManufacturerData)
            manufacturerData[section.CompanyId] = ReadBytes(section.Data);

        if (manufacturerData.Count == 0)
            return;

        // BluetoothAddress is a 48-bit integer; format it as the usual AA:BB:CC:DD:EE:FF.
        string address = FormatAddress(args.BluetoothAddress);

        Received?.Invoke(this, new BleAdvertisement(
            address,
            string.IsNullOrEmpty(args.Advertisement.LocalName) ? null : args.Advertisement.LocalName,
            args.RawSignalStrengthInDBm,
            manufacturerData));
    }

    private static byte[] ReadBytes(IBuffer buffer)
    {
        var bytes = new byte[buffer.Length];
        using var reader = DataReader.FromBuffer(buffer);
        reader.ReadBytes(bytes);
        return bytes;
    }

    private static string FormatAddress(ulong address)
    {
        var bytes = BitConverter.GetBytes(address); // little-endian; MAC is the low 6 bytes
        return string.Join(":", new[] { bytes[5], bytes[4], bytes[3], bytes[2], bytes[1], bytes[0] }
            .Select(b => b.ToString("X2")));
    }
}
