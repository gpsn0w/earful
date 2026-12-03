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

    // VERIFY: the GalaxyBudsClient spec lists these only by symbolic name, with NO numeric values.
    // The values below are placeholders and must be read from GalaxyBudsClient's MsgIds enum.
    // Also note: older Buds expose SET_AMBIENT_MODE (ambient on/off) rather than a 3-way noise
    // control; the Buds2 Pro "noise controls" message is newer and not in the referenced spec.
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

        // Gated: the numeric message IDs above are NOT in the GalaxyBudsClient spec (which lists
        // only symbolic names), so we cannot yet reliably recognise a status frame by its ID.
        // The battery OFFSETS, however, are confirmed — see the readers below. Once the numeric
        // IDs are pulled from GalaxyBudsClient's MsgIds, dispatch to the matching reader here.
        return false;
    }

    // --- Confirmed payload offsets (GalaxyBudsRFCommProtocol.md) ---
    // Battery levels are plain 0..100 percent. Neither basic nor extended status carries the
    // case battery; it arrives in a separate message that the spec does not lay out here.

    /// <summary>STATUS_UPDATED payload: [0]=EarType, [1]=BatteryLeft, [2]=BatteryRight, ...</summary>
    public static BatteryStatus ReadBasicStatusBattery(ReadOnlySpan<byte> payload)
        => payload.Length < 3
            ? BatteryStatus.Empty
            : new BatteryStatus(Left: payload[1], Right: payload[2], Case: null);

    /// <summary>EXTENDED_STATUS_UPDATED payload: [1]=EarType, [2]=BatteryLeft, [3]=BatteryRight, ...</summary>
    public static BatteryStatus ReadExtendedStatusBattery(ReadOnlySpan<byte> payload)
        => payload.Length < 4
            ? BatteryStatus.Empty
            : new BatteryStatus(Left: payload[2], Right: payload[3], Case: null);
}
