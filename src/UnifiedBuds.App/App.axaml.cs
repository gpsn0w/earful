using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using UnifiedBuds.App.ViewModels;
using UnifiedBuds.App.Views;
using UnifiedBuds.Core.Bluetooth.Ble;
using UnifiedBuds.Core.Bluetooth.Linux;
using UnifiedBuds.Core.Devices;
#if WINDOWS
using UnifiedBuds.Platform.Windows;
#endif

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

    // Real data-channel Bluetooth works on Windows (WinRT RFCOMM, Galaxy Buds) and Linux (BlueZ).
    // macOS has no backend yet, so it falls back to sample devices to keep the UI usable.
    private static IBudsDeviceProvider CreateDeviceProvider()
    {
#if WINDOWS
        if (OperatingSystem.IsWindows())
            return new BluetoothBudsDeviceProvider(new WindowsBluetoothBackend());
#endif
        return OperatingSystem.IsLinux()
            ? new BluetoothBudsDeviceProvider(new LinuxBluetoothBackend())
            : new MockBudsDeviceProvider();
    }

    // Real BLE advertisement scanning (for the case-open auto-connect pop-up) works on Windows
    // (BluetoothLEAdvertisementWatcher) and Linux (BlueZ); elsewhere the mock watcher keeps the
    // pop-up demoable until a macOS CoreBluetooth watcher lands.
    private static IBleAdvertisementWatcher CreateBleWatcher()
    {
#if WINDOWS
        if (OperatingSystem.IsWindows())
            return new WindowsBleAdvertisementWatcher();
#endif
        return OperatingSystem.IsLinux()
            ? new LinuxBleAdvertisementWatcher()
            : new MockBleAdvertisementWatcher();
    }
}
