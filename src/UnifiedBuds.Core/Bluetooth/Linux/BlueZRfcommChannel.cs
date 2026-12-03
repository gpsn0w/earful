using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace UnifiedBuds.Core.Bluetooth.Linux;

/// <summary>
/// An RFCOMM (classic Bluetooth SPP) channel on Linux via BlueZ, using raw AF_BLUETOOTH sockets.
///
/// Compiles everywhere; only runnable on Linux with a BlueZ stack and the device already paired.
/// Not exercised by CI against hardware — the framing/protocol logic is what the tests cover.
/// </summary>
[SupportedOSPlatform("linux")]
public sealed class BlueZRfcommChannel : IBluetoothChannel
{
    private const int AF_BLUETOOTH = 31;
    private const int SOCK_STREAM = 1;
    private const int BTPROTO_RFCOMM = 3;

    private int _fd;

    private BlueZRfcommChannel(int fd) => _fd = fd;

    public static BlueZRfcommChannel Connect(string address, int channel)
    {
        var fd = socket(AF_BLUETOOTH, SOCK_STREAM, BTPROTO_RFCOMM);
        if (fd < 0)
            throw new IOException($"socket(AF_BLUETOOTH) failed: errno {Marshal.GetLastWin32Error()}");

        var addr = BuildSockAddr(address, channel);
        if (connect(fd, addr, addr.Length) < 0)
        {
            var err = Marshal.GetLastWin32Error();
            close(fd);
            throw new IOException($"connect() to {address} (channel {channel}) failed: errno {err}");
        }

        return new BlueZRfcommChannel(fd);
    }

    public Task SendAsync(ReadOnlyMemory<byte> data, CancellationToken ct = default)
        => Task.Run(() =>
        {
            var buf = data.ToArray();
            if ((long)send(_fd, buf, buf.Length, 0) < 0)
                throw new IOException($"send() failed: errno {Marshal.GetLastWin32Error()}");
        }, ct);

    public Task<ReadOnlyMemory<byte>> ReceiveAsync(CancellationToken ct = default)
        => Task.Run<ReadOnlyMemory<byte>>(() =>
        {
            var buf = new byte[1024];
            var n = (long)recv(_fd, buf, buf.Length, 0);
            if (n < 0)
                throw new IOException($"recv() failed: errno {Marshal.GetLastWin32Error()}");
            return new ReadOnlyMemory<byte>(buf, 0, (int)n);
        }, ct);

    public ValueTask DisposeAsync()
    {
        if (_fd >= 0)
        {
            close(_fd);
            _fd = -1;
        }
        return ValueTask.CompletedTask;
    }

    // struct sockaddr_rc { sa_family_t rc_family; bdaddr_t rc_bdaddr; uint8_t rc_channel; }
    // rc_bdaddr is stored least-significant-byte first, i.e. the MAC is reversed.
    private static byte[] BuildSockAddr(string address, int channel)
    {
        var parts = address.Split(':');
        if (parts.Length != 6)
            throw new FormatException($"Invalid Bluetooth address: '{address}'");

        var mac = new byte[6];
        for (var i = 0; i < 6; i++)
            mac[i] = Convert.ToByte(parts[i], 16);

        var addr = new byte[10]; // family(2) + bdaddr(6) + channel(1) + pad(1)
        addr[0] = AF_BLUETOOTH & 0xFF;
        addr[1] = (AF_BLUETOOTH >> 8) & 0xFF;
        for (var i = 0; i < 6; i++)
            addr[2 + i] = mac[5 - i];
        addr[8] = (byte)channel;
        return addr;
    }

    [DllImport("libc", SetLastError = true)]
    private static extern int socket(int domain, int type, int protocol);

    [DllImport("libc", SetLastError = true)]
    private static extern int connect(int sockfd, byte[] addr, int addrlen);

    [DllImport("libc", SetLastError = true)]
    private static extern nint send(int sockfd, byte[] buf, nint len, int flags);

    [DllImport("libc", SetLastError = true)]
    private static extern nint recv(int sockfd, byte[] buf, nint len, int flags);

    [DllImport("libc", SetLastError = true)]
    private static extern int close(int fd);
}
