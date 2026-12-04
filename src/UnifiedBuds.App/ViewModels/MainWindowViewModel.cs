using System.Collections.ObjectModel;
using Avalonia.Threading;
using UnifiedBuds.App.Common;
using UnifiedBuds.Core.Bluetooth.Ble;
using UnifiedBuds.Core.Devices;

namespace UnifiedBuds.App.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly IBudsDeviceProvider _provider;
    private readonly ProximityScanService? _proximity;
    private readonly Action<Action> _post;

    private bool _isLoading;
    private bool _hasConnectPrompt;
    private string _promptName = "";
    private string _promptDetail = "";

    public MainWindowViewModel() : this(new MockBudsDeviceProvider()) { }

    /// <param name="post">Marshals an action onto the UI thread. Defaults to the Avalonia
    /// dispatcher; tests can pass a synchronous delegate.</param>
    public MainWindowViewModel(
        IBudsDeviceProvider provider,
        ProximityScanService? proximity = null,
        Action<Action>? post = null)
    {
        _provider = provider;
        _proximity = proximity;
        _post = post ?? (a => Dispatcher.UIThread.Post(a));

        Devices = new ObservableCollection<BudsDeviceViewModel>();
        ConnectPromptCommand = new RelayCommand(_ => AcceptPrompt());
        DismissPromptCommand = new RelayCommand(_ => HasConnectPrompt = false);

        if (_proximity is not null)
        {
            _proximity.EarbudsDetected += (_, e) => _post(() => ShowConnectPrompt(e));
            _ = StartProximityAsync();
        }

        _ = LoadAsync();
    }

    private async Task StartProximityAsync()
    {
        try { await _proximity!.StartAsync(); }
        catch { /* no BLE adapter / no permission — just skip auto-connect */ }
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

    // ---- Auto-connect pop-up (driven by BLE case-open detection) ----

    public bool HasConnectPrompt
    {
        get => _hasConnectPrompt;
        private set => SetField(ref _hasConnectPrompt, value);
    }

    public string PromptName
    {
        get => _promptName;
        private set => SetField(ref _promptName, value);
    }

    public string PromptDetail
    {
        get => _promptDetail;
        private set => SetField(ref _promptDetail, value);
    }

    public RelayCommand ConnectPromptCommand { get; }
    public RelayCommand DismissPromptCommand { get; }

    /// <summary>Shows the "case opened — connect?" pop-up for a detected pair. UI-thread only.</summary>
    public void ShowConnectPrompt(EarbudsProximityEventArgs e)
    {
        PromptName = e.ModelName
            ?? (e.Vendor == ProximityVendor.Apple ? "AirPods" : "Galaxy Buds");
        PromptDetail = BuildDetail(e);
        HasConnectPrompt = true;
    }

    private static string BuildDetail(EarbudsProximityEventArgs e)
    {
        var parts = new List<string>();
        if (e.LeftBattery is { } l) parts.Add($"L {l}%");
        if (e.RightBattery is { } r) parts.Add($"R {r}%");
        if (e.CaseBattery is { } c) parts.Add($"Case {c}%");
        return parts.Count > 0 ? string.Join("  ·  ", parts) : "Nearby · tap to connect";
    }

    private void AcceptPrompt()
    {
        // Connecting over the data channel is the backend's job; here we dismiss the prompt and
        // refresh the device list so a newly connected pair shows up.
        HasConnectPrompt = false;
        _ = LoadAsync();
    }

    public async Task LoadAsync()
    {
        IsLoading = true;
        Devices.Clear();

        try
        {
            var devices = await _provider.GetDevicesAsync();
            foreach (var d in devices)
                Devices.Add(new BudsDeviceViewModel(d));
        }
        catch
        {
            // Scanning failed (no Bluetooth, no permission, no D-Bus…) — show the no-devices hint.
        }

        IsLoading = false;
        OnPropertyChanged(nameof(HasNoDevices));
    }
}
