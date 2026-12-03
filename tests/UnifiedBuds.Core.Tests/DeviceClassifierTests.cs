using UnifiedBuds.Core.Devices;
using Xunit;

namespace UnifiedBuds.Core.Tests;

public class DeviceClassifierTests
{
    [Theory]
    [InlineData("AirPods Pro 2", BudsKind.AirPods)]
    [InlineData("Георги's AirPods", BudsKind.AirPods)]
    [InlineData("Galaxy Buds2 Pro", BudsKind.GalaxyBuds)]
    [InlineData("Buds Live", BudsKind.GalaxyBuds)]
    [InlineData("Some Bluetooth Speaker", BudsKind.Unknown)]
    [InlineData(null, BudsKind.Unknown)]
    public void Classify_ByName(string? name, BudsKind expected)
        => Assert.Equal(expected, DeviceClassifier.Classify(name));

    [Fact]
    public void Classify_UsesVendorHintToo()
        => Assert.Equal(BudsKind.AirPods, DeviceClassifier.Classify("Unknown", vendor: "Apple AirPods"));
}
