using System.Runtime.Versioning;

namespace UnifiedBuds.Core.Bluetooth.MacOS;

/// <summary>
/// macOS Bluetooth access would use IOBluetooth (classic RFCOMM/L2CAP) via a native binding we
/// have not written yet. This is an honest placeholder: it compiles everywhere (plain net8.0) but
/// refuses at runtime rather than pretending to work. Until it is implemented, the app uses sample
/// devices on macOS so the UI stays usable.
///
/// Note: Apple deliberately does not expose a public API for third-party apps to open the AirPods
/// L2CAP (AAP) channel on macOS, so even a full IOBluetooth binding may only reach Galaxy Buds
/// over RFCOMM, not AirPods.
/// </summary>
[SupportedOSPlatform("macos")]
public sealed class MacOSBluetoothBackend : IBluetoothBackend
{
    private const string Reason =
        "Bluetooth access on macOS is not implemented yet (needs an IOBluetooth binding).";

    public Task<IReadOnlyList<BluetoothDeviceInfo>> ScanConnectedAsync(CancellationToken ct = default)
        => throw new PlatformNotSupportedException(Reason);

    public Task<IBluetoothChannel> OpenChannelAsync(string address, CancellationToken ct = default)
        => throw new PlatformNotSupportedException(Reason);

    public Task<IBluetoothChannel> OpenL2capChannelAsync(string address, int psm, CancellationToken ct = default)
        => throw new PlatformNotSupportedException(Reason);
}
