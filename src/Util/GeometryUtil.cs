using System;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Utils;

namespace CS2FogOfWar.Util;

/// <summary>
/// Small, allocation-free vector/angle helpers used by the visibility maths.
/// Everything is in Source engine units (1 unit ≈ 1.9 cm) and degrees.
/// </summary>
public static class GeometryUtil
{
    // Approximate CS2 eye heights above the pawn origin.
    public const float StandingEyeHeight = 64.0f;
    public const float CrouchingEyeHeight = 46.0f;

    private const float DegToRad = MathF.PI / 180.0f;

    /// <summary>Squared length — cheaper when you only need a comparison.</summary>
    public static float LengthSquared(this Vector v) => v.X * v.X + v.Y * v.Y + v.Z * v.Z;

    public static Vector Subtract(Vector a, Vector b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    public static Vector Add(Vector a, Vector b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    /// <summary>
    /// Unit forward vector for a set of Source view angles
    /// (X = pitch, Y = yaw, Z = roll, all in degrees).
    /// </summary>
    public static Vector ForwardFromAngles(QAngle angles)
    {
        float pitch = angles.X * DegToRad;
        float yaw = angles.Y * DegToRad;
        float cp = MathF.Cos(pitch);
        return new Vector(
            cp * MathF.Cos(yaw),
            cp * MathF.Sin(yaw),
            -MathF.Sin(pitch));
    }

    /// <summary>
    /// Angle in degrees between the receiver's facing direction and the
    /// direction from the receiver's eye to <paramref name="worldPoint"/>.
    /// 0° = dead ahead, 180° = directly behind.
    /// </summary>
    public static float AngleToPoint(Vector eye, Vector forward, Vector worldPoint)
    {
        Vector to = Subtract(worldPoint, eye);
        float lenSq = to.LengthSquared();
        if (lenSq < 1e-6f)
            return 0.0f;

        float invLen = 1.0f / MathF.Sqrt(lenSq);
        float dot = (to.X * forward.X + to.Y * forward.Y + to.Z * forward.Z) * invLen;
        dot = Math.Clamp(dot, -1.0f, 1.0f);
        return MathF.Acos(dot) / DegToRad;
    }

    /// <summary>
    /// Eye position for a player pawn: origin plus a stance-dependent height.
    /// Uses a height heuristic rather than camera services so it stays valid
    /// across CS2 updates.
    /// </summary>
    public static Vector EyePosition(CCSPlayerPawn pawn)
    {
        Vector origin = pawn.AbsOrigin ?? new Vector(0, 0, 0);
        bool ducking = (pawn.Flags & (uint)PlayerFlags.FL_DUCKING) != 0;
        float eyeHeight = ducking ? CrouchingEyeHeight : StandingEyeHeight;
        return new Vector(origin.X, origin.Y, origin.Z + eyeHeight);
    }

    /// <summary>
    /// A handful of sample points on a target pawn (feet, chest, head) so a
    /// line-of-sight test can succeed if any part of the body is exposed.
    /// </summary>
    public static void SampleBodyPoints(CCSPlayerPawn pawn, Span<Vector> buffer)
    {
        Vector origin = pawn.AbsOrigin ?? new Vector(0, 0, 0);
        bool ducking = (pawn.Flags & (uint)PlayerFlags.FL_DUCKING) != 0;
        float head = ducking ? CrouchingEyeHeight : StandingEyeHeight;

        buffer[0] = new Vector(origin.X, origin.Y, origin.Z + head);          // head
        buffer[1] = new Vector(origin.X, origin.Y, origin.Z + head * 0.55f);  // chest
        buffer[2] = new Vector(origin.X, origin.Y, origin.Z + 8.0f);          // feet
    }
}

/// <summary>Subset of engine pawn flags we care about.</summary>
[Flags]
public enum PlayerFlags : uint
{
    FL_DUCKING = 1 << 1,
}
