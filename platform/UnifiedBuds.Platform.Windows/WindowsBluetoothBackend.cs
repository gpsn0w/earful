using System.Runtime.Versioning;
using UnifiedBuds.Core.Bluetooth;
using UnifiedBuds.Core.Diagnostics;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Rfcomm;
using Windows.Devices.Enumeration;
using Windows.Networking.Sockets;

namespace UnifiedBuds.Platform.Windows;

/// <summary>
/// Bluetooth access on Windows via WinRT. Supports RFCOMM (Galaxy Buds). AirPods use L2CAP on a
/// fixed PSM, which Windows does not expose to apps through a public API, so that is unsupported.
///
/// Discovery enumerates *connected* Bluetooth devices and resolves their RFCOMM service on demand
/// with <see cref="BluetoothCacheMode.Uncached"/> — mirroring GalaxyBudsClient's WinRT path. The
/// earlier approach (a cached <c>RfcommServiceId.SerialPort</c> device selector) found nothing for
/// Galaxy Buds, because they don't publish an SPP SDP record into the cache until it is queried.
///
/// <see cref="BluetoothDeviceInfo.Address"/> here carries the WinRT device id, which
/// <see cref="OpenChannelAsync"/> passes back to <c>BluetoothDevice.FromIdAsync</c>.
/// </summary>
[SupportedOSPlatform("windows10.0.17763.0")]
public sealed class WindowsBluetoothBackend : IBluetoothBackend
{
    // Galaxy Buds expose their control channel over the standard Serial Port Profile UUID.
    private static readonly Guid SppServiceUuid = Guid.Parse("00001101-0000-1000-8000-00805F9B34FB");

    public async Task<IReadOnlyList<BluetoothDeviceInfo>> ScanConnectedAsync(CancellationToken ct = default)
    {
        var selector = BluetoothDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected);
        var found = await DeviceInformation.FindAllAsync(selector).AsTask(ct).ConfigureAwait(false);
        Diag.Write($"Windows: {found.Count} connected Bluetooth device(s) enumerated.");

        var devices = new List<BluetoothDeviceInfo>();
        foreach (var info in found)
        {
            BluetoothDevice? device;
            try
            {
                device = await BluetoothDevice.FromIdAsync(info.Id).AsTask(ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Diag.Write($"Windows: FromIdAsync failed for '{info.Name}'", ex);
                continue;
            }
            if (device is null)
                continue;

            devices.Add(new BluetoothDeviceInfo(info.Id, device.Name ?? info.Name, "Bluetooth"));
        }

        return devices;
    }

    public async Task<IBluetoothChannel> OpenChannelAsync(string address, CancellationToken ct = default)
    {
        var device = await BluetoothDevice.FromIdAsync(address).AsTask(ct).ConfigureAwait(false)
                     ?? throw new IOException($"Could not open Bluetooth device '{address}'.");

        // Uncached so an SPP server that was not active at pairing time is still discovered.
        var rfcomm = await device
            .GetRfcommServicesForIdAsync(RfcommServiceId.FromUuid(SppServiceUuid), BluetoothCacheMode.Uncached)
            .AsTask(ct).ConfigureAwait(false);

        if (rfcomm.Services.Count == 0)
            throw new IOException(
                $"'{device.Name}' exposes no RFCOMM Serial Port service (UUID 0x1101). " +
                "Make sure the earbuds are connected in Windows Bluetooth settings.");

        var service = rfcomm.Services[0];
        var socket = new StreamSocket();
        try
        {
            await socket.ConnectAsync(service.ConnectionHostName, service.ConnectionServiceName)
                .AsTask(ct).ConfigureAwait(false);
        }
        catch
        {
            socket.Dispose();
            throw;
        }

        return new WindowsRfcommChannel(socket);
    }

    public Task<IBluetoothChannel> OpenL2capChannelAsync(string address, int psm, CancellationToken ct = default)
        => throw new PlatformNotSupportedException(
            "AirPods use L2CAP (PSM 0x1001), which Windows does not expose to apps via a public API. " +
            "On Windows this backend supports RFCOMM devices (e.g. Galaxy Buds) only.");
}
