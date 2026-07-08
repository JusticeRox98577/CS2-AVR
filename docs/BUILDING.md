# Building CS2 Fog of War

## Prerequisites

- [.NET SDK 8.0](https://dotnet.microsoft.com/download)
- A CS2 dedicated server with **Metamod:Source** (Source 2) and
  **CounterStrikeSharp** installed.

## Build

```bash
cd src
dotnet restore
dotnet build -c Release
```

The plugin assembly is produced at
`src/bin/Release/net8.0/CS2FogOfWar.dll`.

### Match the API version

`src/CS2FogOfWar.csproj` pins `CounterStrikeSharp.API`. Set that version to match
the CounterStrikeSharp runtime installed on your server (check the version in the
server console on load, or the `counterstrikesharp` folder). A mismatch can cause
the plugin to fail to load.

## Deploy

Copy the build output into your server:

```
csgo/addons/counterstrikesharp/plugins/CS2FogOfWar/CS2FogOfWar.dll
```

Then start (or `css_plugins reload CS2FogOfWar`) and run `css_fow` in console to
confirm it loaded.

## Enabling full `los` (occlusion) mode

Out of the box the plugin runs in the safe **field-of-view** mode because no
world-geometry ray trace is wired. To get full wallhack protection you provide a
trace in one place: `TryCreate()` in
[`src/Visibility/TraceBackends.cs`](../src/Visibility/TraceBackends.cs).

It must return a delegate with this shape:

```csharp
// true  => the segment from 'from' to 'to' is NOT blocked by solid world
//          geometry (the two points can see each other)
// false => something solid is in the way
EngineTraceService.WorldTrace trace =
    (from, to, ignoreEntity1, ignoreEntity2) => { /* your trace */ };
```

How you implement the trace depends on your CounterStrikeSharp build. Options:

1. **A CounterStrikeSharp trace API**, if your version exposes one — call it with
   an "opaque"/"solid" mask and return `result.Fraction >= 1.0f` (nothing hit
   before the destination). Pass the viewer and target pawns in the ignore list
   so the players themselves don't block the ray.
2. **A helper library** (e.g. a community trace/physics utility) that wraps the
   engine's `TraceShape`/ray-cast, exposed through the same signature.

Once wired, rebuild, redeploy, set `"Mode": "los"` in the config, reload, and
verify `css_fow` reports `trace=on` and `effective=Los`.

### Why it's isolated

Everything above the trace — the CheckTransmit hook, snapshotting, the view-cone
/ grace / gunfire logic, weapon culling and caching — is engine-version-stable
and fully implemented. The raw world trace is the only part that moves between
engine/CSS builds, so it lives behind the `ITraceService` interface and this one
factory. Nothing else needs to change to bring up `los` mode.

## Continuous integration

`.github/workflows/build.yml` runs `dotnet build -c Release` on every push so the
plugin is kept compiling.
