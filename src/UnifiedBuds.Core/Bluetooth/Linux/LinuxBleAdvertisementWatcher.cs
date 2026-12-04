using System.Runtime.Versioning;
using Tmds.DBus;
using UnifiedBuds.Core.Bluetooth.Ble;
using UnifiedBuds.Core.Diagnostics;

namespace UnifiedBuds.Core.Bluetooth.Linux;

/// <summary>
/// BLE advertisement watcher for Linux via BlueZ. It puts the adapter into LE discovery (with a
/// filter that keeps duplicate adverts coming, so repeated case-opens are seen) and polls the
/// ObjectManager for each device's <c>ManufacturerData</c> and <c>RSSI</c>, re-emitting them as
/// <see cref="BleAdvertisement"/>s.
///
/// Polling (rather than wiring D-Bus signals) keeps the implementation small and is responsive
/// enough for a connect prompt. Runs on Linux only; it cannot be exercised in headless CI (no
/// Bluetooth adapter), so the adapter logic here is covered by review, not tests — the parsing
/// and trigger logic it feeds is fully unit-tested via <see cref="ProximityScanService"/>.
/// </summary>
[SupportedOSPlatform("linux")]
public sealed class LinuxBleAdvertisementWatcher : IBleAdvertisementWatcher
{
    private readonly TimeSpan _pollInterval;
    private CancellationTokenSource? _cts;
    private Task? _loop;
    private IBlueZAdapter1? _adapter;

    public event EventHandler<BleAdvertisement>? Received;

    public LinuxBleAdvertisementWatcher(TimeSpan? pollInterval = null)
        => _pollInterval = pollInterval ?? TimeSpan.FromSeconds(1);

    public async Task StartAsync(CancellationToken ct = default)
    {
        if (_loop is not null) return;

        _adapter = await FindAdapterAsync().ConfigureAwait(false)
                   ?? throw new InvalidOperationException("No BlueZ adapter (org.bluez.Adapter1) found.");

        // Transport "le" limits discovery to BLE; DuplicateData keeps repeated adverts flowing so
        // a second case-open (same device) is reported again rather than de-duplicated away.
        await _adapter.SetDiscoveryFilterAsync(new Dictionary<string, object>
        {
            ["Transport"] = "le",
            ["DuplicateData"] = true,
        }).ConfigureAwait(false);
        await _adapter.StartDiscoveryAsync().ConfigureAwait(false);
        Diag.Write("Linux BLE discovery started (BlueZ).");

        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        _loop = Task.Run(() => PollLoopAsync(_cts.Token));
    }

    public async Task StopAsync(CancellationToken ct = default)
    {
        _cts?.Cancel();
        if (_loop is not null)
        {
            try { await _loop.ConfigureAwait(false); }
            catch (OperationCanceledException) { /* expected */ }
            _loop = null;
        }

        if (_adapter is not null)
        {
            try { await _adapter.StopDiscoveryAsync().ConfigureAwait(false); }
            catch { /* adapter may already have stopped */ }
            _adapter = null;
        }

        _cts?.Dispose();
        _cts = null;
    }

    private async Task PollLoopAsync(CancellationToken ct)
    {
        var manager = Connection.System.CreateProxy<IBlueZObjectManager>("org.bluez", ObjectPath.Root);

        while (!ct.IsCancellationRequested)
        {
            var objects = await manager.GetManagedObjectsAsync().ConfigureAwait(false);
            foreach (var entry in objects)
            {
                if (!entry.Value.TryGetValue("org.bluez.Device1", out var props))
                    continue;
                if (!TryBuildAdvertisement(props, out var adv))
                    continue;

                Received?.Invoke(this, adv);
            }

            await Task.Delay(_pollInterval, ct).ConfigureAwait(false);
        }
    }

    private static bool TryBuildAdvertisement(IDictionary<string, object> props, out BleAdvertisement adv)
    {
        adv = default;

        if (!(props.TryGetValue("Address", out var addrObj) && addrObj is string address))
            return false;

        // ManufacturerData is a{qv}: company id (ushort) -> byte[] payload.
        if (!(props.TryGetValue("ManufacturerData", out var mdObj) && mdObj is IDictionary<ushort, object> md)
            || md.Count == 0)
            return false;

        var manufacturerData = new Dictionary<ushort, byte[]>();
        foreach (var kv in md)
            if (kv.Value is byte[] bytes)
                manufacturerData[kv.Key] = bytes;

        if (manufacturerData.Count == 0)
            return false;

        short rssi = props.TryGetValue("RSSI", out var r) && r is short s ? s : (short)-127;
        string? name = (props.TryGetValue("Alias", out var a) ? a as string : null)
                       ?? (props.TryGetValue("Name", out var n) ? n as string : null);

        adv = new BleAdvertisement(address, name, rssi, manufacturerData);
        return true;
    }

    private static async Task<IBlueZAdapter1?> FindAdapterAsync()
    {
        var manager = Connection.System.CreateProxy<IBlueZObjectManager>("org.bluez", ObjectPath.Root);
        var objects = await manager.GetManagedObjectsAsync().ConfigureAwait(false);

        foreach (var entry in objects)
            if (entry.Value.ContainsKey("org.bluez.Adapter1"))
                return Connection.System.CreateProxy<IBlueZAdapter1>("org.bluez", entry.Key);

        return null;
    }
}
