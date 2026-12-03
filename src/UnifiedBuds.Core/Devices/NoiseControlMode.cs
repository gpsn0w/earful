namespace UnifiedBuds.Core.Devices;

/// <summary>Active noise-control state, unified across vendors.</summary>
public enum NoiseControlMode
{
    Off = 0,
    NoiseCancelling,
    Transparency,
    /// <summary>Samsung "Ambient sound" maps here; Apple "Adaptive" maps here too.</summary>
    Adaptive,
}
