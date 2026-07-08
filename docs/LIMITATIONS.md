# Limitations & honest boundaries

This plugin is a real, useful defensive layer — but it is not magic. Know what
it does and does not do before relying on it.

## What it stops

- **Static/PVS wallhacks** that draw enemies the client was told about but that
  are behind walls or out of view. In `los` mode those enemies are never sent,
  so there is nothing to draw. This is the single largest category of cheat.

## What it does *not* stop

- **Aim assistance on visible targets.** If an enemy is legitimately visible,
  they are transmitted, and an aimbot can still snap to them. This is an
  information filter, not an input filter.
- **Sound/positional inference.** Footsteps, gunfire and other cues are still
  sent (deliberately — removing them would break the game), so a cheat can still
  reason about audible enemies. The reveal rules mirror this so honest players
  aren't disadvantaged.
- **Anything on official Valve servers.** This hooks a *dedicated server's* own
  transmit step. It cannot run on Valve matchmaking and does not touch the game
  client.

## Competitive-integrity trade-offs

Culling too aggressively can create visible "pop-in" or hide an enemy a player
*should* see (peripheral vision, a sliver through a gap). The defaults are tuned
to avoid this by biasing toward transmitting:

- generous 110° view cone,
- 300u always-reveal radius,
- 200ms grace period after last sighting,
- 500ms gunfire reveal.

If you tighten these for stronger anti-cheat, test on your maps — especially
angles with thin cover, smokes, and long sightlines — before running on a
competitive server. Because a false cull is a gameplay bug (an enemy you can see
but don't), start loose and tighten gradually.

Two corner cases worth knowing:

- **LOS uses coarse body sample points** (head/chest/feet), not full per-bone
  hitboxes, so a very thin sliver of an enemy exposed between those points could
  be briefly culled until the grace/trace refresh catches it. Larger
  `TraceCacheMs`/lower grace widen this window.
- **Eye height is a stance heuristic**, not read from camera services, so it can
  be a few units off on ladders / in the air. It only affects the cone/LOS
  origin, not correctness of who's an enemy.

## Performance

The transmit hook runs every tick. Cost is roughly `receivers × alive players`
pair checks, with an LOS trace per visible-candidate pair throttled by
`TraceCacheMs`. On a 64-tick, 10-player server this is negligible; on a 64-slot
server with `los` mode, keep `TraceCacheMs` at one or two ticks (15–30ms) and
watch `sv` frame time. `fov` mode has no trace cost at all.

## Trace backend requirement

Full `los` mode needs a world-geometry ray trace wired in
[`TraceBackends.cs`](../src/Visibility/TraceBackends.cs). Until then the plugin
runs in `fov` mode, which removes only enemies *behind* the viewer. That is a
smaller — but completely safe — anti-cheat benefit. Don't advertise full
wallhack protection until you've confirmed `css_fow` reports `trace=on`.
