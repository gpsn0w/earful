using UnifiedBuds.Core.Audio;

namespace UnifiedBuds.Core.Devices;

/// <summary>
/// One connected pair of earbuds. Vendor-specific logic (AirPods / Galaxy Buds)
/// implements this; the UI only ever talks to this interface.
/// </summary>
public interface IBudsDevice
{
    BudsKind Kind { get; }

    /// <summary>Human-readable model name, e.g. "AirPods Pro 2" or "Galaxy Buds2 Pro".</summary>
    string ModelName { get; }

    /// <summary>Stable Bluetooth address / identifier.</summary>
    string Address { get; }

    BatteryStatus Battery { get; }
    NoiseControlMode NoiseControl { get; }

    event EventHandler? StateChanged;

    Task RefreshAsync(CancellationToken ct = default);
    Task SetNoiseControlAsync(NoiseControlMode mode, CancellationToken ct = default);

    /// <summary>Applies a software EQ profile. May be a no-op if unsupported by the device/OS.</summary>
    Task ApplyEqualizerAsync(EqualizerProfile profile, CancellationToken ct = default);
}
