namespace UnifiedBuds.Core.Devices;

/// <summary>Per-component battery levels (0–100), or null when a component is unknown/absent.</summary>
public readonly record struct BatteryStatus(
    int? Left,
    int? Right,
    int? Case)
{
    public static BatteryStatus Empty => new(null, null, null);
}
