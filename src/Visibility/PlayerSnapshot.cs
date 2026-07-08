using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Utils;
using CS2FogOfWar.Util;

namespace CS2FogOfWar.Visibility;

/// <summary>
/// Immutable, cheap-to-copy snapshot of a player's spatial state, computed once
/// per CheckTransmit pass so the inner viewer×target loop never re-reads pawn
/// memory. Only alive players get a full snapshot.
/// </summary>
public readonly struct PlayerSnapshot
{
    public readonly int Slot;
    public readonly int PawnIndex;
    public readonly CsTeam Team;
    public readonly bool Alive;
    public readonly Vector Origin;
    public readonly Vector Eye;
    public readonly Vector Forward;
    public readonly CCSPlayerPawn? Pawn;

    private PlayerSnapshot(int slot, int pawnIndex, CsTeam team, bool alive,
        Vector origin, Vector eye, Vector forward, CCSPlayerPawn? pawn)
    {
        Slot = slot;
        PawnIndex = pawnIndex;
        Team = team;
        Alive = alive;
        Origin = origin;
        Eye = eye;
        Forward = forward;
        Pawn = pawn;
    }

    public static PlayerSnapshot Dead(int slot, CsTeam team)
        => new(slot, -1, team, false, new Vector(0, 0, 0), new Vector(0, 0, 0), new Vector(0, 0, 0), null);

    public static PlayerSnapshot FromPawn(int slot, CsTeam team, CCSPlayerPawn pawn)
    {
        Vector origin = pawn.AbsOrigin ?? new Vector(0, 0, 0);
        Vector eye = GeometryUtil.EyePosition(pawn);
        Vector forward = GeometryUtil.ForwardFromAngles(pawn.EyeAngles);
        return new PlayerSnapshot(slot, (int)pawn.Index, team, true, origin, eye, forward, pawn);
    }
}
