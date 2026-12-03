namespace UnifiedBuds.Core.Bluetooth;

/// <summary>
/// Platform Bluetooth access. Implemented per-OS:
///   Linux   -> BlueZ over D-Bus
///   Windows -> WinRT (Windows.Devices.Bluetooth)
///   macOS   -> CoreBluetooth / IOBluetooth
/// The core and UI depend only on this interface.
/// </summary>
public interface IBluetoothBackend
{
    /// <summary>Discovers currently connected audio devices that look like supported earbuds.</summary>
    Task<IReadOnlyList<BluetoothDeviceInfo>> ScanConnectedAsync(CancellationToken ct = default);

    /// <summary>Opens a raw data channel (e.g. RFCOMM/L2CAP) to a device for protocol exchange.</summary>
    Task<IBluetoothChannel> OpenChannelAsync(string address, CancellationToken ct = default);
}

public readonly record struct BluetoothDeviceInfo(string Address, string Name, string? Vendor);

public interface IBluetoothChannel : IAsyncDisposable
{
    Task SendAsync(ReadOnlyMemory<byte> data, CancellationToken ct = default);
    Task<ReadOnlyMemory<byte>> ReceiveAsync(CancellationToken ct = default);
}
