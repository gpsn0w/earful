using System.Collections.ObjectModel;
using Avalonia.Threading;
using UnifiedBuds.App.Common;
using UnifiedBuds.Core.Bluetooth.Ble;
using UnifiedBuds.Core.Devices;
using UnifiedBuds.Core.Diagnostics;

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
    private BudsKind? _pendingKind;
    private EarbudsProximityEventArgs? _pendingProximity;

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
        Log = new ObservableCollection<string>();
        ConnectPromptCommand = new RelayCommand(_ => _ = AcceptPromptAsync());
        DismissPromptCommand = new RelayCommand(_ => HasConnectPrompt = false);

        foreach (var line in Diag.Recent)
            Log.Add(line);
        Diag.Message += line => _post(() =>
        {
            Log.Add(line);
            while (Log.Count > 200) Log.RemoveAt(0);
        });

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
        catch (Exception ex) { Diag.Write("BLE watcher failed to start", ex); }
    }

    public ObservableCollection<BudsDeviceViewModel> Devices { get; }

    /// <summary>On-screen diagnostics log (what the app scanned, why a connect failed, …).</summary>
    public ObservableCollection<string> Log { get; }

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
        _pendingKind = e.Vendor == ProximityVendor.Apple ? BudsKind.AirPods : BudsKind.GalaxyBuds;
        _pendingProximity = e;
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

    // Opens the real data channel to the detected pair (RFCOMM/L2CAP via the connector) and adds
    // it to the list. If a device of that kind is already connected, there is nothing to do.
    private async Task AcceptPromptAsync()
    {
        HasConnectPrompt = false;

        if (_provider is not IBudsConnector connector || _pendingKind is not { } kind)
        {
            Diag.Write("Connect pressed but this backend cannot connect on demand (mock/none).");
            return;
        }
        if (Devices.Any(d => d.Kind == kind))
        {
            Diag.Write($"{kind} is already connected and shown; nothing to do.");
            return;
        }

        IBudsDevice? device = null;
        try
        {
            device = await connector.ConnectAsync(kind);
        }
        catch (Exception ex)
        {
            // Connect failed (not paired, no permission, out of range…).
            Diag.Write("Connect failed", ex);
        }

        // The data channel opened — full control available.
        if (device is not null)
        {
            if (Devices.All(d => d.Address != device.Address))
            {
                Devices.Add(new BudsDeviceViewModel(device));
                OnPropertyChanged(nameof(HasNoDevices));
            }
            return;
        }

        // No data channel (e.g. AirPods on Windows — L2CAP is not exposed). If the BLE advert
        // carried a battery level, still show the buds as a battery-only card instead of nothing.
        AddBatteryOnlyFromAdvert(kind);
    }

    // Falls back to a read-only, battery-only card from the last proximity advert when the data
    // channel could not be opened. Only meaningful when the advert actually carried a battery
    // (Apple's does; Samsung's is obfuscated), so with no battery it adds nothing.
    private void AddBatteryOnlyFromAdvert(BudsKind kind)
    {
        if (_pendingProximity is not { } p ||
            (p.LeftBattery ?? p.RightBattery ?? p.CaseBattery) is null)
        {
            Diag.Write($"{kind}: no data channel and no battery in the advert — nothing to show.");
            return;
        }

        if (Devices.Any(d => d.Address == p.Address))
            return;

        var battery = new BatteryStatus(p.LeftBattery, p.RightBattery, p.CaseBattery);
        var device = new BleBatteryBudsDevice(
            kind, p.ModelName ?? (kind == BudsKind.AirPods ? "AirPods" : "Galaxy Buds"), p.Address, battery);

        Diag.Write($"{device.ModelName}: showing battery from BLE advert (no control channel on this OS).");
        Devices.Add(new BudsDeviceViewModel(device));
        OnPropertyChanged(nameof(HasNoDevices));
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
        catch (Exception ex)
        {
            // Scanning failed (no Bluetooth, no permission, no D-Bus…) — show the no-devices hint.
            Diag.Write("Device scan failed", ex);
        }

        IsLoading = false;
        OnPropertyChanged(nameof(HasNoDevices));
    }
}
