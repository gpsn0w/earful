namespace UnifiedBuds.Core.Audio;

/// <summary>
/// A simple multi-band EQ profile. Gains are in dB, one per band in <see cref="Bands"/>.
/// Used to approximate a vendor's "intended" sound signature on OSes that lack the
/// native companion app.
/// </summary>
public sealed record EqualizerProfile(string Name, IReadOnlyList<EqualizerBand> Bands)
{
    public static EqualizerProfile Flat { get; } = new("Flat", new[]
    {
        new EqualizerBand(60, 0), new EqualizerBand(150, 0), new EqualizerBand(400, 0),
        new EqualizerBand(1000, 0), new EqualizerBand(2400, 0), new EqualizerBand(6000, 0),
        new EqualizerBand(12000, 0),
    });
}

/// <summary>One EQ band: center frequency in Hz and gain in dB.</summary>
public readonly record struct EqualizerBand(int FrequencyHz, double GainDb);
