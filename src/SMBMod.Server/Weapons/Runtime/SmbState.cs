using System.Numerics;
using System.Runtime.CompilerServices;
using SMBMod.Server.StatusEffects;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;

namespace SMBMod.Server.Weapons;

/// <summary>What a monster (or other target) is made of, as far as weapons care.</summary>
[Flags]
public enum TargetTraits
{
    None = 0,
    Undead = 1 << 0,
    Metal = 1 << 1,
    ExplosionResistant = 1 << 2,
    Boss = 1 << 3,
    Stationary = 1 << 4,
    Decoy = 1 << 5,
    /// <summary>Throws plasma back.</summary>
    ReflectsPlasma = 1 << 6,
}

/// <summary>
/// The modpack's own fields on an engine entity: the QuakeC <c>.dmg</c>, <c>.mana</c>, <c>.clipgroup</c> and so on that the
/// host's <see cref="Entity"/> has no room for. Get it with <see cref="SmbStates.Smb"/>.
/// </summary>
public sealed class SmbState
{
    // Projectiles and other spawned objects.
    public float Dmg, Cnt, Delay, Wait, Speed, SpawnTime, Scale = 1f;
    public string DeathType = "";
    public string Noise = "";
    public QuakeWeaponId Weapon;
    public QuakeProjectileId Look;
    public Vector3 Pos1, Pos2, ColorMod = Vector3.One;
    public object? ClipGroup;
    /// <summary>What this entity is as an item; null for everything else.</summary>
    public Items.QuakeItem? Item;
    public bool IsProjectile;
    /// <summary>The gravity gun may pick this up (<c>.candrag</c>).</summary>
    public bool CanDrag;
    /// <summary>Called instead of the plain ownership swap when a melee parry sends this projectile back.</summary>
    public Action<Entity, Entity>? Parried;

    // Targets.
    public TargetTraits Traits;
    public float ResistShells, ResistNails, ResistRockets, ResistCells;
    /// <summary>The player a charmed monster fights for.</summary>
    public Entity? Charmer;
    public float ElectrocutedUntil;
    /// <summary>When each piercing weapon may hurt this target again.</summary>
    public Dictionary<QuakeWeaponId, float> NextHit => _nextHit ??= [];
    private Dictionary<QuakeWeaponId, float>? _nextHit;

    // Players.
    public readonly HashSet<QuakeWeaponId> Owned = [];
    /// <summary>Weapons the player holds two of.</summary>
    public readonly HashSet<QuakeWeaponId> Dual = [];
    public readonly HashSet<QuakeWeaponId> Collected = [];
    /// <summary>The weapon in hand, the one before it, and the one the host's shared extra slot stands for.</summary>
    public QuakeWeaponId Selected, LastSelected, Extended;
    public readonly WeaponContext?[] Contexts = new WeaponContext?[2];
    public float Mana = 100f, ManaRegenPause, ManaRegenTime;
    public float LavaNails, MultiRockets, PlasmaAmmo, Drills;
    public QuakeArmor Armor;
    public QuakePassive Passives;
    public float PassivePulseTime, PassiveFireballTime, PassiveAuraTime;
    public int Keys;
    public float HealthRotCheck, FieldGeneratorHealth;
    public float ParryTime, ParryCooldown;
    public bool HasBall;
    /// <summary>Set by the movement code; a sprinting player throws the ball harder.</summary>
    public bool Sprinting;
    public float CatchingUntil, DeflectingUntil;
    public int EggType, MagicType, HammerSkin, PistolShots;
    /// <summary>The magic bubble around the player, the object the gravity gun holds and the clockwork egg's body double.</summary>
    public Entity? Bubble, Dragging, BodyDouble;
    public int CurrentSpell, StaffType;
    /// <summary>The spellbook summons goats instead of vorelings.</summary>
    public bool SpellAlternate;
    public KirbyState Kirby { get; } = new();
    public int HitChain;
    public float HitChainUntil;
    public Entity? DraggedBy;
    /// <summary>When the vengeance spheres of this player may strike again.</summary>
    public float NextSphereStrike;
    /// <summary>Double jump boots: the mid-air jump is used up until the next landing.</summary>
    public bool DoubleJumped;
    public float QuadSoundTime, InvulnerableSoundTime, ShieldSoundTime, EmpathySoundTime;
    /// <summary>Spellbook shield: halves damage from the front until then.</summary>
    public float SpellShieldUntil;
    /// <summary>The cannon the player sits in; halves damage.</summary>
    public Entity? Cannon;
    /// <summary>Flying out of a cannon: crushes what the player hits until they land.</summary>
    public bool Cannonball;
    /// <summary>Multiplies the damage this entity deals.</summary>
    public float DamageMod = 1f;

    /// <summary>What the champion changes about weapons: mana price, time between shots (all weapons, and melee on top),
    /// melee reach, and the chance that a shot costs no ammo.</summary>
    public float ManaCost = 1f, AttackInterval = 1f, MeleeInterval = 1f, MeleeReach = 1f, AmmoSaveChance;
    /// <summary>Target, inflictor, attacker: false when this hit does not count at all.</summary>
    public Func<Entity, Entity?, Entity?, bool>? DamageFilter;

    public StatusEffectSet Effects { get; } = new();

    /// <summary>Back to a fresh spawn: no weapons, no effects, full mana.</summary>
    public void ResetPlayer()
    {
        Owned.Clear();
        Dual.Clear();
        Collected.Clear();
        Selected = LastSelected = Extended = QuakeWeaponId.None;
        foreach (WeaponContext? context in Contexts) context?.Cancel();
        Contexts[0] = Contexts[1] = null;
        Mana = 100f;
        ManaRegenPause = ManaRegenTime = 0f;
        LavaNails = MultiRockets = PlasmaAmmo = Drills = 0f;
        Armor = QuakeArmor.None;
        Passives = QuakePassive.None;
        PassivePulseTime = PassiveFireballTime = PassiveAuraTime = 0f;
        HealthRotCheck = FieldGeneratorHealth = 0f;
        ParryTime = ParryCooldown = 0f;
        HasBall = false;
        CatchingUntil = DeflectingUntil = 0f;
        EggType = MagicType = HammerSkin = PistolShots = HitChain = CurrentSpell = StaffType = 0;
        SpellAlternate = false;
        Kirby.Clear();
        _nextHit = null;
        Bubble = Dragging = BodyDouble = null;
        QuadSoundTime = InvulnerableSoundTime = ShieldSoundTime = EmpathySoundTime = SpellShieldUntil = 0f;
        Cannon = null;
        Cannonball = false;
        DamageFilter = null;
        ElectrocutedUntil = NextSphereStrike = 0f;
        DoubleJumped = false;
    }
}

/// <summary>What the Star weapon has swallowed.</summary>
public sealed class KirbyState
{
    public int Consumed;
    /// <summary>Mouth full: the next attack spits.</summary>
    public bool Full;
    /// <summary>Puffed up in the air (set by the movement of the Kirby character): the next attack breathes out.</summary>
    public bool Flying;
    public Entity? Twister;
    /// <summary>Class name of the monster in the mouth, and of the one whose ability is in use.</summary>
    public string Swallowed = "", Ability = "";
    public float Discard;

    public void Clear()
    {
        Consumed = 0;
        Full = Flying = false;
        Swallowed = Ability = "";
        Discard = 0f;
        Twister = null;
    }
}

public static class SmbStates
{
    private static readonly ConditionalWeakTable<Entity, SmbState> Table = new();

    /// <summary>The modpack's state of this entity, created on first use.</summary>
    public static SmbState Smb(this Entity entity) => Table.GetValue(entity, static _ => new SmbState());

    /// <summary>
    /// Drops the state. The engine reuses <see cref="Entity"/> objects after they are removed, so everything the modpack
    /// spawns starts from here.
    /// </summary>
    public static void Forget(Entity entity) => Table.Remove(entity);
}

/// <summary>The few game rules the weapons and items ask about. The game mode sets them when a map starts.</summary>
public static class SmbRules
{
    /// <summary>0 in cooperative play; otherwise Quake's deathmatch number (1 to 5).</summary>
    public static int Deathmatch { get; set; }
    public static bool Coop { get; set; }
    public static bool Horde { get; set; }
    public static bool TowerDefense { get; set; }
    public static bool Dodgeball { get; set; }
    public static int Skill { get; set; } = 1;
    /// <summary>0 medieval, 1 metal (runic), 2 base.</summary>
    public static int WorldType { get; set; }
    /// <summary>The collected runes, one bit each.</summary>
    public static int ServerFlags { get; set; }
    /// <summary>Scales the view kick of every weapon (<c>sv_quake_recoil</c>).</summary>
    public static float Recoil { get; set; } = 1f;
    /// <summary>Players in the game, used to decide when shared cooperative items may disappear.</summary>
    public static int PlayerCount { get; set; } = 1;
    /// <summary>Mission pack maps with their own weapon placement (<c>IsRogueMap</c>).</summary>
    public static bool RogueMap { get; set; }
    /// <summary>The Quake Surf style time trial mode, the only one with bonus point items.</summary>
    public static bool Slide { get; set; }
    /// <summary>The map's name without folder and extension; a few maps place other weapons than their class names say.</summary>
    public static string MapName { get; set; } = "";
    /// <summary>In cooperative play only the player who died can pick up their backpack (<c>sv_quake_instance_backpacks</c>).</summary>
    public static bool InstanceBackpacks { get; set; }

    public static void Reset()
    {
        Deathmatch = 0;
        Coop = Horde = TowerDefense = Dodgeball = RogueMap = Slide = InstanceBackpacks = false;
        MapName = "";
        Skill = 1;
        WorldType = ServerFlags = 0;
        Recoil = 1f;
        PlayerCount = 1;
    }
}
