# How it works

## The CheckTransmit hook

Every server tick, the Source 2 engine builds, for each connected client, the
set of entities to serialize and send to that client. This is the
**CheckTransmit** step. By the time it runs, the engine has already done a coarse
*potentially visible set* (PVS) cull based on the map's visibility leaves — but
PVS is intentionally generous: an enemy standing behind a wall in the same room
is still "potentially visible" and is still sent. That generous data is exactly
what wallhacks read.

CounterStrikeSharp exposes this step via `Listeners.CheckTransmit`. The listener
receives, once per tick, a list of `(CCheckTransmitInfo, CCSPlayerController)`
pairs — one entry per receiving client. Each `CCheckTransmitInfo` has a mutable
`TransmitEntities` set, and calling `TransmitEntities.Remove(entity)` prevents
that entity from being sent to that client this tick.

The plugin's whole job is: for each receiver, remove the enemy pawns (and their
weapons) that the receiver cannot legitimately see.

## Per-tick flow

```
OnCheckTransmit(infoList):
    now = Server.CurrentTime (ms)
    BuildSnapshots()                     # one spatial snapshot per player
    for (info, receiver) in infoList:
        skip bots / invalid / off-map receivers
        viewer = snapshot[receiver.Slot]
        for each other alive player 'target':
            if ShouldTransmit(viewer, target, now): continue
            info.TransmitEntities.Remove(target.pawn)
            optionally remove target's weapon entities
```

`BuildSnapshots()` reads each player's origin, eye position, view angles, team
and alive-state **once** per tick into a flat, slot-indexed array
(`PlayerSnapshot`). The inner viewer×target loop then works purely on those
snapshots, so we never re-read entity memory `N²` times.

## The visibility decision

`VisibilityCalculator.ShouldTransmit` (in
[`src/Visibility/VisibilityCalculator.cs`](../src/Visibility/VisibilityCalculator.cs))
applies the rules in cheapest-first order. It returns `true` (transmit) on the
first rule that matches:

1. **Self / dead target / teammate / spectator** — always transmit.
2. **Recent gunfire** (`GunfireRevealMs`) — a firing enemy is already given away
   by sound and tracers.
3. **Proximity** (`AlwaysRevealRadius`) — close enemies are audible and can peek
   in a single tick; hiding them is pointless and unfair.
4. **Actually visible now** — see below.
5. **Grace period** (`VisibilityGraceMs`) — transmitted recently? Keep doing so
   briefly to avoid visual pop when an enemy clips behind thin cover.

If none match, the enemy is culled.

### "Actually visible now"

- **View cone.** The angle between the viewer's forward vector and the direction
  to the target's eye is compared against `ViewConeHalfAngle` (default 110°). In
  `fov` mode this alone is the answer. In `los` mode it's a cheap early-out: an
  enemy well *behind* the viewer can't be seen, so no trace is needed.
- **Line of sight.** In `los` mode, if the target is within the cone, the plugin
  traces a ray from the viewer's eye to several sample points on the target
  (head, chest, feet). If **any** point is reachable without hitting solid world
  geometry, the target is visible. Trace results are cached per pair for
  `TraceCacheMs` to keep the cost bounded (the grace period absorbs the small
  staleness).

## Supporting state

`VisibilityState` holds, allocation-free:

- last time each pair was visible (grace),
- last time each player fired (gunfire reveal),
- the cached LOS trace result + timestamp per pair.

It is reset per slot on disconnect.

## The trace backend

The one engine-specific piece — casting a ray against world geometry — is
abstracted behind `ITraceService` and injected as a delegate via
[`TraceBackends.cs`](../src/Visibility/TraceBackends.cs). If no backend is wired,
`NullTraceService` reports "unavailable" and the calculator automatically runs in
`fov` mode, so the plugin is always safe: it can never hide an enemy the player
might actually be able to see. See [BUILDING.md](BUILDING.md) to enable full LOS.
