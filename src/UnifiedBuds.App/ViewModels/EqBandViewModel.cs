namespace UnifiedBuds.App.ViewModels;

public sealed class EqBandViewModel : ViewModelBase
{
    private double _gainDb;

    public EqBandViewModel(int frequencyHz, double gainDb)
    {
        FrequencyHz = frequencyHz;
        _gainDb = gainDb;
    }

    public int FrequencyHz { get; }

    public string Label => FrequencyHz >= 1000
        ? $"{FrequencyHz / 1000d:0.#}k"
        : FrequencyHz.ToString();

    public double GainDb
    {
        get => _gainDb;
        set
        {
            if (SetField(ref _gainDb, value))
                OnPropertyChanged(nameof(GainText));
        }
    }

    public string GainText => $"{_gainDb:+0.0;-0.0;0.0} dB";
}
