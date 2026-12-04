using System.Runtime.Versioning;
using UnifiedBuds.Core.Bluetooth;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Rfcomm;
using Windows.Devices.Enumeration;
using Windows.Networking.Sockets;

namespace UnifiedBuds.Platform.Windows;

/// <summary>
/// Bluetooth access on Windows via WinRT. Supports RFCOMM (Galaxy Buds). AirPods use L2CAP on a
/// fixed PSM, which Windows does not expose to apps through a public API, so that is unsupported.
///
/// <see cref="BluetoothDeviceInfo.Address"/> here carries the WinRT RFCOMM-service device id
/// (not a MAC); <see cref="OpenChannelAsync"/> passes it straight back to RfcommDeviceService.
/// </summary>
[SupportedOSPlatform("windows10.0.17763.0")]
public sealed class WindowsBluetoothBackend : IBluetoothBackend
{
    public async Task<IReadOnlyList<BluetoothDeviceInfo>> ScanConnectedAsync(CancellationToken ct = default)
    {
        var selector = RfcommDeviceService.GetDeviceSelector(RfcommServiceId.SerialPort);
        var found = await DeviceInformation.FindAllAsync(selector).AsTask(ct).ConfigureAwait(false);

        var devices = new List<BluetoothDeviceInfo>();
        foreach (var info in found)
        {
            RfcommDeviceService? service = null;
            try
            {
                service = await RfcommDeviceService.FromIdAsync(info.Id).AsTask(ct).ConfigureAwait(false);
            }
            catch
            {
                continue; // service unavailable / access denied
            }

            var device = service?.Device;
            if (device is null || device.ConnectionStatus != BluetoothConnectionStatus.Connected)
                continue;

            devices.Add(new BluetoothDeviceInfo(info.Id, device.Name ?? info.Name, "Bluetooth"));
        }

        return devices;
    }

    public async Task<IBluetoothChannel> OpenChannelAsync(string address, CancellationToken ct = default)
    {
        var service = await RfcommDeviceService.FromIdAsync(address).AsTask(ct).ConfigureAwait(false)
                      ?? throw new IOException($"Could not open RFCOMM service for '{address}'.");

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
