using System;
using CounterStrikeSharp.API.Modules.Utils;

namespace CS2FogOfWar.Visibility;

/// <summary>
/// Line-of-sight backend that delegates to an engine ray-trace function.
///
/// The actual world-geometry trace is the single piece of this plugin that is
/// tied to a specific engine/CounterStrikeSharp build, so it is injected as a
/// delegate rather than hard-coded. Wire it up once in your plugin bootstrap
/// (see <c>docs/BUILDING.md</c>); the rest of the visibility pipeline never
/// changes. If no delegate is supplied the service reports itself unavailable
/// and the calculator safely falls back to field-of-view culling.
/// </summary>
public sealed class EngineTraceService : ITraceService
{
    /// <summary>
    /// (from, to, ignoreEntity1, ignoreEntity2) =&gt; true when the segment is
    /// unobstructed by solid world geometry.
    /// </summary>
    public delegate bool WorldTrace(Vector from, Vector to, int ignoreEntity1, int ignoreEntity2);

    private readonly WorldTrace? _trace;

    public EngineTraceService(WorldTrace? trace)
    {
        _trace = trace;
    }

    public bool IsAvailable => _trace is not null;

    public bool CanSee(Vector from, Vector to, int ignoreEntity1, int ignoreEntity2)
    {
        if (_trace is null)
            return true; // no backend: never claim occlusion

        try
        {
            return _trace(from, to, ignoreEntity1, ignoreEntity2);
        }
        catch (Exception)
        {
            // A failing trace must never hide a visible enemy — fail open.
            return true;
        }
    }
}
