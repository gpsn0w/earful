using UnifiedBuds.Core.Bluetooth;
using UnifiedBuds.Core.Devices;
using UnifiedBuds.Core.Protocols.AirPods;
using Xunit;

namespace UnifiedBuds.Core.Tests;

public class BluetoothBudsDeviceProviderTests
{
    [Fact]
    public async Task Returns_ClassifiedDevices_And_SkipsUnknown()
    {
        var backend = new FakeBackend(new[]
        {
            new BluetoothDeviceInfo("00:11:22:33:44:55", "AirPods Pro 2", null),
            new BluetoothDeviceInfo("66:77:88:99:AA:BB", "Galaxy Buds2 Pro", null),
            new BluetoothDeviceInfo("CC:DD:EE:FF:00:11", "Random Speaker", null),
        });

        var devices = await new BluetoothBudsDeviceProvider(backend).GetDevicesAsync();

        Assert.Equal(2, devices.Count);
        Assert.Contains(devices, d => d.Kind == BudsKind.AirPods && d.ModelName == "AirPods Pro 2");
        Assert.Contains(devices, d => d.Kind == BudsKind.GalaxyBuds);
    }

    [Fact]
    public async Task AirPods_IsInitialized_WithHandshake()
    {
        var backend = new FakeBackend(new[]
        {
            new BluetoothDeviceInfo("00:11:22:33:44:55", "AirPods Pro 2", null),
        });

        await new BluetoothBudsDeviceProvider(backend).GetDevicesAsync();

        Assert.NotNull(backend.LastL2cap);
        Assert.Contains(backend.LastL2cap!.Sent, b => b.SequenceEqual(AapMessages.Handshake));
    }

    [Fact]
    public async Task OpenFailure_IsSkipped_NotThrown()
    {
        var backend = new FakeBackend(new[]
        {
            new BluetoothDeviceInfo("00:11:22:33:44:55", "AirPods Pro 2", null),
        })
        { ThrowOnOpen = true };

        var devices = await new BluetoothBudsDeviceProvider(backend).GetDevicesAsync();

        Assert.Empty(devices);
    }

    [Fact]
    public async Task ConnectAsync_OpensMatchingFamily()
    {
        var backend = new FakeBackend(new[]
        {
            new BluetoothDeviceInfo("00:11:22:33:44:55", "AirPods Pro 2", null),
            new BluetoothDeviceInfo("66:77:88:99:AA:BB", "Galaxy Buds2 Pro", null),
        });

        var provider = new BluetoothBudsDeviceProvider(backend);

        var airpods = await provider.ConnectAsync(BudsKind.AirPods);
        Assert.NotNull(airpods);
        Assert.Equal(BudsKind.AirPods, airpods!.Kind);
        Assert.NotNull(backend.LastL2cap); // opened the AAP L2CAP channel

        var galaxy = await provider.ConnectAsync(BudsKind.GalaxyBuds);
        Assert.NotNull(galaxy);
        Assert.Equal(BudsKind.GalaxyBuds, galaxy!.Kind);
        Assert.NotNull(backend.LastRfcomm); // opened the RFCOMM channel
    }

    [Fact]
    public async Task ConnectAsync_ReturnsNull_WhenNoMatch()
    {
        var backend = new FakeBackend(new[]
        {
            new BluetoothDeviceInfo("CC:DD:EE:FF:00:11", "Random Speaker", null),
        });

        Assert.Null(await new BluetoothBudsDeviceProvider(backend).ConnectAsync(BudsKind.AirPods));
    }

    // --- fakes ---

    private sealed class FakeBackend : IBluetoothBackend
    {
        private readonly IReadOnlyList<BluetoothDeviceInfo> _infos;
        public FakeChannel? LastL2cap { get; private set; }
        public FakeChannel? LastRfcomm { get; private set; }
        public bool ThrowOnOpen { get; init; }

        public FakeBackend(IReadOnlyList<BluetoothDeviceInfo> infos) => _infos = infos;

        public Task<IReadOnlyList<BluetoothDeviceInfo>> ScanConnectedAsync(CancellationToken ct = default)
            => Task.FromResult(_infos);

        public Task<IBluetoothChannel> OpenChannelAsync(string address, CancellationToken ct = default)
        {
            if (ThrowOnOpen) throw new IOException("boom");
            LastRfcomm = new FakeChannel();
            return Task.FromResult<IBluetoothChannel>(LastRfcomm);
        }

        public Task<IBluetoothChannel> OpenL2capChannelAsync(string address, int psm, CancellationToken ct = default)
        {
            if (ThrowOnOpen) throw new IOException("boom");
            LastL2cap = new FakeChannel();
            return Task.FromResult<IBluetoothChannel>(LastL2cap);
        }
    }

    private sealed class FakeChannel : IBluetoothChannel
    {
        public List<byte[]> Sent { get; } = new();

        public Task SendAsync(ReadOnlyMemory<byte> data, CancellationToken ct = default)
        {
            Sent.Add(data.ToArray());
            return Task.CompletedTask;
        }

        public async Task<ReadOnlyMemory<byte>> ReceiveAsync(CancellationToken ct = default)
        {
            await Task.Delay(System.Threading.Timeout.Infinite, ct).ConfigureAwait(false);
            return ReadOnlyMemory<byte>.Empty;
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
