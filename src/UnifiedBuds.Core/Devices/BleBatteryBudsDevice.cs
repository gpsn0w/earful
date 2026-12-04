using UnifiedBuds.Core.Audio;
using UnifiedBuds.Core.Diagnostics;

namespace UnifiedBuds.Core.Devices;

/// <summary>
/// A read-only view of a pair of earbuds built purely from a BLE advertisement: it shows the
/// battery that the buds broadcast, but opens no data channel, so noise control and EQ cannot be
/// changed. This is what AirPods look like on Windows, where the L2CAP control channel (PSM 0x1001)
/// is not exposed to apps, yet the battery still arrives over the Apple proximity-pairing advert.
/// </summary>
public sealed class BleBatteryBudsDevice : IBudsDevice
{
    public BleBatteryBudsDevice(BudsKind kind, string modelName, string address, BatteryStatus battery)
    {
        Kind = kind;
        ModelName = modelName;
        Address = address;
        Battery = battery;
    }

    public BudsKind Kind { get; }
    public string ModelName { get; }
    public string Address { get; }
    public BatteryStatus Battery { get; }

    /// <summary>Not controllable from an advertisement, so it is reported as unknown/off.</summary>
    public NoiseControlMode NoiseControl => NoiseControlMode.Off;

    public bool SupportsControl => false;

    // The battery never changes from a single advert snapshot; nothing raises this.
#pragma warning disable CS0067
    public event EventHandler? StateChanged;
#pragma warning restore CS0067

    public Task RefreshAsync(CancellationToken ct = default) => Task.CompletedTask;

    public Task SetNoiseControlAsync(NoiseControlMode mode, CancellationToken ct = default)
    {
        Diag.Write($"{ModelName}: noise control is not available (battery-only, no data channel on this OS).");
        return Task.CompletedTask;
    }

    public Task ApplyEqualizerAsync(EqualizerProfile profile, CancellationToken ct = default)
    {
        Diag.Write($"{ModelName}: EQ is not available (battery-only, no data channel on this OS).");
        return Task.CompletedTask;
    }
}
