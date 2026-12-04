using System;
using System.Collections.Generic;
using UnifiedBuds.Core.Bluetooth.Ble;
using Xunit;

namespace UnifiedBuds.Core.Tests;

public class ProximityScanServiceTests
{
    private sealed class FakeWatcher : IBleAdvertisementWatcher
    {
        public event EventHandler<BleAdvertisement>? Received;
        public Task StartAsync(CancellationToken ct = default) => Task.CompletedTask;
        public Task StopAsync(CancellationToken ct = default) => Task.CompletedTask;
        public void Emit(BleAdvertisement adv) => Received?.Invoke(this, adv);
    }

    private static BleAdvertisement AppleAdv(string address, byte lidCounter, short rssi = -50)
    {
        var p = new byte[AppleProximityParser.FullLength];
        p[0] = AppleProximityParser.ProximityPairingType;
        p[2] = 0x01;
        p[3] = 0x20; p[4] = 0x0E; // AirPods Pro
        p[6] = 0x87;              // right 80, left 70
        p[7] = 0x59;              // case 90
        p[8] = lidCounter;
        return new BleAdvertisement(address, null, rssi,
            new Dictionary<ushort, byte[]> { [AppleProximityParser.AppleCompanyId] = p });
    }

    private static BleAdvertisement SamsungAdv(string address, short rssi = -50) =>
        new(address, "Galaxy Buds2 Pro", rssi,
            new Dictionary<ushort, byte[]> { [SamsungProximityParser.SamsungCompanyId] = new byte[] { 0x42, 0x09 } });

    private static (ProximityScanService svc, FakeWatcher watcher, List<EarbudsProximityEventArgs> events, Action<DateTimeOffset> setClock)
        Build(short rssiThreshold = -70)
    {
        var watcher = new FakeWatcher();
        var clock = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var svc = new ProximityScanService(watcher, rssiThreshold, TimeSpan.FromSeconds(30), () => clock);
        var events = new List<EarbudsProximityEventArgs>();
        svc.EarbudsDetected += (_, e) => events.Add(e);
        return (svc, watcher, events, c => clock = c);
    }

    [Fact]
    public void FirstAppleSighting_FiresWithModelAndBattery()
    {
        var (_, watcher, events, _) = Build();

        watcher.Emit(AppleAdv("AA:BB", lidCounter: 1));

        var e = Assert.Single(events);
        Assert.Equal(ProximityVendor.Apple, e.Vendor);
        Assert.True(e.CaseJustOpened);
        Assert.Equal("AirPods Pro", e.ModelName);
        Assert.Equal(70, e.LeftBattery);
        Assert.Equal(80, e.RightBattery);
        Assert.Equal(90, e.CaseBattery);
        Assert.Equal(1, e.LidOpenCounter);
    }

    [Fact]
    public void SameLidCounter_DoesNotFireAgain()
    {
        var (_, watcher, events, _) = Build();

        watcher.Emit(AppleAdv("AA:BB", lidCounter: 1));
        watcher.Emit(AppleAdv("AA:BB", lidCounter: 1)); // steady advertising, same counter

        Assert.Single(events);
    }

    [Fact]
    public void IncrementedLidCounter_FiresAgain()
    {
        var (_, watcher, events, _) = Build();

        watcher.Emit(AppleAdv("AA:BB", lidCounter: 1));
        watcher.Emit(AppleAdv("AA:BB", lidCounter: 2)); // case opened again

        Assert.Equal(2, events.Count);
        Assert.True(events[1].CaseJustOpened);
    }

    [Fact]
    public void WeakSignal_IsIgnored()
    {
        var (_, watcher, events, _) = Build(rssiThreshold: -70);

        watcher.Emit(AppleAdv("AA:BB", lidCounter: 1, rssi: -90)); // too far away

        Assert.Empty(events);
    }

    [Fact]
    public void ReappearAfterReArmWindow_FiresAgain()
    {
        var (_, watcher, events, setClock) = Build();

        watcher.Emit(AppleAdv("AA:BB", lidCounter: 1));
        setClock(new DateTimeOffset(2026, 1, 1, 0, 1, 0, TimeSpan.Zero)); // +60s > 30s re-arm
        watcher.Emit(AppleAdv("AA:BB", lidCounter: 1)); // same counter, but after silence

        Assert.Equal(2, events.Count);
    }

    [Fact]
    public void SamsungSighting_FiresWithGatedFields()
    {
        var (_, watcher, events, _) = Build();

        watcher.Emit(SamsungAdv("CC:DD"));

        var e = Assert.Single(events);
        Assert.Equal(ProximityVendor.Samsung, e.Vendor);
        Assert.True(e.CaseJustOpened);
        Assert.Null(e.LeftBattery);
        Assert.Null(e.RightBattery);
        Assert.Null(e.LidOpenCounter);
    }
}
