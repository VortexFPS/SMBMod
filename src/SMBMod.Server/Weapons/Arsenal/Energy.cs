using System.Numerics;
using SMBMod.Server.StatusEffects;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Weapons;

/// <summary>thunderbolt.qc: Quake's lightning gun. Fired under water it discharges every cell at once.</summary>
[Weapon]
public sealed class LightningGun : QuakeWeaponBase
{
    public const float Range = 1024f, DischargePerCell = 35f;

    public LightningGun() : base(QuakeWeaponId.Lightning)
    {
        Damage = 30f;
        Refire = 0.1f;
        AmmoCost = 1f;
    }

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        if (!fire)
        {
            // The beam keeps the gun busy for half a second after its last frame.
            if (c.Flag) c.AttackFinished = MathF.Max(c.AttackFinished, c.Time1 + 0.5f);
            c.Flag = false;
            return;
        }
        if (!c.Ready || !CanFire(c)) return;
        if (!c.Flag)
        {
            c.Flag = true;
            Qc.Sound(c.Actor, SoundChannel.WeaponAuto, "weapons/lstart.wav");
        }
        if (Discharged(c, DischargePerCell)) return;
        if (Qc.Time >= c.Time2)
        {
            c.Time2 = Qc.Time + 0.6f;
            Qc.FireSound(c.Actor, "weapons/lhit.wav");
        }
        c.Time1 = Qc.Time;
        c.Prepare(Refire);
        Pay(c);
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v);
        Vector3 end = Qc.Trace(org, org + v.F * Range, c.Actor).EndPos;
        Qc.Lightning(org, end);
        Qc.LightningDamage(org, end + v.F * 4f, c.Actor, c.Actor, Damage, DeathType);
    }

    /// <summary>In water all the ammunition goes off around the player, and hurts them too.</summary>
    internal static bool Discharged(WeaponContext c, float perCell)
    {
        Entity actor = c.Actor;
        if (actor.WaterLevel <= 1) return false;
        QuakeWeaponBase weapon = QuakeWeaponRegistry.Get(c.Weapon)!;
        float cells = Qc.Ammo(actor, weapon.Def.Ammo);
        Qc.SetAmmo(actor, weapon.Def.Ammo, 0f);
        c.Flag = false;
        c.AttackFinished = MathF.Max(c.AttackFinished, Qc.Time + 0.5f);
        Qc.RadiusDamage(actor, actor, perCell * cells, DeathTypes.WithHitType(weapon.DeathType, QuakeDamageRules.Discharge));
        return true;
    }
}

/// <summary>super_lightning.qc: bolts that bounce off metal and walls.</summary>
[Weapon]
public sealed class SuperLightning : QuakeWeaponBase
{
    public SuperLightning() : base(QuakeWeaponId.Lightme)
    {
        Damage = 16f;
        Refire = 0.1f;
        AmmoCost = 1f;
        Speed = 2000f;
    }

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        if (fire && c.Ready && HasAmmo(c) && LightningGun.Discharged(c, LightningGun.DischargePerCell)) return;
        base.Think(c, fire, alt);
    }

    protected override void Fire(WeaponContext c)
    {
        Qc.Punch(c.Actor, -2f);
        if (++c.Count % 2 == 0) Qc.Sound(c.Actor, SoundChannel.Auto, "weapons/light2/lgstart1.wav");
        else
        {
            float r = Qc.Random();
            Qc.FireSound(c.Actor, r <= 0.3f ? "weapons/light2/lgstart2.wav" : r <= 0.6f ? "weapons/light2/lgstart3.wav" : "weapons/light2/lgstart1.wav");
        }
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v);
        QuakeProjectileManager.Launch(new Shot(c.Actor, Id, org, Qc.Aim(c.Actor, v, org, Speed) * Speed)
        {
            ClassName = "lightme", Model = c.Count % 2 == 0 ? "progs/bolt.mdl" : "progs/bolt2.mdl", Damage = Damage, Touch = Touched,
        });
    }

    private static void Touched(Entity p, Entity other)
    {
        SmbState s = p.Smb();
        bool metal = (other.Smb().Traits & TargetTraits.Metal) != 0;
        if (Qc.Damageable(other) && !metal && Qc.ValidTarget(other, p.Owner))
        {
            bool being = Qc.IsPlayer(other) || Qc.IsMonster(other);
            if (being)
            {
                Qc.Blood(other, p.Origin, p.Velocity, 1000f);
                // With quad damage a nearly dead target is burnt up by the lightning (gibhim).
                if (Qc.HasEffect(p.Owner, QuakeStatusEffectId.Quad) && Qc.Health(other) <= s.Dmg * 4f) other.Smb().ElectrocutedUntil = Qc.Time + 1.6f;
            }
            QuakeProjectileManager.HitDirect(p, other, s.Dmg);
            Qc.Remove(p);
            return;
        }
        if (Qc.IsMonster(other)) QuakeProjectileManager.HitDirect(p, other, s.Dmg);
        if (s.Pos1 != Vector3.Zero) return; // already bouncing
        s.Pos1 = Vector3.One;
        p.MoveType = MoveType.Bounce;
        Qc.ThinkIn(p, 0.1f, Rebound);
    }

    private static void Rebound(Entity p)
    {
        SmbState s = p.Smb();
        s.Pos1 = Vector3.Zero;
        Qc.HitSound(p, "weapons/light2/lghit.wav");
        p.Velocity = QMath.Normalize(p.Velocity) * 1000f;
        p.MoveType = MoveType.FlyMissile;
        p.Angles = QMath.VecToAngles(p.Velocity);
        if (++s.Cnt >= 5f) { Qc.Remove(p); return; }
        int contents = Qc.Contents(p.Origin);
        float splash = (contents & Qc.ContentsWater) != 0 ? 200f : (contents & Qc.ContentsSlime) != 0 ? 150f : (contents & Qc.ContentsLava) != 0 ? 100f : 0f;
        if (splash > 0f)
        {
            Qc.SoundAt(p.Origin, splash == 200f ? "weapons/light2/lgdis1.wav" : splash == 150f ? "weapons/light2/lgdis2.wav" : "weapons/light2/lgdis3.wav");
            Qc.RadiusDamage(p, p.Owner, splash, s.DeathType);
            Qc.Remove(p);
            return;
        }
        Qc.RemoveAfter(p, 0.4f);
    }
}

/// <summary>laser_cannon.qc: lasers that ricochet.</summary>
[Weapon]
public sealed class LaserCannon : QuakeWeaponBase
{
    public LaserCannon() : base(QuakeWeaponId.LaserCannon)
    {
        Damage = 18f;
        Refire = 0.2f;
        AmmoCost = 1f;
        Speed = 1000f;
        Kick = -1f;
        FireSound = "hipweap/laserg.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v) + QMath.Normalize(new Vector3(v.F.X, v.F.Y, 0f)) * 12f;
        Vector3 dir = Qc.Aim(c.Actor, v, org, Speed);
        if (c.Count++ % 2 == 0)
        {
            foreach (float side in (ReadOnlySpan<float>)[4.242f, -4.242f])
                QuakeProjectileManager.RicochetLaser(c.Actor, Id, org + v.R * side - v.U * 4.242f, dir, Damage, Speed);
        }
        else QuakeProjectileManager.RicochetLaser(c.Actor, Id, org + v.U * 6f, dir, Qc.Random() < 0.1f ? 25f : Damage, Speed);
    }
}

/// <summary>plasma_gun.qc: a ball that jumps to everything near where it lands. Discharges under water like lightning.</summary>
[Weapon]
public sealed class PlasmaGun : QuakeWeaponBase
{
    public PlasmaGun() : base(QuakeWeaponId.PlasmaGun)
    {
        Damage = 80f;
        Splash = 70f;
        Refire = 1f;
        AmmoCost = 1f;
        Speed = 1250f;
        Kick = -2f;
    }

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        if (fire && c.Ready && HasAmmo(c) && LightningGun.Discharged(c, LightningGun.DischargePerCell)) return;
        base.Think(c, fire, alt);
    }

    protected override void Fire(WeaponContext c)
    {
        Qc.FireSound(c.Actor, "plasma/fire.wav", 0.5f);
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v) + v.F * 24f - v.U * 10f;
        Launch(c.Actor, Id, org, Qc.Aim(c.Actor, v, org, Speed));
    }

    /// <summary>Slow for a tenth of a second, then at full speed.</summary>
    internal static Entity Launch(Entity owner, QuakeWeaponId weapon, Vector3 org, Vector3 dir)
    {
        Entity p = QuakeProjectileManager.Launch(new Shot(owner, weapon, org, dir * 600f)
        {
            ClassName = "plasma", Look = QuakeProjectileId.Plasma, Spin = new Vector3(300f), Touch = Touched, Damage = 80f,
        });
        Qc.ThinkIn(p, 0.1f, self =>
        {
            self.Velocity = QMath.Normalize(self.Velocity) * 1250f;
            Qc.RemoveAfter(self, 5f);
        });
        return p;
    }

    private static void Touched(Entity p, Entity other)
    {
        bool monster = Qc.IsMonster(p.Owner);
        Qc.SoundAt(p.Origin, "plasma/explode.wav");
        if (Qc.Damageable(other))
        {
            float damage = monster ? 30f : p.Smb().Dmg + Qc.Random() * 20f;
            if (Qc.ResistsExplosions(other)) damage *= 0.5f;
            QuakeProjectileManager.HitDirect(p, other, damage, QuakeAmmo.Cells);
        }
        Qc.RadiusDamage(p, p.Owner, monster ? 20f : 70f, p.Smb().DeathType, other);
        Qc.Effect(QuakeEffectId.TePlasmabig, p.Origin);
        if (Qc.IsPlayer(p.Owner) && (other.Smb().Traits & TargetTraits.ReflectsPlasma) != 0)
        {
            Vector3 dir = Qc.Random() < 0.2f ? p.Owner!.Origin - p.Origin : Qc.RandomVec();
            Launch(other, p.Smb().Weapon, p.Origin, QMath.Normalize(dir));
        }
        else if (Qc.IsPlayer(p.Owner)) QuakeProjectileManager.Arc(p, 320f, 50f, 5, true, true, "weapons/lhit.wav");
        Qc.Remove(p);
    }
}

/// <summary>bfg.qc.</summary>
[Weapon]
public sealed class Bfg : QuakeWeaponBase
{
    public Bfg() : base(QuakeWeaponId.Bfg)
    {
        Damage = 250f;
        Splash = 320f;
        Refire = 2f;
        AmmoCost = 10f;
        Speed = 500f;
    }

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        if (!fire || !c.Ready || !CanFire(c)) return;
        c.Prepare(Refire);
        Qc.FireSound(c.Actor, "weapons/bfgcharge.wav");
        c.After(0.5f, () => Release(c));
    }

    private void Release(WeaponContext c)
    {
        if (!HasAmmo(c)) return;
        Pay(c);
        Qc.FireSound(c.Actor, "weapons/bfgfire.wav");
        Qc.Punch(c.Actor, -4f);
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v);
        Entity ball = QuakeProjectileManager.Launch(new Shot(c.Actor, Id, org, Qc.Aim(c.Actor, v, org, Speed) * Speed)
        {
            ClassName = "plasma", Look = QuakeProjectileId.Bfg, Life = 16f, Damage = Damage, Spin = new Vector3(300f), Touch = Touched,
        });
        QuakeProjectileManager.Every(ball, 0.2f, p =>
        {
            if (!Qc.InLiquid(p.Origin)) { QuakeProjectileManager.Arc(p, 300f, 25f, 3); return; }
            Qc.RadiusDamage(p, p.Owner, 120f, p.Smb().DeathType);
            Qc.Remove(p);
        }, null, 0.01f);
    }

    private void Touched(Entity p, Entity other)
    {
        bool monster = Qc.IsMonster(p.Owner);
        Qc.SoundAt(p.Origin, "weapons/bfgexplode.wav");
        if (Qc.Damageable(other)) QuakeProjectileManager.HitDirect(p, other, monster ? 60f : Damage + Qc.Random() * 20f);
        Qc.RadiusDamage(p, p.Owner, monster ? 50f : Splash, p.Smb().DeathType, other);
        Api.Entities.SetOrigin(p, p.Origin - QMath.Normalize(p.Velocity) * 8f);
        Qc.Effect(QuakeEffectId.ExplosionBig, p.Origin);
        if (Qc.IsPlayer(p.Owner)) QuakeProjectileManager.Arc(p, 500f, 50f, int.MaxValue, false, true);
        Qc.Remove(p);
    }
}

/// <summary>railgun.qc: goes through up to six targets, losing a sixth of its damage at each.</summary>
[Weapon]
public sealed class Railgun : QuakeWeaponBase
{
    public const int Pierces = 5;

    public Railgun() : base(QuakeWeaponId.Railgun)
    {
        Damage = 200f;
        Refire = 1.5f;
        AmmoCost = 10f;
        Kick = -4f;
        FireSound = "weapons/rail2.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.Eye - v.U * 12f + v.R * 8f;
        org = Qc.Trace(org, org + v.F * 32f, c.Actor).EndPos;
        Vector3 dir = Qc.Aim(c.Actor, v, org, 4000f), from = org, end = org;
        Qc.Effect(QuakeEffectId.RailgunMuzzleflash, org, dir);
        List<(Entity Target, Solid Was)> through = [];
        for (int hits = 0; hits <= Pierces; hits++)
        {
            TraceResult t = Qc.Trace(from, org + dir * 4000f, c.Actor);
            end = t.EndPos;
            if (!Qc.Hit(t) || t.Ent is not { } e || !Qc.Damageable(e)) break;
            Qc.Blood(e, end, dir * 100f, Damage);
            float damage = MathF.Floor(Damage * (1f - hits / 6f));
            if (Qc.IsPlayer(e)) e.Velocity.Z += damage * 2f;
            Qc.Damage(e, c.Actor, c.Actor, damage, DeathType);
            if (e.IsFreed) continue;
            if (e.Solid == Solid.Bsp) break;
            // Out of the way for the rest of the shot.
            through.Add((e, e.Solid));
            e.Solid = Solid.Not;
            from = end;
        }
        foreach ((Entity e, Solid was) in through)
            if (!e.IsFreed && Qc.IsAlive(e)) e.Solid = was;
        Qc.Lightning(org, end);
    }
}

/// <summary>shock_gun.qc.</summary>
[Weapon]
public sealed class ShockGun : QuakeWeaponBase
{
    public ShockGun() : base(QuakeWeaponId.ShockGun)
    {
        Damage = 10f;
        Refire = 0.15f;
        AmmoCost = 1f;
        Speed = 1000f;
        Kick = -2f;
        FireSound = "weapons/dsplasma.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v) + v.F * 8f;
        Vector3 velocity = Qc.Aim(c.Actor, v, org, Speed) * Speed + v.R * (Qc.Crandom() * 50f) + v.U * (Qc.Crandom() * 50f);
        Entity ball = QuakeProjectileManager.Launch(new Shot(c.Actor, Id, org, velocity)
        {
            ClassName = "plasma", Look = QuakeProjectileId.ShockgunPlasma, Damage = Damage, Spin = new Vector3(300f),
            Touch = (p, other) =>
            {
                Qc.SoundAt(p.Origin, "weapons/dsfirxpl.wav");
                if (Qc.Damageable(other))
                {
                    float damage = Qc.IsUndead(other) && Qc.Random() < 0.5f ? 1000f : p.Smb().Dmg + Qc.Random() * 50f;
                    QuakeProjectileManager.HitDirect(p, other, damage, QuakeAmmo.Cells);
                }
                Qc.Effect(QuakeEffectId.TePlasmabig, p.Origin);
                Qc.Remove(p);
            },
        });
        QuakeProjectileManager.Every(ball, 0.05f, p =>
        {
            if (!Qc.InLiquid(p.Origin)) return;
            Qc.SoundAt(p.Origin, "enforcer/enfstop.wav");
            Qc.RadiusDamage(p, p.Owner, 60f, DeathTypes.WithHitType(p.Smb().DeathType, QuakeDamageRules.Discharge));
            Qc.Remove(p);
        }, null, 0.001f);
    }
}

/// <summary>smg.qc: no ammunition.</summary>
public sealed class Smg : QuakeWeaponBase
{
    public Smg() : base(QuakeWeaponId.Smg)
    {
        Damage = 15f;
        Refire = 0.1f;
        Speed = 4000f;
        Kick = -2f;
        FireSound = "weapons/hplasma.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v) + v.R * (c.Count++ % 2 == 0 ? 5f : -5f);
        QuakeProjectileManager.Spike(c.Actor, Id, org, Qc.Aim(c.Actor, v, org, Speed), Damage, Speed, "smg_bolt", QuakeProjectileId.Smg);
    }
}

/// <summary>pewpew.qc: a hand that shoots. The other button points at something for the team.</summary>
public sealed class Pewpew : QuakeWeaponBase
{
    /// <summary>Raised when a player points: who, and where.</summary>
    public static event Action<Entity, Vector3>? Pinged;

    public Pewpew() : base(QuakeWeaponId.Pewpew)
    {
        Damage = 25f;
        Speed = 1000f;
        Kick = -2f;
    }

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        base.Think(c, fire, alt);
        if (!alt || Qc.Time < c.Time2) return;
        c.Time2 = Qc.Time + 0.2f;
        if (c.AltHeld) return;
        Qc.Sound(c.Actor, SoundChannel.WeaponAuto, "weapons/pewpew_load.wav");
        Pinged?.Invoke(c.Actor, Qc.Trace(c.Eye, c.Eye + c.View.F * 8192f, c.Actor).EndPos);
    }

    protected override void Fire(WeaponContext c)
    {
        Qc.FireSound(c.Actor, Qc.Pick("weapons/pewpew{0}.wav", 3));
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v) + v.R * 7f;
        QuakeProjectileManager.Launch(new Shot(c.Actor, Id, org, Qc.Aim(c.Actor, v, org, Speed) * Speed)
        {
            ClassName = "laser", Look = QuakeProjectileId.Laser, Damage = Damage, Touch = static (p, other) =>
            {
                Qc.SoundAt(p.Origin, "enforcer/enfstop.wav");
                if (Qc.Damageable(other))
                {
                    Qc.Blood(other, p.Origin, p.Velocity, p.Smb().Dmg);
                    QuakeProjectileManager.HitDirect(p, other, p.Smb().Dmg, QuakeAmmo.Cells);
                }
                else Qc.Gunshot(p.Origin);
                Qc.Remove(p);
            },
        });
    }
}

/// <summary>shadowbeam.qc: a beam that reflects off walls and goes through everyone.</summary>
public sealed class Shadowbeam : QuakeWeaponBase
{
    public const float Length = 1225f;

    public Shadowbeam() : base(QuakeWeaponId.Shadowbeam)
    {
        Damage = 60f;
        Refire = 0.25f;
        ManaCost = 7f;
        FireSound = "weapons/shadowbeam_fire.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v), dir = Qc.Aim(c.Actor, v, org, Length);
        float left = Length, damage = Damage;
        HashSet<Entity> hit = [c.Actor];
        for (int bounce = 0; bounce < 64 && left > 0f; bounce++)
        {
            TraceResult wall = Qc.Trace(org, org + dir * left, c.Actor, MoveFilter.NoMonsters);
            foreach (Entity it in Along(org, wall.EndPos, hit))
            {
                hit.Add(it);
                Qc.Blood(it, Qc.Center(it), dir * 50f, damage);
                Qc.Damage(it, c.Actor, c.Actor, damage, DeathType);
                damage = MathF.Floor(damage * 0.9f);
            }
            Qc.Effect(QuakeEffectId.TrShadowbeam, org, wall.EndPos - org);
            left -= (wall.EndPos - org).Length();
            if (!Qc.Hit(wall) || wall.PlaneNormal == Vector3.Zero || Qc.InSky(wall.EndPos + dir)) return;
            dir = Vector3.Normalize(Vector3.Reflect(dir, wall.PlaneNormal));
            org = wall.EndPos + dir * 0.125f;
        }
    }

    /// <summary>Everyone the segment passes through, nearest first.</summary>
    internal static List<Entity> Along(Vector3 from, Vector3 to, HashSet<Entity> skip)
    {
        List<Entity> near = [], through = [];
        Api.Entities.FindInBox(Vector3.Min(from, to), Vector3.Max(from, to), near);
        foreach (Entity e in near)
            if (!skip.Contains(e) && Qc.Damageable(e) && e.Solid is not (Solid.Not or Solid.Trigger) && Crosses(from, to, e)) through.Add(e);
        through.Sort((a, b) => (Qc.Center(a) - from).LengthSquared().CompareTo((Qc.Center(b) - from).LengthSquared()));
        return through;
    }

    private static bool Crosses(Vector3 from, Vector3 to, Entity e)
    {
        float enter = 0f, leave = 1f;
        Vector3 way = to - from;
        for (int axis = 0; axis < 3; axis++)
        {
            if (MathF.Abs(way[axis]) < 0.0001f)
            {
                if (from[axis] < e.AbsMin[axis] || from[axis] > e.AbsMax[axis]) return false;
                continue;
            }
            float a = (e.AbsMin[axis] - from[axis]) / way[axis], b = (e.AbsMax[axis] - from[axis]) / way[axis];
            enter = MathF.Max(enter, MathF.Min(a, b));
            leave = MathF.Min(leave, MathF.Max(a, b));
        }
        return enter <= leave;
    }
}
