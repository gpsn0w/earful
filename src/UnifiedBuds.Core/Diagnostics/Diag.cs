namespace UnifiedBuds.Core.Diagnostics;

/// <summary>
/// A tiny global diagnostics sink. Core components write human-readable lines here (what was
/// scanned, why a connection failed, which backend is active); the UI subscribes and shows them,
/// so problems on real hardware are visible instead of failing silently. Lightweight on purpose —
/// this is a debug aid, not a logging framework.
/// </summary>
public static class Diag
{
    private const int MaxRecent = 500;
    private static readonly object Gate = new();
    private static readonly List<string> RecentLines = new();

    /// <summary>Raised for every logged line (already timestamped). May fire from any thread.</summary>
    public static event Action<string>? Message;

    /// <summary>Lines logged so far, so a subscriber attaching late can prime its view.</summary>
    public static IReadOnlyList<string> Recent
    {
        get { lock (Gate) return RecentLines.ToArray(); }
    }

    public static void Write(string message)
    {
        var line = $"{DateTime.Now:HH:mm:ss}  {message}";
        lock (Gate)
        {
            RecentLines.Add(line);
            if (RecentLines.Count > MaxRecent)
                RecentLines.RemoveAt(0);
        }
        Message?.Invoke(line);
    }

    /// <summary>Logs an exception compactly (type + message).</summary>
    public static void Write(string context, Exception ex)
        => Write($"{context}: {ex.GetType().Name}: {ex.Message}");
}
