using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using UnifiedBuds.App.ViewModels;
using UnifiedBuds.App.Views;
using UnifiedBuds.Core.Bluetooth.Ble;
using UnifiedBuds.Core.Bluetooth.Linux;
using UnifiedBuds.Core.Devices;

namespace UnifiedBuds.App;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var proximity = new ProximityScanService(CreateBleWatcher());
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainWindowViewModel(CreateDeviceProvider(), proximity),
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    // Real Bluetooth scanning exists only on Linux so far; elsewhere fall back to sample devices
    // so the UI is still usable until Windows/macOS backends land.
    private static IBudsDeviceProvider CreateDeviceProvider()
        => OperatingSystem.IsLinux()
            ? new BluetoothBudsDeviceProvider(new LinuxBluetoothBackend())
            : new MockBudsDeviceProvider();

    // Real BLE advertisement scanning (for the case-open auto-connect pop-up) works on Linux via
    // BlueZ; elsewhere use the mock watcher so the pop-up is still demoable until the Windows/macOS
    // watchers are wired in.
    private static IBleAdvertisementWatcher CreateBleWatcher()
        => OperatingSystem.IsLinux()
            ? new LinuxBleAdvertisementWatcher()
            : new MockBleAdvertisementWatcher();
}
