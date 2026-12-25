namespace SMBMod.Shared;

/// <summary>Quake inventory bits (<c>.items</c>): ammo selection, keys and carried gadgets.</summary>
[Flags]
public enum QuakeItems
{
    None = 0,
    Shells = 1 << 0,
    Nails = 1 << 1,
    Rockets = 1 << 2,
    Cells = 1 << 3,
    SuperHealth = 1 << 7,
    KeySilver = 1 << 8,
    KeyGold = 1 << 9,
    LavaNails = 1 << 10,
    PlasmaAmmo = 1 << 11,
    MultiRockets = 1 << 12,
    Drills = 1 << 13,
    Tank = 1 << 14,

    /// <summary>The third, "platinum" key used by custom maps.</summary>
    KeyPlatinum = 1 << 15,
    Grapple = 1 << 16,

    AllKeys = KeySilver | KeyGold | KeyPlatinum,
}

/// <summary>Timed powerups. The bit doubles as the index into the snapshot's timer list.</summary>
[Flags]
public enum QuakePowerups
{
    None = 0,
    Invisibility = 1 << 0,
    Invulnerability = 1 << 1,
    Suit = 1 << 2,
    Quad = 1 << 3,
    Wetsuit = 1 << 4,
    EmpathyShields = 1 << 5,
    HornOfConjuring = 1 << 6,
    Shield = 1 << 7,
    AntiGrav = 1 << 8,
    VengeanceSphere = 1 << 9,
    FieldGenerator = 1 << 10,
    JumpBoots = 1 << 11,
    Sharpshooter = 1 << 12,
    Revival = 1 << 13,
    DoubleJumpBoots = 1 << 14,
    Vampirism = 1 << 15,
    Berserk = 1 << 16,
}

/// <summary>Permanent perks bought or found during a match.</summary>
[Flags]
public enum QuakePassives
{
    None = 0,
    PulseRifle = 1 << 0,
    Fireball = 1 << 1,
    AmmoPouch = 1 << 2,
    Adrenalin = 1 << 3,
    Boomer = 1 << 4,
    Looter = 1 << 5,
    Aura = 1 << 6,
    Electrifying = 1 << 7,
    BunnyBoots = 1 << 8,
    Arcana = 1 << 9,
    Sponge = 1 << 10,
    HermesBoots = 1 << 11,
}

/// <summary>Episode runes (sigils), kept server-wide in <c>serverflags</c> across a coop campaign.</summary>
[Flags]
public enum QuakeRunes
{
    None = 0,
    Episode1 = 1 << 0,
    Episode2 = 1 << 1,
    Episode3 = 1 << 2,
    Episode4 = 1 << 3,
    Episode5 = 1 << 4,
    Episode6 = 1 << 5,
    AllClassic = Episode1 | Episode2 | Episode3 | Episode4,
    All = Episode1 | Episode2 | Episode3 | Episode4 | Episode5,
    AllWithBonus = All | Episode6,
}

public enum QuakeArmorType : byte
{
    None,
    Green,
    Yellow,
    Red,
    Mage,
    Tech,

    /// <summary>The heavy "lava" suit: absorbs everything until it breaks.</summary>
    Heavy,
}

/// <summary>Decides key names and the lock sounds of doors.</summary>
public enum QuakeWorldType : byte
{
    Medieval = 0,
    Metal = 1,
    Base = 2,
    Hub = 3,
    Skate = 4,
    Slide = 5,
    Dodgeball = 6,
}

public enum QuakeSkill : byte
{
    Easy = 0,
    Normal = 1,
    Hard = 2,
    Nightmare = 3,
}

/// <summary>Spawnflags every map entity understands.</summary>
[Flags]
public enum QuakeSpawnFlags
{
    None = 0,
    NotEasy = 256,
    NotMedium = 512,
    NotHard = 1024,
    NotDeathmatch = 2048,

    /// <summary>Quoth/copper maps: targets 2 to 4 fire on state changes instead of on use.</summary>
    AlternateTargets = 16384,
    CoopOnly = 32768,
    NotInCoop = 131072,
}

/// <summary>Quake weapon slots. The bit <c>1 &lt;&lt; (int)weapon</c> is the owned-weapons mask.</summary>
public enum QuakeWeapon : byte
{
    Axe,
    Shotgun,
    SuperShotgun,
    Nailgun,
    SuperNailgun,
    GrenadeLauncher,
    RocketLauncher,
    LightningGun,
    LaserCannon,
    ProximityGun,
    Mjolnir,
    GrappleHook,
    LavaNailgun,
    LavaSuperNailgun,
    MultiGrenade,
    MultiRocket,
    PlasmaGun,
    GameBoy,
}

/// <summary>Death types. The numeric value is the wire id, so entries are only ever appended.</summary>
public enum QuakeDeathType : byte
{
    Generic,
    Bonetrousle,
    Burning,
    Checkpoint,
    Crush,
    Discharge,
    Drown,
    Explode,
    Fall,
    Fire,
    Fireball,
    GoatBonk,
    Grape,
    Wrath,
    HurtTrigger,
    Kill,
    Laser,
    LaserSkull,
    Lava,
    MimeBall,
    MirrorDamage,
    NoExit,
    Poisoned,
    PulseRifle,
    Rot,
    Shield,
    Slime,
    Sphere,
    Steam,
    Swallow,
    Telefrag,
    Trap,
    VampireBats,
    Void,
    Weapon,
    Withering,
}

/// <summary>Modifiers carried next to a death type.</summary>
[Flags]
public enum QuakeHitFlags
{
    None = 0,
    Secondary = 1 << 8,
    Splash = 1 << 9,
    ArmorPierce = 1 << 11,
    Sound = 1 << 12,
    Magic = 1 << 13,
}

public enum SmbCenterPrintStyle : byte
{
    Normal,
    Bold,
    Secret,
    Objective,
    Death,

    /// <summary>Slow typewriter text (finales, text stories).</summary>
    Story,
}

public enum SmbParticleKind : byte
{
    Explosion,
    TarExplosion,
    LavaSplash,
    TeleportFog,
    Gunshot,
    Spike,
    Blood,
    Gib,
    Lightning,
    Beam,
    Spark,
    Smoke,
    Bubble,
    Rain,
    Snow,
    Electrify,
    PlasmaExplosion,
    PoisonExplosion,
    ParticleField,
    Drip,
    Wood,
    Glass,
    Grapple,
    Leaves,

    /// <summary>A jet of flames from the first point to the second.</summary>
    Flame,
}
