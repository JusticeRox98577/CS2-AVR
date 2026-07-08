namespace CS2FogOfWar.Visibility;

/// <summary>
/// Single integration point for wiring a real engine ray-trace.
///
/// Out of the box no world-geometry trace is provided, so the plugin runs in
/// field-of-view mode (safe, but it does not block wallhacks for enemies inside
/// the view cone). To enable full occlusion ("los" mode), implement the trace
/// for your CounterStrikeSharp build here and return a delegate. See
/// <c>docs/BUILDING.md</c> for a worked example.
/// </summary>
public static class TraceBackends
{
    /// <summary>
    /// Return a world-trace delegate for this server build, or null if none is
    /// available (the plugin then falls back to field-of-view culling).
    /// </summary>
    public static EngineTraceService.WorldTrace? TryCreate()
    {
        // TODO(server-operator): plug in your engine line trace, e.g.
        //
        //   return (from, to, ignore1, ignore2) =>
        //   {
        //       var result = MyTraceApi.TraceLine(from, to,
        //           mask: MASK_OPAQUE, ignore1, ignore2);
        //       return result.Fraction >= 1.0f && !result.DidHit;
        //   };
        //
        // Returning null keeps the plugin in the safe field-of-view mode.
        return null;
    }
}
