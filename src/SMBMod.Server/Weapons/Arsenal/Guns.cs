using System.Numerics;
using SMBMod.Server.StatusEffects;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Weapons;

/// <summary>shotgun.qc.</summary>
[Weapon]
public sealed class Shotgun : QuakeWeaponBase
{
    public const int Pellets = 6;

    public Shotgun() : base(QuakeWeaponId.Shotgun)
    {
        Damage = 4f;
        AmmoCost = 1f;
        Speed = 2000f;
        Kick = -2f;
        FireSound = "weapons/guncock.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v);
        QuakeProjectileManager.Bullets(c, Id, Pellets, Damage, org, Qc.Aim(c.Actor, v, org, 100000f), 0.04f, 0.04f);
    }
}

/// <summary>A gun that fires every fifth of a second while the trigger is held, from alternating barrels.</summary>
public abstract class NailgunWeapon : QuakeWeaponBase
{
    protected NailgunWeapon(QuakeWeaponId id) : base(id)
    {
        Refire = 0.2f;
        AmmoCost = 1f;
        Speed = 1000f;
        Kick = -2f;
    }

    /// <summary>How far left and right of the middle the barrels are.</summary>
    protected float Barrels { get; init; } = 3f;

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v) + v.R * (c.Count++ % 2 == 0 ? Barrels : -Barrels);
        Nail(c, org, Qc.Aim(c.Actor, v, org, Speed));
    }

    protected abstract void Nail(WeaponContext c, Vector3 org, Vector3 dir);
}

/// <summary>nailgun.qc.</summary>
[Weapon]
public sealed class Nailgun : NailgunWeapon
{
    public Nailgun() : base(QuakeWeaponId.Nailgun)
    {
        Damage = 9f;
        FireSound = "weapons/rocket1i.wav";
    }

    protected override void Nail(WeaponContext c, Vector3 org, Vector3 dir) => QuakeProjectileManager.Spike(c.Actor, Id, org, dir, Damage, Speed);
}

/// <summary>The lava nailguns of the second mission pack: nails that go through armour and burn monsters harder.</summary>
public abstract class LavaNailWeapon(QuakeWeaponId id) : NailgunWeapon(id)
{
    /// <summary>Damage to anything that is not a player.</summary>
    public float MonsterDamage { get; protected init; }
    protected QuakeEffectId WallEffect { get; init; } = QuakeEffectId.TeSpike;

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        if (!fire && c.Held && c.Flag)
        {
            c.Flag = false;
            Axes v = c.View;
            Qc.Effect(QuakeEffectId.LavanailPuff, c.ShotOrigin(v) + v.F * 12f);
            Qc.Sound(c.Actor, SoundChannel.WeaponAuto, "lavagun/snail.wav");
        }
        base.Think(c, fire, alt);
    }

    protected override void Nail(WeaponContext c, Vector3 org, Vector3 dir)
    {
        c.Flag = true;
        QuakeProjectileManager.Launch(new Shot(c.Actor, Id, org, dir * Speed)
        {
            ClassName = "lava_spike", Look = QuakeProjectileId.LavaNail, Damage = Damage, Life = 6f,
            DeathType = DeathTypes.WithHitType(DeathType, DeathTypes.ArmorPierce),
            Touch = (p, other) =>
            {
                if (Qc.Damageable(other))
                {
                    Qc.Blood(other, p.Origin, p.Velocity, Damage);
                    if (other.ClassName != "monster_lava_man")
                        QuakeProjectileManager.HitDirect(p, other, Qc.IsPlayer(other) ? Damage : MonsterDamage, QuakeAmmo.Nails);
                }
                else Qc.Effect(WallEffect, p.Origin);
                Qc.Remove(p);
            },
        });
    }
}

/// <summary>lava_nailgun.qc.</summary>
[Weapon]
public sealed class LavaNailgun : LavaNailWeapon
{
    public LavaNailgun() : base(QuakeWeaponId.LavaNailgun)
    {
        Damage = 9f;
        MonsterDamage = 15f;
        FireSound = "weapons/rocket1i.wav";
    }
}

/// <summary>lava_super_nailgun.qc.</summary>
[Weapon]
public sealed class LavaSuperNailgun : LavaNailWeapon
{
    public LavaSuperNailgun() : base(QuakeWeaponId.LavaSuperNailgun)
    {
        Damage = 18f;
        MonsterDamage = 30f;
        AmmoCost = 2f;
        Barrels = 0f;
        WallEffect = QuakeEffectId.TeSuperspike;
        FireSound = "weapons/spike2.wav";
    }
}

/// <summary>biogun.qc: bone shards that burst.</summary>
[Weapon]
public sealed class Biogun : NailgunWeapon
{
    public Biogun() : base(QuakeWeaponId.Biogun)
    {
        Damage = 40f;
        Refire = 0.5f;
        AmmoCost = 2f;
        FireSound = "weapons/bio_fire.wav";
    }

    protected override void Nail(WeaponContext c, Vector3 org, Vector3 dir)
        => QuakeProjectileManager.Spike(c.Actor, Id, org - c.View.U * 4f, dir, Damage, Speed, "bio", QuakeProjectileId.BiogunBoneshard);
}

/// <summary>minishark.qc and megashark.qc: machine guns whose bullets go by the projectile catalog.</summary>
public abstract class SharkGun : QuakeWeaponBase
{
    private readonly QuakeProjectileId _bullet;

    protected SharkGun(QuakeWeaponId id, QuakeProjectileId bullet) : base(id)
    {
        _bullet = bullet;
        Damage = QuakeProjectiles.Get(bullet).Damage;
        Speed = QuakeProjectiles.Get(bullet).Speed;
        Refire = 0.2f;
        Kick = -2f;
    }

    protected float Raise { get; init; }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v) + v.R * 4f + v.U * Raise;
        QuakeProjectileManager.FromCatalog(c.Actor, Id, _bullet, org, Qc.Aim(c.Actor, v, org, Speed));
    }
}

[Weapon]
public sealed class Minishark : SharkGun
{
    public Minishark() : base(QuakeWeaponId.Minishark, QuakeProjectileId.MinisharkBullet)
    {
        AmmoCost = 1f;
        FireSound = "weapons/minishark_fire.wav";
    }
}

public sealed class Megashark : SharkGun
{
    public Megashark() : base(QuakeWeaponId.Megashark, QuakeProjectileId.MegasharkBullet)
    {
        AmmoCost = 2f;
        Raise = 2f;
        FireSound = "weapons/megashark_fire.wav";
    }
}

/// <summary>crossbow.qc: a bolt that goes through everything until a wall stops it.</summary>
[Weapon]
public sealed class Crossbow : QuakeWeaponBase
{
    public Crossbow() : base(QuakeWeaponId.Crossbow)
    {
        Damage = 35f;
        Refire = 1f;
        AmmoCost = 1f;
        Speed = 1000f;
        FireSound = "weapons/penfire.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v) + v.R * (c.Count++ % 2 == 0 ? 5f : -5f) - v.U * 4f;
        Dictionary<Entity, float> again = [];
        bool stuck = false;
        Entity bolt = QuakeProjectileManager.Launch(new Shot(c.Actor, Id, org, Qc.Aim(c.Actor, v, org, Speed) * Speed)
        {
            ClassName = "bolt", Look = QuakeProjectileId.CrossbowBolt, Solid = Solid.Trigger, Damage = Damage, Life = 6f,
            Touch = (p, other) =>
            {
                if (stuck || other.Solid != Solid.Bsp || Qc.Damageable(other)) return;
                stuck = true;
                Qc.HitSound(p, "weapons/tink1.wav");
                p.Velocity = Vector3.Zero;
                p.MoveType = MoveType.None;
                p.Smb().Wait = Qc.Time + 3f;
            },
        });
        QuakeProjectileManager.Every(bolt, 0.001f, p =>
        {
            if (stuck) return;
            foreach (Entity it in Qc.InRadius(p.Origin, 32f))
            {
                if (it == p.Owner || it.Smb().IsProjectile || again.TryGetValue(it, out float at) && Qc.Time < at) continue;
                again[it] = Qc.Time + 0.2f;
                Qc.HitSound(it, $"weapons/pierce{1 + Qc.RandomInt(3)}.wav");
                Qc.Blood(it, p.Origin, p.Velocity, Damage);
                QuakeProjectileManager.HitDirect(p, it, Qc.IsUndead(it) ? 120f : Damage, QuakeAmmo.Nails);
            }
        }, null, 0.001f);
    }
}

/// <summary>coconutgun.qc.</summary>
public sealed class CoconutGun : QuakeWeaponBase
{
    public CoconutGun() : base(QuakeWeaponId.Coconutgun)
    {
        Damage = 40f;
        Splash = 100f;
        AmmoCost = 1f;
        Speed = 800f;
        Kick = -3f;
        FireSound = "weapons/coconutgun_fire.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v) - v.U * 4f + v.R * 10f;
        QuakeProjectileManager.Launch(new Shot(c.Actor, Id, org, Qc.Aim(c.Actor, v, org, Speed) * Speed)
        {
            ClassName = "coconut", Look = QuakeProjectileId.Coconut, Damage = Damage, Life = 6f,
            Touch = (p, other) =>
            {
                if (Qc.Damageable(other)) QuakeProjectileManager.HitDirect(p, other, Damage, QuakeAmmo.Shells);
                Qc.SoundAt(p.Origin, "weapons/coconutgun_impact.wav");
                QuakeProjectileManager.Explode(p, Splash, other, 0f, false);
                Qc.Effect(QuakeEffectId.TeExplosion, p.Origin);
            },
        });
    }
}

/// <summary>pistol.qc: ten shots, then a reload. No ammunition pool.</summary>
[Weapon]
public sealed class Pistol : QuakeWeaponBase
{
    public const int Magazine = 10;

    public Pistol() : base(QuakeWeaponId.Pistol)
    {
        Damage = 20f;
        Refire = 0.3f;
        Speed = 2000f;
        Kick = -2f;
    }

    protected internal override void Raised(WeaponContext c)
    {
        if (c.Actor.Smb().PistolShots >= Magazine) Reload(c);
        else if (c.Actor.Smb().PistolShots == 0) c.AttackFinished = MathF.Max(c.AttackFinished, Qc.Time + 0.1f);
    }

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        if (c.Flag || !c.Ready) return;
        int shots = c.Actor.Smb().PistolShots;
        if (shots >= Magazine && Qc.IsPlayer(c.Actor) || alt && !fire && shots > 0) Reload(c);
        else if (fire) TryFire(c);
    }

    private static void Reload(WeaponContext c)
    {
        c.Flag = true;
        Qc.FireSound(c.Actor, "pistol/gun_click.wav");
        c.AttackFinished = Qc.Time + 1.45f;
        c.After(0.6f, () => Qc.FireSound(c.Actor, "pistol/deadlock_reload.wav"));
        c.After(1.2f, () => c.Actor.Smb().PistolShots = 0);
        c.After(1.45f, () => c.Flag = false);
    }

    protected override void Fire(WeaponContext c)
    {
        Entity actor = c.Actor;
        SmbState s = actor.Smb();
        if (!Qc.HasEffect(actor, QuakeStatusEffectId.SharpShooter)) s.PistolShots++;
        Qc.FireSound(actor, "pistol/pistol_fire.wav", 0.6f);
        Qc.Sound(actor, SoundChannel.WeaponAuto, $"pistol/pistol_fire{1 + Qc.RandomInt(4)}.wav", 0.3f);
        int left = Magazine - s.PistolShots;
        if (left < 4) Qc.Sound(actor, SoundChannel.Auto, "pistol/ammo_rattle.wav", 1f - 0.15f * left);
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v) + v.R * 8f;
        QuakeProjectileManager.Bullets(c, Id, 1, Damage, org, Qc.Aim(actor, v, org, 100000f), 0.015f, 0.015f);
    }
}
