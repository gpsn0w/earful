using UnifiedBuds.Core.Audio;
using UnifiedBuds.Core.Bluetooth;
using UnifiedBuds.Core.Protocols.GalaxyBuds;

namespace UnifiedBuds.Core.Devices;

/// <summary>
/// A real Galaxy Buds device driven over an <see cref="IBluetoothChannel"/> (RFCOMM).
/// Sends commands via <see cref="GalaxyBudsMessages"/> and reassembles incoming frames.
/// </summary>
public sealed class GalaxyBudsDevice : IBudsDevice, IAsyncDisposable
{
    private readonly IBluetoothChannel _channel;
    private readonly List<byte> _rx = new();
    private CancellationTokenSource? _loopCts;

    public GalaxyBudsDevice(IBluetoothChannel channel, string modelName, string address)
    {
        _channel = channel;
        ModelName = modelName;
        Address = address;
    }

    public BudsKind Kind => BudsKind.GalaxyBuds;
    public string ModelName { get; }
    public string Address { get; }
    public BatteryStatus Battery { get; private set; } = BatteryStatus.Empty;
    public NoiseControlMode NoiseControl { get; private set; } = NoiseControlMode.Off;

    public event EventHandler? StateChanged;

    public Task RefreshAsync(CancellationToken ct = default) => Task.CompletedTask; // TODO: request status frame

    public async Task SetNoiseControlAsync(NoiseControlMode mode, CancellationToken ct = default)
    {
        var frame = GalaxyBudsMessages.BuildSetNoiseControl(mode);
        await _channel.SendAsync(frame, ct).ConfigureAwait(false);
        NoiseControl = mode;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public Task ApplyEqualizerAsync(EqualizerProfile profile, CancellationToken ct = default)
        => Task.CompletedTask; // TODO: encode EQ preset frame once message layout is verified

    /// <summary>Begins reading frames from the channel on a background task until cancelled.</summary>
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
                var chunk = await _channel.ReceiveAsync(ct).ConfigureAwait(false);
                if (chunk.Length == 0) continue;
                _rx.AddRange(chunk.ToArray());
                DrainFrames();
            }
        }
        catch (OperationCanceledException)
        {
            // normal shutdown
        }
    }

    private void DrainFrames()
    {
        while (true)
        {
            var som = _rx.IndexOf(GalaxyBudsFrame.Preamble);
            if (som < 0)
            {
                _rx.Clear();
                return;
            }

            if (som > 0)
                _rx.RemoveRange(0, som);

            var buffer = _rx.ToArray();
            if (!GalaxyBudsFrame.TryExtractFrame(buffer, out var consumed))
                return; // wait for more bytes

            if (GalaxyBudsFrame.TryDecode(buffer.AsSpan(0, consumed), out var msgId, out var payload))
                HandleMessage(msgId, payload);

            _rx.RemoveRange(0, consumed);
        }
    }

    private void HandleMessage(byte msgId, byte[] payload)
    {
        var changed = false;

        if (GalaxyBudsMessages.TryParseBattery(msgId, payload, out var battery))
        {
            Battery = battery;
            changed = true;
        }

        if (GalaxyBudsMessages.TryParseNoiseControl(msgId, payload, out var mode))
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
