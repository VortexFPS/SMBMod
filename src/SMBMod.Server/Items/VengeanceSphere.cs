using System.Numerics;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Items;

/// <summary>The spheres of server/rogue/sphere.qc: they circle their owner and throw themselves at enemies.</summary>
public static class VengeanceSphere
{
    public const string ClassName = "Vengeance", DeathType = "sphere";
    public const float Life = 30f, Damage = 150f, Range = 700f;
    private const float Step = 0.1f, OrbitRadius = 16f, ChaseSpeed = 650f;
    private static readonly Vector3 Above = new(0f, 0f, 48f);
    private static readonly Vector3[] Corners = [Vector3.UnitX, Vector3.UnitY, -Vector3.UnitX, -Vector3.UnitY];

    public static Entity Spawn(Entity owner, Vector3 origin)
    {
        Entity e = Qc.Spawn(ClassName, origin, owner);
        SmbState s = e.Smb();
        s.Delay = Qc.Time + Life;
        s.ClipGroup = owner.Smb().ClipGroup;
        s.DeathType = DeathType;
        e.MoveType = MoveType.FlyMissile;
        e.AVelocity = new Vector3(40f);
        Api.Entities.SetModel(e, "progs/sphere.mdl");
        Api.Entities.SetSize(e, Vector3.Zero, Vector3.Zero);
        Qc.ThinkIn(e, Step + Qc.Random(), Circle);
        return e;
    }

    private static void Circle(Entity e)
    {
        SmbState s = e.Smb();
        if (Qc.Time > s.Delay || e.Owner is not { IsFreed: false } owner || Qc.Health(owner) < 1f) { Qc.Remove(e); return; }
        if (s.ShieldSoundTime < Qc.Time)
        {
            Qc.Sound(e, SoundChannel.WeaponSingle, "sphere/sphere.wav");
            s.ShieldSoundTime = Qc.Time + 4f;
        }
        SmbState mine = owner.Smb();
        if (Qc.Time > mine.NextSphereStrike)
        {
            if (Qc.NearbyTarget(e, owner, Range, Qc.View(owner).F) is { } target)
            {
                mine.NextSphereStrike = Qc.Time + 3f;
                e.Enemy = target;
                e.Solid = Solid.Trigger;
                e.Touch = Impact;
                Chase(e);
                return;
            }
            mine.NextSphereStrike = Qc.Time + 1f;
        }

        // Cnt is the corner of the orbit it is heading for.
        Vector3 to = owner.Origin + Above + Corners[(int)s.Cnt] * OrbitRadius;
        if (Qc.Trace(e.Origin, to, e, MoveFilter.NoMonsters).Fraction < 1f)
        {
            Api.Entities.SetOrigin(e, owner.Origin + Above);
            Advance(s);
        }
        Vector3 way = to - e.Origin;
        float distance = way.Length();
        if (distance < 8f) Advance(s);
        e.Velocity = QMath.Normalize(way) * (distance < 50f ? 150f : 500f);
        Qc.ThinkIn(e, Step, Circle);
    }

    private static void Advance(SmbState s) => s.Cnt = (s.Cnt + 1f) % Corners.Length;

    private static void Chase(Entity e)
    {
        if (e.Enemy is not { IsFreed: false } enemy || Qc.Health(enemy) < 1f || e.Owner is not { IsFreed: false }) { Qc.Remove(e); return; }
        e.Velocity = QMath.Normalize(enemy.Origin + enemy.ViewOfs - e.Origin) * ChaseSpeed;
        Qc.ThinkIn(e, Step, Chase);
    }

    private static void Impact(Entity e, Entity other)
    {
        if (e.IsFreed || other == e.Owner || other.Solid is Solid.Not or Solid.Trigger) return;
        e.Touch = null;
        if (Qc.Health(other) > 0f) Qc.Damage(other, e, e.Owner, Damage, DeathType);
        Qc.RadiusDamage(e, e.Owner, Damage, DeathType, other);
        Qc.Explosion(e.Origin - QMath.Normalize(e.Velocity) * 8f);
        Qc.Remove(e);
    }
}
