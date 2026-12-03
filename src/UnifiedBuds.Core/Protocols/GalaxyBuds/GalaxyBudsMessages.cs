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

    // CONFIRMED from GalaxyBudsClient source (GalaxyBudsClient/Message/SppMessageEnums.cs):
    //   STATUS_UPDATED = 96 (0x60), EXTENDED_STATUS_UPDATED = 97 (0x61),
    //   NOISE_CONTROLS_UPDATE = 119 (0x77), NOISE_CONTROLS = 120 (0x78).
    public const byte MsgIdStatusUpdated = 0x60;
    public const byte MsgIdExtendedStatusUpdated = 0x61;
    public const byte MsgIdNoiseControlsUpdate = 0x77;
    public const byte MsgIdSetNoiseControls = 0x78;

    /// <summary>
    /// Encodes a NOISE_CONTROLS command. CONFIRMED values (GalaxyBudsClient NoiseControlModes):
    ///   Off = 0, NoiseReduction (ANC) = 1, AmbientSound (Transparency) = 2, Adaptive = 3.
    /// </summary>
    public static byte[] BuildSetNoiseControl(NoiseControlMode mode)
    {
        byte value = mode switch
        {
            NoiseControlMode.Off => 0,
            NoiseControlMode.NoiseCancelling => 1,
            NoiseControlMode.Transparency => 2,
            NoiseControlMode.Adaptive => 3,
            _ => 0,
        };

        return GalaxyBudsFrame.Encode(MsgIdSetNoiseControls, new[] { value });
    }

    /// <summary>Maps a NOISE_CONTROLS value back to a unified mode (inverse of the send mapping).</summary>
    public static NoiseControlMode ParseNoiseControlValue(byte value) => value switch
    {
        0 => NoiseControlMode.Off,
        1 => NoiseControlMode.NoiseCancelling, // NoiseReduction
        2 => NoiseControlMode.Transparency,    // AmbientSound
        3 => NoiseControlMode.Adaptive,
        _ => NoiseControlMode.Off,
    };

    /// <summary>
    /// Reads the current noise-control mode from a NOISE_CONTROLS_UPDATE (0x77) payload,
    /// whose byte [0] is the mode (GalaxyBudsClient NoiseControlUpdateDecoder).
    /// </summary>
    public static bool TryParseNoiseControl(byte messageId, ReadOnlySpan<byte> payload, out NoiseControlMode mode)
    {
        if (messageId == MsgIdNoiseControlsUpdate && payload.Length >= 1)
        {
            mode = ParseNoiseControlValue(payload[0]);
            return true;
        }

        mode = NoiseControlMode.Off;
        return false;
    }

    /// <summary>
    /// Reads battery from a decoded STATUS_UPDATED / EXTENDED_STATUS_UPDATED payload.
    /// Message IDs and offsets are CONFIRMED from GalaxyBudsClient source.
    /// </summary>
    public static bool TryParseBattery(byte messageId, ReadOnlySpan<byte> payload, out BatteryStatus battery)
    {
        switch (messageId)
        {
            case MsgIdStatusUpdated:
                battery = ReadBasicStatusBattery(payload);
                return true;
            case MsgIdExtendedStatusUpdated:
                battery = ReadExtendedStatusBattery(payload);
                return true;
            default:
                battery = BatteryStatus.Empty;
                return false;
        }
    }

    // --- Confirmed payload offsets (GalaxyBudsClient StatusUpdateDecoder / ExtendedStatusUpdateDecoder) ---
    // Battery levels are plain 0..100 percent.

    /// <summary>STATUS_UPDATED payload: [1]=BatteryLeft, [2]=BatteryRight; newer models add [6]=BatteryCase.</summary>
    public static BatteryStatus ReadBasicStatusBattery(ReadOnlySpan<byte> payload)
    {
        if (payload.Length < 3) return BatteryStatus.Empty;
        int? caseLevel = payload.Length >= 7 ? payload[6] : null;
        return new BatteryStatus(Left: payload[1], Right: payload[2], Case: caseLevel);
    }

    /// <summary>EXTENDED_STATUS_UPDATED payload: [2]=BatteryLeft, [3]=BatteryRight.</summary>
    public static BatteryStatus ReadExtendedStatusBattery(ReadOnlySpan<byte> payload)
        => payload.Length < 4
            ? BatteryStatus.Empty
            : new BatteryStatus(Left: payload[2], Right: payload[3], Case: null);
}
