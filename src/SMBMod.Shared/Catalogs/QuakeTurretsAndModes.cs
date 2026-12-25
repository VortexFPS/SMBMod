namespace SMBMod.Shared.Catalogs;

/// <summary>
/// Every turret of common/turrets/turret, in file order. The numbers go over the network, so new entries go at the end.
/// </summary>
public enum QuakeTurretId : byte
{
    None = 0,
    PlasmaCannon = 1, Gauss = 2, Heliblade = 3, RecycleBin = 4, Sunflower = 5, Peashooter = 6,
    Walnut = 7, SnowPea = 8, PotatoMine = 9, ConcreteBarrier = 10, AutoMachinegun = 11, Phaser = 12,
    Coil = 13, WorldTree = 14, HornetsNest = 15, HarpyPerch = 16, SlimePit = 17, AngryNimbus = 18,
    Ducky = 19, FlakCannon = 20, TwinGun = 21, RocketLauncher = 22, Totem = 23, AngelStatue = 24,
    JumpingCastle = 25, Swings = 26, SmallPresent = 27, DeluxePresent = 28, ExtravagantPresent = 29, JackBox = 30,
    PartyPopper = 31, Dopefish = 32, AlienSniper = 33, Ufo = 34, Swarmer = 35, Frog = 36,
    FlyTrap = 37, BillBlaster = 38, BullseyeBlaster = 39, MimeJr = 40, VendingMachine = 41, Potty = 42,
    Barricade = 43, Nailer = 44, Mortar = 45, Laser = 46, SpikeBlockade = 47, Bouncer = 48,
    Harpoon = 49, SliceNDice = 50, BowlingBall = 51, LaserWall = 52, Robot = 53, Rail = 54,
}

/// <summary><c>TUR_FLAG_*</c>, with the modpack's own bit numbers.</summary>
[Flags]
public enum QuakeTurretFlags
{
    None = 0,
    Sniper = 1 << 1,
    Splash = 1 << 2,
    HitScan = 1 << 3,
    MultiGun = 1 << 4,
    Guided = 1 << 5,
    SlowProjectile = 1 << 6,
    MediumProjectile = 1 << 7,
    FastProjectile = 1 << 8,
    /// <summary>Shoots at players.</summary>
    Player = 1 << 9,
    /// <summary>Shoots projectiles down.</summary>
    Missile = 1 << 10,
    /// <summary>Helps other turrets instead of shooting.</summary>
    Support = 1 << 11,
    AmmoSource = 1 << 12,
    ReceivesTargets = 1 << 13,
    Moves = 1 << 14,
    Roams = 1 << 15,
    IsTurret = 1 << 16,
    /// <summary>Players and monsters walk through it.</summary>
    NonSolid = 1 << 17,
    /// <summary>Hovers where it was built instead of falling to the floor.</summary>
    Floating = 1 << 18,
    /// <summary>Upgrades do not lengthen its range.</summary>
    ConstantRange = 1 << 19,
    /// <summary>Never comes out of a jester's present.</summary>
    NoJester = 1 << 20,
}

/// <summary>How the head follows a target.</summary>
public enum QuakeTurretTrack : byte { None, StepMotor, FluidPrecise, FluidInertia }

/// <summary>What the modpack's turret header declares. Numbers a turret leaves out are 0; the server fills them in.</summary>
/// <param name="NetName">The name used by commands, and by maps as <c>turret_&lt;name&gt;</c>.</param>
/// <param name="Champion">The champion who can build it.</param>
/// <param name="Slot">Its place in that champion's list, from 0.</param>
/// <param name="Cost">Fuel to build it.</param>
/// <param name="Units">Its share of the team's turret limit.</param>
/// <param name="HeadModel">Turns on top of <paramref name="Model"/>; empty when the turret is one piece.</param>
public sealed record QuakeTurretDef(
    QuakeTurretId Id, string NetName, string DisplayName, string Description, string Champion, int Slot, int Cost, int Units,
    float Health, System.Numerics.Vector3 Mins, System.Numerics.Vector3 Maxs, string Model, string HeadModel)
{
    public QuakeTurretFlags Flags { get; init; }
    public QuakeTurretTrack Track { get; init; }
    public float Damage { get; init; }
    /// <summary>Seconds between two shots.</summary>
    public float Refire { get; init; }
    public float Spread { get; init; }
    public float Force { get; init; }
    public float Radius { get; init; }
    public float ShotSpeed { get; init; }
    /// <summary>Shots per salvo.</summary>
    public int Volley { get; init; }
    public float VolleyRefire { get; init; }
    public float Range { get; init; }
    public float RangeMin { get; init; }
    public float RangeOptimal { get; init; }
    public float RangeBias { get; init; }
    public float SameBias { get; init; }
    public float AngleBias { get; init; }
    public float PlayerBias { get; init; }
    public float MissileBias { get; init; }
    /// <summary>How far off the aim may be when it fires, in units at the target.</summary>
    public float FireTolerance { get; init; }
    public float AimSpeed { get; init; }
    /// <summary>How far the head turns to each side, in degrees.</summary>
    public float MaxYaw { get; init; }
    public float MaxPitch { get; init; }
    public float PitchAcceleration { get; init; }
    public float YawAcceleration { get; init; }
    public float BlendRate { get; init; }
    /// <summary>Totem: percent of their damage that enemies lose.</summary>
    public float WeaknessStrength { get; init; }

    /// <summary>The map entity that places it.</summary>
    public string ClassName { get; } = "turret_" + NetName;
    public bool Has(QuakeTurretFlags flag) => (Flags & flag) != 0;
}

public static class QuakeTurrets
{
    public const int MaxLevel = 5;

    private static readonly QuakeTurretDef[] Entries =
    [
        new(QuakeTurretId.None, "", "", "", "", 0, 0, 0, 0, default, default, "", ""),
        new(QuakeTurretId.PlasmaCannon, "plasmacannon", "Plasma Cannon", "Rapidly fires bolts of plasma", "Chief", 0, 90, 4, 250, new(-24, -24, 0), new(24, 24, 45), "progs/tur_plasmacannon_base.mdl", "progs/tur_plasmacannon.mdl")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 12, Refire = 0.5f, Force = 10, ShotSpeed = 600, Range = 700,
            RangeMin = 1, RangeOptimal = 600, RangeBias = 0.5f, SameBias = 0.01f, AngleBias = 0.25f, PlayerBias = 1,
            FireTolerance = 120, AimSpeed = 100, MaxYaw = 35, MaxPitch = 35, PitchAcceleration = 0.5f, YawAcceleration = 0.7f,
            BlendRate = 0.2f,
        },
        new(QuakeTurretId.Gauss, "gauss", "Gauss", "Fires a long range bullet at high velocity", "Chief", 1, 60, 5, 200, new(-24, -24, 0), new(24, 24, 45), "progs/tur_gauss_base.mdl", "progs/tur_gauss.mdl")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 22, Refire = 3, Force = 15, ShotSpeed = 4000, VolleyRefire = 0.5f,
            Range = 1000, RangeMin = 1, RangeOptimal = 700, RangeBias = 0.25f, SameBias = 0.25f, AngleBias = 0.5f,
            PlayerBias = 1, FireTolerance = 25, AimSpeed = 120, MaxYaw = 20, MaxPitch = 20, PitchAcceleration = 0.4f,
            YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.Heliblade, "heliblade", "Heliblade", "Flying turret, pelts enemies below it with\nbullets and launches rockets at those above it", "Chief", 2, 140, 8, 250, new(-16, -16, 0), new(16, 16, 64), "progs/tur_heliblade_body.iqm", "progs/tur_heliblade_gun.iqm")
        {
            Flags = QuakeTurretFlags.Floating, Track = QuakeTurretTrack.FluidInertia, Damage = 8, Refire = 0.4f, Force = 20,
            ShotSpeed = 1000, Range = 550, RangeMin = 1, RangeOptimal = 400, RangeBias = 0.25f, SameBias = 0.25f,
            AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 25, AimSpeed = 120, MaxYaw = 55, MaxPitch = 55,
            PitchAcceleration = 0.4f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.RecycleBin, "recyclebin", "Recycle Bin", "Lobs recycled balls of paper", "Clippy", 0, 40, 3, 250, new(-16, -16, 0), new(16, 16, 48), "progs/tur_recyclebin.mdl", "")
        {
            Track = QuakeTurretTrack.StepMotor, Damage = 12, Refire = 1, Spread = 0.0125f, Force = 20, Radius = 20,
            ShotSpeed = 1000, VolleyRefire = 0.5f, Range = 460, RangeMin = 1, RangeOptimal = 240, RangeBias = 0.25f,
            SameBias = 0.25f, PlayerBias = 1, FireTolerance = 120, AimSpeed = 200, MaxYaw = 50, MaxPitch = 50,
            PitchAcceleration = 0.5f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.Sunflower, "sunflower", "Sunflower", "Produces fuel occasionally", "CrazyDave", 0, 30, 3, 150, new(-16, -16, 0), new(16, 16, 32), "progs/tur_sunflower.mdl", "")
        {
            Flags = QuakeTurretFlags.Support,
        },
        new(QuakeTurretId.Peashooter, "peashooter", "Peashooter", "Spits out peas", "CrazyDave", 1, 40, 4, 250, new(-16, -16, 0), new(16, 16, 32), "progs/tur_peashooter.mdl", "")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 12, Refire = 2, Spread = 0.015f, Force = 10, ShotSpeed = 1000,
            VolleyRefire = 0.5f, Range = 600, RangeMin = 1, RangeOptimal = 500, RangeBias = 0.25f, SameBias = 0.25f,
            AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 25, AimSpeed = 120, MaxYaw = 45, MaxPitch = 45,
            PitchAcceleration = 0.4f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.Walnut, "walnut", "Walnut", "Nutty barricade", "CrazyDave", 2, 50, 3, 1250, new(-24, -24, 0), new(24, 24, 48), "progs/tur_walnut.mdl", ""),
        new(QuakeTurretId.SnowPea, "snowpea", "Snow Pea", "Spits out frozen pees that slow enemies", "CrazyDave", 3, 50, 5, 250, new(-16, -16, 0), new(16, 16, 32), "progs/tur_snowpea.mdl", "")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 10, Refire = 2, Spread = 0.015f, Force = 5, Radius = 20,
            ShotSpeed = 1000, VolleyRefire = 0.5f, Range = 600, RangeMin = 1, RangeOptimal = 500, RangeBias = 0.25f,
            SameBias = 0.25f, AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 25, AimSpeed = 120, MaxYaw = 45,
            MaxPitch = 45, PitchAcceleration = 0.4f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.PotatoMine, "potatomine", "Potato Mine", "Explodes when an enemy comes too close", "CrazyDave", 4, 60, 5, 200, new(-16, -16, 0), new(16, 16, 8), "progs/tur_potatomine.mdl", "")
        {
            Flags = QuakeTurretFlags.NonSolid, Damage = 25, Refire = 3, Range = 90,
        },
        new(QuakeTurretId.ConcreteBarrier, "concretebarrier", "Concrete Barrier", "Armored wall that blocks monsters paths", "Doom", 0, 30, 3, 1400, new(-32, -32, 0), new(32, 32, 48), "progs/tur_concretebarrier.mdl", ""),
        new(QuakeTurretId.AutoMachinegun, "automg", "Auto MachineGun", "Blasts multiple high velocity rounds at enemies", "Doom", 1, 40, 5, 250, new(-16, -16, 0), new(16, 16, 36), "progs/tur_automg_base.mdl", "progs/tur_automg.mdl")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 16, Refire = 0.66f, Spread = 0.18f, Force = 5, ShotSpeed = 800,
            VolleyRefire = 0.5f, Range = 500, RangeOptimal = 400, RangeBias = 0.25f, SameBias = 0.25f, AngleBias = 0.5f,
            PlayerBias = 1, FireTolerance = 25, AimSpeed = 120, MaxYaw = 55, MaxPitch = 55, PitchAcceleration = 0.4f,
            YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.Phaser, "phaser", "Phaser", "Fires a wide-range laser at enemies", "Doom", 2, 60, 6, 250, new(-16, -16, 0), new(16, 16, 32), "progs/tur_phaser_base.mdl", "progs/tur_phaser.mdl")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 18, Refire = 1, Force = 5, ShotSpeed = 600, VolleyRefire = 0.5f,
            Range = 550, RangeOptimal = 420, RangeBias = 0.25f, SameBias = 0.25f, AngleBias = 0.5f, PlayerBias = 1,
            FireTolerance = 25, AimSpeed = 120, MaxYaw = 45, MaxPitch = 45, PitchAcceleration = 0.4f, YawAcceleration = 0.7f,
            BlendRate = 0.2f,
        },
        new(QuakeTurretId.Coil, "coil", "Coil", "Zaps nearby enemies", "Doom", 3, 100, 6, 250, new(-16, -16, 0), new(16, 16, 32), "progs/tur_coil_base.mdl", "progs/tur_coil.mdl")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 9, Refire = 0.2f, Force = 2, VolleyRefire = 0.5f, Range = 400,
            RangeOptimal = 300, RangeBias = 0.25f, SameBias = 0.95f, AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 25,
            AimSpeed = 200, MaxYaw = 40, MaxPitch = 40, PitchAcceleration = 0.4f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.WorldTree, "worldtree", "World Tree", "Slowly heals nearby defenses and players", "Dryad", 0, 20, 3, 420, new(-16, -16, 0), new(16, 16, 32), "progs/tur_worldtree.mdl", "")
        {
            Flags = QuakeTurretFlags.Support, Damage = 2, Range = 256,
        },
        new(QuakeTurretId.HornetsNest, "hornetsnest", "Moss Hornet's Nest", "Releases a Moss Hornet that poisons enemies", "Dryad", 1, 30, 3, 300, new(-24, -24, 0), new(24, 24, 64), "progs/tur_hornetsnest_base.mdl", "progs/tur_hornetsnest.iqm")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 5, Refire = 1.2f, ShotSpeed = 400, VolleyRefire = 0.5f,
            Range = 320, RangeMin = 1, RangeOptimal = 250, RangeBias = 0.25f, SameBias = 0.01f, PlayerBias = 1,
            FireTolerance = 120, AimSpeed = 120, MaxYaw = 360, MaxPitch = 30, PitchAcceleration = 0.4f,
            YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.HarpyPerch, "harpyperch", "Harpy's Perch", "Rapidly launches feathers", "Dryad", 2, 40, 4, 250, new(-24, -24, 0), new(24, 24, 64), "progs/tur_harpyperch.mdl", "")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 9, Refire = 0.33f, Spread = 0.35f, ShotSpeed = 1000,
            VolleyRefire = 0.5f, Range = 600, RangeMin = 5, RangeOptimal = 500, RangeBias = 0.25f, SameBias = 0.25f,
            AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 25, AimSpeed = 120, MaxYaw = 55, MaxPitch = 55,
            PitchAcceleration = 0.4f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.SlimePit, "slimepit", "Slime Pit", "Lobs Slimes that slow enemies briefly", "Dryad", 3, 40, 4, 300, new(-16, -16, 0), new(16, 16, 12), "progs/tur_slimepit.mdl", "")
        {
            Flags = QuakeTurretFlags.NonSolid, Damage = 9, Refire = 3, ShotSpeed = 100, VolleyRefire = 0.5f, Range = 420,
            RangeMin = 1, RangeOptimal = 350, RangeBias = 0.25f, SameBias = 0.25f, PlayerBias = 1, FireTolerance = 75,
            AimSpeed = 200, MaxYaw = 360, MaxPitch = 20,
        },
        new(QuakeTurretId.AngryNimbus, "angrynimbus", "Angry Nimbus", "Sends out an Angry Nimbus that\nchases targets and rains pain on all below it", "Dryad", 4, 60, 6, 320, new(-32, -32, 0), new(32, 32, 48), "progs/tur_angrynimbus.iqm", "progs/nimbus.mdl")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 4, Refire = 2, ShotSpeed = 200, VolleyRefire = 0.5f, Range = 500,
            RangeMin = 5, RangeOptimal = 300, RangeBias = 0.25f, SameBias = 0.01f, AngleBias = 0.5f, PlayerBias = 1,
            FireTolerance = 50, AimSpeed = 120, MaxYaw = 75, MaxPitch = 75, PitchAcceleration = 0.4f, YawAcceleration = 0.7f,
            BlendRate = 0.2f,
        },
        new(QuakeTurretId.Ducky, "ducky", "Ducky", "Spits out that which all ducks seek", "Duck", 0, 60, 4, 300, new(-16, -16, 0), new(16, 16, 48), "progs/tur_ducky_body.iqm", "progs/tur_ducky.iqm")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 24, Refire = 1.5f, Spread = 0.215f, ShotSpeed = 500,
            VolleyRefire = 0.5f, Range = 420, RangeMin = 5, RangeOptimal = 360, RangeBias = 0.25f, SameBias = 0.25f,
            AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 50, AimSpeed = 120, MaxYaw = 40, MaxPitch = 40,
            PitchAcceleration = 0.4f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.FlakCannon, "flakcannon", "Flak Cannon", "Fires a long range missile that explodes", "Duke", 0, 60, 5, 180, new(-24, -24, 0), new(24, 24, 40), "progs/tur_duke_base.mdl", "progs/tur_flakcannon.iqm")
        {
            Flags = QuakeTurretFlags.Splash, Track = QuakeTurretTrack.FluidInertia, Damage = 21, Refire = 2, Spread = 0.015f,
            Force = 20, Radius = 30, ShotSpeed = 1200, VolleyRefire = 0.5f, Range = 700, RangeMin = 1, RangeOptimal = 600,
            RangeBias = 0.25f, SameBias = 0.25f, AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 75, AimSpeed = 120,
            MaxYaw = 30, MaxPitch = 30, PitchAcceleration = 0.4f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.TwinGun, "twingun", "Twin Gun", "Rapidly shoots nearby enemies", "Duke", 1, 60, 4, 200, new(-24, -24, 0), new(24, 24, 36), "progs/tur_duke_base.mdl", "progs/tur_twingun.iqm")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 7, Refire = 0.33f, Spread = 0.015f, Force = 10, ShotSpeed = 1000,
            Volley = 2, VolleyRefire = 0.12f, Range = 600, RangeMin = 1, RangeOptimal = 500, RangeBias = 0.25f,
            SameBias = 0.25f, AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 35, AimSpeed = 120, MaxYaw = 55,
            MaxPitch = 55, PitchAcceleration = 0.4f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.RocketLauncher, "rocketlauncher", "Rocket Launcher", "Launches a powerful rocket", "Duke", 2, 110, 7, 200, new(-24, -24, 0), new(24, 24, 40), "progs/tur_duke_base.mdl", "progs/tur_rocketlauncher.iqm")
        {
            Flags = QuakeTurretFlags.Splash, Track = QuakeTurretTrack.FluidInertia, Damage = 30, Refire = 0.2f,
            Spread = 0.15f, Force = 40, Radius = 50, ShotSpeed = 1000, Volley = 8, VolleyRefire = 4, Range = 600,
            RangeMin = 1, RangeOptimal = 500, RangeBias = 0.25f, SameBias = 0.25f, AngleBias = 0.5f, PlayerBias = 1,
            FireTolerance = 25, AimSpeed = 120, MaxYaw = 55, MaxPitch = 55, PitchAcceleration = 0.4f, YawAcceleration = 0.7f,
            BlendRate = 0.2f,
        },
        new(QuakeTurretId.Totem, "totem", "Totem", "Reduces the damage of enemies\nwithin the totem's ring of power", "Galena", 0, 60, 4, 200, new(-16, -16, -18), new(16, 16, 36), "progs/tur_totem.mdl", "")
        {
            Flags = QuakeTurretFlags.Support | QuakeTurretFlags.NonSolid, Refire = 0.2f, Range = 250, RangeMin = 0.1f,
            RangeOptimal = 250, RangeBias = 0.25f, SameBias = 0.25f, AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 120,
            AimSpeed = 120, MaxYaw = 360, MaxPitch = 45, WeaknessStrength = 30,
        },
        new(QuakeTurretId.AngelStatue, "angelstatue", "Angel Statue", "\"It doesn't do anything\"\nRevives nearby turrets below 20% health", "Galena", 1, 90, 7, 900, new(-32, -32, 0), new(32, 32, 48), "progs/anglstat.mdl", "progs/angel_guardian.mdl")
        {
            Flags = QuakeTurretFlags.Support, Range = 384,
        },
        new(QuakeTurretId.JumpingCastle, "jumpingcastle", "Jumping Castle", "⠀⠀⠀⠀⠀⠀⠀⠠⠴⠶⠾⠿⠿⠿⢶⣦⣄⡀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀\n⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠉⢿⣿⣆⠐⣄⠀⠀⠀⠀⠀⠀⠀⠀⠀\n⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠿⠿⠆⠹⠦⠀⠀⠀⠀⠀⠀⠀⠀\n⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⢀⣤⣤⣤⣤⣀⠐⣶⣶⣶⣶⣶⣶⡀⢀⣀⣀⠀⠀⠀\n⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠉⠛⠻⢿⣿⡆⢹⡿⠻⢿⣿⣿⣷⠈⠿⠛⠁⠀⠀\n⠀⠀⠀⠀⠀⠀⠀⠀⢀⣀⣤⣴⣾⣷⣤⣉⣠⣾⣷⣦⣼⣿⣿⣿⣧⠀⠀⠀⠀⠀\n⠀⣶⣶⣶⣶⣶⣶⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣇⠀⠀⠀⠀\n⠀⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⡄⠀⠀⠀\n⠀⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣛⠻⢧⣘⡷⠀⠀⠀\n⠀⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⡿⠋⠀⠀⣉⠛⠿⣷⣦⣌⠁⠀⠀⠀\n⠀⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⡿⠋⣠⠘⠀⠀⢹⣿⣶⣶⠀⠀⠀⠀⠀⠀\n⠀⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⡿⠋⠀⢺⣿⠀⠀⠀⠘⣿⣿⡟⠀⠀⠀⠀⠀⠀\n⠀⣿⣿⣿⣿⣿⣿⣿⣿⣿⡿⠋⠀⠀⠀⠀⠁⠀⠀⠀⠀⠻⡟⠃⠀⠀⠀⠀⠀⠀\n⠀⠛⠛⠛⠛⠛⠛⠛⠛⠋⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀", "Goat", 0, 100, 10, 1000, new(-82, -82, 0), new(82, 82, 16), "progs/tur_jumpingcastle.mdl", "")
        {
            Flags = QuakeTurretFlags.Support | QuakeTurretFlags.NonSolid,
        },
        new(QuakeTurretId.Swings, "swings", "Swing Set", "⠀⠀⠀⠀⠀⠀⠀⠠⠴⠶⠾⠿⠿⠿⢶⣦⣄⡀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀\n⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠉⢿⣿⣆⠐⣄⠀⠀⠀⠀⠀⠀⠀⠀⠀\n⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠿⠿⠆⠹⠦⠀⠀⠀⠀⠀⠀⠀⠀\n⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⢀⣤⣤⣤⣤⣀⠐⣶⣶⣶⣶⣶⣶⡀⢀⣀⣀⠀⠀⠀\n⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠉⠛⠻⢿⣿⡆⢹⡿⠻⢿⣿⣿⣷⠈⠿⠛⠁⠀⠀\n⠀⠀⠀⠀⠀⠀⠀⠀⢀⣀⣤⣴⣾⣷⣤⣉⣠⣾⣷⣦⣼⣿⣿⣿⣧⠀⠀⠀⠀⠀\n⠀⣶⣶⣶⣶⣶⣶⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣇⠀⠀⠀⠀\n⠀⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⡄⠀⠀⠀\n⠀⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣛⠻⢧⣘⡷⠀⠀⠀\n⠀⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⡿⠋⠀⠀⣉⠛⠿⣷⣦⣌⠁⠀⠀⠀\n⠀⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⡿⠋⣠⠘⠀⠀⢹⣿⣶⣶⠀⠀⠀⠀⠀⠀\n⠀⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⡿⠋⠀⢺⣿⠀⠀⠀⠘⣿⣿⡟⠀⠀⠀⠀⠀⠀\n⠀⣿⣿⣿⣿⣿⣿⣿⣿⣿⡿⠋⠀⠀⠀⠀⠁⠀⠀⠀⠀⠻⡟⠃⠀⠀⠀⠀⠀⠀\n⠀⠛⠛⠛⠛⠛⠛⠛⠛⠋⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀", "Goat", 1, 60, 6, 800, new(-70, -70, 0), new(70, 70, 48), "progs/tur_swings.mdl", "")
        {
            Flags = QuakeTurretFlags.NonSolid, Damage = 10,
        },
        new(QuakeTurretId.SmallPresent, "smallpresent", "Small Present", "", "Jester", 0, 40, 2, 200, new(-16, -16, 0), new(16, 16, 42), "progs/tur_present1.mdl", "")
        {
            Flags = QuakeTurretFlags.NoJester,
        },
        new(QuakeTurretId.DeluxePresent, "deluxepresent", "Deluxe Present", "", "Jester", 1, 80, 3, 200, new(-16, -16, 0), new(16, 16, 42), "progs/tur_present2.mdl", "")
        {
            Flags = QuakeTurretFlags.NoJester,
        },
        new(QuakeTurretId.ExtravagantPresent, "extravagantpresent", "Extravagant Present", "", "Jester", 2, 120, 4, 200, new(-16, -16, 0), new(16, 16, 42), "progs/tur_present3.mdl", "")
        {
            Flags = QuakeTurretFlags.NoJester,
        },
        new(QuakeTurretId.JackBox, "jackbox", "Jack in the Box", "A present box containing a boxing glove\nwhich springs loose to send nearby foes flying!", "Jester", 3, 40, 3, 415, new(-16, -16, 0), new(16, 16, 40), "progs/tur_jackbox.mdl", "")
        {
            Flags = QuakeTurretFlags.ConstantRange, Track = QuakeTurretTrack.FluidInertia, Damage = 24, Refire = 2,
            Force = 400, Range = 175, RangeMin = 1, RangeOptimal = 128, RangeBias = 0.25f, SameBias = 0.25f, AngleBias = 0.5f,
            PlayerBias = 1, FireTolerance = 25, AimSpeed = 120, MaxYaw = 20, MaxPitch = 20, PitchAcceleration = 0.4f,
            YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.PartyPopper, "partypopper", "Party Popper", "Fires various projectiles in a randomized order", "Jester", 4, 50, 4, 250, new(-16, -16, 0), new(16, 16, 40), "progs/tur_popper.mdl", "")
        {
            Track = QuakeTurretTrack.FluidInertia, Refire = 1, VolleyRefire = 0.5f, Range = 450, RangeMin = 1,
            RangeOptimal = 200, RangeBias = 0.25f, SameBias = 0.25f, AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 25,
            AimSpeed = 120, MaxYaw = 45, MaxPitch = 45, PitchAcceleration = 0.4f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.Dopefish, "dopefish", "Dopefish", "The Dopefish Lives!", "Keen", 0, 60, 4, 800, new(-32, -32, 0), new(32, 32, 40), "progs/tur_dopefish.mdl", "")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 16, Refire = 1.5f, Spread = 0.8f, ShotSpeed = 300,
            VolleyRefire = 0.25f, Range = 200, RangeMin = 1, RangeOptimal = 150, RangeBias = 0.25f, SameBias = 0.25f,
            AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 25, AimSpeed = 120, MaxYaw = 40, MaxPitch = 40,
            PitchAcceleration = 0.4f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.AlienSniper, "aliensniper", "Alien Sniper", "Fires a long range laser bolt", "Keen", 1, 110, 6, 250, new(-24, -24, 0), new(24, 24, 36), "progs/tur_aliensniper.mdl", "")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 18, Refire = 1, Spread = 0.015f, ShotSpeed = 1800,
            VolleyRefire = 0.25f, Range = 2000, RangeMin = 1, RangeOptimal = 1500, RangeBias = 0.25f, SameBias = 0.25f,
            AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 25, AimSpeed = 120, MaxYaw = 25, MaxPitch = 25,
            PitchAcceleration = 0.4f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.Ufo, "ufo", "UFO", "Laser beams anything below it", "Keen", 2, 150, 9, 400, new(-48, -48, -16), new(48, 48, 16), "progs/tur_ufo.mdl", "")
        {
            Flags = QuakeTurretFlags.Floating | QuakeTurretFlags.NoJester, Damage = 8, Refire = 0.25f, VolleyRefire = 0.25f,
            Range = 300, RangeMin = 1, RangeOptimal = 200, RangeBias = 0.25f, SameBias = 0.25f, AngleBias = 0.5f,
            PlayerBias = 1, FireTolerance = 25, AimSpeed = 120, MaxYaw = 15, MaxPitch = 15, PitchAcceleration = 0.4f,
            YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.Swarmer, "swarmer", "Swarmer", "Unleashes a swarm of bees that\nchase targets and deal area damage", "Keyleth", 0, 70, 5, 350, new(-30, -30, -4), new(30, 30, 32), "progs/tur_swarmer.mdl", "")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 4, Refire = 1.5f, Radius = 16, ShotSpeed = 400,
            VolleyRefire = 0.5f, Range = 320, RangeMin = 1, RangeOptimal = 250, RangeBias = 0.25f, SameBias = 0.01f,
            PlayerBias = 1, FireTolerance = 120, AimSpeed = 120, MaxYaw = 75, MaxPitch = 75, PitchAcceleration = 0.4f,
            YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.Frog, "frog", "Frog", "Spits on targets, slowing them briefly", "Keyleth", 1, 40, 4, 200, new(-16, -16, -24), new(16, 16, 8), "progs/tur_frog.mdl", "")
        {
            Flags = QuakeTurretFlags.Support, Track = QuakeTurretTrack.FluidInertia, Refire = 3, Spread = 0.015f,
            ShotSpeed = 600, VolleyRefire = 0.5f, Range = 600, RangeMin = 1, RangeOptimal = 500, RangeBias = 0.25f,
            SameBias = 0.25f, AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 25, AimSpeed = 120, MaxYaw = 55,
            MaxPitch = 55, PitchAcceleration = 0.4f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.FlyTrap, "flytrap", "Fly Trap", "Catches nearby projectiles and spits them back", "Keyleth", 2, 40, 2, 280, new(-16, -16, -18), new(16, 16, 36), "progs/tur_flytrap.mdl", "")
        {
            Flags = QuakeTurretFlags.Support | QuakeTurretFlags.NonSolid, Range = 150, MaxYaw = 55, MaxPitch = 55,
        },
        new(QuakeTurretId.BillBlaster, "billblaster", "Bill Blaster", "Launches a Bullet Bill", "Mario", 0, 80, 5, 200, new(-16, -16, 0), new(16, 16, 64), "progs/tur_billblaster_base.mdl", "progs/tur_billblaster.mdl")
        {
            Track = QuakeTurretTrack.StepMotor, Damage = 30, Refire = 2, Force = 40, Radius = 60, ShotSpeed = 700,
            VolleyRefire = 0.5f, Range = 420, RangeMin = 1, RangeOptimal = 320, RangeBias = 0.25f, SameBias = 0.25f,
            AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 120, AimSpeed = 100, MaxYaw = 40, MaxPitch = 40,
            PitchAcceleration = 0.7f, YawAcceleration = 0.4f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.BullseyeBlaster, "bullseyeblaster", "Bull's-Eye Blaster", "Launches a Bull's-Eye Bill", "Mario", 1, 110, 7, 200, new(-16, -16, 0), new(16, 16, 64), "progs/tur_bullseyeblaster_base.mdl", "progs/tur_bullseyeblaster.mdl")
        {
            Track = QuakeTurretTrack.StepMotor, Damage = 40, Refire = 2.5f, Force = 40, Radius = 60, ShotSpeed = 700,
            VolleyRefire = 0.5f, Range = 500, RangeMin = 1, RangeOptimal = 420, RangeBias = 0.25f, SameBias = 0.25f,
            AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 120, AimSpeed = 100, MaxYaw = 60, MaxPitch = 60,
            PitchAcceleration = 0.7f, YawAcceleration = 0.4f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.MimeJr, "mimejr", "Mime Jr.", "Miiiiiime!", "Mime", 0, 70, 3, 260, new(-8, -8, 0), new(8, 8, 48), "progs/tur_mimejr.mdl", "")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 8, Refire = 2, Spread = 0.125f, Force = 5, ShotSpeed = 400,
            VolleyRefire = 0.5f, Range = 600, RangeMin = 5, RangeOptimal = 500, RangeBias = 0.25f, SameBias = 0.25f,
            AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 75, AimSpeed = 120, MaxYaw = 45, MaxPitch = 45,
            PitchAcceleration = 0.4f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.VendingMachine, "vendingmachine", "Vending Machine", "Dispenses soda cans that roll through enemies", "Pepsiman", 0, 80, 4, 850, new(-24, -24, 0), new(24, 24, 96), "progs/tur_vendingmachine.mdl", "")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 10, Refire = 1, Spread = 0.015f, Force = 25, Radius = 24,
            ShotSpeed = 500, VolleyRefire = 0.5f, Range = 400, RangeMin = 1, RangeOptimal = 250, RangeBias = 0.25f,
            SameBias = 0.25f, AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 45, AimSpeed = 120, MaxYaw = 35,
            MaxPitch = 35, PitchAcceleration = 0.4f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.Potty, "potty", "Potty", "Hurls dookie at any who dare approach", "Poop", 0, 60, 4, 666, new(-32, -32, -24), new(32, 32, 48), "progs/tur_potty.mdl", "")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 12, Refire = 0.7f, Spread = 0.35f, Force = 15, Radius = 20,
            ShotSpeed = 400, VolleyRefire = 0.5f, Range = 250, RangeOptimal = 200, RangeBias = 0.25f, SameBias = 0.25f,
            AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 25, AimSpeed = 120, MaxYaw = 55, MaxPitch = 55,
            PitchAcceleration = 0.4f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.Barricade, "barricade", "Barricade", "Damages and pushes back approaching enemies", "Ranger", 0, 30, 3, 700, new(-32, -32, 0), new(32, 32, 32), "progs/tur_barricade.mdl", "")
        {
            Damage = 3,
        },
        new(QuakeTurretId.Nailer, "nailer", "Nailer", "Rapidly shoots nearby enemies", "Ranger", 1, 40, 4, 200, new(-16, -16, 0), new(16, 16, 32), "progs/tur_nailer_base.mdl", "progs/tur_nailer.iqm")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 6, Refire = 0.33f, Spread = 0.015f, Force = 20, ShotSpeed = 1000,
            VolleyRefire = 0.5f, Range = 600, RangeMin = 5, RangeOptimal = 500, RangeBias = 0.25f, SameBias = 0.25f,
            AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 25, AimSpeed = 120, MaxYaw = 55, MaxPitch = 55,
            PitchAcceleration = 0.4f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.Mortar, "mortar", "Mortar", "Lobs bombs that explode in an area", "Ranger", 2, 60, 5, 300, new(-16, -16, 0), new(16, 16, 32), "progs/debris.mdl", "progs/tur_mortar.iqm")
        {
            Flags = QuakeTurretFlags.Splash, Track = QuakeTurretTrack.StepMotor, Damage = 20, Refire = 1.7f, Spread = 0.05f,
            Force = 25, Radius = 125, ShotSpeed = 500, VolleyRefire = 5, Range = 420, RangeMin = 10, RangeOptimal = 300,
            RangeBias = 0.25f, SameBias = 0.5f, AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 120, AimSpeed = 100,
            MaxYaw = 40, MaxPitch = 40, PitchAcceleration = 0.5f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.Laser, "laser", "Laser", "Fires a pair of long range lasers", "Ranger", 3, 110, 6, 250, new(-24, -24, 0), new(24, 24, 36), "progs/tur_laser_base.mdl", "progs/tur_laser.iqm")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 10, Refire = 1, Force = 15, ShotSpeed = 600, Range = 900,
            RangeMin = 10, RangeOptimal = 800, RangeBias = 0.5f, SameBias = 0.01f, AngleBias = 0.25f, PlayerBias = 1,
            FireTolerance = 120, AimSpeed = 100, MaxYaw = 25, MaxPitch = 25, PitchAcceleration = 0.5f, YawAcceleration = 0.7f,
            BlendRate = 0.2f,
        },
        new(QuakeTurretId.SpikeBlockade, "spikeblockade", "Spike Blockade", "Damages and pushes back enemies in front of it", "Squire", 0, 30, 3, 1000, new(-32, -32, 0), new(32, 32, 36), "progs/tur_spikeblockade.mdl", "")
        {
            Damage = 3,
        },
        new(QuakeTurretId.Bouncer, "bouncer", "Bouncer Blockade", "Periodically lashes out sending all nearby\nenemies flying in pain", "Squire", 1, 40, 4, 666, new(-32, -32, 0), new(32, 32, 32), "progs/tur_bouncer.mdl", "")
        {
            Flags = QuakeTurretFlags.ConstantRange, Damage = 15, Refire = 1.5f, Force = 350, Range = 96, RangeMin = 1,
            RangeOptimal = 64, RangeBias = 0.25f, SameBias = 0.25f, AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 360,
            AimSpeed = 120, MaxYaw = 360, MaxPitch = 45, PitchAcceleration = 0.4f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.Harpoon, "harpoon", "Harpoon Turret", "Fires piercing bolts", "Squire", 2, 80, 4, 250, new(-24, -24, 0), new(24, 24, 36), "progs/tur_harpoon_base.mdl", "progs/tur_harpoon.mdl")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 8, Refire = 1.5f, Force = 35, ShotSpeed = 800,
            VolleyRefire = 0.5f, Range = 800, RangeMin = 1, RangeOptimal = 600, RangeBias = 0.25f, SameBias = 0.25f,
            AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 25, AimSpeed = 120, MaxYaw = 45, MaxPitch = 45,
            PitchAcceleration = 0.4f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.SliceNDice, "slicendice", "Slice N Dice Blockade", "Spins up when enemies are nearby\nrapidly slicing everything around it", "Squire", 3, 140, 8, 600, new(-20, -20, 0), new(20, 20, 50), "progs/tur_slicendice_base.mdl", "progs/tur_slicendice_blades.mdl")
        {
            Flags = QuakeTurretFlags.ConstantRange, Damage = 6, Range = 170, RangeMin = 1, RangeOptimal = 120,
            RangeBias = 0.25f, SameBias = 0.25f, AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 360, AimSpeed = 120,
            MaxYaw = 360, MaxPitch = 45, PitchAcceleration = 0.4f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.BowlingBall, "bowlingball", "Bowling Ball Turret", "Spits out stone balls that\nbounce around and hurt enemies", "Squire", 4, 110, 7, 400, new(-16, -16, 0), new(16, 16, 48), "progs/tur_bowlingball.mdl", "")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 9, Refire = 2, Spread = 0.215f, Force = 20, ShotSpeed = 200,
            VolleyRefire = 0.5f, Range = 900, RangeMin = 1, RangeOptimal = 800, RangeBias = 0.25f, SameBias = 0.25f,
            AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 45, AimSpeed = 120, MaxYaw = 15, MaxPitch = 15,
            PitchAcceleration = 0.4f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.LaserWall, "laserwall", "Laser Wall", "Wall of lasers that electrocute enemies passing through", "V1", 0, 30, 3, 600, new(-32, -32, 0), new(32, 32, 64), "progs/tur_laserwall.mdl", "")
        {
            Flags = QuakeTurretFlags.NonSolid, Damage = 6,
        },
        new(QuakeTurretId.Robot, "robot", "Robot", "Rapidly fires powerful bullets at ground-based targets", "V1", 1, 50, 5, 350, new(-24, -24, 0), new(24, 24, 72), "progs/tur_robot.mdl", "")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 14, Refire = 0.5f, Spread = 0.015f, Force = 5, ShotSpeed = 1000,
            VolleyRefire = 0.5f, Range = 550, RangeOptimal = 450, RangeBias = 0.25f, SameBias = 0.25f, AngleBias = 0.5f,
            PlayerBias = 1, FireTolerance = 25, AimSpeed = 120, MaxYaw = 60, MaxPitch = 35, PitchAcceleration = 0.4f,
            YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
        new(QuakeTurretId.Rail, "rail", "Rail", "Vaporizes targets within range with a piercing rail shot", "V1", 2, 100, 7, 200, new(-24, -24, 0), new(24, 24, 45), "progs/tur_rail_base.mdl", "progs/tur_rail.mdl")
        {
            Track = QuakeTurretTrack.FluidInertia, Damage = 45, Refire = 5, Force = 40, VolleyRefire = 0.5f, Range = 500,
            RangeOptimal = 450, RangeBias = 0.25f, SameBias = 0.25f, AngleBias = 0.5f, PlayerBias = 1, FireTolerance = 25,
            AimSpeed = 120, MaxYaw = 25, MaxPitch = 25, PitchAcceleration = 0.4f, YawAcceleration = 0.7f, BlendRate = 0.2f,
        },
    ];

    /// <summary>Every turret, without the empty entry.</summary>
    public static ReadOnlySpan<QuakeTurretDef> All => Entries.AsSpan(1);

    public static QuakeTurretDef Get(QuakeTurretId id) => (uint)id < (uint)Entries.Length ? Entries[(int)id] : Entries[0];

    public static QuakeTurretDef? Find(string netName)
        => netName.Length == 0 ? null : Array.Find(Entries, t => t.NetName.Equals(netName, StringComparison.OrdinalIgnoreCase));

    /// <summary>What a champion builds, by slot; the Ranger's turrets for champions without their own.</summary>
    public static QuakeTurretDef[] For(string champion)
    {
        QuakeTurretDef[] own = Array.FindAll(Entries, t => t.Id != QuakeTurretId.None && t.Champion.Equals(champion, StringComparison.OrdinalIgnoreCase));
        if (own.Length == 0) return For("Ranger");
        Array.Sort(own, static (a, b) => a.Slot.CompareTo(b.Slot));
        return own;
    }

    /// <summary>Fuel for the step up from a level (0 to 4); 0 at the top.</summary>
    public static int UpgradeCost(int level) => level switch { 0 => 100, 1 => 200, 2 => 400, 3 => 700, 4 => 1220, _ => 0 };
}

/// <summary>What is being played. The first eight are the numbers of common/gametypes.qh.</summary>
public enum QuakeGametypeId : byte
{
    /// <summary>One player against the monsters of a map.</summary>
    SinglePlayer = 0,
    Horde = 1,
    /// <summary>Kickflip, the skateboarding mode.</summary>
    Skate = 2,
    Dodgeball = 3,
    Slide = 4,
    JumpsDoneWell = 5,
    Instagib = 6,
    TowerDefense = 7,
    Coop = 8,
    Deathmatch = 9,
    Tank = 10,
    RogueCtf = 11,
    RogueTag = 12,
}

[Flags]
public enum QuakeGametypeFlags
{
    None = 0,
    /// <summary>Players fight monsters together.</summary>
    Cooperative = 1 << 0,
    /// <summary>Players fight each other.</summary>
    Versus = 1 << 1,
    Teams = 1 << 2,
    Rounds = 1 << 3,
    /// <summary>Monsters come in numbered waves.</summary>
    Waves = 1 << 4,
    /// <summary>Has its own movement.</summary>
    Movement = 1 << 5,
    /// <summary>The map chooses it (an entity or its worldtype).</summary>
    FromMap = 1 << 6,
}

/// <param name="Marker">The map entity, worldtype or setting that selects it.</param>
public sealed record QuakeGametypeDef(QuakeGametypeId Id, string NetName, string DisplayName, string Description, QuakeGametypeFlags Flags, string Marker)
{
    public bool Has(QuakeGametypeFlags flag) => (Flags & flag) != 0;
}

public static class QuakeGametypes
{
    private static readonly QuakeGametypeDef[] Entries =
    [
        new(QuakeGametypeId.SinglePlayer, "sp", "Single Player", "Fight through the map alone", QuakeGametypeFlags.None, ""),
        new(QuakeGametypeId.Horde, "horde", "Horde", "Survive waves of monsters", QuakeGametypeFlags.Cooperative | QuakeGametypeFlags.Waves | QuakeGametypeFlags.Rounds | QuakeGametypeFlags.FromMap, "horde_manager"),
        new(QuakeGametypeId.Skate, "kickflip", "Kickflip", "Score points with skateboard tricks", QuakeGametypeFlags.Movement | QuakeGametypeFlags.FromMap, "worldtype 4"),
        new(QuakeGametypeId.Dodgeball, "dodgeball", "Dodgeball", "Throw the ball at the other team, catch theirs", QuakeGametypeFlags.Versus | QuakeGametypeFlags.Teams | QuakeGametypeFlags.Rounds | QuakeGametypeFlags.FromMap, "worldtype 6"),
        new(QuakeGametypeId.Slide, "slide", "Slide", "Race down the slope", QuakeGametypeFlags.Movement | QuakeGametypeFlags.FromMap, "worldtype 5"),
        new(QuakeGametypeId.JumpsDoneWell, "jdw", "JumpsDoneWell", "Jump from platform to platform", QuakeGametypeFlags.Movement | QuakeGametypeFlags.FromMap, "maps/map2.bsp"),
        new(QuakeGametypeId.Instagib, "instagib", "Instagib", "One hit kills", QuakeGametypeFlags.Versus, "deathmatch 1, skill 3"),
        new(QuakeGametypeId.TowerDefense, "td", "Tower Defense", "Build turrets to protect the towers", QuakeGametypeFlags.Cooperative | QuakeGametypeFlags.Waves | QuakeGametypeFlags.Rounds | QuakeGametypeFlags.FromMap, "td_manager"),
        new(QuakeGametypeId.Coop, "coop", "Cooperative", "Fight through the map together", QuakeGametypeFlags.Cooperative, "coop 1"),
        new(QuakeGametypeId.Deathmatch, "dm", "Deathmatch", "Every player for themselves", QuakeGametypeFlags.Versus, "deathmatch 1"),
        new(QuakeGametypeId.Tank, "tank", "Tank", "Everybody drives a tank", QuakeGametypeFlags.Movement, "g_tank 1"),
        new(QuakeGametypeId.RogueCtf, "ctf", "Capture the Flag", "Bring the other team's flag to your own", QuakeGametypeFlags.Versus | QuakeGametypeFlags.Teams, "g_rogue_ctf 1"),
        new(QuakeGametypeId.RogueTag, "tag", "Tag", "Kills count more while you hold the token", QuakeGametypeFlags.Versus, "g_rogue_tag 1"),
    ];

    public static ReadOnlySpan<QuakeGametypeDef> All => Entries;

    public static QuakeGametypeDef Get(QuakeGametypeId id) => (uint)id < (uint)Entries.Length ? Entries[(int)id] : Entries[0];

    public static QuakeGametypeDef? Find(string netName)
        => Array.Find(Entries, g => g.NetName.Equals(netName, StringComparison.OrdinalIgnoreCase));
}

/// <summary>Whose map this is: some class names and spawnflags mean different things in different packs.</summary>
[Flags]
public enum QuakeMissionPack : byte
{
    None = 0,
    Quake = 1 << 0,
    /// <summary>Mission Pack 1, Scourge of Armagon.</summary>
    Hipnotic = 1 << 1,
    /// <summary>Mission Pack 2, Dissolution of Eternity.</summary>
    Rogue = 1 << 2,
    ArcaneDimensions = 1 << 3,
    Rubicon2 = 1 << 4,
    Horde = 1 << 5,
}

public static class QuakeMissionPacks
{
    /// <summary>The pack a map name belongs to; None for maps that follow no known naming.</summary>
    public static QuakeMissionPack OfMap(string mapName)
    {
        string map = mapName.ToLowerInvariant();
        if (map.StartsWith("hip", StringComparison.Ordinal)) return QuakeMissionPack.Hipnotic;
        if (map.StartsWith("ad_", StringComparison.Ordinal)) return QuakeMissionPack.ArcaneDimensions;
        if (map.StartsWith("rub2", StringComparison.Ordinal) || map.StartsWith("rubicon", StringComparison.Ordinal)) return QuakeMissionPack.Rubicon2;
        if (map.StartsWith("horde", StringComparison.Ordinal)) return QuakeMissionPack.Horde;
        if (map is "start" or "end") return QuakeMissionPack.Quake;
        if (map.Length >= 4 && (map[0] is 'r' or 'e') && char.IsAsciiDigit(map[1]) && map[2] == 'm' && char.IsAsciiDigit(map[3]))
            return map[0] == 'r' ? QuakeMissionPack.Rogue : QuakeMissionPack.Quake;
        return QuakeMissionPack.None;
    }
}
