using System.Numerics;
using SMBMod.Shared;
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

    private readonly int[] _ammo = new int[AmmoLimits.Length];
    private readonly float[] _powerupUntil = new float[SmbHudSnapshot.PowerupCount];
    private readonly Dictionary<string, float> _statusUntil = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _customKeys = new(StringComparer.OrdinalIgnoreCase);

    public QuakePlayerState(Entity player) => Player = player;

    public Entity Player { get; }

    // ----- items -----
    public QuakeArmorType ArmorType { get; set; }

    public QuakeItems Items { get; set; }

    public QuakeRunes Runes { get; set; }

    public QuakePassives Passives { get; set; }

    /// <summary>Owned weapons, one bit per <see cref="QuakeWeapon"/>.</summary>
    public long Weapons { get; set; }

    public QuakeWeapon ActiveWeapon { get; set; }

    /// <summary>Currency of the shop.</summary>
    public int Gold { get; set; }

    /// <summary>The selected champion, 0 for none.</summary>
    public byte Champion { get; set; }

    public int Mana { get; set; } = 100;

    /// <summary>Health of the field generator powerup's shield.</summary>
    public float FieldGeneratorHealth { get; set; }

    /// <summary>Movement speed factor of the champion or item that set it.</summary>
    public float SpeedFactor { get; set; } = 1f;

    public float JumpFactor { get; set; } = 1f;

    /// <summary>Keys a map defines with its own name (the <c>item_key_custom</c> netname).</summary>
    public ISet<string> CustomKeys => _customKeys;

    // ----- timers -----
    public float NextHealthTick { get; set; }

    public float NextManaTick { get; set; }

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

    /// <summary>The Game Boy state, set by the Game Boy module; the core only shows it to other players.</summary>
    public object? GameBoy { get; set; }

    public bool GameBoyActive { get; set; }

    internal bool Glowing { get; set; }

    internal bool Invisible { get; set; }

    /// <summary>The last HUD snapshot sent to this player.</summary>
    internal SmbHudSnapshot LastSnapshot;

    internal bool SnapshotSent;

    internal float SnapshotTime;

    internal float NextFullSnapshot;

    // ----- ammo -----
    public int GetAmmo(QuakeAmmo type) => _ammo[(int)type];

    public void SetAmmo(QuakeAmmo type, int amount) => _ammo[(int)type] = Math.Clamp(amount, 0, AmmoLimits[(int)type]);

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

    public void GiveWeapon(QuakeWeapon weapon) => Weapons |= 1L << (int)weapon;

    public void RemoveWeapon(QuakeWeapon weapon) => Weapons &= ~(1L << (int)weapon);

    // ----- powerups -----
    public bool HasPowerup(int index, float now) => _powerupUntil[index] > now;

    public bool HasPowerup(QuakePowerups powerup, float now) => HasPowerup(IndexOf(powerup), now);

    public float PowerupTimeLeft(QuakePowerups powerup, float now)
        => MathF.Max(0f, _powerupUntil[IndexOf(powerup)] - now);

    /// <summary>Gives a powerup, or extends the time that is left of it.</summary>
    public void GivePowerup(QuakePowerups powerup, float now, float duration)
    {
        int index = IndexOf(powerup);
        _powerupUntil[index] = MathF.Max(_powerupUntil[index], now) + duration;
        if (powerup == QuakePowerups.FieldGenerator)
            FieldGeneratorHealth = 100f;
    }

    public void RemovePowerup(QuakePowerups powerup) => _powerupUntil[IndexOf(powerup)] = 0f;

    public void ClearPowerups()
    {
        Array.Clear(_powerupUntil);
        FieldGeneratorHealth = 0f;
    }

    public QuakePowerups ActivePowerups(float now)
    {
        int bits = 0;
        for (int i = 0; i < _powerupUntil.Length; i++)
        {
            if (_powerupUntil[i] > now)
                bits |= 1 << i;
        }
        return (QuakePowerups)bits;
    }

    // ----- status effects -----
    public bool HasStatus(string name, float now) => _statusUntil.TryGetValue(name, out float until) && until > now;

    public void SetStatus(string name, float until) => _statusUntil[name] = until;

    public void ClearStatus(string name) => _statusUntil.Remove(name);

    public IEnumerable<string> ActiveStatuses(float now)
        => _statusUntil.Where(pair => pair.Value > now).Select(pair => pair.Key);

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
        NextHealthTick = NextManaTick = NextArmorTick = now + 1f;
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
        Array.Clear(_ammo);
        Weapons = 0;
        GiveWeapon(QuakeWeapon.Axe);
        GiveWeapon(QuakeWeapon.Shotgun);
        ActiveWeapon = QuakeWeapon.Shotgun;
        SetAmmo(QuakeAmmo.Shells, 25);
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
