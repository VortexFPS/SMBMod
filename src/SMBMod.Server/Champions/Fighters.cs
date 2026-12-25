using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using QuakeAmmo = SMBMod.Shared.Catalogs.QuakeAmmo;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Math;
using VortexArena.Common.Services;
using VortexArena.Common.Gameplay;
using static SMBMod.Server.Champions.ChampionTools;

namespace SMBMod.Server.Champions;

// Champions who hit harder, last longer or get angry.

/// <summary>Slow and thick-skinned, with a taste for rockets. The ability is a short burst of speed.</summary>
public sealed class BigJohnBehavior() : ChampionBehavior(QuakeChampionId.BigJohn)
{
    private const float OwnDamage = 0.2f;

    public override void Ability(ChampionPlayer c)
    {
        Qc.Sound(c.Player, SoundChannel.PlayerAuto, "player_bigjohn/ability.wav");
        c.Say("player_bigjohn/bigjabl{0}.wav", 2);
        c.ActiveUntil = c.Now + c.Def.ActiveDuration;
        c.Cooldown(c.Def.ActiveCooldown);
    }

    /// <summary>His own rockets hardly tickle.</summary>
    public override float Taken(ChampionPlayer c, Entity? inflictor, Entity? attacker, float damage, string type)
        => attacker == c.Player ? damage / c.Def.DamageTaken * OwnDamage : damage;

    public override float Dealt(ChampionPlayer c, Entity target, float damage, string type, QuakeWeaponDef weapon)
        => weapon.Ammo is QuakeAmmo.Rockets or QuakeAmmo.MultiRockets ? damage * 1.5f : damage;
}

/// <summary>Bats drink for him, and a blow that should kill makes him angry instead.</summary>
public sealed class CalebBehavior() : ChampionBehavior(QuakeChampionId.Caleb)
{
    public const int HeartsToLive = 3;
    private const float HeartTime = 5f, BatRadius = 250f, BatDamage = 5f;

    public override int Charges(ChampionPlayer c) => c.Flag ? Math.Max(0, c.Count) : 0;

    public override void Activate(ChampionPlayer c) => c.Time3 = c.Now + 10f + Qc.Random() * 15f;

    public override void Ability(ChampionPlayer c)
    {
        c.Cooldown(c.Def.ActiveCooldown);
        c.ActiveUntil = c.Now + c.Def.ActiveDuration;
        Qc.Sound(c.Player, SoundChannel.Player, "player_caleb/bats.wav");
        Entity bats = Place(c, "bats", "progs/bats.mdl", c.Player.Origin, c.Def.ActiveDuration, self =>
        {
            self.Origin = c.Player.Origin;
            if (c.Now < self.Smb().Wait) return;
            self.Smb().Wait = c.Now + 0.5f;
            foreach (Entity it in Foes(c.Player, c.Player.Origin, BatRadius, sight: true).Where(static e => !Qc.IsUndead(e)).Take(3).ToArray())
            {
                float before = Qc.Health(it);
                QuakeGame.Hurt(it, self, c.Player, BatDamage, QuakeDeathType.VampireBats);
                float drunk = before - MathF.Max(0f, Qc.Health(it));
                if (drunk > 0f) Qc.Heal(c.Player, drunk, ignoreMax: false);
            }
        }, every: 0.05f);
        c.Things.Add(bats);
    }

    public override void Think(ChampionPlayer c, float dt)
    {
        if (!c.Flag)
        {
            if (c.Now < c.Time3) return;
            c.Time3 = c.Now + 10f + Qc.Random() * 15f;
            c.Voice($"quips/{1027 + Qc.RandomInt(12)}.wav");
            return;
        }
        c.Time3 = c.Now + 10f + Qc.Random() * 15f;
        if (c.Now >= c.Time2)
        {
            c.Voice("player_caleb/heartbeat.wav");
            c.Time2 = c.Now + 1.8f;
        }
        if (c.Now < c.Time1) return;
        c.Time1 = c.Now + HeartTime;
        c.PassiveCooldown(HeartTime);
        if (--c.Count >= 0) return;
        Entity? killer = c.Linked is { IsFreed: false } alive ? alive : null;
        c.Flag = false;
        c.Count = 0;
        QuakeGame.Hurt(c.Player, killer, killer, 4000f, QuakeDeathType.Generic);
    }

    /// <summary>While the rage lasts only the world itself can end it.</summary>
    public override float Taken(ChampionPlayer c, Entity? inflictor, Entity? attacker, float damage, string type) => c.Flag ? 0f : damage;

    public override bool Survive(ChampionPlayer c, Entity? attacker)
    {
        if (c.Flag) return true;
        c.Flag = true;
        c.Count = 0;
        c.Linked = attacker;
        c.Health = 1f;
        c.Time1 = c.Now + HeartTime;
        c.Time2 = c.Now;
        c.PassiveCooldown(HeartTime);
        c.Module.Tell(c.Player, $"Blood rage! Kill {HeartsToLive} to live");
        return true;
    }

    public override void Killed(ChampionPlayer c, Entity victim)
    {
        if (!c.Flag) return;
        c.Time1 = c.Now + HeartTime;
        c.PassiveCooldown(HeartTime);
        if (++c.Count < HeartsToLive) return;
        c.Flag = false;
        c.Count = 0;
        c.PassiveTime = 0f;
        c.Health = MathF.Max(c.Health, 100f);
    }
}

/// <summary>Armor pickups charge an energy shield, and plasma burns hotter.</summary>
public sealed class ChiefBehavior() : ChampionBehavior(QuakeChampionId.Chief)
{
    private const float ShieldTime = 20f;

    public override float Dealt(ChampionPlayer c, Entity target, float damage, string type, QuakeWeaponDef weapon)
        => weapon.Ammo is QuakeAmmo.Cells or QuakeAmmo.Plasma ? damage * 1.5f : damage;

    public override void GotArmor(ChampionPlayer c, float before)
    {
        StatusEffectManager.Apply(c.Player, QuakeStatusEffectId.FieldGen, ShieldTime, c.Player.GetResource(ResourceType.Armor));
        c.PassiveCooldown(ShieldTime);
    }
}

/// <summary>It looks like you are trying to fight a war. Would you like help?</summary>
public sealed class ClippyBehavior() : ChampionBehavior(QuakeChampionId.Clippy)
{
    private static readonly string[] Tips =
    [
        "It looks like you're trying to survive. Would you like help?",
        "It looks like you're holding a weapon. Press fire to use it!",
        "Did you know? Monsters are easier to fight when they are dead.",
        "It looks like you're lost. Have you tried going the other way?",
        "Tip: walking into lava is not recommended.",
        "It looks like you're writing a suicide note. Would you like a template?",
    ];

    public override void Activate(ChampionPlayer c) => c.Time1 = c.Now + 30f + Qc.Random() * 120f;

    public override void Think(ChampionPlayer c, float dt)
    {
        if (c.Now < c.Time1) return;
        c.Time1 = c.Now + 30f + Qc.Random() * 120f;
        Talk(c, Tips[Qc.RandomInt(Tips.Length)]);
    }

    public override void Hurt(ChampionPlayer c, Entity? attacker, float damage)
    {
        if (c.Health - damage > 50f || c.Now < c.Time2) return;
        c.Time2 = c.Now + 20f;
        Talk(c, "It looks like you're running low on health. Would you like to find a health box?");
    }

    private static void Talk(ChampionPlayer c, string text)
    {
        c.Voice("player_clippy/talk.wav");
        c.Module.Tell(c.Player, text);
    }
}

/// <summary>So crazy that everything goes for him first.</summary>
public sealed class CrazyDaveBehavior() : ChampionBehavior(QuakeChampionId.CrazyDave)
{
    private const float TauntRadius = 768f;

    public override void Activate(ChampionPlayer c) => c.Time1 = c.Now + 20f + Qc.Random() * 20f;

    public override void Ability(ChampionPlayer c)
    {
        c.Voice("player_crazydave/awooga.wav");
        foreach (Entity it in Qc.InRadius(c.Player.Origin, TauntRadius))
        {
            if (!Qc.IsMonster(it) || !Qc.IsAlive(it) || it.Enemy is null || it.Smb().Charmer is not null) continue;
            it.Enemy = c.Player;
        }
        c.Cooldown(c.Def.ActiveCooldown);
    }

    public override void Think(ChampionPlayer c, float dt)
    {
        if (c.Now < c.Time1) return;
        c.Time1 = c.Now + 20f + Qc.Random() * 20f;
        c.Say("player_crazydave/talk{0}.wav", 13);
    }

    public override float Taken(ChampionPlayer c, Entity? inflictor, Entity? attacker, float damage, string type)
    {
        bool taco = Qc.HasEffect(c.Player, QuakeStatusEffectId.TacoPower);
        float wanted = SmbRules.Deathmatch != 0 ? taco ? 0.6f : 0.75f : taco ? 0.3f : 0.5f;
        return damage / c.Def.DamageTaken * wanted;
    }
}

/// <summary>Keyleth as a fiend: claws on the ground, and a jump that lands on somebody.</summary>
public sealed class DemonBehavior() : ChampionBehavior(QuakeChampionId.Demon)
{
    private const float Reach = 102f;

    public override void Think(ChampionPlayer c, float dt)
    {
        if (c.Now < c.ActiveUntil) Bash(c, 70f, 120f, 50f, 125f, 0.5f, QuakeDeathType.Crush, "shambler/smack.wav");
        if (!c.Firing || !c.OnGround || c.Now < c.Time1) return;
        c.Time1 = c.Now + 1.5f;
        c.After(0.5f, () => Claw(c, 1f));
        c.After(1.1f, () => Claw(c, -1f));
    }

    public override void Jump(ChampionPlayer c, ref MutatorHooks.PlayerJumpArgs args, bool fresh)
    {
        if (!fresh || !c.OnGround || c.Flat.Length() >= c.MaxSpeed * 0.8f) return;
        c.Player.Velocity += c.Facing.F * 600f;
        args.JumpHeight = MathF.Max(args.JumpHeight, 300f);
        c.ActiveUntil = c.Now + 1f;
        c.Voice("demon/djump.wav");
    }

    private static void Claw(ChampionPlayer c, float side)
    {
        Player p = c.Player;
        Axes v = Qc.View(p);
        Vector3 from = Qc.ShotOrigin(p, v);
        Entity? target = Qc.Trace(from, from + v.F * Reach, p).Ent;
        if (target is null || !Foe(target, p)) target = Foes(p, p.Origin + v.F * 48f, 60f, sight: true).FirstOrDefault();
        if (target is null) return;
        float damage = 60f + 15f * Qc.Random();
        QuakeGame.Hurt(target, p, p, Qc.IsPlayer(target) ? damage * 0.5f : damage, QuakeDeathType.Generic);
        Qc.Blood(target, Qc.Center(target), v.R * (side * 200f), damage);
        Qc.HitSound(p, "demon/dhit2.wav");
    }
}

/// <summary>Rip and tear. Shotguns and fists hit harder, some shots are free, and nothing is left of the dead.</summary>
public sealed class DoomBehavior() : ChampionBehavior(QuakeChampionId.Doom)
{
    public const float FreeShots = 0.2f;
    private const float GibHealth = -200f;

    public override float Dealt(ChampionPlayer c, Entity target, float damage, string type, QuakeWeaponDef weapon)
        => weapon.Has(QuakeWeaponFlags.Melee) ? damage * 3f
            : weapon.Id is QuakeWeaponId.Shotgun or QuakeWeaponId.SuperShotgun ? damage * 1.5f : damage;

    public override void Killed(ChampionPlayer c, Entity victim)
    {
        if (!Qc.IsMonster(victim) || IsBoss(victim) || Qc.Health(victim) <= GibHealth) return;
        // The next look at its health decides between a corpse and gibs.
        victim.SetResourceExplicit(ResourceType.Health, GibHealth);
    }
}

/// <summary>A knight with a sword to charge with and a shield to stand behind.</summary>
public sealed class GalenaBehavior() : ChampionBehavior(QuakeChampionId.Galena)
{
    private const float ChargeReach = 120f, ChargeDamage = 40f, DodgeTime = 0.33f;

    public static bool Charging(ChampionPlayer c)
        => c.Firing2 && Holding(c) == QuakeWeaponId.Sword && c.Player.Velocity.LengthSquared() > 1f
            && Vector3.Dot(Vector3.Normalize(c.Player.Velocity), c.Facing.F) >= 0.3f;

    public static bool Blocking(ChampionPlayer c) => c.Firing2 && !QuakeWeapons.Get(Holding(c)).Has(QuakeWeaponFlags.TwoHanded);

    public override float SpeedScale(ChampionPlayer c)
    {
        // The catalog speed is that of a plain walk.
        float walk = c.Def.SpeedScale;
        return Charging(c) ? 2.5f / walk : Blocking(c) ? 0.25f / walk : 1f;
    }

    public override void Ability(ChampionPlayer c)
    {
        Player p = c.Player;
        float speed = p.Velocity.Length();
        if (!c.OnGround || Charging(c) || speed > c.MaxSpeed * 1.01f || speed <= c.MaxSpeed * 0.5f) return;
        if (p.MovementForward == 0f && p.MovementRight == 0f) return;
        p.Velocity += c.WishDirection * 300f + new Vector3(0f, 0f, 200f);
        QuakeGame.ClearOnGround(p);
        c.ActiveUntil = c.Now + DodgeTime;
        c.Cooldown(c.Def.ActiveCooldown);
        c.Voice("player_galena/plyrjmp8.wav");
    }

    public override void Think(ChampionPlayer c, float dt)
    {
        if (!Charging(c)) return;
        Player p = c.Player;
        WeaponContext hands = QuakeWeaponRegistry.Context(p, 0);
        hands.AttackFinished = MathF.Max(hands.AttackFinished, c.Now + 0.25f);
        if (c.Now < c.Time1) return;
        c.Time1 = c.Now + 0.1f;
        Vector3 from = Qc.ShotOrigin(p, c.Facing);
        var hit = Qc.Trace(from, from + c.Facing.F * ChargeReach, p);
        if (!Qc.Hit(hit)) return;
        if (hit.Ent is { } target && Qc.Damageable(target))
        {
            Qc.Damage(target, p, p, ChargeDamage, Qc.DeathTypeOf(QuakeWeaponId.Sword));
            Qc.MeleeHitSound(target);
        }
        else if (p.Velocity.Length() >= c.MaxSpeed * 0.8f) Qc.HitSound(p, "player/axhit2.wav");
    }

    public override float Taken(ChampionPlayer c, Entity? inflictor, Entity? attacker, float damage, string type)
        => c.Now < c.ActiveUntil ? 0f : Blocking(c) ? damage * (SmbRules.Deathmatch != 0 ? 0.6f : 0.25f) : damage;
}

/// <summary>Knows where armor is weak.</summary>
public sealed class GordonBehavior() : ChampionBehavior(QuakeChampionId.Gordon)
{
    public override float Dealt(ChampionPlayer c, Entity target, float damage, string type, QuakeWeaponDef weapon)
    {
        if (Qc.IsPlayer(target)) return target.GetResource(ResourceType.Armor) > 0f ? damage * 1.5f : damage;
        return (target.Smb().Traits & TargetTraits.Metal) != 0 ? damage * 2f : damage;
    }
}

/// <summary>A small knight with a big temper.</summary>
public sealed class SquireBehavior() : ChampionBehavior(QuakeChampionId.Squire)
{
    private const float FullRage = 100f, Rest = 20f;

    public override int Charges(ChampionPlayer c) => (int)c.Charge;

    public override float SpeedScale(ChampionPlayer c) => c.Flag ? c.Def.ActiveSpeedScale / c.Def.SpeedScale : 1f;

    public override void Ability(ChampionPlayer c)
    {
        if (c.Flag) return;
        Qc.Sound(c.Player, SoundChannel.PlayerAuto, Qc.Random() < 0.15f ? "player_squire/reee.wav" : "player_squire/rage_activate.wav");
        c.Flag = true;
        c.Player.Skin = 1;
        c.Charge = FullRage;
        c.Time1 = c.Now + 0.2f;
        c.Time2 = c.Now;
        c.Cooldown(Rest);
    }

    public override void Think(ChampionPlayer c, float dt)
    {
        if (!c.Flag) return;
        c.ActiveUntil = c.Now + 0.1f;
        if (c.Now >= c.Time2)
        {
            c.Time2 = c.Now + 2.5f;
            Qc.Sound(c.Player, SoundChannel.Player, "player_squire/rage_loop.wav");
        }
        if (c.Now <= c.Time1) return;
        c.Time1 = c.Now + 0.2f;
        c.Charge -= SmbRules.Deathmatch != 0 ? 2f : 1f;
        if (c.Charge > 0f) return;
        Clear(c);
        Qc.Sound(c.Player, SoundChannel.PlayerAuto, "player_squire/rage_deactivate.wav");
        c.Cooldown(Rest);
    }

    public override void Clear(ChampionPlayer c)
    {
        if (!c.Flag) return;
        c.Flag = false;
        c.Charge = 0f;
        c.Player.Skin = 0;
        QuakeGame.StopSound(c.Player, SoundChannel.Player);
    }

    public override float Dealt(ChampionPlayer c, Entity target, float damage, string type, QuakeWeaponDef weapon) => c.Flag ? damage * 1.5f : damage;

    public override void Killed(ChampionPlayer c, Entity victim)
    {
        bool deathmatch = SmbRules.Deathmatch != 0;
        if (c.Flag && (deathmatch || !Qc.IsPlayer(victim))) c.Charge = MathF.Min(FullRage, c.Charge + (deathmatch ? 15f : 5f));
    }
}

/// <summary>Earns her wings with time and with kills.</summary>
public sealed class EnyoBehavior() : ChampionBehavior(QuakeChampionId.Enyo)
{
    public const float FullCharge = 100f;
    private const float WingHealth = 100f;

    private static readonly string[] Lines = ["beloved", "didthathurt", "dogethis", "downboy", "maniaclaugh", "scrapeoffthefloor", "targetlocked"];

    public override int Charges(ChampionPlayer c) => (int)c.Charge;

    public override void Ability(ChampionPlayer c)
    {
        if (c.Charge < FullCharge) return;
        c.Transform(QuakeChampionId.Valkyrie, c.Def.ActiveDuration, WingHealth);
        c.Cooldown(QuakeChampions.Get(QuakeChampionId.Enyo).ActiveCooldown);
    }

    public override void Think(ChampionPlayer c, float dt)
    {
        if (c.Now <= c.Time1) return;
        c.Time1 = c.Now + 0.2f;
        Add(c, SmbRules.Deathmatch != 0 ? 2f : 1f);
    }

    public override void Killed(ChampionPlayer c, Entity victim)
    {
        bool deathmatch = SmbRules.Deathmatch != 0;
        if (!deathmatch && Qc.IsPlayer(victim)) return;
        Add(c, deathmatch ? 15f : 5f);
        if (Qc.Random() < 0.15f) c.Voice($"player_enyo/taunts/{Lines[Qc.RandomInt(Lines.Length)]}.wav");
    }

    private static void Add(ChampionPlayer c, float charge)
    {
        if (c.Charge >= FullCharge) return;
        c.Charge = MathF.Min(FullCharge, c.Charge + charge);
        if (c.Charge >= FullCharge)
            Qc.Sound(c.Player, SoundChannel.Auto, Qc.Random() <= 0.1f ? "player_enyo/friesdone.wav" : "player_enyo/wings_got.wav");
    }
}

/// <summary>A kiwi. It can say "kiwi".</summary>
public sealed class KiwiBehavior() : ChampionBehavior(QuakeChampionId.Kiwi)
{
    public override void Think(ChampionPlayer c, float dt)
    {
        if (!c.Firing || c.Now < c.Time1) return;
        c.Time1 = c.Now + 1f;
        c.Voice("kiwi/kiwi.wav");
    }
}

/// <summary>A Dryad gone bad: hard to hurt and quick to kill, but the corruption eats whoever stays too long.</summary>
public sealed class CorruptedBehavior() : ChampionBehavior(QuakeChampionId.Corrupted)
{
    public const float Limit = 10f;

    public override int Charges(ChampionPlayer c) => (int)c.Corruption;

    public override void Ability(ChampionPlayer c)
    {
        if (c.Form != Id) return;
        c.EndForm();
        c.Cooldown(1f);
        c.Voice("player_dryad/player_transform.wav");
    }

    public override void Think(ChampionPlayer c, float dt)
    {
        c.Corruption = MathF.Min(Limit, c.Corruption + dt * 0.5f);
        if (c.Now < c.ActiveUntil && !Qc.HasEffect(c.Player, QuakeStatusEffectId.PowerShield))
        {
            foreach (Entity it in Touching(c))
            {
                if (Vector3.Dot(it.Origin - c.Player.Origin, c.Facing.F) < 0f || !c.MayBump(it, 0.5f)) continue;
                Push(it, c.Facing.F, 300f, 125f);
                Qc.Damage(it, c.Player, c.Player, Qc.IsUndead(it) ? 120f : 60f, Qc.DeathTypeOf(QuakeWeaponId.CorruptedClaws));
                Qc.HitSound(c.Player, "impact/hit_player4.wav");
            }
        }
        if (c.Corruption < Limit || c.Now < c.Time1) return;
        c.Time1 = c.Now + 0.5f;
        c.Say("player_corrupted/corrupt_damage{0}.wav", 2);
        QuakeGame.Hurt(c.Player, null, null, 5f, QuakeDeathType.Generic);
    }

    public override void Physics(ChampionPlayer c, ref GameHooks.PlayerPhysicsModifyArgs args)
    {
        if (!c.Firing2 || !c.OnGround || c.Now < c.ActiveUntil || c.Player.Velocity.Length() >= c.MaxSpeed * 0.6f) return;
        QuakeWeaponRegistry.Context(c.Player, 0).AttackFinished = c.Now + 0.5f;
        GoatBehavior.Leap(c, 700f, 100f, 0.7f);
    }
}
