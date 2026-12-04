using Tmds.DBus;

namespace UnifiedBuds.Core.Bluetooth.Linux;

/// <summary>Minimal proxy for org.bluez.Adapter1 — just the discovery controls we need.</summary>
[DBusInterface("org.bluez.Adapter1")]
public interface IBlueZAdapter1 : IDBusObject
{
    Task StartDiscoveryAsync();
    Task StopDiscoveryAsync();
    Task SetDiscoveryFilterAsync(IDictionary<string, object> filter);
}
