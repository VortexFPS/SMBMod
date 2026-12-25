using System.Numerics;
using SMBMod.Shared;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using QuakePassives = SMBMod.Shared.QuakePassives;
using Catalog = SMBMod.Shared.Catalogs;
using Effect = SMBMod.Shared.Catalogs.QuakeStatusEffectId;
using Gun = SMBMod.Shared.Catalogs.QuakeWeaponId;
using VortexArena.Common.Framework;

namespace SMBMod.Server.Core;

/// <summary>Ammunition a player carries.</summary>
public enum QuakeAmmo : byte
{
    Shells,
    Nails,
    Rockets,
    Cells,
    LavaNails,
    MultiRockets,
    Plasma,
}

/// <summary>
/// Everything the mod knows about one player beyond the host's <see cref="Entity"/>. Health, armor points, position
/// and velocity stay on the entity, where the host networks them.
/// </summary>
public sealed class QuakePlayerState
{
    private static readonly int[] AmmoLimits = [100, 200, 100, 200, 200, 100, 200];

    // Explicit maps: the catalog and the original Quake bit fields have different orders.
    private static readonly Catalog.QuakeAmmo[] AmmoIds =
    [
        Catalog.QuakeAmmo.Shells, Catalog.QuakeAmmo.Nails, Catalog.QuakeAmmo.Rockets, Catalog.QuakeAmmo.Cells,
        Catalog.QuakeAmmo.LavaNails, Catalog.QuakeAmmo.MultiRockets, Catalog.QuakeAmmo.Plasma,
    ];
    private static readonly Gun[] Guns =
    [
        Gun.Axe, Gun.Shotgun, Gun.SuperShotgun, Gun.Nailgun, Gun.SuperNailgun, Gun.GrenadeLauncher,
        Gun.RocketLauncher, Gun.Lightning, Gun.LaserCannon, Gun.ProximityGun, Gun.Hammer, Gun.None,
        Gun.LavaNailgun, Gun.LavaSuperNailgun, Gun.MultiGrenade, Gun.MultiRocket, Gun.PlasmaGun, Gun.Gameboy,
    ];
    private static readonly Effect[] Effects =
    [
        Effect.Invisibility, Effect.Invulnerability, Effect.Biosuit, Effect.Quad, Effect.Wetsuit,
        Effect.EmpathyShields, Effect.None, Effect.PowerShield, Effect.Antigrav, Effect.None,
        Effect.FieldGen, Effect.JumpBoots, Effect.SharpShooter, Effect.None, Effect.DoubleJumpBoots,
        Effect.Vampirism, Effect.Berserk,
    ];
    private long _extraWeapons;
    private QuakeItems _items;
    internal StatusModifiers Movement = StatusModifiers.None;
    private readonly float[] _powerupUntil = new float[SmbHudSnapshot.PowerupCount];
    private readonly Dictionary<string, float> _statusUntil = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _customKeys = new(StringComparer.OrdinalIgnoreCase);

    public QuakePlayerState(Entity player) => Player = player;

    public Entity Player { get; }

    // ----- items -----
    public QuakeArmorType ArmorType
    {
        get => (QuakeArmorType)Player.Smb().Armor;
        set => Player.Smb().Armor = (Catalog.QuakeArmor)value;
    }

    private const QuakeItems Keys = QuakeItems.KeyGold | QuakeItems.KeySilver;
    public QuakeItems Items
    {
        get => _items | ((QuakeItems)Player.Smb().Keys & Keys);
        set
        {
            _items = value & ~Keys;
            var state = Player.Smb();
            state.Keys = (state.Keys & ~(int)Keys) | (int)(value & Keys);
        }
    }

    public QuakeRunes Runes { get; set; }

    public QuakePassives Passives
    {
        get => (QuakePassives)Player.Smb().Passives;
        set => Player.Smb().Passives = (Catalog.QuakePassive)value;
    }

    /// <summary>Owned weapons, one bit per <see cref="QuakeWeapon"/>.</summary>
    public long Weapons
    {
        get
        {
            long bits = _extraWeapons;
            foreach (var id in Player.Smb().Owned)
            {
                int index = Array.IndexOf(Guns, id);
                if (index >= 0) bits |= 1L << index;
            }
            return bits;
        }
    }

    public QuakeWeapon ActiveWeapon
    {
        get
        {
            Gun id = Player.Smb().Selected;
            int index = id == Gun.None ? -1 : Array.IndexOf(Guns, id);
            return index < 0 ? (QuakeWeapon)byte.MaxValue : (QuakeWeapon)index;
        }
    }

    /// <summary>Currency of the shop.</summary>
    public int Gold { get; set; }

    /// <summary>The selected champion, 0 for none.</summary>
    public byte Champion { get; set; }

    public int Mana { get => (int)Player.Smb().Mana; set => Player.Smb().Mana = value; }

    /// <summary>Health of the field generator powerup's shield.</summary>
    public float FieldGeneratorHealth { get => Player.Smb().FieldGeneratorHealth; set => Player.Smb().FieldGeneratorHealth = value; }

    /// <summary>Movement speed factor of the champion or item that set it.</summary>
    public float SpeedFactor { get; set; } = 1f;

    public float JumpFactor { get; set; } = 1f;

    /// <summary>Seconds between two points of regenerated health; 0 turns regeneration off.</summary>
    public float RegenInterval { get; set; } = 1f;

    /// <summary>Health rots only above this many times the maximum.</summary>
    public float RotMax { get; set; } = 1f;

    /// <summary>Keys a map defines with its own name (the <c>item_key_custom</c> netname).</summary>
    public ISet<string> CustomKeys => _customKeys;

    // ----- timers -----
    public float NextHealthTick { get; set; }

    public float NextArmorTick { get; set; }

    public float LastDamageTime { get; set; } = float.NegativeInfinity;

    public float NextProtectSound { get; set; }

    // ----- environment -----
    public float AirFinished { get; set; }

    public float DrownDamage { get; set; } = 2f;

    public float NextDrownPain { get; set; }

    public float NextLiquidDamage { get; set; }

    public bool InWater { get; set; }

    /// <summary>Vertical speed at the end of the last step in the air; the fall damage goes by it.</summary>
    public float FallSpeed { get; set; }

    public Entity? Pusher { get; set; }

    public float PushedUntil { get; set; }

    public float FrozenUntil { get; set; }

    public float PausedUntil { get; set; }

    public float NextKeyMessage { get; set; }

    public float NextDoorMessage { get; set; }

    public float TriggerPeaceUntil { get; set; }

    public string LastDeathType { get; set; } = "";

    // ----- movement -----
    public bool JumpPressed { get; set; }

    /// <summary>The jump key was already used for a jump and has not been let go since.</summary>
    public bool JumpConsumed { get; set; }

    public bool UsedDoubleJump { get; set; }

    /// <summary>The next sound a swimmer makes.</summary>
    public float NextSwimSound { get; set; }

    /// <summary>The mod moved this player in the last step instead of the host.</summary>
    public bool MovedByMod { get; set; }

    public SlideState Slide { get; } = new();

    public SkateState Skate { get; } = new();

    public JumpRunState JumpRun { get; } = new();

    public GrappleState Grapple { get; } = new();

    public AntilagHistory Antilag { get; } = new();

    public bool GameBoyActive => GameBoy.Of(Player).Active;

    internal bool Glowing { get; set; }

    internal bool Invisible { get; set; }

    /// <summary>The last HUD snapshot sent to this player.</summary>
    internal SmbHudSnapshot LastSnapshot;

    internal bool SnapshotSent;

    internal float SnapshotTime;

    internal float NextFullSnapshot;

    // ----- ammo -----
    public int GetAmmo(QuakeAmmo type) => (int)Qc.Ammo(Player, AmmoIds[(int)type]);

    public void SetAmmo(QuakeAmmo type, int amount) => Qc.SetAmmo(Player, AmmoIds[(int)type], Math.Clamp(amount, 0, AmmoLimits[(int)type]));

    /// <summary>Adds ammunition up to the limit and returns whether the player could take any of it.</summary>
    public bool GiveAmmo(QuakeAmmo type, int amount)
    {
        int before = GetAmmo(type);
        SetAmmo(type, before + amount);
        return GetAmmo(type) != before;
    }

    public static int AmmoLimit(QuakeAmmo type) => AmmoLimits[(int)type];

    // ----- weapons -----
    public bool HasWeapon(QuakeWeapon weapon) => (Weapons & (1L << (int)weapon)) != 0;

    public void GiveWeapon(QuakeWeapon weapon)
    {
        if ((int)weapon < Guns.Length && Guns[(int)weapon] is not Gun.None)
            QuakeWeaponRegistry.Give(Player, Guns[(int)weapon], ammo: false);
        else _extraWeapons |= 1L << (int)weapon;
    }

    public void RemoveWeapon(QuakeWeapon weapon)
    {
        if ((int)weapon < Guns.Length && Guns[(int)weapon] is not Gun.None)
            QuakeWeaponRegistry.Take(Player, Guns[(int)weapon]);
        else _extraWeapons &= ~(1L << (int)weapon);
    }

    // Only powers without a catalog equivalent keep a private timer.
    private float Left(int index, float now) => Effects[index] == Effect.None
        ? MathF.Max(0, _powerupUntil[index] - now)
        : Player.Smb().Effects[Effects[index]]?.Remaining(now) ?? 0;

    public bool HasPowerup(int index, float now) => Left(index, now) > 0;
    public bool HasPowerup(QuakePowerups powerup, float now) => HasPowerup(IndexOf(powerup), now);
    public float PowerupTimeLeft(QuakePowerups powerup, float now)
    {
        float left = Left(IndexOf(powerup), now);
        return float.IsPositiveInfinity(left) ? -1 : left;
    }

    public void GivePowerup(QuakePowerups powerup, float now, float duration)
    {
        int index = IndexOf(powerup);
        if (Effects[index] != Effect.None) StatusEffectManager.Stack(Player, Effects[index], duration);
        else _powerupUntil[index] = MathF.Max(_powerupUntil[index], now) + duration;
    }

    public void RemovePowerup(QuakePowerups powerup)
    {
        int index = IndexOf(powerup);
        if (Effects[index] != Effect.None) StatusEffectManager.Remove(Player, Effects[index]);
        else _powerupUntil[index] = 0;
    }

    public void ClearPowerups()
    {
        Array.Clear(_powerupUntil);
        foreach (var id in Effects)
            if (id != Effect.None) StatusEffectManager.Remove(Player, id);
        FieldGeneratorHealth = 0;
    }

    public QuakePowerups ActivePowerups(float now)
    {
        int bits = 0;
        for (int i = 0; i < Effects.Length; i++)
            if (HasPowerup(i, now)) bits |= 1 << i;
        return (QuakePowerups)bits;
    }

    // ----- status effects -----
    public bool HasStatus(string name, float now)
    {
        if (Catalog.QuakeStatusEffects.Find(name) is { } def)
            return Player.Smb().Effects[def.Id]?.Remaining(now) > 0;
        return _statusUntil.TryGetValue(name, out float until) && until > now;
    }

    public void SetStatus(string name, float until)
    {
        if (Catalog.QuakeStatusEffects.Find(name) is { } def)
        {
            if (until <= QuakeGame.Now) StatusEffectManager.Remove(Player, def.Id);
            else StatusEffectManager.Apply(Player, def.Id, until - QuakeGame.Now);
        }
        else _statusUntil[name] = until;
    }

    public void ClearStatus(string name)
    {
        if (Catalog.QuakeStatusEffects.Find(name) is { } def) StatusEffectManager.Remove(Player, def.Id);
        else _statusUntil.Remove(name);
    }

    public IEnumerable<string> ActiveStatuses(float now)
    {
        foreach (var effect in Player.Smb().Effects.Active)
            if (effect.Remaining(now) > 0) yield return Catalog.QuakeStatusEffects.Get(effect.Id).NetName;
        foreach (var pair in _statusUntil)
            if (pair.Value > now) yield return pair.Key;
    }

    // ----- life cycle -----

    /// <summary>What a fresh spawn starts with: 100 health is the host's matter, the rest is reset here.</summary>
    public void OnSpawn(float now, bool keepItems)
    {
        ClearPowerups();
        _statusUntil.Clear();
        AirFinished = now + QuakeHazards.AirSupply;
        DrownDamage = 2f;
        NextLiquidDamage = 0f;
        InWater = false;
        FallSpeed = 0f;
        Pusher = null;
        PushedUntil = 0f;
        FrozenUntil = 0f;
        PausedUntil = 0f;
        TriggerPeaceUntil = 0f;
        LastDamageTime = float.NegativeInfinity;
        NextHealthTick = NextArmorTick = now + 1f;
        JumpConsumed = true;
        UsedDoubleJump = false;
        Mana = 100;
        LastDeathType = "";
        Antilag.Clear();
        Slide.OnSpawn();
        Skate.OnSpawn();
        JumpRun.OnSpawn(now);
        if (keepItems)
            return;

        ArmorType = QuakeArmorType.None;
        Items = QuakeItems.None;
        _customKeys.Clear();
        // The arsenal's spawn hook has already equipped the player and reset ammunition.
        _extraWeapons = 0;
        Movement = StatusModifiers.None;
    }

    internal static int IndexOf(QuakePowerups powerup) => BitOperations.TrailingZeroCount((uint)powerup);
}

/// <summary>The state of every player who is on the server.</summary>
public sealed class QuakePlayerStates
{
    private readonly Dictionary<Entity, QuakePlayerState> _states = new(ReferenceEqualityComparer.Instance);

    public IReadOnlyCollection<QuakePlayerState> All => _states.Values;

    /// <summary>The state of <paramref name="player"/>, made on first use.</summary>
    public QuakePlayerState Of(Entity player)
    {
        if (!_states.TryGetValue(player, out QuakePlayerState? state))
            _states[player] = state = new QuakePlayerState(player);
        return state;
    }

    public QuakePlayerState? Find(Entity? player) => player is not null && _states.TryGetValue(player, out QuakePlayerState? state) ? state : null;

    public void Remove(Entity player) => _states.Remove(player);

    public void Clear() => _states.Clear();
}
