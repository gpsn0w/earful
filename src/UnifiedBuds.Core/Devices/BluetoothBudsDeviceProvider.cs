using UnifiedBuds.Core.Bluetooth;
using UnifiedBuds.Core.Protocols.AirPods;

namespace UnifiedBuds.Core.Devices;

/// <summary>
/// Real device provider: scans a Bluetooth backend for connected earbuds, opens the right transport
/// per family (L2CAP for AirPods, RFCOMM for Galaxy Buds) and returns live <see cref="IBudsDevice"/>s.
/// A device that fails to open (not paired, no permission, wrong channel…) is skipped.
/// </summary>
public sealed class BluetoothBudsDeviceProvider : IBudsDeviceProvider, IBudsConnector
{
    private readonly IBluetoothBackend _backend;

    public BluetoothBudsDeviceProvider(IBluetoothBackend backend) => _backend = backend;

    /// <summary>Connects to the paired earbuds of the given kind by scanning the backend and
    /// opening the data channel to the first device that classifies as that family.</summary>
    public async Task<IBudsDevice?> ConnectAsync(BudsKind kind, CancellationToken ct = default)
    {
        var infos = await _backend.ScanConnectedAsync(ct).ConfigureAwait(false);
        foreach (var info in infos)
            if (DeviceClassifier.Classify(info.Name, info.Vendor) == kind)
                return await CreateAsync(info, ct).ConfigureAwait(false);
        return null;
    }

    public async Task<IReadOnlyList<IBudsDevice>> GetDevicesAsync(CancellationToken ct = default)
    {
        var result = new List<IBudsDevice>();
        var infos = await _backend.ScanConnectedAsync(ct).ConfigureAwait(false);

        foreach (var info in infos)
        {
            try
            {
                var device = await CreateAsync(info, ct).ConfigureAwait(false);
                if (device is not null)
                    result.Add(device);
            }
            catch
            {
                // Couldn't open this one — skip it so one bad device doesn't fail the whole scan.
            }
        }

        return result;
    }

    private async Task<IBudsDevice?> CreateAsync(BluetoothDeviceInfo info, CancellationToken ct)
    {
        switch (DeviceClassifier.Classify(info.Name, info.Vendor))
        {
            case BudsKind.AirPods:
            {
                var channel = await _backend
                    .OpenL2capChannelAsync(info.Address, AapMessages.L2capPsm, ct)
                    .ConfigureAwait(false);
                var device = new AirPodsDevice(channel, info.Name, info.Address);
                await device.InitializeAsync(ct).ConfigureAwait(false);
                device.StartReceiveLoop(ct);
                return device;
            }
            case BudsKind.GalaxyBuds:
            {
                var channel = await _backend.OpenChannelAsync(info.Address, ct).ConfigureAwait(false);
                var device = new GalaxyBudsDevice(channel, info.Name, info.Address);
                device.StartReceiveLoop(ct);
                return device;
            }
            default:
                return null;
        }
    }
}
