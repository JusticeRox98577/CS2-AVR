using System;
using CounterStrikeSharp.API.Modules.Utils;
using CS2FogOfWar.Config;
using CS2FogOfWar.Util;

namespace CS2FogOfWar.Visibility;

/// <summary>
/// The heart of the plugin: decides whether a given <paramref name="target"/>
/// should be transmitted to a given <paramref name="viewer"/> this tick.
///
/// The decision is deliberately biased toward transmitting. It only hides an
/// enemy when we are confident the viewer cannot legitimately perceive them, so
/// that no honest player is ever put at an information disadvantage. That
/// confidence is what defeats wallhacks: hidden enemies are simply never sent
/// to the client, so there is nothing for a cheat to read.
/// </summary>
public sealed class VisibilityCalculator
{
    public enum Mode { Off, Fov, Los }

    private readonly FogOfWarConfig _config;
    private readonly ITraceService _trace;
    private readonly VisibilityState _state;
    private readonly Mode _mode;

    // Reusable buffer for body-point sampling. CheckTransmit runs single-threaded
    // on the main game thread, so a shared buffer avoids per-trace allocation.
    // (Vector is a reference type and cannot be stackalloc'd.)
    private readonly Vector[] _bodyPoints = new Vector[3];

    public VisibilityCalculator(FogOfWarConfig config, ITraceService trace, VisibilityState state)
    {
        _config = config;
        _trace = trace;
        _state = state;
        _mode = config.Mode.ToLowerInvariant() switch
        {
            "off" => Mode.Off,
            "fov" => Mode.Fov,
            _ => Mode.Los,
        };
    }

    /// <summary>Effective mode after accounting for trace-backend availability.</summary>
    public Mode EffectiveMode =>
        _mode == Mode.Los && !_trace.IsAvailable ? Mode.Fov : _mode;

    public bool ShouldTransmit(in PlayerSnapshot viewer, in PlayerSnapshot target, long nowMs)
    {
        if (_mode == Mode.Off || !_config.Enabled)
            return true;

        // Always send the viewer their own pawn.
        if (viewer.Slot == target.Slot)
            return true;

        // Dead / non-spatial targets: let the engine handle them normally.
        if (!target.Alive)
            return true;

        // Teammates are on the radar/HUD anyway.
        if (_config.RevealTeammates && viewer.Team == target.Team)
            return true;

        // Dead viewers / free spectators legitimately see everything.
        if (_config.RevealToSpectators && !viewer.Alive)
            return true;

        // A firing enemy is given away by sound and tracers — keep them visible.
        if (nowMs - _state.LastFiredMs(target.Slot) < _config.GunfireRevealMs)
            return true;

        // Close enough to be heard / to peek in a single tick.
        float distSq = GeometryUtil.Subtract(target.Origin, viewer.Origin).LengthSquared();
        if (distSq <= _config.AlwaysRevealRadius * _config.AlwaysRevealRadius)
        {
            _state.MarkVisible(viewer.Slot, target.Slot, nowMs);
            return true;
        }

        bool visible = IsVisibleNow(in viewer, in target, nowMs);

        if (visible)
        {
            _state.MarkVisible(viewer.Slot, target.Slot, nowMs);
            return true;
        }

        // Hysteresis: keep transmitting briefly after last real sighting so
        // enemies don't visually pop when clipping behind thin cover.
        if (nowMs - _state.LastVisibleMs(viewer.Slot, target.Slot) < _config.VisibilityGraceMs)
            return true;

        // Fully hidden: do not transmit. A wallhack now has nothing to show.
        return false;
    }

    private bool IsVisibleNow(in PlayerSnapshot viewer, in PlayerSnapshot target, long nowMs)
    {
        // View-cone test (used directly in FOV mode, and as a cheap early-out
        // in LOS mode — an enemy well behind the viewer cannot be seen).
        float angle = GeometryUtil.AngleToPoint(viewer.Eye, viewer.Forward, target.Eye);
        bool inCone = angle <= _config.ViewConeHalfAngle;

        if (EffectiveMode == Mode.Fov)
            return inCone;

        // LOS mode.
        if (!inCone)
            return false;

        // Reuse a recent trace result if we have one.
        bool cached = _state.GetCachedTrace(viewer.Slot, target.Slot, nowMs, _config.TraceCacheMs, out bool needsRecompute);
        if (!needsRecompute)
            return cached;

        bool los = HasLineOfSight(in viewer, in target);
        _state.StoreTrace(viewer.Slot, target.Slot, nowMs, los);
        return los;
    }

    private bool HasLineOfSight(in PlayerSnapshot viewer, in PlayerSnapshot target)
    {
        if (target.Pawn is null)
            return true;

        GeometryUtil.SampleBodyPoints(target.Pawn, _bodyPoints);

        foreach (Vector p in _bodyPoints)
        {
            if (_trace.CanSee(viewer.Eye, p, viewer.PawnIndex, target.PawnIndex))
                return true; // any exposed body point => visible
        }

        return false;
    }
}
