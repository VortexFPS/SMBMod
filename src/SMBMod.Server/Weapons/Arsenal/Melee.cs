using System.Numerics;
using SMBMod.Server.StatusEffects;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Weapons;

/// <summary>A swing: a line in front of the player some moments after the trigger, which another swing can parry.</summary>
public abstract class MeleeWeapon(QuakeWeaponId id) : QuakeWeaponBase(id)
{
    /// <summary>Seconds from the trigger to the blow, and to the moment in which it can be parried.</summary>
    protected float HitDelay { get; init; } = 0.2f;
    protected float ParryDelay { get; init; }

    protected override void Fire(WeaponContext c)
    {
        if (ParryDelay <= 0f) Qc.OpenParry(c.Actor);
        else c.After(ParryDelay, () => Qc.OpenParry(c.Actor));
        c.After(HitDelay, () => Swing(c));
    }

    protected virtual void Swing(WeaponContext c)
    {
        if (Qc.Parry(c.Actor, null)) return;
        Strike(c, c.ShotOrigin(c.View), Reach * c.Actor.Smb().MeleeReach, Damage);
    }

    /// <summary>One line of a swing. Returns what it met.</summary>
    protected TraceResult Strike(WeaponContext c, Vector3 from, float reach, float damage)
    {
        Entity actor = c.Actor;
        Vector3 forward = c.View.F;
        TraceResult t = Qc.Trace(from, from + forward * reach, actor);
        if (!Qc.Hit(t)) return t;
        if (t.Ent is { } parried && Qc.Parry(actor, parried)) return t;
        Vector3 org = t.EndPos - forward * 4f;
        if (t.Ent is { } hit && Qc.Damageable(hit))
        {
            HitBody(c, hit, org);
            Qc.Damage(hit, actor, actor, damage, DeathType);
        }
        else HitWall(c, org);
        return t;
    }

    protected virtual void HitBody(WeaponContext c, Entity target, Vector3 org)
    {
        Qc.MeleeHitSound(target);
        Qc.Blood(target, org, Vector3.Zero, 20f);
    }

    protected virtual void HitWall(WeaponContext c, Vector3 org)
    {
        Qc.HitSound(c.Actor, "player/axhit2.wav");
        Qc.Gunshot(org);
    }

    /// <summary>A wide swing: several lines side by side, and up to <paramref name="most"/> different targets.</summary>
    protected List<Entity> Sweep(WeaponContext c, Vector3 from, ReadOnlySpan<(float Forward, float Right)> lines, int most, out TraceResult? wall)
    {
        Axes v = c.View;
        List<Entity> hits = [];
        wall = null;
        foreach ((float forward, float right) in lines)
        {
            TraceResult t = Qc.Trace(from, from + v.F * forward + v.R * right, c.Actor);
            if (!Qc.Hit(t)) continue;
            if (t.Ent is { } e && Qc.Damageable(e))
            {
                if (hits.Count < most && !hits.Contains(e)) hits.Add(e);
            }
            else wall ??= t;
        }
        return hits;
    }

    /// <summary>A wide swing that hurts everything it meets.</summary>
    protected void StrikeAll(WeaponContext c, ReadOnlySpan<(float Forward, float Right)> lines, int most, float damage)
    {
        if (Qc.Parry(c.Actor, null)) return;
        List<Entity> hits = Sweep(c, c.ShotOrigin(c.View), lines, most, out TraceResult? wall);
        foreach (Entity hit in hits)
        {
            if (Qc.Parry(c.Actor, hit)) return;
            HitBody(c, hit, Qc.Center(hit));
            Qc.Damage(hit, c.Actor, c.Actor, damage, DeathType);
        }
        if (hits.Count == 0 && wall is { } w) HitWall(c, w.EndPos - c.View.F * 4f);
    }
}

/// <summary>axe.qc. In horde mode the third rune speeds it up until several hits land in a row.</summary>
[Weapon]
public sealed class Axe : MeleeWeapon
{
    public Axe() : base(QuakeWeaponId.Axe)
    {
        Damage = 20f;
        Reach = 64f;
    }

    protected override void Fire(WeaponContext c)
    {
        SmbState s = c.Actor.Smb();
        Qc.FireSound(c.Actor, Qc.Random() < 0.7f ? "weapons/ax1.wav" : "zombie/z_shot1.wav");
        // TryFire already waited the usual half second; half of the swings are a tenth faster.
        float wait = Qc.Random() < 0.5f ? 0.4f : Refire;
        if (SmbRules.Horde && (SmbRules.ServerFlags & 4) != 0)
            wait = s.HitChain >= 2 && Qc.Time < s.HitChainUntil ? 0.8f : s.HitChain > 1 ? 0.6f : 0.4f;
        c.AttackFinished += wait - Refire;
        base.Fire(c);
    }
}

/// <summary>berserker_fists.qc: only while berserk.</summary>
public sealed class BerserkerFists : MeleeWeapon
{
    public BerserkerFists() : base(QuakeWeaponId.BerserkerFists)
    {
        Damage = 480f;
        Reach = 100f;
        FireSound = "impact/wrench_swing.wav";
    }

    public override bool Usable(Entity player) => Qc.HasEffect(player, QuakeStatusEffectId.Berserk);
    public override bool HasAmmo(WeaponContext c) => !Qc.IsPlayer(c.Actor) || Usable(c.Actor);

    protected override void Fire(WeaponContext c)
    {
        if (Qc.Time >= c.Time1)
        {
            c.Time1 = Qc.Time + 1f;
            Qc.Sound(c.Actor, SoundChannel.Player, "items/berserk_fire.wav");
        }
        c.After(0.2f, () => Punch(c));
    }

    private void Punch(WeaponContext c)
    {
        if (!Qc.IsAlive(c.Actor)) return;
        Vector3 forward = c.View.F;
        TraceResult t = Qc.Trace(c.Eye, c.Eye + forward * (Reach * c.Actor.Smb().MeleeReach), c.Actor);
        if (!Qc.Hit(t)) return;
        Vector3 org = t.EndPos - forward * 4f;
        if (t.Ent is not { } hit || !Qc.Damageable(hit))
        {
            Qc.FireSound(c.Actor, "impact/fist_hit.wav");
            Qc.Gunshot(org);
            return;
        }
        if (Qc.IsMonster(hit)) Qc.HitSound(hit, $"impact/fist_impact{1 + Qc.RandomInt(4)}.wav");
        SmbState s = hit.Smb();
        bool heavy = (s.Traits & (TargetTraits.Boss | TargetTraits.Stationary)) != 0;
        if (hit.MoveType is MoveType.Step or MoveType.Walk && !heavy)
        {
            Vector3 toss = QMath.Normalize(forward with { Z = 0f });
            bool undead = Qc.IsUndead(hit);
            Qc.LeaveGround(hit);
            hit.Velocity = toss * (undead ? 200f : 800f) + new Vector3(0f, 0f, undead ? 150f : 100f);
        }
        Qc.Damage(hit, c.Actor, c.Actor, Damage, DeathType);
        Qc.Blood(hit, org, Vector3.Zero, 20f);
    }
}

/// <summary>bladeofgrass.qc.</summary>
public sealed class BladeOfGrass : MeleeWeapon
{
    public BladeOfGrass() : base(QuakeWeaponId.Bladeofgrass)
    {
        Damage = 50f;
        Reach = 152f;
        ParryDelay = 0.1f;
        HitDelay = 0.3f;
        FireSound = "weapons/sword_swing.wav";
    }

    protected override void Swing(WeaponContext c) => StrikeAll(c, [(100f, -40f), (124f, -20f), (152f, 0f), (124f, 20f), (100f, 40f)], 2, Damage);

    protected override void HitBody(WeaponContext c, Entity target, Vector3 org)
    {
        Qc.HitSound(target, $"impact/hit_player{1 + Qc.RandomInt(4)}.wav");
        Qc.Blood(target, org, c.View.R * 20f - c.View.U * 5f, 20f);
    }

    protected override void HitWall(WeaponContext c, Vector3 org)
    {
        Qc.HitSound(c.Actor, $"weapons/leafattack{1 + Qc.RandomInt(4)}.wav", 0.8f);
        Qc.Gunshot(org);
    }
}

/// <summary>chainsaw.qc: three bites every half second for as long as the trigger is held.</summary>
public sealed class Chainsaw : MeleeWeapon
{
    public Chainsaw() : base(QuakeWeaponId.Chainsaw)
    {
        Damage = 24f;
        Reach = 64f;
        Refire = 0.55f;
    }

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        if (!fire)
        {
            c.Cancel();
            if (Qc.Time <= c.Time1) return;
            c.Time1 = Qc.Time + 0.1f;
            Qc.FireSound(c.Actor, "weapons/sawidle.wav");
        }
        else if (c.Ready) TryFire(c);
    }

    protected override void Fire(WeaponContext c)
    {
        Qc.HitSound(c.Actor, "weapons/sawatck.wav");
        Bite(c);
        c.After(0.2f, () => Bite(c));
        c.After(0.4f, () => Bite(c));
    }

    private void Bite(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 from = c.ShotOrigin(v) - v.U * 6f;
        TraceResult t = Qc.Trace(from, from + v.F * (Reach * c.Actor.Smb().MeleeReach), c.Actor);
        if (!Qc.Hit(t)) return;
        if (t.Ent is { } hit && Qc.Damageable(hit))
        {
            Qc.Blood(hit, t.EndPos, new Vector3(0f, 0f, 5f), 20f);
            if ((hit.Smb().Traits & TargetTraits.Metal) == 0) Qc.Effect(QuakeEffectId.Meatspray, c.Actor.Origin + v.F * 16f, v.F * 100f + v.R * (Qc.Crandom() * 150f));
            Qc.Damage(hit, c.Actor, c.Actor, SmbRules.Deathmatch == 0 ? Damage : 30f, DeathType);
            hit.Velocity *= 0.5f;
            Qc.FireSound(c.Actor, "weapons/sawguts.wav");
            Qc.Punch(c.Actor, -8f);
        }
        else
        {
            Qc.FireSound(c.Actor, "player/axhit2.wav");
            Qc.Effect(QuakeEffectId.TeSuperspike, t.EndPos - v.F * 4f);
        }
    }
}

/// <summary>corrupted_claws.qc.</summary>
public sealed class CorruptedClaws : MeleeWeapon
{
    public CorruptedClaws() : base(QuakeWeaponId.CorruptedClaws)
    {
        Damage = 80f;
        Reach = 86f;
        Refire = 0.33f;
        HitDelay = 0.1f;
        FireSound = "weapons/terra_swing.wav";
    }

    protected override void Swing(WeaponContext c) => StrikeAll(c, [(60f, -40f), (72f, -20f), (86f, 0f), (72f, 20f), (60f, 40f)], 2, Damage);
}

/// <summary>crowbar.qc.</summary>
public sealed class Crowbar : MeleeWeapon
{
    public Crowbar() : base(QuakeWeaponId.Crowbar)
    {
        Damage = 20f;
        Reach = 110f;
        Refire = 0.4f;
        HitDelay = 0.2f;
        FireSound = "weapons/cbar_miss1.wav";
    }

    protected override void HitBody(WeaponContext c, Entity target, Vector3 org)
    {
        Qc.HitSound(target, $"weapons/cbar_hitbod{1 + Qc.RandomInt(3)}.wav");
        Qc.Blood(target, org, Vector3.Zero, 20f);
    }

    protected override void HitWall(WeaponContext c, Vector3 org)
    {
        Qc.HitSound(c.Actor, Qc.Random() < 0.5f ? "weapons/cbar_hit1.wav" : "weapons/cbar_hit2.wav");
        Qc.Gunshot(org);
    }
}

/// <summary>
/// hammer.qc, the mission pack's Mjolnir as the modpack plays it: hold to charge through three stages, let go to swing. A miss
/// in the air throws the player forward, a blow on the ground throws the player up.
/// </summary>
[Weapon]
public sealed class Hammer : MeleeWeapon
{
    public const int SkinCount = 29;
    private const float LowUntil = 0.7f, MediumUntil = 1.35f;

    public Hammer() : base(QuakeWeaponId.Hammer)
    {
        Damage = 30f;
        Reach = 128f;
        Refire = 0.4f;
    }

    /// <summary>What a charge held for this long does: damage, force multiplier and the height of a hop off the ground.</summary>
    public static (int Stage, float Damage, float Force, float Hop) Charged(float held)
        => held < LowUntil ? (0, 30f, 0.2f, 64f) : held < MediumUntil ? (1, 80f, 2f, 128f) : (2, 200f, 4f, 192f);

    protected internal override void Raised(WeaponContext c)
    {
        if (c.Actor.Smb().Collected.Contains(Id)) Qc.Sound(c.Actor, SoundChannel.WeaponAuto, "weapons/ax1.wav", 0.5f);
    }

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        if (alt && !c.AltHeld && !fire && Qc.Time >= c.Time2)
        {
            c.Time2 = Qc.Time + 0.25f;
            SmbState s = c.Actor.Smb();
            s.HammerSkin = (s.HammerSkin + 1) % SkinCount;
        }
        if (!c.Flag)
        {
            if (!fire || !c.Ready) return;
            c.Flag = true;
            c.Time1 = Qc.Time;
            c.Count = 0;
            return;
        }
        int stage = Charged(Qc.Time - c.Time1).Stage;
        if (stage > c.Count)
        {
            c.Count = stage;
            Qc.Sound(c.Actor, SoundChannel.WeaponAuto, stage == 1 ? "hammer/charge_med.wav" : "hammer/charge_full.wav", stage == 1 ? 0.4f : 0.8f);
        }
        if (fire) return;
        float held = Qc.Time - c.Time1;
        c.Flag = false;
        Qc.FireSound(c.Actor, "weapons/ax1.wav");
        c.Prepare(Refire + 0.025f);
        Qc.OpenParry(c.Actor);
        c.After(0.025f, () => SwingHammer(c, held));
    }

    private void SwingHammer(WeaponContext c, float held)
    {
        (int stage, float damage, float force, float hop) = Charged(held);
        Entity actor = c.Actor;
        if (Qc.Parry(actor, null)) return;
        Axes v = c.View;
        Vector3 from = c.Eye - new Vector3(0f, 0f, 6f);
        TraceResult centre = Qc.Trace(from, from + v.F * 128f, actor);
        List<Entity> hits = Sweep(c, from, [(64f, -16f), (96f, -8f), (128f, 0f), (96f, 8f), (64f, 16f)], 2, out TraceResult? wall);
        if (hits.Count == 0 && wall is null)
        {
            if (!actor.OnGround)
            {
                actor.Velocity += v.F * (force * 125f);
                if (stage > 0) actor.Velocity = actor.Velocity with { Z = force * 60f };
                Qc.Sound(actor, SoundChannel.WeaponAuto, $"hammer/slice{stage + 1}.wav", stage == 0 ? 0.25f : stage == 1 ? 0.5f : 1f);
            }
            return;
        }
        bool quad = Qc.HasEffect(actor, QuakeStatusEffectId.Quad);
        foreach (Entity hit in hits)
        {
            if (Qc.Parry(actor, hit)) return;
            Qc.HitSound(hit, Qc.Random() < 0.5f ? "weapons/axhit1.wav" : "weapons/axhit2.wav");
            Qc.Blood(hit, Qc.Center(hit), Vector3.Zero, damage);
            if (Qc.IsMonster(hit) && Qc.Health(hit) <= damage)
            {
                Qc.HitSound(hit, "hammer/frying_pan.wav");
                Qc.Damage(hit, actor, actor, damage * 2f, DeathType);
            }
            if (hit.MoveType is MoveType.Step or MoveType.Walk && hit.Maxs.X <= 32f && Qc.IsAlive(hit) && (hit.Smb().Traits & TargetTraits.Boss) == 0
                && Qc.ValidTarget(hit, actor))
            {
                Vector3 flat = QMath.Normalize(v.F with { Z = 0f });
                Qc.LeaveGround(hit);
                hit.Velocity = flat * (force * (quad ? 250f : 135f)) + new Vector3(0f, 0f, force * (quad ? 50f : 25f));
            }
            Qc.Damage(hit, actor, actor, damage, DeathType);
        }
        if (hits.Count != 0) return;

        TraceResult surface = Qc.Hit(centre) ? centre : wall!.Value;
        actor.Velocity += v.F * (force * -55f);
        if (surface.PlaneNormal.Z > 0.71f)
        {
            Vector3 feet = actor.Origin + new Vector3(0f, 0f, actor.Mins.Z);
            float below = Qc.Trace(feet, feet - new Vector3(0f, 0f, 64f), actor).Fraction * 64f;
            actor.Velocity = actor.Velocity with { Z = MathF.Sqrt(MathF.Max(0f, 2f * (hop + 32f - below) * 800f)) };
        }
        Qc.LeaveGround(actor);
        Qc.Sound(actor, SoundChannel.WeaponAuto, stage == 2 ? "hammer/hammer_clang.wav" : "hammer/hammer_clang2.wav", stage == 0 ? 0.3f : stage == 1 ? 0.6f : 0.8f);
        Qc.Gunshot(surface.EndPos - v.F * 4f);
    }
}

/// <summary>katana.qc: a lunge at a distant target, then cuts until one lands.</summary>
public sealed class Katana : MeleeWeapon
{
    public Katana() : base(QuakeWeaponId.Katana)
    {
        Damage = 80f;
        Reach = 110f;
        Refire = 0.7f;
        ParryDelay = 0.1f;
        FireSound = "weapons/katana_swing2.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Entity actor = c.Actor;
        Vector3 centre = Qc.Center(actor), forward = c.View.F;
        Vector3 box = new(8f);
        TraceResult t = Api.Trace.Trace(centre, -box, box, centre + forward * (actor.OnGround ? 400f : 600f), MoveFilter.Normal, actor);
        if (t.Ent is { } prey && Qc.Damageable(prey))
        {
            float distance = (t.EndPos - centre).Length();
            if (distance > 110f)
            {
                actor.Velocity += forward * (distance * 2.5f) + new Vector3(0f, 0f, 800f * Qc.FrameTime);
                if (actor.WaterLevel < 2) Qc.LeaveGround(actor);
            }
        }
        c.Count = 0;
        c.After(ParryDelay, () => Qc.OpenParry(actor));
        for (int step = 4; step <= 6; step++) c.After(step * 0.1f, () => Cut(c));
    }

    private void Cut(WeaponContext c)
    {
        if (c.Count != 0) return;
        if (Qc.Parry(c.Actor, null)) { c.Count = 1; return; }
        Vector3 from = c.ShotOrigin(c.View);
        TraceResult t = Strike(c, from, Reach * c.Actor.Smb().MeleeReach, Damage);
        if (Qc.Hit(t)) c.Count = 1;
        if (t.Ent is { } hit && Qc.Damageable(hit)) Qc.FireSound(c.Actor, "weapons/katana_swing1.wav");
    }
}

/// <summary>meowmere.qc: every swing also throws a bouncing cat.</summary>
public sealed class Meowmere : MeleeWeapon
{
    public Meowmere() : base(QuakeWeaponId.Meowmere)
    {
        Damage = 80f;
        Reach = 120f;
        ParryDelay = 0.1f;
        FireSound = QuakeSounds.PathOf(QuakeSoundId.MeowmereSwing);
    }

    protected override void Swing(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v);
        QuakeProjectileManager.FromCatalog(c.Actor, Id, QuakeProjectileId.Cat, org + v.R * 8f, Qc.Aim(c.Actor, v, org, 1000f));
        base.Swing(c);
    }

    protected override void HitBody(WeaponContext c, Entity target, Vector3 org)
    {
        Qc.HitSound(target, "enviro/physics/trcut.wav");
        Qc.Blood(target, org, Vector3.Zero, 20f);
    }
}

/// <summary>northpole.qc: a stab that also throws an ice spear raining icicles, unless it meets a wall.</summary>
public sealed class NorthPole : MeleeWeapon
{
    public NorthPole() : base(QuakeWeaponId.Northpole)
    {
        Damage = 90f;
        Splash = 50f;
        Reach = 180f;
        Refire = 0.7f;
        FireSound = QuakeSounds.PathOf(QuakeSoundId.NorthpoleSwing);
    }

    protected override void Swing(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v);
        TraceResult t = Strike(c, org, Reach * c.Actor.Smb().MeleeReach, Damage);
        if (!Qc.Hit(t) || Qc.Damageable(t.Ent)) IceSpear(c.Actor, org, v.F);
    }

    private void IceSpear(Entity owner, Vector3 org, Vector3 dir)
    {
        float nextDrop = Qc.Time + 0.3f;
        int hits = 0;
        Dictionary<Entity, float> again = [];
        Entity spear = QuakeProjectileManager.Launch(new Shot(owner, Id, org, dir * 1000f + new Vector3(0f, 0f, 100f))
        {
            ClassName = "icespear", Look = QuakeProjectileId.IceSpear, Move = MoveType.Toss, Solid = Solid.Trigger, Gravity = 0.45f,
            Damage = Splash, Life = 10f,
            Touch = static (p, other) => { if (other.Solid == Solid.Bsp && !Qc.Damageable(other)) Shatter(p); },
        });
        QuakeProjectileManager.Every(spear, 0.001f, p =>
        {
            if (Qc.Time >= nextDrop)
            {
                nextDrop = Qc.Time + 0.15f;
                Icicle(owner, p.Origin);
            }
            bool any = false;
            foreach (Entity it in Qc.InRadius(p.Origin, 32f))
            {
                if (it == owner || !Qc.Damageable(it) || again.TryGetValue(it, out float at) && Qc.Time < at) continue;
                if (p.Smb().ClipGroup is { } group && it.Smb().ClipGroup == group) continue;
                again[it] = Qc.Time + 0.2f;
                QuakeProjectileManager.HitDirect(p, it, Qc.IsUndead(it) ? 120f : p.Smb().Dmg);
                any = true;
            }
            if (any && ++hits >= 3) Shatter(p);
        }, Shatter);
    }

    private static void Shatter(Entity p)
    {
        Qc.SoundAt(p.Origin, "ice_queen/frostshard_impact.wav");
        Qc.Remove(p);
    }

    private void Icicle(Entity owner, Vector3 org)
        => QuakeProjectileManager.Launch(new Shot(owner, Id, org, Vector3.UnitZ)
        {
            ClassName = "icicle", Look = QuakeProjectileId.Icicle, Move = MoveType.Toss, Damage = 40f, Life = 6f,
            Touch = static (p, other) =>
            {
                if (Qc.Damageable(other)) QuakeProjectileManager.HitDirect(p, other, p.Smb().Dmg);
                Shatter(p);
            },
        });
}

/// <summary>pan.qc. Holding it turns a third of all nails aside.</summary>
public sealed class FryingPan : MeleeWeapon
{
    public FryingPan() : base(QuakeWeaponId.Pan)
    {
        Damage = 45f;
        Reach = 120f;
        Refire = 0.6f;
        ParryDelay = 0.1f;
        FireSound = "weapons/ax1.wav";
    }

    private static string Ping()
    {
        float r = Qc.Random();
        return r < 0.33f ? "cook/ping1.wav" : r < 0.66f ? "cook/ping2.wav" : "cook/pong1.wav";
    }

    protected internal override void Raised(WeaponContext c) => c.Actor.Smb().DamageFilter = Counts;
    protected internal override void Lowered(WeaponContext c) => c.Actor.Smb().DamageFilter = null;

    /// <summary><c>Pan_CheckDamage</c>.</summary>
    private static bool Counts(Entity target, Entity? inflictor, Entity? attacker)
    {
        if (inflictor is not { ClassName: "spike" or "superspike" or "bullet" } || !Qc.IsAlive(target) || Qc.Random() > 0.35f) return true;
        Qc.HitSound(target, Ping(), 0.25f);
        return false;
    }

    protected override void HitBody(WeaponContext c, Entity target, Vector3 org)
    {
        if ((target.Smb().Traits & TargetTraits.Metal) != 0 || Qc.IsPlayer(target) && target.GetResource(ResourceType.Armor) > 0f) Qc.MeleeHitSound(target);
        else if (Qc.Health(target) <= Damage) Qc.HitSound(target, "cook/dpong.wav");
        else Qc.Sound(target, SoundChannel.ShotsAuto, "weapons/fryingpan_wack.wav", 1f, 1f, false, Math.Clamp(Qc.Random() * 2f, 0.5f, 1.5f));
        Qc.Blood(target, org, Vector3.Zero, 20f);
    }

    protected override void HitWall(WeaponContext c, Vector3 org)
    {
        Qc.SoundAt(org, Ping());
        Qc.Gunshot(org);
    }
}

/// <summary>pogo.qc: the stick has no attack of its own; it is what Keen bounces on.</summary>
public sealed class PogoStick() : QuakeWeaponBase(QuakeWeaponId.Pogo)
{
    protected internal override void Think(WeaponContext c, bool fire, bool alt) { }
}
