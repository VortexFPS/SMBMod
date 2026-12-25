using System.Numerics;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Math;
using VortexArena.Common.Physics;
using VortexArena.Common.Services;

namespace SMBMod.Server.Core;

/// <summary>
/// Quake's damage rules on top of the host's damage system: what powerups and passives do to a hit, how armor
/// splits it, splash damage, healing and what dying costs.
/// </summary>
public sealed class QuakeCombatSystem(QuakeGame game)
{
    /// <summary>More damage than any armor or powerup holds back.</summary>
    public const float LethalDamage = 50000f;

    /// <summary>Damage from here on goes through the Pentagram of Protection.</summary>
    public const float PierceProtection = 666f;

    public const float HealthLimit = 250f;

    private const float HostSelfDamagePercent = 0.65f;
    private const float BaseHealth = 100f;
    private const float EmpathyShare = 0.5f;
    private const float SplashFalloff = 0.5f;
    private const float SplashReach = 40f;
    private const float SpongeLimit = 50f;
    private const float WeaknessFactor = 0.7f;
    private const float BerserkFactor = 0.5f;
    private const float MageFactor = 1.2f;
    private const float StompFactor = 0.5f;
    private const float ProtectSoundInterval = 2f;
    private const float TechArmorInterval = 1f / 30f;
    private const float TechArmorPause = 5f;
    private const float ElectrifyRadius = 200f;
    private const float ElectrifyDamage = 40f;
    private const float JumpRunMercy = 0.4f;

    /// <summary>Damage the mod itself deals for the map, so the host's own hazards can be told apart.</summary>
    private bool _mapDamage;

    private bool _reflecting;

    public bool Enabled => QuakeCvars.Combat.Bool;

    // ----- host hooks -----

    /// <summary>Changes a hit before armor: the host calls this for every hit on anything.</summary>
    public bool OnDamageCalculate(ref MutatorHooks.DamageCalculateArgs args)
    {
        if (!Enabled || args.Damage <= 0f || Weapons.QuakeDamageRules.Handles(args.DeathType))
            return false;

        Entity target = args.Target;
        if (!_mapDamage && args.Attacker is null && QuakeGame.IsPlayer(target) && IsHazard(args.DeathType))
        {
            // The host's own hazard rules; QuakeHazards does this job.
            args.Damage = 0f;
            args.Force = Vector3.Zero;
            return false;
        }

        float now = QuakeGame.Now;
        float damage = Modify(target, args.Attacker, args.Damage, args.DeathType, now, out float reflected);
        if (args.Force == Vector3.Zero)
            Push(target, args.Inflictor, args.Attacker, damage);

        if (reflected > 0f && !_reflecting)
        {
            _reflecting = true;
            try
            {
                game.CenterPrint(args.Attacker, $"You feel {QuakeDeath.NameOf(target)}'s pain!");
                game.CenterPrint(target, $"You shared your pain with {QuakeDeath.NameOf(args.Attacker!)}");
                Combat.Damage(args.Attacker!, target, target, reflected, args.DeathType, args.Attacker!.Origin, Vector3.Zero);
            }
            finally
            {
                _reflecting = false;
            }
        }

        // The host scales what players do to themselves by its own share; the mod's is applied already.
        if (args.Attacker == target)
        {
            float share = HostSelfDamageShare();
            if (share > 0f)
                damage /= share;
        }
        args.Damage = damage;
        return false;
    }

    /// <summary>Divides a hit on a player between health and armor by the kind of armor they wear.</summary>
    public bool OnDamageSplit(ref GameHooks.PlayerDamageArgs args)
    {
        if (!Enabled || Weapons.QuakeDamageRules.Handles(args.FragDeathType) || !QuakeGame.IsPlayer(args.Target) || args.DamageTake + args.DamageSave <= 0f)
            return false;

        QuakePlayerState state = game.Players.Of(args.Target);
        if (state.ArmorType == QuakeArmorType.None && args.Target.ArmorValue > 0f)
            state.ArmorType = QuakeArmor.TypeForPoints(args.Target.ArmorValue);

        QuakeArmorSplit split = QuakeArmor.Split(state.ArmorType, args.Target.ArmorValue,
            args.DamageTake + args.DamageSave, args.FragDeathType);
        args.DamageTake = split.Take;
        args.DamageSave = split.Save;
        if (split.ArmorGone)
            state.ArmorType = QuakeArmorType.None;
        state.LastDamageTime = QuakeGame.Now;
        state.LastDeathType = args.FragDeathType;

        // Credit for a death by the map a moment later.
        if (args.FragAttacker is { } attacker && attacker != args.Target && QuakeGame.IsPlayer(attacker))
        {
            state.Pusher = attacker;
            state.PushedUntil = QuakeGame.Now + QuakeCvars.MaxPushTime.Value;
        }
        return false;
    }

    // ----- rules of a hit -----

    /// <summary>
    /// The damage that is left of a hit once powerups, passives and status effects had their say.
    /// </summary>
    /// <param name="reflected">Damage the attacker feels themselves through empathy shields.</param>
    public float Modify(Entity target, Entity? attacker, float damage, string deathType, float now, out float reflected)
    {
        reflected = 0f;
        QuakePlayerState? victim = game.Players.Find(target);
        QuakePlayerState? source = game.Players.Find(attacker);
        bool self = attacker == target;
        QuakeDeathType cause = QuakeDeath.FromHostName(deathType);

        if (game.Coop && !self && victim is not null && source is not null)
            return 0f;

        if (source is not null)
        {
            if (source.ArmorType == QuakeArmorType.Mage && DeathTypes.HasHitType(deathType, QuakeDeath.MagicHit))
                damage *= MageFactor;
            if (source.HasStatus("weakness", now))
                damage *= WeaknessFactor;
            if (source.HasPowerup(QuakePowerups.Quad, now) && cause != QuakeDeathType.Telefrag)
                damage *= QuakeCvars.QuadDamage.Value;
        }
        if (self && DeathTypes.HasHitType(deathType, DeathTypes.Splash))
            damage *= QuakeCvars.SelfDamage.Value;
        if (victim is null)
            return damage;

        if (game.Mode == QuakeGameMode.JumpsDoneWell && damage < PierceProtection)
        {
            // A jump run has few hearts, so one hit gives a moment to get away.
            if (now < victim.JumpRun.InvulnerableUntil)
                return 0f;
            victim.JumpRun.InvulnerableUntil = now + JumpRunMercy;
        }

        if (victim.HasPowerup(QuakePowerups.Berserk, now))
            damage *= BerserkFactor;
        if (source is not null && !self && victim.HasPowerup(QuakePowerups.JumpBoots, now) && target.Origin.Z > attacker!.Origin.Z + attacker.Maxs.Z)
            damage *= StompFactor;
        if (victim.Passives.HasFlag(QuakePassives.Sponge) && cause is not (QuakeDeathType.Kill or QuakeDeathType.HurtTrigger or QuakeDeathType.Telefrag))
            damage = MathF.Min(damage, SpongeLimit);

        if (attacker is not null && !self && !_reflecting && damage < PierceProtection
            && victim.HasPowerup(QuakePowerups.EmpathyShields, now)
            && source?.HasPowerup(QuakePowerups.EmpathyShields, now) != true)
        {
            reflected = attacker.TakeDamage == DamageMode.No ? 0f : damage * EmpathyShare;
            damage *= 1f - EmpathyShare;
        }

        if (damage < PierceProtection && victim.HasPowerup(QuakePowerups.Invulnerability, now))
        {
            if (now >= victim.NextProtectSound)
            {
                victim.NextProtectSound = now + ProtectSoundInterval;
                QuakeGame.Sound(target, "items/protect3.wav", channel: SoundChannel.Item);
            }
            return 0f;
        }

        if (damage < PierceProtection && victim.FieldGeneratorHealth > 0f && victim.HasPowerup(QuakePowerups.FieldGenerator, now))
        {
            float absorbed = MathF.Min(damage, victim.FieldGeneratorHealth);
            victim.FieldGeneratorHealth -= absorbed;
            damage -= absorbed;
        }
        return damage;
    }

    /// <summary>Quake's knockback, for hits that bring no force of their own.</summary>
    private static void Push(Entity target, Entity? inflictor, Entity? attacker, float damage)
    {
        if (inflictor is null || inflictor == target || damage <= 0f || target.MoveType != MoveType.Walk
            || (target.SpawnShieldExpire > QuakeGame.Now && attacker != target))
            return;
        Vector3 direction = QMath.Normalize(target.Origin - CenterOf(inflictor));
        target.Velocity += direction * damage * QuakeCvars.Knockback.Value;
    }

    private static bool IsHazard(string deathType)
        => DeathTypes.BaseOf(deathType) is DeathTypes.Lava or DeathTypes.Slime or DeathTypes.Drown or DeathTypes.Fall;

    private static float HostSelfDamageShare()
        => Api.Services is not null && Api.Cvars.Has("g_balance_selfdamagepercent")
            ? Api.Cvars.GetFloat("g_balance_selfdamagepercent")
            : HostSelfDamagePercent;

    // ----- dealing damage -----

    /// <summary>Damage by the map. Whoever pushed the player here gets the credit.</summary>
    public void HurtByMap(Entity target, float amount, QuakeDeathType cause)
    {
        QuakePlayerState? state = game.Players.Find(target);
        Entity? pusher = state is { Pusher.IsFreed: false } && state.PushedUntil > QuakeGame.Now ? state.Pusher : null;
        _mapDamage = true;
        try
        {
            QuakeGame.Hurt(target, null, pusher, amount, cause);
        }
        finally
        {
            _mapDamage = false;
        }
    }

    /// <summary>Kills whatever stands in the way of somebody who arrives by teleporter.</summary>
    public static void Telefrag(Entity target, Entity attacker)
        => QuakeGame.Hurt(target, attacker, attacker, LethalDamage, QuakeDeathType.Telefrag);

    /// <summary>The damage of an explosion at some distance: half a point less for every unit.</summary>
    public static float SplashAt(float damage, float distance) => MathF.Max(0f, damage - SplashFalloff * distance);

    /// <summary>
    /// Hurts everything around <paramref name="inflictor"/> that the blast reaches in a straight line.
    /// </summary>
    public void SplashDamage(Entity inflictor, Entity? attacker, float damage, Entity? ignore, QuakeDeathType cause)
        => SplashDamage(inflictor, attacker, damage, ignore, QuakeDeath.HostName(cause));

    public void SplashDamage(Entity inflictor, Entity? attacker, float damage, Entity? ignore, string deathType)
    {
        QuakeDeathType cause = QuakeDeath.FromHostName(deathType);
        Vector3 center = inflictor.Origin;
        deathType = DeathTypes.WithHitType(deathType, DeathTypes.Splash);
        foreach (Entity target in Api.Entities.FindInRadius(center, damage + SplashReach).ToArray())
        {
            if (target == ignore || target.IsFreed || target.TakeDamage == DamageMode.No)
                continue;
            if (cause == QuakeDeathType.Discharge && target.WaterLevel <= 0)
                continue;
            if (cause == QuakeDeathType.Explode && QuakeGame.IsPlayer(target))
                continue;

            Vector3 middle = CenterOf(target);
            float points = SplashAt(damage, Vector3.Distance(center, middle));
            if (points > 0f && CanDamage(target, inflictor))
                Combat.Damage(target, inflictor, attacker, points, deathType, middle, Vector3.Zero);
        }
    }

    /// <summary>Whether a straight line leads from the inflictor to the target or close to its middle.</summary>
    public static bool CanDamage(Entity target, Entity inflictor)
    {
        Vector3 from = inflictor.Origin;
        // Movers have their origin somewhere else in the map.
        if (target.MoveType == MoveType.Push || target.Solid == Solid.Bsp)
        {
            TraceResult toMover = Api.Trace.Trace(from, Vector3.Zero, Vector3.Zero, CenterOf(target), MoveFilter.NoMonsters, inflictor);
            return toMover.Fraction >= 1f || toMover.Ent == target;
        }

        ReadOnlySpan<Vector2> offsets = [new(0f, 0f), new(15f, 15f), new(-15f, -15f), new(-15f, 15f), new(15f, -15f)];
        foreach (Vector2 offset in offsets)
        {
            Vector3 to = target.Origin + new Vector3(offset, 0f);
            TraceResult trace = Api.Trace.Trace(from, Vector3.Zero, Vector3.Zero, to, MoveFilter.NoMonsters, inflictor);
            if (trace.Fraction >= 1f || trace.Ent == target)
                return true;
        }
        return false;
    }

    internal static Vector3 CenterOf(Entity entity)
        => entity.Origin + (entity.Mins + entity.Maxs) * 0.5f;

    /// <summary>An explosion everybody sees and hears.</summary>
    public void Explode(Vector3 origin, Entity source, SmbParticleKind kind = SmbParticleKind.Explosion, string sample = "weapons/r_exp3.wav")
    {
        game.Particles(kind, origin);
        QuakeGame.Sound(source, sample, channel: SoundChannel.Auto);
    }

    // ----- health -----

    /// <summary>
    /// Heals up to the usual maximum, or up to 250 with <paramref name="beyondMaximum"/>. False when there was
    /// nothing to heal.
    /// </summary>
    public bool Heal(Entity target, float amount, bool beyondMaximum = false)
    {
        if (!QuakeGame.IsAlive(target))
            return false;
        float maximum = target.MaxHealth > 0f ? target.MaxHealth : BaseHealth;
        float limit = beyondMaximum ? HealthLimit : maximum;
        if (target.Health >= limit)
            return false;
        target.Health = MathF.Min(limit, target.Health + MathF.Ceiling(amount));
        return true;
    }

    /// <summary>Megahealth runs out, slow regeneration, mana and the recharging tech armor.</summary>
    public void UpdateVitals(QuakePlayerState state, float now)
    {
        Entity player = state.Player;
        if (!QuakeGame.IsAlive(player))
            return;

        if (now >= state.NextHealthTick)
        {
            state.NextHealthTick = now + 1f;
            float regen = state.RegenInterval;
            float maximum = game.Mode == QuakeGameMode.JumpsDoneWell ? state.JumpRun.MaxHealth
                : player.MaxHealth > 0f ? player.MaxHealth : BaseHealth;
            if (StatusEffects.StatusEffectManager.IsActive(player, Shared.Catalogs.QuakeStatusEffectId.TacoPower)) maximum *= 2;
            if (player.Health > maximum * state.RotMax)
                player.Health = MathF.Max(maximum * state.RotMax, player.Health - 1f);
            else if (QuakeCvars.Regeneration.Bool && regen > 0f && player.Health < maximum && game.Mode != QuakeGameMode.JumpsDoneWell
                && !state.HasStatus("poisoned", now) && !state.HasStatus("burning", now))
            {
                player.Health = MathF.Min(maximum, player.Health + 1f);
                state.NextHealthTick = now + regen;
            }
            if (player.Health <= maximum)
                state.Items &= ~QuakeItems.SuperHealth;
        }

        if (state.ArmorType == QuakeArmorType.Tech && now >= state.NextArmorTick && now > state.LastDamageTime + TechArmorPause)
        {
            state.NextArmorTick = now + TechArmorInterval;
            float full = QuakeArmor.Points(QuakeArmorType.Tech);
            if (player.ArmorValue < full)
                player.ArmorValue = MathF.Min(full, player.ArmorValue + 1f);
        }
        if (player.ArmorValue <= 0f && state.ArmorType != QuakeArmorType.Tech)
            state.ArmorType = QuakeArmorType.None;
    }

    // ----- death -----

    /// <summary>Somebody died: the obituary, and everything a player loses.</summary>
    public void OnDeath(Entity victim, Entity? attacker, Entity? inflictor, string deathType)
    {
        if (QuakeGame.IsMonster(victim))
        {
            game.MonstersKilled++;
            return;
        }
        if (game.Players.Find(victim) is not { } state)
            return;

        float now = QuakeGame.Now;
        QuakeDeathType cause = QuakeDeath.FromHostName(deathType);
        Entity? killer = attacker is not null && attacker != victim && (QuakeGame.IsPlayer(attacker) || QuakeGame.IsMonster(attacker))
            ? attacker
            : null;
        if (QuakeCvars.Obituaries.Bool)
        {
            if ((Monsters.QuakeMonsterObituaries.Line(deathType, QuakeDeath.NameOf(victim))
                ?? QuakeDeath.Obituary(cause, QuakeDeath.NameOf(victim), killer is null ? null : QuakeDeath.NameOf(killer), inflictor?.Message)) is { } line)
                game.Announce(line);
            if (killer is not null)
            {
                game.CenterPrint(killer, $"You killed {QuakeDeath.NameOf(victim)}", SmbCenterPrintStyle.Bold);
                game.CenterPrint(victim, $"You were killed by {QuakeDeath.NameOf(killer)}!", SmbCenterPrintStyle.Death);
            }
            else if (QuakeDeath.CenterText(cause) is { } text)
            {
                game.CenterPrint(victim, text, SmbCenterPrintStyle.Death);
            }
        }

        if (state.Passives.HasFlag(QuakePassives.Boomer))
        {
            Explode(victim.Origin, victim);
            float blast = Math.Clamp(MathF.Max(victim.MaxHealth, BaseHealth) * 0.7f, 20f, 100f);
            SplashDamage(victim, victim, blast, victim, QuakeDeathType.Fire);
        }
        if (state.Passives.HasFlag(QuakePassives.Electrifying))
            Electrify(victim);

        QuakeGrapple.Release(state);
        state.ClearPowerups();
        QuakePowerupSystem.Update(game, state, now, 0f);
        state.Slide.Active = false;
        state.Skate.Active = false;
        victim.Gravity = 1f;
    }

    private void Electrify(Entity victim)
    {
        foreach (Entity target in Api.Entities.FindInRadius(victim.Origin, ElectrifyRadius).ToArray())
        {
            if (target == victim || !QuakeGame.IsAlive(target) || !(QuakeGame.IsPlayer(target) || QuakeGame.IsMonster(target)) || !CanDamage(target, victim))
                continue;
            game.Beam(SmbParticleKind.Lightning, victim.Origin, CenterOf(target));
            QuakeGame.Hurt(target, victim, victim, ElectrifyDamage, QuakeDeathType.Trap);
        }
    }

    // ----- keys -----

    /// <summary>
    /// Takes the key out of the player's hand after it opened something, unless keys stay (coop servers and the
    /// original id maps can ask for that).
    /// </summary>
    public void SpendKey(QuakePlayerState state, QuakeItems key)
    {
        if (!QuakeCvars.GlobalKeys.Bool && !game.MapName.EndsWith("_q1", StringComparison.OrdinalIgnoreCase))
            state.Items &= ~key;
    }
}
