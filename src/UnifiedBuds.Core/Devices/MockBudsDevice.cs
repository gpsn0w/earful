using UnifiedBuds.Core.Audio;

namespace UnifiedBuds.Core.Devices;

/// <summary>
/// A fake device used for UI development and demos, before real Bluetooth backends exist.
/// Implements <see cref="IBudsDevice"/> exactly like a real device will.
/// </summary>
public sealed class MockBudsDevice : IBudsDevice
{
    public BudsKind Kind { get; }
    public string ModelName { get; }
    public string Address { get; }
    public BatteryStatus Battery { get; private set; }
    public NoiseControlMode NoiseControl { get; private set; }
    public EqualizerProfile? AppliedEqualizer { get; private set; }

    public event EventHandler? StateChanged;

    public MockBudsDevice(
        BudsKind kind,
        string modelName,
        string address,
        BatteryStatus battery,
        NoiseControlMode noiseControl)
    {
        Kind = kind;
        ModelName = modelName;
        Address = address;
        Battery = battery;
        NoiseControl = noiseControl;
    }

    public Task RefreshAsync(CancellationToken ct = default) => Task.CompletedTask;

    public Task SetNoiseControlAsync(NoiseControlMode mode, CancellationToken ct = default)
    {
        NoiseControl = mode;
        StateChanged?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    public Task ApplyEqualizerAsync(EqualizerProfile profile, CancellationToken ct = default)
    {
        AppliedEqualizer = profile;
        StateChanged?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }
}
