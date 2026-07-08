# CS2 Fog of War (CS2-AVR)

A server-side anti-wallhack add-on for **Counter-Strike 2**, in the spirit of
Valorant's *Fog of War* — but for CS2 community servers.

**The core idea:** a wallhack is only possible because the server sends the
client the position of every enemy in the coarse *potentially-visible set*,
including enemies fully behind walls. This plugin changes that. Every tick,
before the server transmits entities to a player, it removes the enemies that
player **cannot legitimately see**. If the client never receives a hidden
enemy's position, there is nothing for a cheat to draw.

It runs as a [CounterStrikeSharp](https://docs.cssharp.dev/) plugin on top of
[Metamod:Source](https://www.sourcemm.net/) on a Source 2 dedicated server.

> ⚠️ **Scope.** This is a defensive tool for **community server operators** who
> run their own CS2 dedicated servers. It hooks the *server's* own transmit
> logic — it does **not** modify the game client, read another process, or work
> on official Valve matchmaking. It is not a client mod and contains no
> game-memory hacks.

---

## Why this helps with the cheating crisis

Most wallhacks are *information* cheats: they read data the server already sent
to the PC. You cannot draw an enemy through a wall if your PC was never told
where that enemy is. By moving the "can this player see that player?" decision
to the **server**, where it can't be tampered with, the most common category of
cheat loses its data source entirely.

A useful side effect: fewer transmitted entities per tick means less networking
and client CPU work, which can improve frame rates on busy servers — hence the
name *AVR* (anti-cheat + frames) in the original brief.

## What it does, precisely

For every (viewer → enemy) pair each tick, the enemy is **transmitted** if any
of these hold — otherwise it is **culled** (hidden):

| Rule | Why |
| --- | --- |
| Same player / teammate | You always see yourself; teammates are on the radar anyway |
| Viewer is dead / spectating | Spectators, GOTV and demos must see everything |
| Enemy within `AlwaysRevealRadius` (default 300u) | Audible footsteps / can peek in one tick — hiding them would be unfair |
| Enemy fired within `GunfireRevealMs` (default 500ms) | Gunfire and tracers already give away the position |
| Enemy is in the view cone **and** has line of sight | The player can actually see them |
| Enemy was visible within `VisibilityGraceMs` (default 200ms) | Hysteresis — prevents flicker/pop behind thin cover |

The design is deliberately **biased toward transmitting**: it only hides an
enemy when confident the viewer can't perceive them, so no honest player is ever
put at an information disadvantage.

## Visibility modes

Set `Mode` in the config:

- **`los`** *(recommended)* — full occlusion. An enemy is only sent when a ray
  from the viewer's eye reaches some part of their body. This is what defeats
  wallhacks. Requires a trace backend (see [docs/BUILDING.md](docs/BUILDING.md));
  if none is wired it safely falls back to `fov`.
- **`fov`** — sends enemies in front of the viewer only. Removes enemies *behind*
  the player from the wallhack, with zero risk of ever hiding a visible enemy,
  but does not block wallhacks inside the view cone.
- **`off`** — transmit everything (vanilla behaviour). Handy for A/B testing.

## Install

1. Install **Metamod:Source** (Source 2 build) and **CounterStrikeSharp** on your
   CS2 dedicated server. Follow the official CounterStrikeSharp install guide.
2. Build this plugin (see [docs/BUILDING.md](docs/BUILDING.md)) to produce
   `CS2FogOfWar.dll`.
3. Copy the build output to:
   ```
   csgo/addons/counterstrikesharp/plugins/CS2FogOfWar/
   ```
4. Start the server once; a default config is written to
   `csgo/addons/counterstrikesharp/configs/plugins/CS2FogOfWar/CS2FogOfWar.json`.
   The tuned example lives in [`configs/CS2FogOfWar.example.json`](configs/CS2FogOfWar.example.json).
5. In the server console, run `css_fow` to see the active mode and whether the
   trace backend is enabled.

## Configuration

All options are documented inline in
[`src/Config/FogOfWarConfig.cs`](src/Config/FogOfWarConfig.cs) and mirrored in
the [example config](configs/CS2FogOfWar.example.json). The ones you'll tune most:

- `Mode` — `los` / `fov` / `off`.
- `AlwaysRevealRadius` — closer enemies are never hidden.
- `VisibilityGraceMs` — higher = smoother (less pop), lower = tighter anti-cheat.
- `TraceCacheMs` — perf vs. responsiveness of the LOS trace.

## How it works & limitations

- [docs/HOW-IT-WORKS.md](docs/HOW-IT-WORKS.md) — the CheckTransmit pipeline and
  the visibility algorithm in detail.
- [docs/LIMITATIONS.md](docs/LIMITATIONS.md) — honest boundaries: what it does
  and does not stop, competitive-integrity considerations, and performance.

## Project layout

```
src/
  FogOfWarPlugin.cs            # plugin entry: hooks CheckTransmit + events
  Config/FogOfWarConfig.cs     # tunable options
  Visibility/
    VisibilityCalculator.cs    # the transmit / cull decision
    PlayerSnapshot.cs          # per-tick spatial snapshot of a player
    VisibilityState.cs         # grace + gunfire + trace-cache state
    ITraceService.cs           # ray-trace abstraction
    EngineTraceService.cs      # LOS via an injected engine trace
    NullTraceService.cs        # safe no-trace fallback
    TraceBackends.cs           # single place to wire your engine trace
  Util/GeometryUtil.cs         # vector / angle maths
configs/                       # example config
docs/                          # design & limitations
```

## Status

Early / `0.1.0`. The full pipeline (CheckTransmit hook, snapshotting, FOV +
grace + gunfire logic, weapon culling) is implemented. The world-geometry trace
that powers full `los` mode is intentionally isolated to one file
([`TraceBackends.cs`](src/Visibility/TraceBackends.cs)) because it is the only
piece tied to a specific engine build — wire it in per
[docs/BUILDING.md](docs/BUILDING.md).

## License

MIT — see [LICENSE](LICENSE).
