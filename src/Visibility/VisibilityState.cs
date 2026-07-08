using System;

namespace CS2FogOfWar.Visibility;

/// <summary>
/// Per viewer→target state used for hysteresis (grace period) and for caching
/// expensive line-of-sight traces between recomputes. Stored in a flat
/// slot-indexed table so no allocations happen on the hot CheckTransmit path.
/// </summary>
public sealed class VisibilityState
{
    public const int MaxSlots = 64;

    private struct PairState
    {
        public long LastVisibleMs;   // last time target was actually visible to viewer
        public long LastTraceMs;     // last time an LOS trace was computed
        public bool LastTraceResult; // cached trace outcome
    }

    private readonly PairState[] _pairs = new PairState[MaxSlots * MaxSlots];

    // Per-target: last time this player fired a weapon (gunfire reveal).
    private readonly long[] _lastFiredMs = new long[MaxSlots];

    private static int Index(int viewer, int target) => viewer * MaxSlots + target;

    public void MarkVisible(int viewer, int target, long nowMs)
        => _pairs[Index(viewer, target)].LastVisibleMs = nowMs;

    public long LastVisibleMs(int viewer, int target)
        => _pairs[Index(viewer, target)].LastVisibleMs;

    public void MarkFired(int target, long nowMs) => _lastFiredMs[target] = nowMs;

    public long LastFiredMs(int target) => _lastFiredMs[target];

    /// <summary>
    /// Returns a cached trace result if it is still fresh; otherwise signals a
    /// recompute is needed via <paramref name="needsRecompute"/>.
    /// </summary>
    public bool GetCachedTrace(int viewer, int target, long nowMs, int cacheMs, out bool needsRecompute)
    {
        ref PairState p = ref _pairs[Index(viewer, target)];
        if (p.LastTraceMs != 0 && nowMs - p.LastTraceMs < cacheMs)
        {
            needsRecompute = false;
            return p.LastTraceResult;
        }

        needsRecompute = true;
        return false;
    }

    public void StoreTrace(int viewer, int target, long nowMs, bool result)
    {
        ref PairState p = ref _pairs[Index(viewer, target)];
        p.LastTraceMs = nowMs;
        p.LastTraceResult = result;
    }

    /// <summary>Clear all state for a slot when a player disconnects.</summary>
    public void ResetSlot(int slot)
    {
        _lastFiredMs[slot] = 0;
        for (int other = 0; other < MaxSlots; other++)
        {
            _pairs[Index(slot, other)] = default;
            _pairs[Index(other, slot)] = default;
        }
    }
}
