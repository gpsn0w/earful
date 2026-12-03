using System.Runtime.Versioning;
using Tmds.DBus;

namespace UnifiedBuds.Core.Bluetooth.Linux;

/// <summary>
/// BlueZ-backed Bluetooth access for Linux. Enumeration uses the ObjectManager over the system
/// D-Bus; channels use <see cref="BlueZRfcommChannel"/> / <see cref="BlueZL2capChannel"/>.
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

    public async Task<IReadOnlyList<BluetoothDeviceInfo>> ScanConnectedAsync(CancellationToken ct = default)
    {
        var devices = new List<BluetoothDeviceInfo>();

        var manager = Connection.System.CreateProxy<IBlueZObjectManager>("org.bluez", ObjectPath.Root);
        var objects = await manager.GetManagedObjectsAsync().ConfigureAwait(false);

        foreach (var entry in objects)
        {
            if (!entry.Value.TryGetValue("org.bluez.Device1", out var props))
                continue;
            if (!(props.TryGetValue("Connected", out var connected) && connected is true))
                continue;
            if (!(props.TryGetValue("Address", out var addr) && addr is string address))
                continue;

            var name = (props.TryGetValue("Alias", out var alias) ? alias as string : null)
                       ?? (props.TryGetValue("Name", out var n) ? n as string : null)
                       ?? address;

            devices.Add(new BluetoothDeviceInfo(address, name, null));
        }

        return devices;
    }

    public Task<IBluetoothChannel> OpenChannelAsync(string address, CancellationToken ct = default)
        => Task.Run<IBluetoothChannel>(() => BlueZRfcommChannel.Connect(address, _rfcommChannel), ct);

    public Task<IBluetoothChannel> OpenL2capChannelAsync(string address, int psm, CancellationToken ct = default)
        => Task.Run<IBluetoothChannel>(() => BlueZL2capChannel.Connect(address, psm), ct);
}
