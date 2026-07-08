using System;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Utils;
using CS2FogOfWar.Config;
using CS2FogOfWar.Visibility;
using Microsoft.Extensions.Logging;

namespace CS2FogOfWar;

/// <summary>
/// CS2 Fog of War — a server-side anti-wallhack transmit filter.
///
/// The Source 2 server decides, every tick, which entities to send to each
/// connected client (the "CheckTransmit" step). Normally every enemy inside the
/// coarse PVS is sent, which is exactly what wallhacks read to draw players
/// through walls. This plugin tightens that decision: enemies a player cannot
/// legitimately see (out of view AND with no line of sight, not recently heard
/// firing, not close by) are removed from that player's transmit set. Their
/// position never reaches the client, so there is nothing for a cheat to reveal.
///
/// As a side effect it also cuts the amount of entity data sent per tick, which
/// can help client frame rates on busy servers.
/// </summary>
public sealed class FogOfWarPlugin : BasePlugin, IPluginConfig<FogOfWarConfig>
{
    public override string ModuleName => "CS2 Fog of War";
    public override string ModuleVersion => "0.1.0";
    public override string ModuleAuthor => "CS2-AVR";
    public override string ModuleDescription =>
        "Server-side occlusion culling: stops hidden enemy positions being sent to clients to defeat wallhacks.";

    public FogOfWarConfig Config { get; set; } = new();

    private readonly VisibilityState _state = new();
    private ITraceService _trace = new NullTraceService();
    private VisibilityCalculator? _calculator;

    private readonly PlayerSnapshot[] _snapshots = new PlayerSnapshot[VisibilityState.MaxSlots];
    private readonly bool[] _present = new bool[VisibilityState.MaxSlots];

    public void OnConfigParsed(FogOfWarConfig config)
    {
        Config = config;
        RebuildPipeline();
    }

    public override void Load(bool hotReload)
    {
        RebuildPipeline();

        RegisterListener<Listeners.CheckTransmit>(OnCheckTransmit);
        AddCommand("css_fow", "Show Fog of War status", OnStatusCommand);

        Logger.LogInformation(
            "CS2 Fog of War loaded — mode '{Mode}' (effective '{Effective}', trace backend {Trace}).",
            Config.Mode, _calculator?.EffectiveMode, _trace.IsAvailable ? "available" : "unavailable");

        if (_calculator?.EffectiveMode == VisibilityCalculator.Mode.Fov &&
            Config.Mode.Equals("los", StringComparison.OrdinalIgnoreCase))
        {
            Logger.LogWarning(
                "Configured for 'los' but no trace backend is wired — running in view-cone mode. " +
                "See docs/BUILDING.md to enable full occlusion.");
        }
    }

    private void RebuildPipeline()
    {
        var backend = TraceBackends.TryCreate();
        _trace = backend is null ? new NullTraceService() : new EngineTraceService(backend);
        _calculator = new VisibilityCalculator(Config, _trace, _state);
    }

    // ---- Events ---------------------------------------------------------

    [GameEventHandler]
    public HookResult OnWeaponFire(EventWeaponFire ev, GameEventInfo _)
    {
        CCSPlayerController? shooter = ev.Userid;
        if (shooter is { IsValid: true } && InRange(shooter.Slot))
            _state.MarkFired(shooter.Slot, NowMs());
        return HookResult.Continue;
    }

    [GameEventHandler]
    public HookResult OnPlayerDisconnect(EventPlayerDisconnect ev, GameEventInfo _)
    {
        CCSPlayerController? player = ev.Userid;
        if (player is { IsValid: true } && InRange(player.Slot))
            _state.ResetSlot(player.Slot);
        return HookResult.Continue;
    }

    // ---- The transmit filter -------------------------------------------

    private void OnCheckTransmit(CCheckTransmitInfoList infoList)
    {
        if (!Config.Enabled || _calculator is null || _calculator.EffectiveMode == VisibilityCalculator.Mode.Off)
            return;

        long now = NowMs();
        BuildSnapshots();

        int culled = 0;

        foreach ((CCheckTransmitInfo info, CCSPlayerController? receiver) in infoList)
        {
            if (receiver is not { IsValid: true })
                continue;

            int viewerSlot = receiver.Slot;
            if (!InRange(viewerSlot) || !_present[viewerSlot])
                continue;

            if (Config.IgnoreBotReceivers && receiver.IsBot)
                continue;

            ref readonly PlayerSnapshot viewer = ref _snapshots[viewerSlot];

            for (int t = 0; t < VisibilityState.MaxSlots; t++)
            {
                if (t == viewerSlot || !_present[t])
                    continue;

                ref readonly PlayerSnapshot target = ref _snapshots[t];
                if (!target.Alive || target.Pawn is null)
                    continue;

                if (_calculator.ShouldTransmit(in viewer, in target, now))
                    continue;

                info.TransmitEntities.Remove(target.Pawn);
                if (Config.CullWeapons)
                    RemoveWeapons(info, target.Pawn);
                culled++;
            }
        }

        if (Config.Debug && culled > 0)
            Logger.LogInformation("CheckTransmit: culled {Count} hidden player entities.", culled);
    }

    private void BuildSnapshots()
    {
        Array.Clear(_present, 0, _present.Length);

        foreach (CCSPlayerController controller in Utilities.GetPlayers())
        {
            if (controller is not { IsValid: true })
                continue;

            int slot = controller.Slot;
            if (!InRange(slot))
                continue;

            var team = (CsTeam)controller.TeamNum;
            CCSPlayerPawn? pawn = controller.PlayerPawn?.Value;

            if (controller.PawnIsAlive && pawn is { IsValid: true } && pawn.AbsOrigin is not null)
                _snapshots[slot] = PlayerSnapshot.FromPawn(slot, team, pawn);
            else
                _snapshots[slot] = PlayerSnapshot.Dead(slot, team);

            _present[slot] = true;
        }
    }

    private static void RemoveWeapons(CCheckTransmitInfo info, CCSPlayerPawn pawn)
    {
        var weaponServices = pawn.WeaponServices;
        if (weaponServices is null)
            return;

        foreach (var handle in weaponServices.MyWeapons)
        {
            var weapon = handle.Value;
            if (weapon is { IsValid: true })
                info.TransmitEntities.Remove(weapon);
        }
    }

    // ---- Command --------------------------------------------------------

    private void OnStatusCommand(CCSPlayerController? player, CommandInfo command)
    {
        string msg =
            $"[Fog of War] enabled={Config.Enabled} mode={Config.Mode} " +
            $"effective={_calculator?.EffectiveMode} trace={( _trace.IsAvailable ? "on" : "off")}";
        command.ReplyToCommand(msg);
    }

    // ---- Helpers --------------------------------------------------------

    private static bool InRange(int slot) => slot >= 0 && slot < VisibilityState.MaxSlots;

    private static long NowMs() => (long)(Server.CurrentTime * 1000.0);
}
