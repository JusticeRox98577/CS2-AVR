using System.Text.Json.Serialization;
using CounterStrikeSharp.API.Core;

namespace CS2FogOfWar.Config;

/// <summary>
/// Runtime configuration for the Fog of War transmit filter.
///
/// CounterStrikeSharp serializes this to
/// <c>csgo/addons/counterstrikesharp/configs/plugins/CS2FogOfWar/CS2FogOfWar.json</c>
/// on first load. Edit that file (or the example in <c>configs/</c>) and reload
/// the plugin to apply changes.
/// </summary>
public sealed class FogOfWarConfig : BasePluginConfig
{
    [JsonPropertyName("ConfigVersion")]
    public override int Version { get; set; } = 1;

    /// <summary>
    /// Master switch. When false the plugin transmits everything exactly like a
    /// vanilla server (no culling), which is useful for A/B testing.
    /// </summary>
    [JsonPropertyName("Enabled")]
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Visibility mode:
    ///   "los" - full occlusion: an enemy is only transmitted when the receiver
    ///           can actually trace a clear line to them (blocks wallhacks).
    ///           Requires a working trace backend; falls back to "fov" with a
    ///           warning if tracing is unavailable on the running build.
    ///   "fov" - transmit enemies in front of the receiver only. Cannot see
    ///           through walls conceptually but does NOT block wallhacks for
    ///           enemies in the view cone. Zero risk of hiding a visible enemy.
    ///   "off" - never cull (same as Enabled = false).
    /// </summary>
    [JsonPropertyName("Mode")]
    public string Mode { get; set; } = "los";

    /// <summary>
    /// Enemies closer than this (game units) are always transmitted. They are
    /// audible via footsteps and can round a corner in a single tick, so hiding
    /// them would be both pointless and unfair. 300u ≈ point-blank/close duel.
    /// </summary>
    [JsonPropertyName("AlwaysRevealRadius")]
    public float AlwaysRevealRadius { get; set; } = 300.0f;

    /// <summary>
    /// Half-angle (degrees) of the receiver's view cone used in "fov" mode and
    /// as a cheap early-out in "los" mode. 110 keeps peripheral targets visible
    /// and only culls enemies that are clearly behind the player.
    /// </summary>
    [JsonPropertyName("ViewConeHalfAngle")]
    public float ViewConeHalfAngle { get; set; } = 110.0f;

    /// <summary>
    /// After an enemy stops being visible, keep transmitting them for this many
    /// milliseconds. Prevents visual "pop" / flicker when an enemy briefly ducks
    /// behind cover, at the cost of a short window where a wallhack still works.
    /// </summary>
    [JsonPropertyName("VisibilityGraceMs")]
    public int VisibilityGraceMs { get; set; } = 200;

    /// <summary>
    /// After an enemy fires a weapon, force-reveal them for this many
    /// milliseconds. A firing player gives away their position through sound and
    /// tracers anyway, so this avoids an unfair information disadvantage.
    /// </summary>
    [JsonPropertyName("GunfireRevealMs")]
    public int GunfireRevealMs { get; set; } = 500;

    /// <summary>
    /// How often (milliseconds) an expensive line-of-sight trace is recomputed
    /// for a given viewer→target pair. Between recomputes the last result is
    /// reused. Lower = more responsive, higher = cheaper. One or two ticks
    /// (15–30ms) is a good balance on a 64-tick server.
    /// </summary>
    [JsonPropertyName("TraceCacheMs")]
    public int TraceCacheMs { get; set; } = 30;

    /// <summary>
    /// Teammates are shown on the radar/HUD in CS2 regardless, so they are
    /// transmitted normally by default.
    /// </summary>
    [JsonPropertyName("RevealTeammates")]
    public bool RevealTeammates { get; set; } = true;

    /// <summary>
    /// Dead players and free spectators legitimately see the whole map. Leave
    /// this true so demos, GOTV and casting are unaffected. Set false only if
    /// you specifically want to fog spectators too.
    /// </summary>
    [JsonPropertyName("RevealToSpectators")]
    public bool RevealToSpectators { get; set; } = true;

    /// <summary>
    /// Also strip the hidden player's weapon and wearable entities from the
    /// transmit set. Those carry their own origin and would otherwise leak the
    /// owner's position to a wallhack even when the pawn is culled.
    /// </summary>
    [JsonPropertyName("CullWeapons")]
    public bool CullWeapons { get; set; } = true;

    /// <summary>
    /// Skip culling work for bot receivers (bots have no client PC to protect).
    /// Purely a performance optimisation.
    /// </summary>
    [JsonPropertyName("IgnoreBotReceivers")]
    public bool IgnoreBotReceivers { get; set; } = true;

    /// <summary>
    /// Print per-tick culling counts to the server console. Debugging only —
    /// leave off in production.
    /// </summary>
    [JsonPropertyName("Debug")]
    public bool Debug { get; set; } = false;
}
