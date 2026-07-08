using CounterStrikeSharp.API.Modules.Utils;

namespace CS2FogOfWar.Visibility;

/// <summary>
/// Fallback trace backend used when no real engine tracing is available.
/// It reports <see cref="IsAvailable"/> = false and never claims that a point
/// is occluded, so the calculator falls back to view-cone culling and can never
/// hide an enemy the player might actually be able to see.
/// </summary>
public sealed class NullTraceService : ITraceService
{
    public bool IsAvailable => false;

    public bool CanSee(Vector from, Vector to, int ignoreEntity1, int ignoreEntity2) => true;
}
