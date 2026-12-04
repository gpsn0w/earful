namespace UnifiedBuds.Core.Bluetooth.Ble;

/// <summary>
/// A fake watcher for UI development and demos, where no real Bluetooth adapter is available
/// (e.g. on macOS, or in a dev build). Shortly after <see cref="StartAsync"/> it emits one sample
/// AirPods "case opened" advertisement so the auto-connect pop-up can be seen end-to-end, exactly
/// as a real advert would drive it. Mirrors <c>MockBudsDeviceProvider</c>.
/// </summary>
public sealed class MockBleAdvertisementWatcher : IBleAdvertisementWatcher
{
    private readonly TimeSpan _delay;
    private CancellationTokenSource? _cts;

    public event EventHandler<BleAdvertisement>? Received;

    public MockBleAdvertisementWatcher(TimeSpan? delay = null)
        => _delay = delay ?? TimeSpan.FromSeconds(2);

    public Task StartAsync(CancellationToken ct = default)
    {
        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var token = _cts.Token;

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(_delay, token).ConfigureAwait(false);
                Received?.Invoke(this, SampleAirPodsCaseOpen());
            }
            catch (OperationCanceledException) { /* stopped before firing */ }
        }, token);

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken ct = default)
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
        return Task.CompletedTask;
    }

    // AirPods Pro, right 80% / left 70% / case 90%, lid-open counter 1, strong signal.
    private static BleAdvertisement SampleAirPodsCaseOpen()
    {
        var payload = new byte[AppleProximityParser.FullLength];
        payload[0] = AppleProximityParser.ProximityPairingType;
        payload[2] = 0x01;
        payload[3] = 0x20; payload[4] = 0x0E; // model 0x0E20 (AirPods Pro)
        payload[6] = 0x87;                     // right 80, left 70
        payload[7] = 0x59;                     // case 90
        payload[8] = 0x01;                     // lid-open counter

        return new BleAdvertisement(
            "AA:BB:CC:DD:EE:FF", "AirPods Pro", rssi: -45,
            new Dictionary<ushort, byte[]> { [AppleProximityParser.AppleCompanyId] = payload });
    }
}
