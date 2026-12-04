namespace UnifiedBuds.Core.Devices;

/// <summary>
/// Connects to a specific earbud family on demand — used when the auto-connect pop-up's "Connect"
/// is pressed after a case-open advertisement. The BLE advertisement address is not usable for the
/// data channel (it is random/rotating on Apple), so we connect by family: open the data channel to
/// the paired pair of that kind and return a live device.
/// </summary>
public interface IBudsConnector
{
    /// <summary>Connects to the paired earbuds of the given kind, or null if none is reachable.</summary>
    Task<IBudsDevice?> ConnectAsync(BudsKind kind, CancellationToken ct = default);
}
