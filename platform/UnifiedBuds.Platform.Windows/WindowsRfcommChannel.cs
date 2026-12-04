using System.Runtime.Versioning;
using UnifiedBuds.Core.Bluetooth;
using Windows.Networking.Sockets;
using Windows.Storage.Streams;

namespace UnifiedBuds.Platform.Windows;

/// <summary>An RFCOMM channel backed by a WinRT <see cref="StreamSocket"/>.</summary>
[SupportedOSPlatform("windows10.0.17763.0")]
internal sealed class WindowsRfcommChannel : IBluetoothChannel
{
    private readonly StreamSocket _socket;
    private readonly DataWriter _writer;
    private readonly DataReader _reader;

    public WindowsRfcommChannel(StreamSocket socket)
    {
        _socket = socket;
        _writer = new DataWriter(socket.OutputStream);
        _reader = new DataReader(socket.InputStream) { InputStreamOptions = InputStreamOptions.Partial };
    }

    public async Task SendAsync(ReadOnlyMemory<byte> data, CancellationToken ct = default)
    {
        _writer.WriteBytes(data.ToArray());
        await _writer.StoreAsync().AsTask(ct).ConfigureAwait(false);
    }

    public async Task<ReadOnlyMemory<byte>> ReceiveAsync(CancellationToken ct = default)
    {
        var count = await _reader.LoadAsync(1024).AsTask(ct).ConfigureAwait(false);
        if (count == 0) return ReadOnlyMemory<byte>.Empty;

        var buffer = new byte[count];
        _reader.ReadBytes(buffer);
        return buffer;
    }

    public ValueTask DisposeAsync()
    {
        _writer.DetachStream();
        _reader.DetachStream();
        _writer.Dispose();
        _reader.Dispose();
        _socket.Dispose();
        return ValueTask.CompletedTask;
    }
}
