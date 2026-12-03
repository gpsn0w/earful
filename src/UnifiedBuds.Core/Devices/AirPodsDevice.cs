using UnifiedBuds.Core.Audio;
using UnifiedBuds.Core.Bluetooth;
using UnifiedBuds.Core.Protocols.AirPods;

namespace UnifiedBuds.Core.Devices;

/// <summary>
/// A real AirPods device driven over an <see cref="IBluetoothChannel"/> (L2CAP, AAP).
/// Sends the handshake + notification request on <see cref="InitializeAsync"/>, then reads
/// incoming battery/status packets.
/// </summary>
public sealed class AirPodsDevice : IBudsDevice, IAsyncDisposable
{
    private readonly IBluetoothChannel _channel;
    private CancellationTokenSource? _loopCts;

    public AirPodsDevice(IBluetoothChannel channel, string modelName, string address)
    {
        _channel = channel;
        ModelName = modelName;
        Address = address;
    }

    public BudsKind Kind => BudsKind.AirPods;
    public string ModelName { get; }
    public string Address { get; }
    public BatteryStatus Battery { get; private set; } = BatteryStatus.Empty;
    public NoiseControlMode NoiseControl { get; private set; } = NoiseControlMode.Off;

    public event EventHandler? StateChanged;

    /// <summary>Performs the AAP handshake and subscribes to notifications.</summary>
    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await _channel.SendAsync(AapMessages.Handshake, ct).ConfigureAwait(false);
        await _channel.SendAsync(AapMessages.SetNotifications, ct).ConfigureAwait(false);
    }

    public Task RefreshAsync(CancellationToken ct = default) => Task.CompletedTask; // notifications are push-based

    public async Task SetNoiseControlAsync(NoiseControlMode mode, CancellationToken ct = default)
    {
        await _channel.SendAsync(AapMessages.BuildSetNoiseControl(mode), ct).ConfigureAwait(false);
        NoiseControl = mode;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    // Apple's EQ (Adaptive EQ / spatial) is closed and not controllable over AAP; this is a no-op.
    public Task ApplyEqualizerAsync(EqualizerProfile profile, CancellationToken ct = default)
        => Task.CompletedTask;

    /// <summary>Begins reading AAP packets on a background task until cancelled.</summary>
    public void StartReceiveLoop(CancellationToken ct = default)
    {
        _loopCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        _ = ReceiveLoopAsync(_loopCts.Token);
    }

    private async Task ReceiveLoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var packet = await _channel.ReceiveAsync(ct).ConfigureAwait(false);
                if (packet.Length == 0) continue;
                HandlePacket(packet.Span);
            }
        }
        catch (OperationCanceledException)
        {
            // normal shutdown
        }
    }

    private void HandlePacket(ReadOnlySpan<byte> packet)
    {
        var changed = false;

        if (AapMessages.TryParseBattery(packet, out var battery))
        {
            Battery = battery;
            changed = true;
        }

        if (AapMessages.TryParseNoiseControl(packet, out var mode))
        {
            NoiseControl = mode;
            changed = true;
        }

        if (changed)
            StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public async ValueTask DisposeAsync()
    {
        _loopCts?.Cancel();
        await _channel.DisposeAsync().ConfigureAwait(false);
    }
}
