using UnifiedBuds.Core.Devices;

namespace UnifiedBuds.Core.Protocols.GalaxyBuds;

/// <summary>
/// Samsung Galaxy Buds protocol messages, built on <see cref="GalaxyBudsFrame"/>.
///
/// Transport: Bluetooth RFCOMM, SPP UUID 00001101-0000-1000-8000-00805f9b34fb.
///
/// WARNING: message IDs and payload layouts below are best-effort and **must be verified**
/// against the GalaxyBudsClient reference per model (Buds / Buds+ / Live / Buds2 / Buds2 Pro /
/// Buds3) before trusting on hardware. They are isolated here so the framing layer can be
/// unit-tested independently of these unverified constants.
/// </summary>
public static class GalaxyBudsMessages
{
    public const string SppUuid = "00001101-0000-1000-8000-00805f9b34fb";

    // VERIFY: message IDs vary by model.
    public const byte MsgIdSetNoiseControls = 0x78;
    public const byte MsgIdStatusUpdated = 0x60;
    public const byte MsgIdExtendedStatusUpdated = 0x61;

    /// <summary>Encodes a "set noise control" command frame.</summary>
    public static byte[] BuildSetNoiseControl(NoiseControlMode mode)
    {
        // VERIFY: value mapping per model.
        byte value = mode switch
        {
            NoiseControlMode.Off => 0,
            NoiseControlMode.Transparency => 1,
            NoiseControlMode.NoiseCancelling => 2,
            NoiseControlMode.Adaptive => 3,
            _ => 0,
        };

        return GalaxyBudsFrame.Encode(MsgIdSetNoiseControls, new[] { value });
    }

    /// <summary>
    /// Attempts to read battery + noise-control state from a decoded status payload.
    /// Offsets are VERIFY placeholders; returns false until confirmed for the target model.
    /// </summary>
    public static bool TryParseStatus(
        byte messageId,
        ReadOnlySpan<byte> payload,
        out BatteryStatus battery,
        out NoiseControlMode noiseControl)
    {
        battery = BatteryStatus.Empty;
        noiseControl = NoiseControlMode.Off;

        if (messageId != MsgIdStatusUpdated && messageId != MsgIdExtendedStatusUpdated)
            return false;

        // TODO(verify): the real offsets differ per model. Keeping this gated so we never
        // report fabricated battery values. Fill in from GalaxyBudsClient message specs.
        return false;
    }
}
