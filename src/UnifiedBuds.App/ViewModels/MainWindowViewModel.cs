using System.Collections.ObjectModel;
using UnifiedBuds.Core.Devices;

namespace UnifiedBuds.App.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly IBudsDeviceProvider _provider;
    private bool _isLoading;

    public MainWindowViewModel() : this(new MockBudsDeviceProvider()) { }

    public MainWindowViewModel(IBudsDeviceProvider provider)
    {
        _provider = provider;
        Devices = new ObservableCollection<BudsDeviceViewModel>();
        _ = LoadAsync();
    }

    public ObservableCollection<BudsDeviceViewModel> Devices { get; }

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (SetField(ref _isLoading, value))
                OnPropertyChanged(nameof(HasNoDevices));
        }
    }

    public bool HasNoDevices => !IsLoading && Devices.Count == 0;

    public async Task LoadAsync()
    {
        IsLoading = true;
        Devices.Clear();

        var devices = await _provider.GetDevicesAsync();
        foreach (var d in devices)
            Devices.Add(new BudsDeviceViewModel(d));

        IsLoading = false;
        OnPropertyChanged(nameof(HasNoDevices));
    }
}
