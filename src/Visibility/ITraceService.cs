using CounterStrikeSharp.API.Modules.Utils;

namespace CS2FogOfWar.Visibility;

/// <summary>
/// Abstraction over the engine's ray tracing so the visibility logic does not
/// depend on any single CounterStrikeSharp trace API. Swap in a concrete
/// implementation for your runtime; the rest of the plugin is unchanged.
/// </summary>
public interface ITraceService
{
    /// <summary>
    /// True if a usable trace backend is present. When false the calculator
    /// degrades to field-of-view culling instead of attempting occlusion.
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>
    /// Returns true when a ray from <paramref name="from"/> to
    /// <paramref name="to"/> reaches its destination without hitting solid
    /// world geometry — i.e. the two points can see each other.
    /// </summary>
    /// <param name="ignoreEntity1">Entity index to ignore (the viewer pawn).</param>
    /// <param name="ignoreEntity2">Entity index to ignore (the target pawn).</param>
    bool CanSee(Vector from, Vector to, int ignoreEntity1, int ignoreEntity2);
}
