namespace UnifiedBuds.App.ViewModels;

public sealed class MainWindowViewModel
{
    public string Greeting =>
        "UnifiedBuds — no earbuds connected yet.\n\n" +
        "Next steps: implement a Bluetooth backend for this OS and wire up\n" +
        "battery + noise control for AirPods and Galaxy Buds.";
}
