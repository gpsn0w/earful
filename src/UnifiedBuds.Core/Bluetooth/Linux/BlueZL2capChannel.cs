using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace UnifiedBuds.Core.Bluetooth.Linux;

/// <summary>
/// An L2CAP channel on Linux via BlueZ, using raw AF_BLUETOOTH sockets. Used for the AirPods
/// accessory protocol (PSM 0x1001).
///
/// Compiles everywhere; only runnable on Linux with BlueZ and the device paired. Opening the
/// AAP PSM typically needs elevated privileges (CAP_NET_ADMIN / root).
/// </summary>
[SupportedOSPlatform("linux")]
public sealed class BlueZL2capChannel : IBluetoothChannel
{
    private const int AF_BLUETOOTH = 31;
    private const int SOCK_SEQPACKET = 5;
    private const int BTPROTO_L2CAP = 0;

    private int _fd;

    private BlueZL2capChannel(int fd) => _fd = fd;

    public static BlueZL2capChannel Connect(string address, int psm)
    {
        var fd = socket(AF_BLUETOOTH, SOCK_SEQPACKET, BTPROTO_L2CAP);
        if (fd < 0)
            throw new IOException($"socket(AF_BLUETOOTH, L2CAP) failed: errno {Marshal.GetLastWin32Error()}");

        var addr = BuildSockAddr(address, psm);
        if (connect(fd, addr, addr.Length) < 0)
        {
            var err = Marshal.GetLastWin32Error();
            close(fd);
            throw new IOException($"connect() to {address} (PSM 0x{psm:X}) failed: errno {err}");
        }

        return new BlueZL2capChannel(fd);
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

    // struct sockaddr_l2 { sa_family_t l2_family; unsigned short l2_psm; bdaddr_t l2_bdaddr;
    //                      unsigned short l2_cid; uint8_t l2_bdaddr_type; }
    // l2_psm is little-endian; l2_bdaddr is the MAC reversed; bdaddr_type 0 = BR/EDR (classic).
    private static byte[] BuildSockAddr(string address, int psm)
    {
        var parts = address.Split(':');
        if (parts.Length != 6)
            throw new FormatException($"Invalid Bluetooth address: '{address}'");

        var mac = new byte[6];
        for (var i = 0; i < 6; i++)
            mac[i] = Convert.ToByte(parts[i], 16);

        var addr = new byte[14]; // family(2)+psm(2)+bdaddr(6)+cid(2)+type(1)+pad(1)
        addr[0] = AF_BLUETOOTH & 0xFF;
        addr[1] = (AF_BLUETOOTH >> 8) & 0xFF;
        addr[2] = (byte)(psm & 0xFF);
        addr[3] = (byte)((psm >> 8) & 0xFF);
        for (var i = 0; i < 6; i++)
            addr[4 + i] = mac[5 - i];
        // cid (2 bytes) stays 0; bdaddr_type at [12] stays 0 (BR/EDR)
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
