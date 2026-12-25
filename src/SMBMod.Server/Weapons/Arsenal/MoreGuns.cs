using PlayerKeys = SMBMod.Server.Core.PlayerKeys;
using System.Numerics;
using SMBMod.Server.StatusEffects;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Weapons;

/// <summary>super_shotgun.qc. With one shell left it fires as the plain shotgun.</summary>
[Weapon]
public sealed class SuperShotgun : QuakeWeaponBase
{
    public const int Pellets = 14;

    public SuperShotgun() : base(QuakeWeaponId.SuperShotgun)
    {
        Damage = 4f;
        Refire = 0.7f;
        AmmoCost = 2f;
        Speed = 2000f;
        Kick = -4f;
        FireSound = "weapons/shotgn2.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v);
        QuakeProjectileManager.Bullets(c, Id, Pellets, Damage, org, Qc.Aim(c.Actor, v, org, 100000f), 0.14f, 0.08f);
    }
}

/// <summary>super_nailgun.qc.</summary>
[Weapon]
public sealed class SuperNailgun : NailgunWeapon
{
    public SuperNailgun() : base(QuakeWeaponId.SuperNailgun)
    {
        Damage = 18f;
        AmmoCost = 2f;
        Barrels = 0f;
        FireSound = "weapons/spike2.wav";
    }

    protected override void Nail(WeaponContext c, Vector3 org, Vector3 dir)
        => QuakeProjectileManager.Spike(c.Actor, Id, org, dir, Damage, Speed, "superspike", QuakeProjectileId.SuperSpike);
}

/// <summary>rocket_launcher.qc.</summary>
[Weapon]
public sealed class RocketLauncher : QuakeWeaponBase
{
    public RocketLauncher() : base(QuakeWeaponId.RocketLauncher)
    {
        QuakeProjectileDef def = QuakeProjectiles.Get(QuakeProjectileId.Rocket);
        Damage = def.Damage;
        Speed = def.Speed;
        Refire = 0.8f;
        AmmoCost = 1f;
        Kick = -2f;
        FireSound = "weapons/sgun1.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v);
        QuakeProjectileManager.FromCatalog(c.Actor, Id, QuakeProjectileId.Rocket, org, Qc.Aim(c.Actor, v, org, Speed));
    }
}

/// <summary>rebar_cannon.qc: iron bars that skewer a whole row and stick in the wall.</summary>
public sealed class RebarCannon : QuakeWeaponBase
{
    public RebarCannon() : base(QuakeWeaponId.RebarCannon)
    {
        Damage = 100f;
        Refire = 1f;
        AmmoCost = 10f;
        Speed = 1400f;
        Kick = -2f;
        FireSound = "rebar/penfire.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Entity actor = c.Actor;
        Qc.Sound(actor, SoundChannel.WeaponAuto, "rebar/bow_reload1.wav", 0.5f);
        c.After(0.4f, () => Qc.Sound(actor, SoundChannel.WeaponAuto, "rebar/bow_reload2.wav", 0.3f));
        c.After(0.5f, () => Qc.Sound(actor, SoundChannel.WeaponAuto, "rebar/bow_clank.wav", 0.4f));
        c.After(0.65f, () => Qc.Sound(actor, SoundChannel.WeaponAuto, "rebar/bow_reload3.wav", 0.3f));
        c.After(0.8f, () => Qc.Sound(actor, SoundChannel.WeaponAuto, "rebar/bow_reload4.wav", 0.4f));
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v) - v.U * 8f;
        QuakeProjectileManager.Reaper(new Shot(actor, Id, org, Qc.Aim(actor, v, org, Speed) * Speed)
        {
            ClassName = "rebar", Model = "progs/proj_rebar.mdl", Damage = Damage, Touch = static (p, other) =>
            {
                if (Qc.Damageable(other)) return;
                Vector3 forward = QMath.Normalize(p.Velocity);
                Qc.HitSound(p, "rebar/stick1.wav", 0.5f);
                Qc.HitSound(p, Qc.Pick("rebar/stick_metal{0}.wav", 2), 0.7f);
                Qc.Gunshot(p.Origin);
                Qc.Effect(QuakeEffectId.RebarCannonBounce, p.Origin);
                Entity stuck = Qc.Spawn("rebar_stuck", p.Origin + forward * 4f);
                stuck.Angles = p.Angles;
                Api.Entities.SetModel(stuck, "progs/proj_rebar_nosmoke.mdl");
                Qc.RemoveAfter(stuck, 10f);
                Qc.Remove(p);
            },
        }, 12f, 1f, 59f, int.MaxValue, static (p, it) =>
        {
            Qc.HitSound(it, Qc.Pick("rebar/pierce{0}.wav", 3));
            Qc.HitSound(p, "rebar/pierce_impact.wav");
            if ((it.Smb().Traits & TargetTraits.Metal) == 0) Qc.Effect(QuakeEffectId.Gib, p.Origin, p.Velocity * 0.1f);
        });
    }
}

/// <summary>rifle.qc: double damage to the head.</summary>
[Weapon]
public sealed class Rifle : QuakeWeaponBase
{
    public Rifle() : base(QuakeWeaponId.Rifle)
    {
        Damage = 64f;
        Refire = 0.7f;
        AmmoCost = 2f;
        Speed = 6000f;
        Kick = -3f;
        FireSound = "weapons/rifle_fire.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v) + v.R * 6f + v.U * 6f;
        QuakeProjectileManager.Launch(new Shot(c.Actor, Id, org, Qc.Aim(c.Actor, v, org, 100000f) * Speed)
        {
            ClassName = "rifle_bullet", Look = QuakeProjectileId.SuperSpike, Damage = Damage, Life = 6f, Touch = static (p, other) =>
            {
                float damage = p.Smb().Dmg;
                if (Qc.Damageable(other))
                {
                    if (Qc.Headshot(other, p.Origin)) damage *= 2f;
                    Qc.Blood(other, p.Origin, p.Velocity, damage);
                    QuakeProjectileManager.HitDirect(p, other, damage, QuakeAmmo.Nails);
                }
                else Qc.Effect(QuakeEffectId.TeSuperspike, p.Origin);
                Qc.Remove(p);
            },
        });
    }
}

/// <summary>ripper.qc: saw blades that bounce up to six times.</summary>
[Weapon]
public sealed class Ripper : QuakeWeaponBase
{
    public const int Bounces = 6;

    public Ripper() : base(QuakeWeaponId.Ripper)
    {
        Damage = 45f;
        Refire = 0.66f;
        AmmoCost = 2f;
        Speed = 1000f;
        Kick = -2f;
        FireSound = "weapons/bzfire.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v);
        Entity shooter = c.Actor;
        Entity blade = QuakeProjectileManager.Launch(new Shot(shooter, Id, org, Qc.Aim(shooter, v, org, Speed) * Speed)
        {
            ClassName = "blade", Look = QuakeProjectileId.Sawblade, Move = MoveType.BounceMissile, Damage = Damage,
        });
        blade.Touch = (p, other) =>
        {
            SmbState s = p.Smb();
            if (p.IsFreed || other == shooter && s.Cnt == 0f || other.Solid == Solid.Trigger && !Qc.Damageable(other)) return;
            if (Qc.InSky(p.Origin)) { Qc.Remove(p); return; }
            if (Qc.Damageable(other))
            {
                float damage = Qc.Headshot(other, p.Origin) ? 105f : s.Dmg;
                Qc.Blood(other, p.Origin, p.Velocity, damage);
                QuakeProjectileManager.HitDirect(p, other, damage);
                Qc.Remove(p);
                return;
            }
            if (++s.Cnt > Bounces) { Qc.Remove(p); return; }
            Qc.HitSound(p, "weapons/bzric.wav");
            Qc.Gunshot(p.Origin);
            Qc.Effect(QuakeEffectId.RipperBounce, p.Origin);
            // The engine has already reflected it; it only keeps its speed.
            p.Velocity = QMath.Normalize(p.Velocity) * s.Speed;
        };
    }
}

/// <summary>scattercrumb.qc: fourteen bread crumbs that bounce around.</summary>
public sealed class Scattercrumb : QuakeWeaponBase
{
    public const int Crumbs = 14;

    public Scattercrumb() : base(QuakeWeaponId.Scattercrumb)
    {
        Damage = 4f;
        Refire = 0.7f;
        AmmoCost = 1f;
        Speed = 2000f;
        Kick = -4f;
        FireSound = "weapons/breadgun_fire.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v), dir = Qc.Aim(c.Actor, v, org, 100000f);
        for (int i = 0; i < Crumbs; i++)
        {
            Vector3 way = dir + v.R * (Qc.Crandom() * 0.14f) + v.U * (Qc.Crandom() * 0.08f);
            Entity crumb = QuakeProjectileManager.Launch(new Shot(c.Actor, Id, org, way * (Speed + Qc.Crandom() * 10f))
            {
                ClassName = "crumb", Look = QuakeProjectileId.Crumb, Move = MoveType.Bounce, Damage = Damage, Life = 4f,
                Touch = static (p, other) =>
                {
                    if (!Qc.Damageable(other)) return;
                    Qc.Blood(other, p.Origin, p.Velocity, p.Smb().Dmg);
                    QuakeProjectileManager.HitDirect(p, other, p.Smb().Dmg, QuakeAmmo.Shells);
                    Qc.Remove(p);
                },
            });
            crumb.BounceFactor = 0.5f;
            crumb.BounceStop = 0.125f;
        }
    }
}

/// <summary>snowball.qc.</summary>
public sealed class Snowball : QuakeWeaponBase
{
    public Snowball() : base(QuakeWeaponId.Snowball)
    {
        Damage = 15f;
        Refire = 0.25f;
        Speed = 1000f;
        FireSound = "weapons/sword_swing.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 velocity = v.F * Speed + v.U * 100f + v.R * (Qc.Crandom() * 10f) + v.U * (Qc.Crandom() * 10f);
        QuakeProjectileManager.Launch(new Shot(c.Actor, Id, c.ShotOrigin(v) + v.R * 3f, velocity)
        {
            ClassName = "snowball", Look = QuakeProjectileId.Snowball, Move = MoveType.Toss, Gravity = 0.5f, Damage = Damage, Life = 6f,
            Touch = static (p, other) =>
            {
                if (Qc.Damageable(other)) QuakeProjectileManager.HitDirect(p, other, p.Smb().Dmg);
                Qc.SoundAt(p.Origin, "weapons/snowball_impact.wav");
                Qc.Effect(QuakeEffectId.SnowballImpact, p.Origin);
                Qc.Remove(p);
            },
        });
    }
}

/// <summary>vortexbeater.qc: a wild machine gun that adds a seeking rocket every half second.</summary>
public sealed class Vortexbeater : QuakeWeaponBase
{
    public Vortexbeater() : base(QuakeWeaponId.Vortexbeater)
    {
        Damage = 18f;
        Splash = 80f;
        Refire = 0.1f;
        Speed = 1500f;
        Kick = -2f;
        FireSound = "weapons/vortexbeater_fire.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        // Two of three bullets are free.
        if (Qc.Random() > 0.6667f) Qc.TakeAmmo(c.Actor, Def.Ammo, 1f);
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v) + v.R * 8f;
        Vector3 dir = Qc.Aim(c.Actor, v, org, Speed) + v.R * (Qc.Crandom() * 0.1f) + v.U * (Qc.Crandom() * 0.1f);
        QuakeProjectileManager.Spike(c.Actor, Id, org, dir, Damage, Speed, "superspike", QuakeProjectileId.SuperSpike);
        if (Qc.Time < c.Time1) return;
        c.Time1 = Qc.Time + 0.5f;
        FireRocket(c.Actor, org, Qc.Aim(c.Actor, v, org, 1000f));
    }

    private void FireRocket(Entity owner, Vector3 org, Vector3 dir)
    {
        Entity rocket = QuakeProjectileManager.Launch(new Shot(owner, Id, org, dir * 1000f)
        {
            ClassName = "vortexbeater_rocket", Look = QuakeProjectileId.VortexRocket, Solid = Solid.Corpse, Life = 10f, Damage = Splash,
            Touch = static (p, other) =>
            {
                if (Qc.IsUndead(other)) QuakeProjectileManager.HitDirect(p, other, 110f);
                Qc.SoundAt(p.Origin, "weapons/vortexbeater_explode.wav");
                Qc.Effect(QuakeEffectId.VortexExplosion, Qc.BetterLocation(p.Origin, 8f));
                QuakeProjectileManager.Explode(p, p.Smb().Dmg, null, 0f, false);
            },
        });
        Seek(rocket, 800f, 0.1f, 500f, static e => Qc.Center(e), SmbRules.Deathmatch == 0);
    }

    /// <summary>Looks for a target every so often and then flies straight at it.</summary>
    internal static void Seek(Entity missile, float speed, float look, float range, Func<Entity, Vector3> aim, bool seek = true)
    {
        float next = Qc.Time + look;
        QuakeProjectileManager.Every(missile, 0.001f, p =>
        {
            if (p.Enemy is { } lost && (!Qc.IsAlive(lost) || (lost.Flags & EntFlags.NoTarget) != 0)) p.Enemy = null;
            if (p.Enemy is null && seek && Qc.Time > next)
            {
                p.Enemy = Qc.NearbyTarget(p, p.Owner, range);
                next = Qc.Time + look;
            }
            if (p.Enemy is { } target)
            {
                p.Velocity = QMath.Normalize(aim(target) - p.Origin) * speed;
                p.Angles = QMath.VecToAngles(p.Velocity);
            }
        }, null, 0.001f);
    }
}

/// <summary>squeaker.qc: throws an egg that hatches a friendly squeak.</summary>
public sealed class Squeaker : QuakeWeaponBase
{
    public Squeaker() : base(QuakeWeaponId.Squeaker)
    {
        Refire = 1f;
        ManaCost = 20f;
        Speed = 400f;
        Kick = -2f;
    }

    protected override void Fire(WeaponContext c)
    {
        Qc.FireSound(c.Actor, Qc.Pick("weapons/squeaker_fire{0}.wav", 3));
        QuakeProjectileManager.Launch(new Shot(c.Actor, Id, c.ShotOrigin(c.View), GrenadeLauncher.Toss(c, 400f))
        {
            ClassName = "egg", Model = "progs/squeak_egg.mdl", Move = MoveType.Bounce, Solid = Solid.Corpse, HalfSize = 12f, Life = 1.5f,
            Expire = static p =>
            {
                Qc.Effect(QuakeEffectId.TeWizspike, p.Origin);
                if (p.Owner is { } owner && Qc.SummonAlly?.Invoke("monster_squeak", p.Origin, owner) is { } squeak) squeak.Smb().Charmer = owner;
                Qc.Remove(p);
            },
            Touch = static (p, other) =>
            {
                Qc.HitSound(p, Qc.Random() > 0.5f ? "wraith/bounce.wav" : "shalrath/bounce.wav");
                if (p.Velocity == Vector3.Zero) p.AVelocity = Vector3.Zero;
                else if (other.TakeDamage == DamageMode.Aim) p.Velocity = -p.Velocity;
            },
        });
    }
}

/// <summary>breegullblaster.qc: a bird that shoots six kinds of eggs. The other button changes the egg.</summary>
public sealed class BreegullBlaster : QuakeWeaponBase
{
    public const int Kinds = 6;
    private static readonly float[] Waits = [0.5f, 1f, 1.25f, 1f, 1f, 0.25f];

    public BreegullBlaster() : base(QuakeWeaponId.Breegullblaster)
    {
        Damage = 30f;
        Speed = 600f;
    }

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        SmbState s = c.Actor.Smb();
        if (s.BodyDouble is not null) return; // steering a clockwork egg
        if (!fire) c.Count = 0;
        if (alt && Qc.Time >= c.Time2)
        {
            c.Time2 = Qc.Time + 0.5f;
            s.EggType = (s.EggType + 1) % Kinds;
            c.AttackFinished = MathF.Max(c.AttackFinished, Qc.Time + 0.5f);
            Qc.FireSound(c.Actor, $"weapons/egg{s.EggType}.wav");
            return;
        }
        if (!fire || !c.Ready) return;
        int kind = s.EggType;
        // Every third plain egg in a row takes twice as long.
        c.Prepare(kind == 0 && ++c.Count % 3 == 0 ? 1f : Waits[kind]);
        Qc.FireSound(c.Actor, $"weapons/egg{kind}_fire.wav");
        Shoot(c, kind);
    }

    private void Shoot(WeaponContext c, int kind)
    {
        Entity owner = c.Actor;
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v) - new Vector3(0f, 0f, 12f);
        Vector3 dir = Qc.Aim(owner, v, org, Speed);
        QuakeProjectileId look = kind switch
        {
            1 => QuakeProjectileId.EggFire, 2 => QuakeProjectileId.EggGrenade, 3 => QuakeProjectileId.EggIce,
            4 => QuakeProjectileId.EggClockwork, 5 => QuakeProjectileId.EggGold, _ => QuakeProjectileId.EggNormal,
        };
        if (kind == 4)
        {
            QuakeProjectileManager.Launch(new Shot(owner, Id, org, dir * 400f + v.U * 60f)
            {
                ClassName = "clockwork_egg", Look = look, Move = MoveType.Toss, HalfSize = 8f, Damage = 70f,
                Expire = static p => QuakeProjectileManager.Explode(p, 50f),
                Touch = static (p, other) =>
                {
                    if (Qc.Damageable(other)) { QuakeProjectileManager.MissileTouch(p, other); return; }
                    if (!p.OnGround && Qc.Trace(p.Origin, p.Origin - new Vector3(0f, 0f, 12f), p).PlaneNormal.Z < 0.7f) return;
                    Entity? player = p.Owner;
                    Vector3 at = p.Origin;
                    if (player is not null && Qc.IsPlayer(player) && Qc.IsAlive(player) && player.Smb() is { Cannon: null, BodyDouble: null })
                    {
                        Qc.Remove(p);
                        ClockworkEgg.Enter(player, at);
                    }
                    else QuakeProjectileManager.Explode(p, 50f);
                },
            });
            return;
        }
        float damage = kind switch { 0 => 30f, 1 => 20f, 2 => 60f, 3 => 20f, _ => 10f };
        Entity shell = QuakeProjectileManager.Launch(new Shot(owner, Id, org, dir * Speed)
        {
            ClassName = "egg", Look = look, Damage = damage,
            Touch = kind == 2 ? static (p, other) => { Qc.SoundAt(p.Origin, "drole/r_explode.wav"); QuakeProjectileManager.MissileTouch(p, other); }
                : (p, other) => Crack(p, other, kind),
        });
        shell.Smb().Scale = 0.6f;
    }

    private static void Crack(Entity p, Entity other, int kind)
    {
        float damage = p.Smb().Dmg;
        if (Qc.Damageable(other))
        {
            if (kind == 1) StatusEffectManager.Extend(other, QuakeStatusEffectId.Burning, 7f);
            else if (kind == 3)
            {
                if (Qc.HasEffect(other, QuakeStatusEffectId.Burning))
                {
                    StatusEffectManager.Remove(other, QuakeStatusEffectId.Burning);
                    damage = 100f;
                }
                StatusEffectManager.Extend(other, QuakeStatusEffectId.Slowness, 7f);
            }
            Qc.Blood(other, p.Origin, p.Velocity, damage);
            QuakeProjectileManager.HitDirect(p, other, damage);
        }
        Qc.Effect(kind switch
        {
            0 => QuakeEffectId.TeWizspike, 1 => QuakeEffectId.TeKnightspike, 3 => QuakeEffectId.SnowballImpact, _ => QuakeEffectId.TeSpike,
        }, p.Origin);
        Qc.Remove(p);
    }
}

/// <summary>
/// The clockwork egg: the player leaves a dummy behind, walks the egg around for seven seconds and blows it up.
/// </summary>
internal static class ClockworkEgg
{
    private sealed class Journey
    {
        public required Entity Double;
        public Vector3 Mins, Maxs, Angles;
        public string Model = "";
        public float Until;
        public DamageMode TakeDamage;
        public MoveType Move;
        public Solid Solid;
    }

    public static void Enter(Entity player, Vector3 at)
    {
        SmbState s = player.Smb();
        Entity dummy = Qc.Spawn("clockwork_dummy", player.Origin + Vector3.UnitZ);
        Journey j = new() { Double = dummy, Mins = player.Mins, Maxs = player.Maxs, Angles = player.Angles, Model = player.Model,
            Until = Qc.Time + 7f, TakeDamage = player.TakeDamage, Move = player.MoveType, Solid = player.Solid };
        dummy.Angles = player.Angles;
        if (player.Model.Length != 0) Api.Entities.SetModel(dummy, player.Model);
        Api.Entities.SetSize(dummy, player.Mins, player.Maxs);
        dummy.Solid = Solid.BBox;
        dummy.MoveType = MoveType.Toss;
        dummy.Velocity = player.Velocity;
        dummy.TakeDamage = DamageMode.Yes;
        dummy.SetResourceExplicit(ResourceType.Health, Qc.Health(player));
        s.BodyDouble = dummy;
        player.Velocity = Vector3.Zero;
        player.Flags |= EntFlags.NoTarget;
        player.SetResourceExplicit(ResourceType.Health, 15f);
        Api.Entities.SetModel(player, "progs/clockwork.mdl");
        Api.Entities.SetSize(player, new Vector3(-8f, -8f, -1f), new Vector3(8f));
        Api.Entities.SetOrigin(player, at + new Vector3(0f, 0f, 8f));
        Entity clock = Qc.Spawn("clockwork_timer", at, player);
        Qc.ThinkIn(clock, 0.01f, self => Steer(self, player, j));
    }

    private static void Steer(Entity clock, Entity player, Journey j)
    {
        if (player.IsFreed || player.Smb().BodyDouble != j.Double) { Qc.Remove(clock); Drop(j); return; }
        bool dead = !Qc.IsAlive(player);
        WeaponContext c = QuakeWeaponRegistry.Context(player, 0);
        bool fire = PlayerKeys.Attack(player) && c.Ready;
        bool touched = Qc.InRadius(player.Origin, 24f).Any(it => it != player && it != j.Double && (Qc.IsMonster(it) || Qc.IsPlayer(it))
            && Qc.Damageable(it) && Qc.ValidTarget(it, player));
        if (!dead && !fire && !touched && Qc.Time < j.Until) { Qc.ThinkIn(clock, 0.01f, self => Steer(self, player, j)); return; }
        if (dead)
        {
            player.Smb().BodyDouble = null;
            player.Flags &= ~EntFlags.NoTarget;
            Api.Entities.SetSize(player, j.Mins, j.Maxs);
            Qc.Remove(clock);
            Drop(j);
            return;
        }
        player.SetResourceExplicit(ResourceType.Health, j.Double.IsFreed || !Qc.IsAlive(j.Double) ? 50f : Qc.Health(j.Double));
        player.Velocity = Vector3.Zero;
        player.MoveType = MoveType.None;
        player.Solid = Solid.Not;
        player.TakeDamage = DamageMode.No;
        Api.Entities.SetOrigin(clock, player.Origin);
        clock.Owner = player;
        Qc.RadiusDamage(clock, player, 120f, Qc.DeathTypeOf(QuakeWeaponId.Breegullblaster), player);
        Qc.Explosion(player.Origin);
        Qc.ThinkIn(clock, 1f, self => { Return(player, j); Qc.Remove(self); });
    }

    private static void Return(Entity player, Journey j)
    {
        if (player.IsFreed || player.Smb().BodyDouble != j.Double) { Drop(j); return; }
        player.Smb().BodyDouble = null;
        if (j.Model.Length != 0) Api.Entities.SetModel(player, j.Model);
        Api.Entities.SetSize(player, j.Mins, j.Maxs);
        if (!j.Double.IsFreed)
        {
            Api.Entities.SetOrigin(player, j.Double.Origin);
            player.Velocity = j.Double.Velocity;
        }
        player.Angles = j.Angles;
        player.Solid = j.Solid;
        player.TakeDamage = j.TakeDamage;
        player.MoveType = j.Move;
        player.Flags &= ~EntFlags.NoTarget;
        QuakeWeaponRegistry.Context(player, 0).AttackFinished = Qc.Time + 1f;
        Drop(j);
    }

    private static void Drop(Journey j)
    {
        if (!j.Double.IsFreed) Qc.Remove(j.Double);
    }
}
