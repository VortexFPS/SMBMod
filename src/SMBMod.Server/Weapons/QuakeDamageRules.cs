using System.Numerics;
using SMBMod.Server.StatusEffects;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Math;
using VortexArena.Common.Services;
using VortexArena.Engine.Collision;

namespace SMBMod.Server.Weapons;

/// <summary>
/// The middle of <c>T_Damage</c>: everything that changes how much a hit hurts, in the original's order, run inside the
/// host's damage pipeline while installed. Quake's knockback and armour replace the host's.
///
/// Nothing else should apply Quad, armour or status effects to damage, or they count twice.
/// </summary>
public static class QuakeDamageRules
{
    /// <summary>Starts the death type of damage that comes from no weapon, such as <c>quake_burning</c>.</summary>
    public const string Prefix = "quake_";

    /// <summary>Hit types added to a death type: magic meets mage armour, a discharge does not hurt a wetsuit.</summary>
    public const string Magic = "magic", Discharge = "discharge";

    private const int EfBrightField = 1;

    /// <summary>
    /// More multipliers, for champions and game modes: target, inflictor, attacker, damage so far, death type → new damage.
    /// Runs just before Quad.
    /// </summary>
    public static event Func<Entity, Entity?, Entity?, float, string, float>? Modify;

    /// <summary>Raised when a weapon or effect of the modpack kills something: victim, attacker, death type.</summary>
    public static event Action<Entity, Entity?, string>? Killed;

    public static bool Installed { get; private set; }

    private static TraceService? _trace;
    private static bool _hostMissileRule;

    private static bool _useCoreRules;

    internal static bool Handles(string? type) => !_useCoreRules || Qc.WeaponOf(type) != QuakeWeaponId.None
        || type is Prefix + "burning" or Prefix + "poisoned" or Prefix + "withering";

    public static void Install(bool useCoreRules = false)
    {
        if (Installed) return;
        _useCoreRules = useCoreRules;
        MutatorHooks.DamageCalculate.Add(Calculate);
        GameHooks.PlayerDamageSplitHealthArmor.Add(Split);
        ResourceHooks.GetResourceLimit.Add(Limit);
        // Quake expands missiles against monsters only.
        _trace = Api.Trace as TraceService;
        if (_trace is not null)
        {
            _hostMissileRule = _trace.MissileGrowsOnlyAgainstMonsters;
            _trace.MissileGrowsOnlyAgainstMonsters = true;
        }
        Installed = true;
    }

    public static void Uninstall()
    {
        if (!Installed) return;
        MutatorHooks.DamageCalculate.Remove(Calculate);
        GameHooks.PlayerDamageSplitHealthArmor.Remove(Split);
        ResourceHooks.GetResourceLimit.Remove(Limit);
        if (_trace is not null) _trace.MissileGrowsOnlyAgainstMonsters = _hostMissileRule;
        _trace = null;
        Installed = _useCoreRules = false;
        Modify = null;
        Killed = null;
    }

    /// <summary>
    /// The items keep Quake's own limits when they give something. The host's (200 health, 60 shells) would be applied the
    /// next time anything is taken away, so whoever carries Quake weapons is freed from them.
    /// </summary>
    private static bool Limit(ref ResourceHooks.GetResourceLimitArgs args)
    {
        if (args.Entity.Smb().Owned.Count != 0) args.Limit = Resources.HardLimit;
        return false;
    }

    private static bool Calculate(ref MutatorHooks.DamageCalculateArgs args)
    {
        Entity target = args.Target;
        SmbState t = target.Smb();
        if (!Handles(args.DeathType)) return false;
        float before = args.Damage, damage = before;
        string type = args.DeathType;
        QuakeWeaponId weapon = Qc.WeaponOf(type);
        bool self = args.Attacker == target;

        if (args.Attacker is { } mage && Qc.MageArmor(mage)) damage *= 1.2f;
        if (!Qc.ValidTarget(target, args.Attacker)
            || DeathTypes.HasHitType(type, Discharge) && StatusEffectManager.IsActive(target, QuakeStatusEffectId.Wetsuit)
            || t.DamageFilter?.Invoke(target, args.Inflictor, args.Attacker) == false)
        {
            args.Damage = args.MirrorDamage = 0f;
            args.Force = Vector3.Zero;
            return false;
        }

        if (Qc.HasPassive(target, QuakePassive.Sponge) && type != DeathTypes.Kill) damage = MathF.Min(damage, 50f);
        if (args.Inflictor is { } shot && StatusEffectManager.IsActive(target, QuakeStatusEffectId.PowerShield) && InFront(target, shot, 0f))
        {
            damage *= shot.ClassName == "lava_spike" ? 0.7f : 0.3f;
            if (Qc.Time > t.ShieldSoundTime)
            {
                t.ShieldSoundTime = Qc.Time + 0.5f;
                Qc.Sound(target, SoundChannel.Item, "shield/hit.wav");
            }
        }
        if (t.Cannon is not null) damage *= 0.5f;
        damage *= StatusEffectManager.Modifiers(target).DamageTaken;
        if (args.Attacker is { } attacker)
        {
            damage *= StatusEffectManager.Modifiers(attacker).DamageDealt * attacker.Smb().DamageMod;
        }
        if (Modify is { } modify)
            foreach (Func<Entity, Entity?, Entity?, float, string, float> step in modify.GetInvocationList().Cast<Func<Entity, Entity?, Entity?, float, string, float>>())
                damage = step(target, args.Inflictor, args.Attacker, damage, type);

        if (!self && StatusEffectManager.IsActive(target, QuakeStatusEffectId.EmpathyShields))
        {
            if (args.Attacker is { } hurtBack && !StatusEffectManager.IsActive(hurtBack, QuakeStatusEffectId.EmpathyShields))
            {
                damage *= 0.5f;
                Qc.Damage(hurtBack, target, target, damage, type);
            }
            if (Qc.Time > t.EmpathySoundTime)
            {
                t.EmpathySoundTime = Qc.Time + 0.5f;
                Qc.Sound(target, SoundChannel.Item, "hipitems/empathy2.wav");
            }
        }
        if (!self && StatusEffectManager.IsActive(target, QuakeStatusEffectId.JumpBoots)
            && (args.Attacker is { } below && target.Origin.Z > below.Origin.Z || args.Inflictor is { } under && target.Origin.Z > under.Origin.Z))
            damage *= 0.5f;

        // Host weapons keep the host's knockback.
        if (weapon != QuakeWeaponId.None || type.StartsWith(Prefix, StringComparison.Ordinal))
        {
            Push(target, args.Inflictor, MathF.Max(damage, before), self && weapon == QuakeWeaponId.Loosecannon ? 4f : 1f);
            args.Force = Vector3.Zero;
        }

        if (damage < 666f && StatusEffectManager.IsActive(target, QuakeStatusEffectId.Invulnerability))
        {
            if (Qc.Time > t.InvulnerableSoundTime)
            {
                t.InvulnerableSoundTime = Qc.Time + 2f;
                Qc.Sound(target, SoundChannel.Item, "items/protect3.wav");
            }
            args.Damage = 0f;
            return false;
        }
        if (!self && Qc.Time < t.SpellShieldUntil && (args.Inflictor ?? args.Attacker) is { } from && InFront(target, from, 0.3f)) damage *= 0.5f;
        if (!Qc.IsPlayer(target)) damage = Absorb(target, MathF.Ceiling(damage));
        // The host lowers damage to oneself after this; the modpack's explosions already have.
        if (self && weapon != QuakeWeaponId.None)
        {
            float share = Api.Cvars.GetFloat("g_balance_selfdamagepercent");
            damage /= share > 0f ? share : 0.65f;
        }
        args.Damage = damage;
        return false;
    }

    /// <summary>
    /// Quake armour: a fixed share of every hit, by colour. As in the original, a hit that takes at least as much as is left
    /// afterwards breaks the armour, even when a few points remain.
    /// </summary>
    private static bool Split(ref GameHooks.PlayerDamageArgs args)
    {
        Entity target = args.Target;
        SmbState t = target.Smb();
        if (!Handles(args.FragDeathType)) return false;
        string type = args.FragDeathType ?? "";
        float damage = args.FragDamage, armor = target.GetResource(ResourceType.Armor);
        float strength = armor > 0f ? QuakeItems.ArmorStrength(t.Armor) : 0f;
        QuakeWeaponId weapon = Qc.WeaponOf(type);
        bool magic = DeathTypes.HasHitType(type, Magic) || QuakeWeapons.Get(weapon).Has(QuakeWeaponFlags.Mana);
        if (magic && t.Armor == QuakeArmor.Mage) strength *= 1.5f;
        if (DeathTypes.HasHitType(type, DeathTypes.ArmorPierce)) strength *= 0.5f;
        if (args.FragAttacker is { } attacker) strength *= 1f - StatusEffectManager.Modifiers(attacker).ArmorIgnored;
        if (DeathTypes.BaseOf(type) is DeathTypes.Drown or DeathTypes.Generic or Prefix + "poisoned" or Prefix + "burning") strength = 0f;
        float save = MathF.Ceiling(strength * damage);
        args.DamageTake = Absorb(target, MathF.Max(0f, MathF.Ceiling(damage - save)));
        args.DamageSave = MathF.Min(save, armor);
        if (save > 0f && save >= MathF.Max(0f, armor - save) && t.Armor != QuakeArmor.Tech) t.Armor = QuakeArmor.None;
        return false;
    }

    /// <summary>The force field takes damage first; what it cannot hold goes through.</summary>
    private static float Absorb(Entity target, float take)
    {
        if (take <= 0f || !StatusEffectManager.IsActive(target, QuakeStatusEffectId.FieldGen)) return take;
        SmbState t = target.Smb();
        float r = Qc.Random();
        Qc.Sound(target, SoundChannel.Auto, r < 0.3f ? "weapons/field/genhit1.wav" : r < 0.6f ? "weapons/field/genhit2.wav" : "weapons/field/genhit3.wav");
        target.Effects |= EfBrightField;
        t.FieldGeneratorHealth -= take;
        return MathF.Max(0f, -t.FieldGeneratorHealth);
    }

    /// <summary>Quake knockback: eight units a second for every point of damage, whatever the target's armour.</summary>
    private static void Push(Entity target, Entity? inflictor, float force, float lift)
    {
        if (inflictor is null || target.MoveType != MoveType.Walk) return;
        target.Velocity += QMath.Normalize(target.Origin - Qc.Center(inflictor)) * (force * 8f);
        target.Velocity.Z += lift;
        Qc.LeaveGround(target);
    }

    private static bool InFront(Entity target, Entity from, float minimum)
    {
        Vector3 to = from.Origin - target.Origin;
        Vector3 forward = Axes.From(target.Angles with { X = 0f }).F;
        if (minimum <= 0f) to.Z = 0f;
        return Vector3.Dot(QMath.Normalize(to), forward) >= minimum;
    }

    /// <summary>What a kill sets off: the attacker's passives and vampirism.</summary>
    internal static void OnKilled(Entity victim, Entity? attacker, string deathType)
    {
        Killed?.Invoke(victim, attacker, deathType);
        if (attacker is null || attacker == victim || !Qc.IsPlayer(attacker)) return;
        if (StatusEffectManager.IsActive(attacker, QuakeStatusEffectId.Vampirism) && (Qc.IsMonster(victim) || Qc.IsPlayer(victim) && SmbRules.Deathmatch != 0))
            VampireGlobe.Drop(victim, attacker);
        QuakePassives.OnKill(victim, attacker);
    }
}
