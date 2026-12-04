using System.Collections.Generic;
using UnifiedBuds.Core.Bluetooth.Ble;
using Xunit;

namespace UnifiedBuds.Core.Tests;

public class AppleProximityParserTests
{
    // Builds a proximity-pairing payload per the furiousMAC field order:
    // [0]=0x07 [1]=len [2]=0x01 [3..4]=model(LE) [5]=status [6]=battery(R|L) [7]=case [8]=lid counter ...
    private static byte[] Payload(ushort model, byte battery, byte caseByte, byte lidCounter)
    {
        var p = new byte[AppleProximityParser.FullLength];
        p[0] = AppleProximityParser.ProximityPairingType;
        p[1] = 0x19;
        p[2] = 0x01;
        p[3] = (byte)(model & 0xFF);
        p[4] = (byte)(model >> 8);
        p[5] = 0x00;
        p[6] = battery;
        p[7] = caseByte;
        p[8] = lidCounter;
        return p;
    }

    [Fact]
    public void TryParse_ReadsModelBatteryAndCounter()
    {
        // model 0x0E20 (AirPods Pro), battery byte 0x87 -> right 80%, left 70%,
        // case byte 0x59 -> case nibble 9 -> 90%, lid counter 3.
        var payload = Payload(0x0E20, battery: 0x87, caseByte: 0x59, lidCounter: 3);

        Assert.True(AppleProximityParser.TryParse(payload, out var p));
        Assert.Equal(0x0E20, p.ModelId);
        Assert.Equal("AirPods Pro", p.ModelName);
        Assert.Equal(80, p.RightBattery);
        Assert.Equal(70, p.LeftBattery);
        Assert.Equal(90, p.CaseBattery);
        Assert.Equal(3, p.LidOpenCounter);
    }

    [Fact]
    public void TryParse_UnknownNibble_IsNull()
    {
        // 0x0F in a battery nibble means "unknown".
        var payload = Payload(0x0E20, battery: 0xF7, caseByte: 0x5F, lidCounter: 1);

        Assert.True(AppleProximityParser.TryParse(payload, out var p));
        Assert.Null(p.RightBattery);     // high nibble 0x0F
        Assert.Equal(70, p.LeftBattery); // low nibble 7
        Assert.Null(p.CaseBattery);      // case nibble 0x0F
    }

    [Fact]
    public void TryParse_UnknownModel_FallsBackToGenericName()
    {
        var payload = Payload(0x1234, battery: 0x55, caseByte: 0x05, lidCounter: 0);

        Assert.True(AppleProximityParser.TryParse(payload, out var p));
        Assert.Equal("AirPods", p.ModelName);
    }

    [Fact]
    public void TryParse_RejectsWrongTypeOrTooShort()
    {
        var notProximity = Payload(0x0E20, 0x55, 0x05, 0);
        notProximity[0] = 0x10; // some other Apple message type
        Assert.False(AppleProximityParser.TryParse(notProximity, out _));

        Assert.False(AppleProximityParser.TryParse(new byte[] { 0x07, 0x19, 0x01 }, out _));
    }

    [Fact]
    public void TryParse_FromManufacturerData_RequiresAppleCompanyId()
    {
        var payload = Payload(0x0E20, 0x87, 0x59, 3);

        var apple = new Dictionary<ushort, byte[]> { [AppleProximityParser.AppleCompanyId] = payload };
        Assert.True(AppleProximityParser.TryParse(apple, out _));

        var samsung = new Dictionary<ushort, byte[]> { [0x0075] = payload };
        Assert.False(AppleProximityParser.TryParse(samsung, out _));
    }
}
