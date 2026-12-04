using System.Collections.ObjectModel;
using UnifiedBuds.App.Common;
using UnifiedBuds.Core.Audio;
using UnifiedBuds.Core.Devices;

namespace UnifiedBuds.App.ViewModels;

public sealed class BudsDeviceViewModel : ViewModelBase
{
    private readonly IBudsDevice _device;

    public BudsDeviceViewModel(IBudsDevice device)
    {
        _device = device;
        _device.StateChanged += (_, _) => RefreshFromDevice();

        Bands = new ObservableCollection<EqBandViewModel>(
            EqualizerProfile.Flat.Bands.Select(b => new EqBandViewModel(b.FrequencyHz, b.GainDb)));

        SetNoiseControlCommand = new RelayCommand(p =>
        {
            if (p is string s && Enum.TryParse<NoiseControlMode>(s, out var mode))
                _ = _device.SetNoiseControlAsync(mode);
        });

        ApplyEqualizerCommand = new RelayCommand(_ =>
        {
            var profile = new EqualizerProfile(
                "Custom",
                Bands.Select(b => new EqualizerBand(b.FrequencyHz, b.GainDb)).ToList());
            _ = _device.ApplyEqualizerAsync(profile);
        });

        ResetEqualizerCommand = new RelayCommand(_ =>
        {
            foreach (var b in Bands) b.GainDb = 0;
        });

        BassBoostCommand = new RelayCommand(_ =>
        {
            foreach (var b in Bands)
                b.GainDb = b.FrequencyHz <= 150 ? 6 : b.FrequencyHz <= 400 ? 3 : 0;
        });
    }

    public string ModelName => _device.ModelName;
    public string Address => _device.Address;
    public BudsKind Kind => _device.Kind;

    /// <summary>True when ANC/EQ can actually be changed; false for a battery-only BLE card.</summary>
    public bool SupportsControl => _device.SupportsControl;
    public bool IsBatteryOnly => !_device.SupportsControl;

    public string KindLabel => _device.Kind switch
    {
        BudsKind.AirPods => "Apple",
        BudsKind.GalaxyBuds => "Samsung",
        _ => "Unknown",
    };

    public string LeftBattery => Format(_device.Battery.Left);
    public string RightBattery => Format(_device.Battery.Right);
    public string CaseBattery => Format(_device.Battery.Case);

    public string CurrentNoiseControl => _device.NoiseControl switch
    {
        NoiseControlMode.Off => "Off",
        NoiseControlMode.NoiseCancelling => "Noise Cancelling",
        NoiseControlMode.Transparency => "Transparency",
        NoiseControlMode.Adaptive => "Adaptive",
        _ => "—",
    };

    public ObservableCollection<EqBandViewModel> Bands { get; }

    public RelayCommand SetNoiseControlCommand { get; }
    public RelayCommand ApplyEqualizerCommand { get; }
    public RelayCommand ResetEqualizerCommand { get; }
    public RelayCommand BassBoostCommand { get; }

    private void RefreshFromDevice()
    {
        OnPropertyChanged(nameof(LeftBattery));
        OnPropertyChanged(nameof(RightBattery));
        OnPropertyChanged(nameof(CaseBattery));
        OnPropertyChanged(nameof(CurrentNoiseControl));
    }

    private static string Format(int? level) => level is { } v ? $"{v}%" : "—";
}
