using UnifiedBuds.Core.Diagnostics;

namespace UnifiedBuds.Core.Bluetooth.Ble;

public enum ProximityVendor { Apple, Samsung }

/// <summary>A nearby pair of earbuds worth offering to connect to.</summary>
public sealed class EarbudsProximityEventArgs : EventArgs
{
    public required ProximityVendor Vendor { get; init; }
    public required string Address { get; init; }
    public required short Rssi { get; init; }

    /// <summary>Model name when known (Apple); null for Samsung, whose advert is obfuscated.</summary>
    public string? ModelName { get; init; }

    public int? LeftBattery { get; init; }
    public int? RightBattery { get; init; }
    public int? CaseBattery { get; init; }

    /// <summary>Apple lid-open counter, when available; null otherwise.</summary>
    public int? LidOpenCounter { get; init; }

    /// <summary>
    /// True when this looks like a fresh "case just opened" event — the moment to raise the
    /// connect prompt, mirroring the native ecosystems. For Apple this is a change in the
    /// lid-open counter (or a first/returning sighting); for Samsung, a first/returning sighting
    /// (no counter is readable from its advert).
    /// </summary>
    public required bool CaseJustOpened { get; init; }
}

/// <summary>
/// Turns raw BLE advertisements from an <see cref="IBleAdvertisementWatcher"/> into
/// "earbuds are nearby — offer to connect" events, like the AirPods / Galaxy Buds pop-up.
///
/// It fires <see cref="EarbudsDetected"/> only on a fresh trigger — a case-open (Apple lid-open
/// counter changed) or a device that has just appeared (or reappeared after <see cref="_reArmAfter"/>
/// of silence) — so a device that keeps advertising steadily does not spam the prompt. Adverts
/// weaker than <see cref="_rssiThreshold"/> are ignored so only genuinely nearby buds trigger it.
/// </summary>
public sealed class ProximityScanService
{
    private readonly IBleAdvertisementWatcher _watcher;
    private readonly short _rssiThreshold;
    private readonly TimeSpan _reArmAfter;
    private readonly Func<DateTimeOffset> _now;
    private readonly Dictionary<string, Tracked> _seen = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _gate = new();

    public event EventHandler<EarbudsProximityEventArgs>? EarbudsDetected;

    /// <param name="rssiThreshold">Minimum signal strength (dBm) to treat buds as "nearby".
    /// Closer to zero is stronger; -70 is roughly within a metre or two.</param>
    /// <param name="reArmAfter">How long a device must be unseen before a new sighting counts as
    /// a fresh trigger again.</param>
    public ProximityScanService(
        IBleAdvertisementWatcher watcher,
        short rssiThreshold = -70,
        TimeSpan? reArmAfter = null,
        Func<DateTimeOffset>? now = null)
    {
        _watcher = watcher;
        _rssiThreshold = rssiThreshold;
        _reArmAfter = reArmAfter ?? TimeSpan.FromSeconds(30);
        _now = now ?? (() => DateTimeOffset.UtcNow);
        _watcher.Received += (_, adv) => Handle(adv);
    }

    public Task StartAsync(CancellationToken ct = default) => _watcher.StartAsync(ct);
    public Task StopAsync(CancellationToken ct = default) => _watcher.StopAsync(ct);

    /// <summary>Processes one advertisement. Internal so unit tests can drive it directly.</summary>
    internal void Handle(BleAdvertisement adv)
    {
        if (adv.Rssi < _rssiThreshold)
            return;

        if (AppleProximityParser.TryParse(adv.ManufacturerData, out var ap))
        {
            bool justOpened = Evaluate(adv.Address, ap.LidOpenCounter);
            Raise(new EarbudsProximityEventArgs
            {
                Vendor = ProximityVendor.Apple,
                Address = adv.Address,
                Rssi = adv.Rssi,
                ModelName = ap.ModelName,
                LeftBattery = ap.LeftBattery,
                RightBattery = ap.RightBattery,
                CaseBattery = ap.CaseBattery,
                LidOpenCounter = ap.LidOpenCounter,
                CaseJustOpened = justOpened,
            }, justOpened);
        }
        else if (SamsungProximityParser.TryParse(adv.ManufacturerData, out _))
        {
            bool justOpened = Evaluate(adv.Address, lidCounter: null);
            Raise(new EarbudsProximityEventArgs
            {
                Vendor = ProximityVendor.Samsung,
                Address = adv.Address,
                Rssi = adv.Rssi,
                ModelName = adv.LocalName, // whatever the advert's local name is, if any
                CaseJustOpened = justOpened,
            }, justOpened);
        }
    }

    // Returns whether this sighting is a fresh trigger, and records the new state.
    private bool Evaluate(string address, byte? lidCounter)
    {
        var now = _now();
        lock (_gate)
        {
            bool justOpened;
            if (_seen.TryGetValue(address, out var prev))
            {
                bool expired = now - prev.LastSeen >= _reArmAfter;
                bool lidChanged = lidCounter is { } c && c != prev.LidCounter;
                justOpened = expired || lidChanged;
            }
            else
            {
                justOpened = true; // first time we have ever seen this device
            }

            _seen[address] = new Tracked(now, lidCounter);
            return justOpened;
        }
    }

    private void Raise(EarbudsProximityEventArgs args, bool justOpened)
    {
        Diag.Write($"BLE: {args.Vendor} advert from {args.Address} (RSSI {args.Rssi})" +
                   (justOpened ? " → case-open, prompting" : " (ignored, not a fresh open)"));
        if (justOpened)
            EarbudsDetected?.Invoke(this, args);
    }

    private readonly record struct Tracked(DateTimeOffset LastSeen, byte? LidCounter);
}
