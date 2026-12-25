using System.Buffers.Binary;
using System.Numerics;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Services;

namespace SMBMod.Server.StatusEffects;

/// <summary>Why an effect ended (QuakeC <c>STATUSEFFECT_REMOVE_*</c>).</summary>
public enum EffectRemoval
{
    /// <summary>Dispelled, or its owner died.</summary>
    Normal,
    Timeout,
    /// <summary>Respawn and disconnect: no sounds.</summary>
    Clear,
}

/// <summary>What an entity's effects do to its numbers, all combined.</summary>
/// <param name="DamageDealt">Multiplies damage it deals, Quad included.</param>
/// <param name="DamageTaken">Multiplies damage it takes from any direction.</param>
/// <param name="ArmorIgnored">Share of the target's armour its hits go through.</param>
public readonly record struct StatusModifiers(
    float DamageDealt, float DamageTaken, float ArmorIgnored, float MoveSpeed, float JumpHeight, float Gravity, float HealthRotLimit)
{
    public static readonly StatusModifiers None = new(1f, 1f, 0f, 1f, 1f, 1f, 1f);
}

/// <summary>
/// The 32 status effects of common/status_effects: applying, ticking, ending, and what the client is told.
///
/// An effect holds an absolute end time. Applying it again overwrites the end time, as in the original; use
/// <see cref="Extend"/> where the caller only wants to lengthen it. Damage modifiers are read by
/// <see cref="QuakeDamageRules"/>.
/// </summary>
public static class StatusEffectManager
{
    private const int EfBrightField = 1, EfDimLight = 8, EfFlame = 1024, EfStardust = 2048, EfShock = 262144;
    private const byte WireVersion = 1;
    private const float WarnTime = 3f;

    /// <summary>Raised after an effect starts (or is refreshed) and after it ends.</summary>
    public static event Action<Entity, QuakeStatusEffectId>? Applied;
    public static event Action<Entity, QuakeStatusEffectId, EffectRemoval>? Removed;

    /// <summary>Shows a catalog message in the middle of a player's screen. Replace it to send messages another way.</summary>
    public static Action<Entity, QuakeNotificationId> Notify { get; set; } = static (player, id) =>
        MapMover.Centerprint(player, QuakeNotifications.Get(id).Text);

    public static bool IsActive(Entity e, QuakeStatusEffectId id) => e.Smb().Effects[id] is not null;

    /// <summary>Seconds left; 0 when not active, infinity when it has no end.</summary>
    public static float Remaining(Entity e, QuakeStatusEffectId id) => e.Smb().Effects[id]?.Remaining(Qc.Time) ?? 0f;

    // ---- starting and ending ------------------------------------------------------------------------------------------

    /// <summary>Starts an effect, or restarts it with this duration. Dead and removed entities cannot have one.</summary>
    public static bool Apply(Entity e, QuakeStatusEffectId id, float seconds, float strength = 0f)
        => Start(e, id, Qc.Time + seconds, false, strength);

    /// <summary>Starts an effect that lasts until it is removed.</summary>
    public static bool ApplyPersistent(Entity e, QuakeStatusEffectId id, float strength = 0f) => Start(e, id, 0f, true, strength);

    /// <summary>Applies an effect unless it is already going to last longer.</summary>
    public static bool Extend(Entity e, QuakeStatusEffectId id, float seconds, float strength = 0f)
        => Remaining(e, id) < seconds && Apply(e, id, seconds, strength);

    /// <summary>Adds time to what is left, as picking up a second powerup of a kind does in cooperative play.</summary>
    public static bool Stack(Entity e, QuakeStatusEffectId id, float seconds, float strength = 0f)
        => !float.IsPositiveInfinity(Remaining(e, id)) && Apply(e, id, Remaining(e, id) + seconds, strength);

    private static bool Start(Entity e, QuakeStatusEffectId id, float end, bool persistent, float strength)
    {
        if (id == QuakeStatusEffectId.None || e.IsFreed || e.DeadState != DeadFlag.No) return false;
        if (!persistent && end <= Qc.Time) return false;
        SmbState s = e.Smb();
        bool fresh = s.Effects[id] is null;
        ActiveEffect effect = s.Effects.Add(id);
        effect.EndTime = end;
        effect.Persistent = persistent;
        effect.Strength = strength;
        if (persistent || end > Qc.Time + WarnTime) effect.Warned = false;
        switch (id)
        {
            case QuakeStatusEffectId.Berserk when Qc.IsPlayer(e):
                QuakeWeaponRegistry.Give(e, QuakeWeaponId.BerserkerFists, ammo: false);
                QuakeWeaponRegistry.Select(e, QuakeWeaponId.BerserkerFists, force: true);
                break;
            case QuakeStatusEffectId.Invisibility when Qc.IsPlayer(e):
                foreach (Entity it in Api.Entities.All ?? [])
                    if (Qc.IsMonster(it) && it.Enemy == e && Qc.Health(it) > 0f) it.Enemy = null;
                break;
            case QuakeStatusEffectId.FieldGen when fresh && s.FieldGeneratorHealth <= 0f:
                s.FieldGeneratorHealth = 200f;
                break;
        }
        Applied?.Invoke(e, id);
        return true;
    }

    public static bool Remove(Entity e, QuakeStatusEffectId id, EffectRemoval why = EffectRemoval.Normal)
    {
        SmbState s = e.Smb();
        if (!s.Effects.Drop(id)) return false;
        QuakeStatusEffectDef def = QuakeStatusEffects.Get(id);
        // The warning sound may still be playing when a powerup is lost early.
        if (def.FadeSound.Length != 0 && Api.Services is not null) Api.Sound.Stop(e, SoundChannel.Item);
        switch (id)
        {
            case QuakeStatusEffectId.Quad or QuakeStatusEffectId.Invulnerability or QuakeStatusEffectId.EmpathyShields or QuakeStatusEffectId.PowerShield:
                if (!IsActive(e, QuakeStatusEffectId.Quad) && !IsActive(e, QuakeStatusEffectId.Invulnerability)
                    && !IsActive(e, QuakeStatusEffectId.EmpathyShields) && !IsActive(e, QuakeStatusEffectId.PowerShield)) e.Effects &= ~EfDimLight;
                break;
            case QuakeStatusEffectId.Slowness or QuakeStatusEffectId.Weakness:
                if (!IsActive(e, QuakeStatusEffectId.Slowness) && !IsActive(e, QuakeStatusEffectId.Weakness)) e.Effects &= ~EfShock;
                break;
            case QuakeStatusEffectId.Antigrav or QuakeStatusEffectId.Levitation:
                if (!IsActive(e, QuakeStatusEffectId.Antigrav) && !IsActive(e, QuakeStatusEffectId.Levitation)) e.Gravity = 1f;
                break;
            case QuakeStatusEffectId.Invisibility:
                e.Alpha = 1f;
                break;
            case QuakeStatusEffectId.Confused:
                e.Effects &= ~EfStardust;
                break;
            case QuakeStatusEffectId.Burning:
                e.Effects &= ~EfFlame;
                if (why == EffectRemoval.Normal) Qc.Sound(e, SoundChannel.TriggerAuto, "desertfactory/steam_burst.wav");
                break;
            case QuakeStatusEffectId.FieldGen:
                e.Effects &= ~EfBrightField;
                s.FieldGeneratorHealth = 0f;
                if (why != EffectRemoval.Clear) Qc.Sound(e, SoundChannel.Auto, "weapons/field/genstop.wav");
                break;
            case QuakeStatusEffectId.Berserk when Qc.IsPlayer(e):
                bool holding = s.Selected == QuakeWeaponId.BerserkerFists;
                QuakeWeaponRegistry.Take(e, QuakeWeaponId.BerserkerFists);
                if (holding && why != EffectRemoval.Clear && Qc.IsAlive(e)) QuakeWeaponRegistry.SwitchToLast(e);
                break;
        }
        Removed?.Invoke(e, id, why);
        return true;
    }

    public static void RemoveAll(Entity e, EffectRemoval why = EffectRemoval.Clear)
    {
        foreach (ActiveEffect effect in e.Smb().Effects.Active) Remove(e, effect.Id, why);
    }

    /// <summary>Ends one debuff picked at random, as healing magic does. Returns which, or None.</summary>
    public static QuakeStatusEffectId Cleanse(Entity e)
    {
        QuakeStatusEffectId[] debuffs = [.. e.Smb().Effects.Active.Select(a => a.Id).Where(id => QuakeStatusEffects.Get(id).Kind == QuakeStatusKind.Debuff)];
        if (debuffs.Length == 0) return QuakeStatusEffectId.None;
        QuakeStatusEffectId picked = debuffs[Qc.RandomInt(debuffs.Length)];
        Remove(e, picked);
        return picked;
    }

    // ---- ticking ------------------------------------------------------------------------------------------------------

    /// <summary>One server tick of every effect on an entity. Call it for players and monsters alike.</summary>
    public static void Tick(Entity e)
    {
        StatusEffectSet effects = e.Smb().Effects;
        if (effects.Count == 0 || e.MoveType == MoveType.Noclip) return;
        foreach (ActiveEffect effect in effects.Active)
        {
            if (e.IsFreed) return;
            if (effects[effect.Id] != effect) continue; // ended by one before it
            if (!effect.Persistent && Qc.Time > effect.EndTime) Remove(e, effect.Id, EffectRemoval.Timeout);
            else if (Prevented(e, effect.Id)) Remove(e, effect.Id);
            else TickEffect(e, effect);
        }
    }

    /// <summary>Conditions that put an effect out at once.</summary>
    private static bool Prevented(Entity e, QuakeStatusEffectId id) => id switch
    {
        QuakeStatusEffectId.Burning => IsActive(e, QuakeStatusEffectId.Invulnerability) || IsActive(e, QuakeStatusEffectId.Biosuit)
            || e.WaterLevel != 0 && !Qc.InLava(e),
        QuakeStatusEffectId.Poisoned => IsActive(e, QuakeStatusEffectId.Invulnerability) || IsActive(e, QuakeStatusEffectId.Biosuit),
        QuakeStatusEffectId.Withering => IsActive(e, QuakeStatusEffectId.Invulnerability),
        QuakeStatusEffectId.Inked or QuakeStatusEffectId.Darkness => IsActive(e, QuakeStatusEffectId.Biosuit),
        QuakeStatusEffectId.Slowness => e.FrozenStat != 0,
        QuakeStatusEffectId.FieldGen => e.Smb().FieldGeneratorHealth <= 0f,
        _ => false,
    };

    private static void TickEffect(Entity e, ActiveEffect effect)
    {
        float left = effect.Remaining(Qc.Time);
        QuakeStatusEffectDef def = QuakeStatusEffects.Get(effect.Id);
        if (def.FadeSound.Length != 0 && left < WarnTime && !effect.Warned && Qc.IsPlayer(e))
        {
            effect.Warned = true;
            if (!SmbRules.Horde && def.FadeMessage != QuakeNotificationId.None) Notify(e, def.FadeMessage);
            Qc.Sound(e, SoundChannel.Item, def.FadeSound);
        }
        switch (effect.Id)
        {
            case QuakeStatusEffectId.Quad or QuakeStatusEffectId.Invulnerability or QuakeStatusEffectId.EmpathyShields or QuakeStatusEffectId.PowerShield:
                e.Effects |= EfDimLight;
                break;
            case QuakeStatusEffectId.Biosuit or QuakeStatusEffectId.Wetsuit:
                e.AirFinished = Qc.Time + 12f;
                break;
            case QuakeStatusEffectId.Antigrav:
                e.Gravity = 0.25f;
                break;
            case QuakeStatusEffectId.Levitation:
                e.Gravity = 0.25f;
                e.Velocity.Z += 0.33f * WorldGravity() * Qc.FrameTime;
                Qc.LeaveGround(e);
                break;
            case QuakeStatusEffectId.Slowness or QuakeStatusEffectId.Weakness:
                e.Effects |= EfShock;
                break;
            case QuakeStatusEffectId.Confused:
                e.Effects |= EfStardust;
                break;
            case QuakeStatusEffectId.Invisibility:
                e.Alpha = 0.25f;
                if (!effect.Warned && Qc.Time > effect.NextSound && Qc.IsPlayer(e))
                {
                    Qc.Sound(e, SoundChannel.Item, "items/inv3.wav", 0.5f, 2f);
                    effect.NextSound = Qc.Time + Qc.Random() * 3f + 1f;
                }
                break;
            case QuakeStatusEffectId.Burning:
                e.Effects |= EfFlame;
                Hurt(e, effect, Qc.IsPlayer(e) && SmbRules.Deathmatch == 0 ? 1f : 10f, 1f, "burning");
                break;
            case QuakeStatusEffectId.Poisoned:
                if (Hurt(e, effect, Qc.IsMonster(e) || SmbRules.Deathmatch != 0 ? 5f : 1f, 1f, "poisoned") && !e.IsFreed)
                    Qc.Effect(QuakeEffectId.PoopStink, e.Origin);
                break;
            case QuakeStatusEffectId.Withering:
                Hurt(e, effect, Qc.IsMonster(e) ? 10f : 5f, 2f, "withering");
                break;
            case QuakeStatusEffectId.Corrosion when Qc.Time > effect.NextTick:
                Qc.Effect(QuakeEffectId.TeBlood, e.Origin, default, 10);
                effect.NextTick = Qc.Time + 0.25f;
                break;
            case QuakeStatusEffectId.Golden when Qc.Time > effect.NextTick:
                Qc.Effect(QuakeEffectId.Golden, Qc.Center(e));
                effect.NextTick = Qc.Time + 1f;
                break;
            case QuakeStatusEffectId.FieldGen:
                TickFieldGenerator(e, effect, left);
                break;
        }
    }

    /// <summary>
    /// The force field hums, and warns as its strength passes 150, 50 and 10 or when ten seconds are left; it flickers
    /// more the weaker it is.
    /// </summary>
    private static void TickFieldGenerator(Entity e, ActiveEffect effect, float left)
    {
        float health = e.Smb().FieldGeneratorHealth;
        if (Qc.Time > effect.NextSound)
        {
            Qc.Sound(e, SoundChannel.Auto, "weapons/field/genpulse.wav");
            effect.NextSound = Qc.Time + 1.8f;
        }
        float stage = left < 10f || health <= 10f ? 3f : health <= 50f ? 2f : health <= 150f ? 1f : 0f;
        if (stage > effect.Stage)
        {
            effect.Stage = stage;
            Qc.Sound(e, SoundChannel.Auto, "weapons/field/genlev.wav");
        }
        if (health <= 100f && Qc.Random() > health / 50f || left < 10f && Qc.Random() > left / 5f) e.Effects |= EfBrightField;
        else e.Effects &= ~EfBrightField;
    }

    private static bool Hurt(Entity e, ActiveEffect effect, float damage, float every, string kind)
    {
        if (Qc.Time <= effect.NextTick) return false;
        effect.NextTick = Qc.Time + every;
        Qc.Damage(e, null, null, damage, QuakeDamageRules.Prefix + kind);
        return true;
    }

    private static float WorldGravity()
    {
        float gravity = Api.Cvars.GetFloat("sv_gravity");
        return gravity > 0f ? gravity : 800f;
    }

    // ---- modifiers ----------------------------------------------------------------------------------------------------

    public static StatusModifiers Modifiers(Entity e)
    {
        StatusEffectSet effects = e.Smb().Effects;
        if (effects.Count == 0) return StatusModifiers.None;
        bool player = Qc.IsPlayer(e);
        float dealt = 1f, taken = 1f, ignored = 0f, speed = 1f, jump = 1f, gravity = 1f, rot = 1f;
        foreach (ActiveEffect effect in effects.Active)
        {
            switch (effect.Id)
            {
                case QuakeStatusEffectId.Quad: dealt *= 4f; break;
                case QuakeStatusEffectId.Weakness:
                    dealt *= effect.Strength > 0f ? Math.Clamp(1f - effect.Strength / 100f, 0.01f, 0.99f) : 0.7f;
                    break;
                case QuakeStatusEffectId.Berserk: taken *= 0.5f; break;
                case QuakeStatusEffectId.JesterBuff:
                    dealt *= player ? 1.1f : 2.5f;
                    taken *= player ? 0.5f : 0.66f;
                    break;
                case QuakeStatusEffectId.JesterDebuff:
                    dealt *= 0.5f;
                    taken *= 1.42f;
                    break;
                case QuakeStatusEffectId.Golden:
                    dealt *= 1.5f;
                    taken *= 0.33f;
                    break;
                case QuakeStatusEffectId.Corrosion: ignored = 0.3f; break;
                case QuakeStatusEffectId.Slowness: speed *= 0.25f; break;
                case QuakeStatusEffectId.JesterSpeed: speed *= 1.5f; break;
                case QuakeStatusEffectId.JesterJumpBoost: jump *= 2f; break;
                case QuakeStatusEffectId.JumpBoots: jump *= 1.5f; break;
                case QuakeStatusEffectId.Antigrav or QuakeStatusEffectId.Levitation: gravity = 0.25f; break;
                case QuakeStatusEffectId.TacoPower: rot = 2f; break;
            }
        }
        return new StatusModifiers(dealt, taken, ignored, speed, jump, gravity, rot);
    }

    // ---- wire format --------------------------------------------------------------------------------------------------

    /// <summary>
    /// The <c>StatusEffectsSync</c> message: version, count, then for each effect its id and the seconds left as a
    /// little-endian float, -1 for no end. It always holds the full list, so a lost effect is one that is not in it.
    /// </summary>
    public static byte[] Serialize(Entity e)
    {
        StatusEffectSet effects = e.Smb().Effects;
        byte[] data = new byte[2 + effects.Count * 5];
        data[0] = WireVersion;
        data[1] = (byte)effects.Count;
        int at = 2;
        foreach (ActiveEffect effect in effects.Active)
        {
            data[at] = (byte)effect.Id;
            BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(at + 1), effect.Persistent ? -1f : effect.Remaining(Qc.Time));
            at += 5;
        }
        return data;
    }

    /// <summary>Reads what <see cref="Serialize"/> wrote. False for anything malformed.</summary>
    public static bool TryDeserialize(ReadOnlySpan<byte> data, out List<(QuakeStatusEffectId Id, float Seconds)> effects)
    {
        effects = [];
        if (data.Length < 2 || data[0] != WireVersion || data.Length != 2 + data[1] * 5) return false;
        for (int at = 2; at < data.Length; at += 5)
            effects.Add(((QuakeStatusEffectId)data[at], BinaryPrimitives.ReadSingleLittleEndian(data[(at + 1)..])));
        return true;
    }
}
