using Tmds.DBus;

namespace UnifiedBuds.Core.Bluetooth.Linux;

/// <summary>
/// Minimal proxy for the standard freedesktop ObjectManager, used to enumerate BlueZ's
/// (org.bluez) device objects in one call.
/// </summary>
[DBusInterface("org.freedesktop.DBus.ObjectManager")]
public interface IBlueZObjectManager : IDBusObject
{
    Task<IDictionary<ObjectPath, IDictionary<string, IDictionary<string, object>>>> GetManagedObjectsAsync();
}
