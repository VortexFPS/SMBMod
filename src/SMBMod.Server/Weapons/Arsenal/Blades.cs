using System.Numerics;
using SMBMod.Server.StatusEffects;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Weapons;

/// <summary>sword.qc.</summary>
public sealed class Sword : MeleeWeapon
{
    public Sword() : base(QuakeWeaponId.Sword)
    {
        Damage = 60f;
        Refire = 0.6f;
        Reach = 120f;
        FireSound = "weapons/sword_swing.wav";
    }

    protected override void HitWall(WeaponContext c, Vector3 org)
    {
        Qc.HitSound(c.Actor, Qc.Pick("enviro/physics/axemet{0}.wav", 3));
        Qc.Gunshot(org);
    }
}

/// <summary>starfury.qc: every second swing also calls a star down on what the player looks at.</summary>
public sealed class Starfury : MeleeWeapon
{
    public Starfury() : base(QuakeWeaponId.Starfury)
    {
        Damage = 60f;
        Splash = 100f;
        Refire = 0.33f;
        Reach = 120f;
        Speed = 1800f;
        FireSound = "weapons/terra_swing.wav";
    }

    protected override void HitWall(WeaponContext c, Vector3 org)
    {
        Qc.HitSound(c.Actor, Qc.Pick("enviro/physics/axemet{0}.wav", 3));
        Qc.Gunshot(org);
    }

    protected override void Fire(WeaponContext c)
    {
        base.Fire(c);
        if (Qc.Time < c.Time2) return;
        c.Time2 = Qc.Time + 1f;
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v);
        Vector3 end = Qc.Trace(org, org + v.F * 800f, c.Actor).EndPos;
        Vector3 start = end + new Vector3(Qc.Crandom() * 256f, Qc.Crandom() * 256f, 1000f);
        Vector3 dir = QMath.Normalize(end - start);
        Entity star = QuakeProjectileManager.Reaper(new Shot(c.Actor, Id, start + v.R * 8f, dir * Speed)
        {
            ClassName = "starfury_star", Look = QuakeProjectileId.Starfury, Move = MoveType.Noclip, Damage = Splash, Life = 1000f / Speed,
            Expire = static p =>
            {
                Qc.SoundAt(p.Origin, "weapons/starfury_star_impact.wav");
                Qc.Effect(QuakeEffectId.MeowmereGlimmer, p.Origin, new Vector3(0f, 0f, 20f));
                Qc.Remove(p);
            },
        }, 24f, 0.2f, 120f, 3);
        Qc.Sound(star, SoundChannel.WeaponSingle, "weapons/starfury_star_fall.wav", 1f, 0.5f);
    }
}

/// <summary>sickle.qc: a swing that throws a ghost of the blade ahead.</summary>
public sealed class Sickle : MeleeWeapon
{
    public Sickle() : base(QuakeWeaponId.Sickle)
    {
        Damage = 80f;
        Splash = 20f;
        Reach = 120f;
        Speed = 800f;
        FireSound = "weapons/sickle_fire.wav";
    }

    protected override void HitBody(WeaponContext c, Entity target, Vector3 org)
    {
        Qc.HitSound(target, "enviro/physics/trcut.wav");
        Qc.Blood(target, org, Vector3.Zero, 60f);
    }

    protected override void HitWall(WeaponContext c, Vector3 org)
    {
        Qc.HitSound(c.Actor, Qc.Pick("enviro/physics/axemet{0}.wav", 3));
        Qc.Gunshot(org);
    }

    protected override void Swing(WeaponContext c)
    {
        if (Qc.Parry(c.Actor, null)) return;
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v);
        float parried = c.Actor.Smb().ParryCooldown;
        Strike(c, org, Reach, Damage);
        if (c.Actor.Smb().ParryCooldown != parried) return;
        QuakeProjectileManager.Reaper(new Shot(c.Actor, Id, org + v.R * 8f, Qc.Aim(c.Actor, v, org, Speed) * Speed)
        {
            ClassName = "ghost_sickle", Look = QuakeProjectileId.GhostSickle, Move = MoveType.Noclip, Damage = Splash, Life = 2f,
        }, 32f, 0.2f, 120f, int.MaxValue, null, static p => p.Velocity *= MathF.Max(0f, 1f - 4f * Qc.FrameTime));
    }
}

/// <summary>theaxe.qc: a guitar that is an axe. Throws a bouncing thorn ball with every swing.</summary>
[Weapon]
public sealed class TheAxe : MeleeWeapon
{
    public TheAxe() : base(QuakeWeaponId.Theaxe)
    {
        Damage = 69f;
        Splash = 40f;
        Reach = 100f;
        Speed = 400f;
        FireSound = "weapons/theaxe_fire.wav";
        RandomPitch = true;
    }

    protected override void Swing(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v);
        Entity ball = QuakeProjectileManager.Reaper(new Shot(c.Actor, Id, org + v.R * 8f, v.F * Speed + new Vector3(0f, 0f, 200f))
        {
            ClassName = "thornball", Look = QuakeProjectileId.Thornball, Move = MoveType.Bounce, HalfSize = 10f, Damage = Splash, Life = 10f,
            Spin = new Vector3(300f), Expire = static p => { Qc.Effect(QuakeEffectId.TeWizspike, p.Origin); Qc.Remove(p); },
        }, 20f, 1f, -1f, int.MaxValue, static (p, _) =>
        {
            if (Qc.Time < p.Smb().Delay) return;
            p.Smb().Delay = Qc.Time + 0.2f;
            Qc.HitSound(p, "break/wood_i3.wav");
        });
        ball.BounceFactor = 0.7f;
        ball.BounceStop = 0.075f;
        base.Swing(c);
    }

    protected override void HitBody(WeaponContext c, Entity target, Vector3 org)
    {
        bool kills = Qc.Health(target) <= Damage;
        if ((target.Smb().Traits & TargetTraits.Metal) != 0 || Qc.IsPlayer(target) && target.GetResource(ResourceType.Armor) > 0f)
            Qc.HitSound(target, Qc.Pick("enviro/physics/axemet{0}.wav", 3));
        else Qc.HitSound(target, kills ? "weapons/kabong.wav" : "hammer/hammer_clang2_guitar.wav");
        Qc.Blood(target, org, Vector3.Zero, kills ? Damage * 3f : Damage);
    }

    protected override void HitWall(WeaponContext c, Vector3 org)
    {
        Qc.HitSound(c.Actor, "hammer/charge_full_guitar.wav");
        Qc.Gunshot(org);
    }
}

/// <summary>wrench.qc: a wide swing for up to two targets, which it knocks away.</summary>
public sealed class Wrench : MeleeWeapon
{
    private static readonly (float, float)[] Lines = [(60f, -40f), (72f, -20f), (86f, 0f), (72f, 20f), (60f, 40f)];

    public Wrench() : base(QuakeWeaponId.Wrench)
    {
        Damage = 60f;
        Refire = 0.8f;
        Reach = 86f;
        HitDelay = 0.2f;
        FireSound = "impact/wrench_swing.wav";
    }

    protected override void Fire(WeaponContext c) => c.After(HitDelay, () => Swing(c));

    protected override void Swing(WeaponContext c)
    {
        Entity actor = c.Actor;
        List<Entity> hits = Sweep(c, c.Eye, Lines, 2, out TraceResult? wall);
        foreach (Entity hit in hits)
        {
            Qc.Blood(hit, Qc.Center(hit), c.View.R * 20f, 60f);
            // One point short of what would put a zombie down.
            Qc.Damage(hit, actor, actor, Qc.IsUndead(hit) ? 59f : Damage, DeathType);
            if (hit.Solid == Solid.Bsp) { Qc.HitSound(actor, "player/axhit2.wav"); continue; }
            Qc.HitSound(hit, Qc.Pick("impact/wrench_impact{0}.wav", 4));
            if (!Qc.IsMonster(hit)) Qc.FireSound(actor, "zombie/z_hit.wav");
            Swat(hit, c.View.F, Qc.HasEffect(actor, QuakeStatusEffectId.Quad) ? 800f : 200f);
        }
        if (wall is not { } w) return;
        Qc.FireSound(actor, "player/axhit2.wav", 0.2f);
        Qc.Gunshot(w.EndPos - c.View.F * 4f);
    }

    /// <summary>Knocks someone of ordinary size off their feet.</summary>
    internal static void Swat(Entity target, Vector3 forward, float force)
    {
        if (target.MoveType is not (MoveType.Step or MoveType.Walk) || target.Maxs.X > 32f || !Qc.IsAlive(target)) return;
        if ((target.Smb().Traits & TargetTraits.Boss) != 0) return;
        Vector3 toss = QMath.Normalize(new Vector3(forward.X, forward.Y, 0f)) * force;
        Api.Entities.SetOrigin(target, target.Origin + Vector3.UnitZ);
        target.Velocity = toss with { Z = 150f };
        Qc.LeaveGround(target);
    }
}

/// <summary>solareruption.qc: a burning blade that reaches far and sweeps from side to side.</summary>
public sealed class SolarEruption : QuakeWeaponBase
{
    private const int Lines = 10;

    public SolarEruption() : base(QuakeWeaponId.Solareruption)
    {
        Damage = 70f;
        Splash = 105f;
        Refire = 1f;
        Reach = 380f;
        FireSound = "weapons/solareruption_fire.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        // The blade is drawn back for 0.4 s and crosses the view in 0.15 s.
        HashSet<Entity> hit = [];
        for (int i = 0; i < Lines; i++)
        {
            int line = i;
            c.After(0.4f + 0.15f * i / Lines, () => Sweep(c, line, hit));
        }
    }

    private void Sweep(WeaponContext c, int line, HashSet<Entity> hit)
    {
        Entity actor = c.Actor;
        if (!Qc.IsAlive(actor)) return;
        Axes v = c.View;
        float factor = (1f - line / (float)Lines) * 2f - 1f;
        TraceResult t = Qc.Trace(c.Eye, c.Eye + (v.U * 30f + v.R * 250f) * factor + v.F * Reach, actor);
        if (!Qc.Hit(t)) return;
        if (t.Ent is not { } target || !Qc.Damageable(target))
        {
            if (hit.Add(actor))
            {
                Qc.HitSound(actor, "player/axhit2.wav", 0.2f);
                Qc.Gunshot(t.EndPos - v.F * 4f);
            }
            return;
        }
        if (!hit.Add(target)) return;
        bool first = !hit.Any(e => e != target && e != actor);
        float damage = (Qc.IsPlayer(target) ? Damage * 0.5f : Damage) * MathF.Min(1f, factor + 1f);
        Qc.Lightning(c.ShotOrigin(v), t.EndPos);
        Qc.HitSound(target, Qc.Pick("impact/wrench_impact{0}.wav", 4));
        StatusEffectManager.Extend(target, QuakeStatusEffectId.Burning, MathF.Floor(3f + 2f * Qc.Random()));
        Vector3 at = t.EndPos;
        Qc.Damage(target, actor, actor, damage, DeathType);
        if (!first) return;
        Entity blast = Qc.Spawn("solareruption_blast", at, actor);
        blast.Smb().ClipGroup = actor.Smb().ClipGroup;
        Qc.ThinkIn(blast, 0.1f, p =>
        {
            Qc.RadiusDamage(p, actor, Damage * 1.5f, DeathType, target);
            Qc.SoundAt(p.Origin, "weapons/solareruption_impact.wav");
            Qc.Effect(QuakeEffectId.ExplosionSmall, p.Origin);
            Qc.Remove(p);
        });
    }
}

/// <summary>shield.qc: no attack; while the other button is held it turns blows and projectiles back.</summary>
public sealed class Shield : QuakeWeaponBase
{
    public Shield() : base(QuakeWeaponId.Shield) => Refire = 0.6f;

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        if (!c.Flag)
        {
            if (!alt || !c.Ready) return;
            c.Flag = true;
            c.Time1 = Qc.Time + 0.1f;
            c.Prepare(Refire);
            Qc.FireSound(c.Actor, "weapons/ax1.wav");
            Qc.OpenParry(c.Actor);
            return;
        }
        if (!alt)
        {
            c.Flag = false;
            c.AttackFinished = Qc.Time + 0.2f;
            return;
        }
        if (Qc.Time < c.Time1) return;
        c.Time1 = Qc.Time + 0.1f;
        c.AttackFinished = Qc.Time + 1f;
        Qc.OpenParry(c.Actor);
        Qc.Parry(c.Actor, null);
    }
}

/// <summary>taco.qc: eat it. Heals a little, cures poison and doubles how much health the player can hold for a while.</summary>
public sealed class Taco : QuakeWeaponBase
{
    public const float Healing = 5f, PowerTime = 10f, EatTime = 0.8f;

    public Taco() : base(QuakeWeaponId.Taco)
    {
        Refire = 2f;
        FireSound = "player_crazydave/talk12.wav";
    }

    protected override void Fire(WeaponContext c) => c.After(EatTime, () =>
    {
        if (!Qc.Heal(c.Actor, Healing, true)) return;
        c.Actor.Smb().HealthRotCheck = Qc.Time + 2f;
        Qc.Effect(QuakeEffectId.QccMushroom, c.Actor.Origin);
        StatusEffectManager.Apply(c.Actor, QuakeStatusEffectId.TacoPower, PowerTime);
        StatusEffectManager.Remove(c.Actor, QuakeStatusEffectId.Poisoned);
    });
}
