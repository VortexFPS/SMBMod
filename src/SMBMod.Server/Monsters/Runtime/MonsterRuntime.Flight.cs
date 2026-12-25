using System.Numerics;
using SMBMod.Server.Weapons;
using VortexArena.Common.Framework;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Monsters;

/// <summary>
/// Two rules of the Quake engine for shots that the host does not have: a shot that starts inside something hits it, and
/// things of one clip group (the parts of one monster, the monsters of a horde) do not stop each other's shots.
/// </summary>
internal static partial class MonsterRuntime
{
    /// <summary>A missile is this much fatter on every side against monsters.</summary>
    private const float MissileGrowth = 15f;

    [MapState] private static List<(Ent Shot, Vector3 From)> _launched = [];

    internal static bool SameClipgroup(Ent a, Ent b) => a.Clipgroup is { } group && Equals(group, b.Clipgroup);

    private static void Launched(Ent shot) => _launched.Add((shot, shot.Origin));

    /// <summary>Lets the shots fired since the last call hit what their muzzle was already inside.</summary>
    internal static void HitAtMuzzle()
    {
        if (_launched.Count == 0) return;
        List<(Ent Shot, Vector3 From)> launched = _launched;
        _launched = [];
        List<Entity> near = [];
        foreach ((Ent shot, Vector3 from) in launched)
        {
            if (shot.HostOrNull is not { IsFreed: false, Touch: { } touch } host || host.Solid < Solid.BBox || host.Velocity == Vector3.Zero) continue;
            near.Clear();
            Vector3 grown = new(MissileGrowth);
            Api.Entities.FindInBox(from + host.Mins - grown, from + host.Maxs + grown, near);
            Entity? hit = near.Find(it => Holds(shot, host, from, it));
            if (hit is null) continue;
            SetOrigin(shot, from);
            touch(host, hit);
        }
    }

    private static bool Holds(Ent shot, Entity host, Vector3 from, Entity it)
    {
        if (it == host || it.IsFreed || it == host.Owner || it.Owner == host || it.Solid is not (Solid.BBox or Solid.SlideBox)) return false;
        Ent target = Ent.Of(it);
        if (target.Takedamage == 0 || target == shot.Realowner || it.Smb().IsProjectile || SameClipgroup(shot, target)) return false;
        bool monster = IsMonster(target);
        // Beside or behind the muzzle: the growth alone would hit a neighbour the shot is not aimed at.
        if (monster && Vector3.Dot(CenterOf(it) - from, host.Velocity) <= 0f) return false;
        Vector3 grown = new(monster && host.MoveType == MoveType.FlyMissile ? MissileGrowth : 0f);
        Vector3 low = it.Origin + it.Mins - host.Maxs - grown, high = it.Origin + it.Maxs - host.Mins + grown;
        return from.X > low.X && from.Y > low.Y && from.Z > low.Z && from.X < high.X && from.Y < high.Y && from.Z < high.Z;
    }

    private static Vector3 CenterOf(Entity e) => e.Origin + (e.Mins + e.Maxs) * 0.5f;

    /// <summary>Moves a shot out of the far side of something of its own clip group, unless a wall is in between.</summary>
    internal static void PassThrough(Ent shot, Ent other)
    {
        Entity host = shot.Host, it = other.Host;
        if (host.Velocity == Vector3.Zero) return;
        Vector3 dir = Vector3.Normalize(host.Velocity), org = host.Origin;
        Vector3 low = it.Origin + it.Mins - host.Maxs - new Vector3(MissileGrowth), high = it.Origin + it.Maxs - host.Mins + new Vector3(MissileGrowth);
        float way = MathF.Min(Exit(org.X, dir.X, low.X, high.X), MathF.Min(Exit(org.Y, dir.Y, low.Y, high.Y), Exit(org.Z, dir.Z, low.Z, high.Z)));
        if (!float.IsFinite(way) || way < 0f) way = 0f;
        TraceResult path = Api.Trace.Trace(org, host.Mins, host.Maxs, org + dir * (way + 1f), MoveFilter.NoMonsters, host);
        SetOrigin(shot, path.EndPos);
    }

    private static float Exit(float at, float dir, float low, float high)
        => MathF.Abs(dir) < 1e-6f ? float.PositiveInfinity : ((dir > 0f ? high : low) - at) / dir;
}
