using System.Runtime.Versioning;

namespace UnifiedBuds.Core.Bluetooth.Linux;

/// <summary>
/// BlueZ-backed Bluetooth access for Linux. Opening a channel uses <see cref="BlueZRfcommChannel"/>.
/// </summary>
[SupportedOSPlatform("linux")]
public sealed class LinuxBluetoothBackend : IBluetoothBackend
{
    private readonly int _rfcommChannel;

    /// <param name="rfcommChannel">
    /// RFCOMM channel to connect on. Should come from SDP discovery; defaults to 1 until that
    /// is implemented. (TODO: query the SPP record for the real channel per device.)
    /// </param>
    public LinuxBluetoothBackend(int rfcommChannel = 1) => _rfcommChannel = rfcommChannel;

    public Task<IReadOnlyList<BluetoothDeviceInfo>> ScanConnectedAsync(CancellationToken ct = default)
    {
        // TODO: enumerate connected devices through BlueZ over D-Bus (org.bluez, Adapter1/Device1).
        IReadOnlyList<BluetoothDeviceInfo> none = Array.Empty<BluetoothDeviceInfo>();
        return Task.FromResult(none);
    }

    public Task<IBluetoothChannel> OpenChannelAsync(string address, CancellationToken ct = default)
        => Task.Run<IBluetoothChannel>(() => BlueZRfcommChannel.Connect(address, _rfcommChannel), ct);

    public Task<IBluetoothChannel> OpenL2capChannelAsync(string address, int psm, CancellationToken ct = default)
        => Task.Run<IBluetoothChannel>(() => BlueZL2capChannel.Connect(address, psm), ct);
}
