using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Math;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;
using static SMBMod.Server.Champions.ChampionTools;

namespace SMBMod.Server.Champions;

// Champions who throw, spit, summon projectiles or change shape.

/// <summary>Throws Teddy, who keeps everybody around him from harm.</summary>
public sealed class BeanBehavior() : ChampionBehavior(QuakeChampionId.Bean)
{
    private const float TeddyRadius = 120f, TeddyTime = 4f, FlightTime = 3f;

    public override void Ability(ChampionPlayer c)
    {
        Axes v = Qc.View(c.Player);
        float landBy = c.Now + FlightTime, until = 0f;
        Entity teddy = Place(c, "teddy", "progs/teddy.mdl", c.Player.Origin + new Vector3(0f, 0f, 16f), FlightTime + TeddyTime, self =>
        {
            if (until == 0f)
            {
                if (!QuakeGame.OnGround(self) && c.Now < landBy) return;
                until = c.Now + TeddyTime;
                Qc.Sound(self, SoundChannel.TriggerAuto, "player_bean/teddy.wav");
            }
            if (c.Now >= until)
            {
                Qc.Remove(self);
                return;
            }
            foreach (Entity it in Qc.InRadius(self.Origin, TeddyRadius))
                if (Qc.IsPlayer(it) && Qc.IsAlive(it) && (SmbRules.Deathmatch == 0 || it == c.Player))
                    StatusEffectManager.Extend(it, QuakeStatusEffectId.Invulnerability, 1f);
        });
        teddy.MoveType = MoveType.Toss;
        teddy.Velocity = v.F * 400f + v.U * 64f;
        c.Cooldown(c.Def.ActiveCooldown);
    }
}

/// <summary>Spits five grapes, one after the other.</summary>
public sealed class DuckBehavior() : ChampionBehavior(QuakeChampionId.Duck)
{
    public override void Ability(ChampionPlayer c)
    {
        for (int i = 0; i < 5; i++) c.After(0.25f * i, () => Grape(c));
        c.ActiveUntil = c.Now + c.Def.ActiveDuration;
        c.Cooldown(c.Def.ActiveCooldown);
    }

    private static void Grape(ChampionPlayer c)
    {
        Axes v = Qc.View(c.Player);
        Vector3 dir = Vector3.Normalize(v.F + v.R * (0.1f * Qc.Crandom()) + v.U * (0.1f * Qc.Crandom()));
        Qc.Sound(c.Player, SoundChannel.VoiceAuto, "player_duck/attack.wav");
        Throw(c, "grape", "", Qc.ShotOrigin(c.Player, v), dir * 300f, QuakeDeathType.Grape, 20f, 7f, MoveType.FlyMissile, look: QuakeProjectileId.Grape, touch: (p, other) =>
        {
            Qc.Sound(p, SoundChannel.ShotsAuto, "weapons/grape_impact.wav");
            Hit(p, other);
        });
    }
}

/// <summary>A horrible belch that freezes and poisons whoever stands in front. Max the dog comes along when monsters can be summoned.</summary>
public sealed class GrinchBehavior() : ChampionBehavior(QuakeChampionId.Grinch)
{
    private const float BelchReach = 120f, FreezeTime = 3f, PoisonTime = 7f, DogHealth = 1000f;

    public override void Ability(ChampionPlayer c)
    {
        c.Say("player_grinch/belch{0}.wav", 2);
        c.Cooldown(c.Def.ActiveCooldown);
        Vector3 forward = Qc.View(c.Player).F;
        foreach (Entity it in Foes(c.Player, c.Player.Origin, BelchReach, sight: true).ToArray())
        {
            if (Qc.IsPlayer(it) || IsBoss(it) || Vector3.Dot(it.Origin - c.Player.Origin, forward) <= 0f || !c.MayBump(it, FreezeTime + 2f)) continue;
            float until = c.Now + FreezeTime;
            // A monster that keeps being held back cannot walk or bite.
            Entity frozen = it;
            Place(c, "belch", "", it.Origin, FreezeTime, _ =>
            {
                if (frozen.IsFreed || !Qc.IsAlive(frozen)) return;
                frozen.Velocity = frozen.Velocity with { X = 0f, Y = 0f };
                frozen.NextThink = MathF.Max(frozen.NextThink, MathF.Min(until, Qc.Time + 0.15f));
            }, every: 0.05f);
            it.NextThink = MathF.Max(it.NextThink, c.Now + 0.15f);
            StatusEffectManager.Apply(it, QuakeStatusEffectId.Poisoned, PoisonTime);
        }
    }

    public override void Think(ChampionPlayer c, float dt)
    {
        if (c.Now < c.Time1) return;
        c.Time1 = c.Now + 3f;
        if (c.Linked is { IsFreed: false } dog && Qc.IsAlive(dog)) return;
        if (SmbRules.Deathmatch != 0 || Qc.SummonAlly?.Invoke("monster_rottweiler", c.Player.Origin + c.Facing.F * -48f, c.Player) is not { } max) return;
        max.Smb().Charmer = c.Player;
        max.Smb().DamageMod = 2f;
        max.NetName = "Max";
        SummonTools.SetHealth(max, SmbChallengesOneHealth ? 1f : MathF.Max(DogHealth, Qc.Health(max)));
        c.Linked = max;
    }

    private static bool SmbChallengesOneHealth => Shop.QuakeChallenges.Active(Shop.QuakeChallenge.OneHealth);

    public override void Clear(ChampionPlayer c)
    {
        if (c.Linked is { IsFreed: false } dog && Qc.IsAlive(dog)) SummonTools.Weaken(dog);
        c.Linked = null;
    }
}

/// <summary>Magic hits harder. The ability turns them into a monkey on land and into a mermaid in water.</summary>
public sealed class ShantaeBehavior() : ChampionBehavior(QuakeChampionId.Shantae)
{
    public override void Ability(ChampionPlayer c)
    {
        bool wet = c.Player.WaterLevel >= 2;
        QuakeChampionId form = wet ? QuakeChampionId.Mermaid : QuakeChampionId.Monkey;
        c.Say("player_shantae/transform{0}.wav", 7);
        c.Transform(form, 0f, QuakeChampions.Get(form).BaseHealth);
    }

    public override float Dealt(ChampionPlayer c, Entity target, float damage, string type, QuakeWeaponDef weapon)
        => weapon.Has(QuakeWeaponFlags.Mana) ? damage * 1.5f : damage;

    internal static void Back(ChampionPlayer c)
    {
        if (c.Form == QuakeChampionId.None) return;
        c.EndForm();
        Qc.Sound(c.Player, SoundChannel.PlayerAuto, "player_shantae/player_transform.wav");
        c.Cooldown(1f);
    }
}

/// <summary>At home in water, where the bubbles come in threes.</summary>
public sealed class MermaidBehavior() : ChampionBehavior(QuakeChampionId.Mermaid)
{
    public override void Ability(ChampionPlayer c) => ShantaeBehavior.Back(c);

    public override void Think(ChampionPlayer c, float dt)
    {
        if (!c.Firing || c.Now < c.Time1) return;
        c.Time1 = c.Now + 0.5f;
        Axes v = Qc.View(c.Player);
        Qc.Sound(c.Player, SoundChannel.WeaponSingle, "weapons/bubble_shoot.wav");
        int bubbles = c.Player.WaterLevel >= 2 ? 3 : 1;
        for (int i = 0; i < bubbles; i++)
        {
            Vector3 dir = Vector3.Normalize(v.F + v.R * (0.1f * (i - (bubbles - 1) / 2f)));
            Entity bubble = Throw(c, "bubble", "", Qc.ShotOrigin(c.Player, v), dir * 600f, QuakeDeathType.Generic, 20f, 7f, MoveType.FlyMissile,
                touch: Pop, look: QuakeProjectileId.MermaidBubble);
            bubble.Smb().DeathType = Qc.DeathTypeOf(QuakeWeaponId.Magic);
        }
    }

    private static void Pop(Entity bubble, Entity other)
    {
        Qc.Sound(bubble, SoundChannel.ShotsAuto, "weapons/bubble_impact.wav");
        Hit(bubble, other);
    }
}

/// <summary>Magic hits harder, and a fiend waits inside.</summary>
public sealed class KeylethBehavior() : ChampionBehavior(QuakeChampionId.Keyleth)
{
    public override void Ability(ChampionPlayer c)
    {
        QuakeChampionDef me = c.Def;
        c.Transform(QuakeChampionId.Demon, me.ActiveDuration, QuakeChampions.Get(QuakeChampionId.Demon).BaseHealth);
        c.Cooldown(me.ActiveCooldown);
    }

    public override float Dealt(ChampionPlayer c, Entity target, float damage, string type, QuakeWeaponDef weapon)
        => weapon.Has(QuakeWeaponFlags.Mana) ? damage * 1.5f : damage;
}

/// <summary>Juggles a ball nobody can see.</summary>
public sealed class MimeBehavior() : ChampionBehavior(QuakeChampionId.Mime)
{
    public override void Ability(ChampionPlayer c)
    {
        Axes v = Qc.View(c.Player);
        Qc.Sound(c.Player, SoundChannel.WeaponAuto, "weapons/sword_swing.wav");
        Throw(c, "mime_ball", "", Qc.ShotOrigin(c.Player, v), v.F * 700f + new Vector3(0f, 0f, 200f), QuakeDeathType.MimeBall, 30f, 7f, MoveType.Bounce, look: QuakeProjectileId.MimeBall, touch: (p, other) =>
        {
            Qc.Sound(p, SoundChannel.ShotsAuto, "player_mime/bounce.wav");
            if (Foe(other, c.Player) && c.MayBump(other, 0.1f)) QuakeProjectileManager.HitDirect(p, other, 30f);
        });
        c.Cooldown(c.Def.ActiveCooldown);
    }
}

/// <summary>Bores everybody to a standstill, and leaks healing milk when hurt.</summary>
public sealed class MasterShakeBehavior() : ChampionBehavior(QuakeChampionId.MasterShake)
{
    private const float TalkRadius = 600f, PoolTime = 4f;

    public override void Ability(ChampionPlayer c)
    {
        c.Voice("player_mshake/forbidden.wav");
        bool any = false;
        foreach (Entity it in Foes(c.Player, c.Player.Origin, TalkRadius, sight: true).Where(static e => !IsBoss(e)).ToArray())
        {
            StatusEffectManager.Apply(it, QuakeStatusEffectId.Slowness, c.Def.ActiveDuration);
            StatusEffectManager.Apply(it, QuakeStatusEffectId.Confused, c.Def.ActiveDuration);
            any = true;
        }
        if (any) c.ActiveUntil = c.Now + c.Def.ActiveDuration;
        c.Cooldown(any ? c.Def.ActiveCooldown : 3f);
    }

    public override void Hurt(ChampionPlayer c, Entity? attacker, float damage)
    {
        if (attacker is null || attacker == c.Player || damage * 1.5f < 10f) return;
        float healing = MathF.Min(damage, 100f);
        Entity drop = Place(c, "milk", "progs/s_milk.mdl", c.Player.Origin, PoolTime + 3f, self =>
        {
            if (self.Smb().Wait == 0f)
            {
                if (!QuakeGame.OnGround(self)) return;
                Api.Entities.SetModel(self, "progs/s_milkpool.mdl");
                self.Smb().Wait = c.Now + PoolTime;
            }
            if (c.Now >= self.Smb().Wait) Qc.Remove(self);
            else if (Qc.IsAlive(c.Player) && (c.Player.Origin - self.Origin).Length() < 48f && Qc.Heal(c.Player, healing, ignoreMax: false))
            {
                c.Voice("player_mshake/slurp.wav");
                Qc.Remove(self);
            }
        });
        drop.MoveType = MoveType.Toss;
        drop.Velocity = new Vector3(100f * Qc.Crandom(), 100f * Qc.Crandom(), 200f);
    }
}

/// <summary>Bones for everybody, a laser skull for whoever is close, and a moment of safety after every hit.</summary>
public sealed class PapyrusBehavior() : ChampionBehavior(QuakeChampionId.Papyrus)
{
    private const float SkullReach = 700f, LaserReach = 500f, LaserDamage = 50f, SafeTime = 0.5f;

    public override void Ability(ChampionPlayer c)
    {
        if (Qc.Random() < 0.1f) c.Voice("player_papyrus/talk.wav");
        Entity? target = SmbRules.Deathmatch != 0 ? null : Qc.NearbyTarget(c.Player, c.Player, SkullReach, Qc.View(c.Player).F);
        if (target is not null) Charge(c, target);
        else Bone(c);
        c.Cooldown(c.Def.ActiveCooldown);
    }

    private static void Bone(ChampionPlayer c)
    {
        Axes v = Qc.View(c.Player);
        Qc.Sound(c.Player, SoundChannel.WeaponAuto, "player_papyrus/throw.wav");
        float size = MathF.Max(0.3f, Qc.Random() * 3f);
        Entity bone = Throw(c, "bone", "progs/bone.mdl", Qc.ShotOrigin(c.Player, v), v.F * 300f + v.U * 200f, QuakeDeathType.Bonetrousle, 30f * size, 4f, MoveType.Bounce,
            touch: (p, other) =>
            {
                if (!Foe(other, c.Player) || c.Now < p.Smb().Wait) return;
                p.Smb().Wait = c.Now + 0.1f;
                QuakeProjectileManager.HitDirect(p, other, 30f * size);
            });
        bone.Smb().Scale = size;
    }

    private void Charge(ChampionPlayer c, Entity target)
    {
        Qc.Sound(c.Player, SoundChannel.WeaponAuto, "player_papyrus/laser_charge.wav");
        Axes f = c.Facing;
        Vector3 spot = c.Player.Origin + f.F * 48f + f.R * (Qc.Random() > 0.5f ? 32f : -32f) + new Vector3(0f, 0f, 24f);
        bool fired = false;
        c.ActiveUntil = c.Now + c.Def.ActiveDuration;
        Place(c, "skull", "progs/h_player_papyrus.mdl", spot, c.Def.ActiveDuration + 0.5f, self =>
        {
            if (fired) return;
            fired = true;
            Vector3 at = target.IsFreed ? spot + f.F : target.Origin + new Vector3(0f, 0f, 16f);
            Vector3 dir = Vector3.Normalize(at - spot);
            Vector3 end = Qc.Trace(spot, spot + dir * LaserReach, self, MoveFilter.NoMonsters).EndPos;
            Qc.Sound(self, SoundChannel.WeaponAuto, "player_papyrus/laser_fire.wav");
            Qc.Lightning(spot, end);
            Qc.LightningDamage(spot, end, self, c.Player, LaserDamage, QuakeDeath.HostName(QuakeDeathType.LaserSkull));
        }, every: c.Def.ActiveDuration);
    }

    public override float Taken(ChampionPlayer c, Entity? inflictor, Entity? attacker, float damage, string type)
    {
        if (damage <= 0f || attacker == c.Player) return damage;
        if (c.Now < c.PassiveTime) return SmbRules.Deathmatch != 0 ? damage * 0.5f : 0f;
        c.PassiveCooldown(SafeTime);
        return damage;
    }
}

/// <summary>A giant can rolls over everything in the way.</summary>
public sealed class PepsimanBehavior() : ChampionBehavior(QuakeChampionId.Pepsiman)
{
    private const float Speed = 500f, Damage = 60f, HalfSize = 48f, RollTime = 1.7f;

    public override void Ability(ChampionPlayer c)
    {
        Vector3 forward = c.Facing.F;
        Dictionary<Entity, float> hit = [];
        Entity can = Place(c, "pepsi_can", QuakeModels.PathOf(QuakeModelId.ProjectileCan), c.Player.Origin - forward * 150f, RollTime, self =>
        {
            foreach (Entity it in Foes(c.Player, self.Origin, HalfSize + 48f).ToArray())
            {
                Vector3 d = Vector3.Abs(it.Origin - self.Origin);
                if (d.X > HalfSize + 16f || d.Y > HalfSize + 16f || d.Z > HalfSize + 32f || hit.GetValueOrDefault(it) > c.Now) continue;
                hit[it] = c.Now + 0.5f;
                QuakeGame.Hurt(it, self, c.Player, Damage, QuakeDeathType.Crush);
            }
        }, every: 0.05f);
        can.MoveType = MoveType.Noclip;
        can.Velocity = forward * Speed;
        can.AVelocity = new Vector3(-400f, 0f, 0f);
        Qc.Sound(can, SoundChannel.TriggerAuto, "player_pepsiman/can_roll.wav");
        c.ActiveUntil = c.Now + RollTime;
        c.Cooldown(c.Def.ActiveCooldown);
    }
}

/// <summary>What Poop Head and Sorlag share: a series of spits that leave pools behind.</summary>
public abstract class SpitBehavior(QuakeChampionId id) : ChampionBehavior(id)
{
    protected const float PoolTime = 4.1f, PoolRadius = 40f;

    public override void Ability(ChampionPlayer c)
    {
        int more = Math.Clamp(ChampionCvars.PoopCount.Int, 0, 32);
        for (int i = 0; i <= more; i++) c.After(0.16f * i, () => Spit(c));
        c.ActiveUntil = c.Now + 0.16f * more;
        c.Cooldown(c.Def.ActiveCooldown);
    }

    protected abstract void Spit(ChampionPlayer c);

    protected static void Launch(ChampionPlayer c, Vector3 velocity, string model, string pool, QuakeDeathType cause, QuakeStatusEffectId effect)
    {
        Vector3 org = c.Player.Origin + new Vector3(0f, 0f, 16f);
        Throw(c, "spit", model, org, velocity, cause, 15f, 5f, MoveType.Toss, touch: (p, other) =>
        {
            if (Foe(other, c.Player))
            {
                QuakeProjectileManager.HitDirect(p, other, 15f);
                StatusEffectManager.Extend(other, effect, 30f);
            }
            else
            {
                Place(c, "spit_pool", pool, p.Origin, PoolTime, self =>
                {
                    foreach (Entity it in Foes(c.Player, self.Origin, PoolRadius).ToArray()) StatusEffectManager.Extend(it, effect, 30f);
                });
            }
            Qc.Remove(p);
        });
    }
}

/// <summary>Spits in every direction. The pools are poisonous.</summary>
public sealed class PoopHeadBehavior() : SpitBehavior(QuakeChampionId.PoopHead)
{
    protected override void Spit(ChampionPlayer c)
    {
        Vector3 side = new(400f * Qc.Crandom(), 400f * Qc.Crandom(), 100f);
        Qc.Sound(c.Player, SoundChannel.WeaponAuto, "player_sorlag/acidspit.wav");
        Launch(c, side, "progs/s_sorspit.mdl", "progs/s_mayo.mdl", QuakeDeathType.Trap, QuakeStatusEffectId.Poisoned);
    }
}

/// <summary>Spits acid forward. It eats armor.</summary>
public sealed class SorlagBehavior() : SpitBehavior(QuakeChampionId.Sorlag)
{
    protected override void Spit(ChampionPlayer c)
    {
        Qc.Sound(c.Player, SoundChannel.WeaponAuto, "player_sorlag/acidspit.wav");
        Launch(c, Qc.View(c.Player).F * 600f + new Vector3(0f, 0f, 200f), "progs/s_sorspit.mdl", "progs/s_sorpool.mdl", QuakeDeathType.Slime, QuakeStatusEffectId.Corrosion);
    }
}
