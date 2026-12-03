namespace UnifiedBuds.Core.Devices;

/// <summary>Decides which earbud family a discovered Bluetooth device belongs to, by name/vendor.</summary>
public static class DeviceClassifier
{
    public static BudsKind Classify(string? name, string? vendor = null)
    {
        var text = $"{name} {vendor}".ToLowerInvariant();

        if (text.Contains("airpods"))
            return BudsKind.AirPods;

        if (text.Contains("galaxy buds") || text.Contains("buds"))
            return BudsKind.GalaxyBuds;

        return BudsKind.Unknown;
    }
}
