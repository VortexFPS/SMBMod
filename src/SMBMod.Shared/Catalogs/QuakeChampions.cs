using System.Numerics;

namespace SMBMod.Shared.Catalogs;

/// <summary>Wire ids of the champions. 0 means "no champion state", which hides the champion part of the HUD.</summary>
public enum QuakeChampionId : byte
{
    None = 0,
    Ranger = 1,
    Banjo = 2,
    Bean = 3,
    BigJohn = 4,
    Caleb = 5,
    Chief = 6,
    Clippy = 7,
    Corrupted = 8,
    CrazyDave = 9,
    Demon = 10,
    Dingus = 11,
    Doom = 12,
    Dryad = 13,
    Duck = 14,
    Duke = 15,
    Dusk = 16,
    Enyo = 17,
    Erebus = 18,
    Floyd = 19,
    Galena = 20,
    Goat = 21,
    Gordon = 22,
    Grinch = 23,
    Jester = 24,
    Katria = 25,
    Keen = 26,
    Keyleth = 27,
    Kirby = 28,
    Kiwi = 29,
    Mario = 30,
    Mermaid = 31,
    Mime = 32,
    Monkey = 33,
    MasterShake = 34,
    Nyx = 35,
    Papyrus = 36,
    Pepsiman = 37,
    PoopHead = 38,
    Shantae = 39,
    Sorlag = 40,
    Squire = 41,
    Steve = 42,
    V1 = 43,
    Valkyrie = 44,
}

[Flags]
public enum QuakeChampionFlags
{
    None = 0,

    /// <summary>Not shown in the selection list. A player who knows the name can still pick it.</summary>
    Hidden = 1 << 0,

    /// <summary>Only reached by transforming; asking for it gives Ranger.</summary>
    NotSelectable = 1 << 1,

    /// <summary>Only for players named in the champion's own allow-list cvar.</summary>
    Listed = 1 << 2,

    /// <summary>Holding jump keeps hopping.</summary>
    AutoHop = 1 << 3,
    Jetpack = 1 << 4,
    WallClimb = 1 << 5,
    Flying = 1 << 6,

    /// <summary>The signature weapon is the only one this champion can hold.</summary>
    LockedWeapon = 1 << 7,

    /// <summary>Attacks with the body; the weapon in hand does nothing.</summary>
    NoWeapons = 1 << 8,
    NoDrown = 1 << 9,

    /// <summary>Health comes from kills only.</summary>
    NoHealthPickups = 1 << 10,

    /// <summary>The ability lasts for as long as its button is held.</summary>
    HoldAbility = 1 << 11,
    ThirdPerson = 1 << 12,
}

/// <summary>One playable character: <c>common/champions/champion/&lt;netname&gt;.qh</c>.</summary>
public sealed record QuakeChampionDef(QuakeChampionId Id, string NetName, string DisplayName, string Description)
{
    public float BaseHealth { get; init; } = 100f;
    public float MaxHealth { get; init; } = 100f;
    public float BaseArmor { get; init; }
    public float MaxArmor { get; init; } = 250f;
    public float SpeedScale { get; init; } = 1f;

    /// <summary>Speed while the active ability runs.</summary>
    public float ActiveSpeedScale { get; init; } = 1f;
    public float SwimScale { get; init; } = 1f;
    public float GravityScale { get; init; } = 1f;
    public float AirControl { get; init; } = 1f;
    public float JumpScale { get; init; } = 1f;
    public float DamageTaken { get; init; } = 1f;
    public float FallDamage { get; init; } = 1f;
    public float SlimeDamage { get; init; } = 1f;
    public float BreathScale { get; init; } = 1f;

    /// <summary>Time between regenerated health points against the normal one: 0.5 is twice as fast, 0 is never.</summary>
    public float RegenInterval { get; init; } = 1f;

    /// <summary>Health above this many times the maximum rots away.</summary>
    public float RotMax { get; init; } = 1f;

    /// <summary>Time between shots against the normal one; lower is faster.</summary>
    public float AttackInterval { get; init; } = 1f;
    public float ManaCost { get; init; } = 1f;
    public float MeleeRange { get; init; } = 1f;
    public float MeleeRate { get; init; } = 1f;
    public float ViewHeight { get; init; } = 22f;
    public Vector3 HullMins { get; init; } = new(-16f, -16f, -24f);
    public Vector3 HullMaxs { get; init; } = new(16f, 16f, 32f);
    public string Model { get; init; } = "progs/player.mdl";
    public string FacePrefix { get; init; } = "gfx/quake/";

    /// <summary>Which melee model replaces the axe; empty keeps the axe.</summary>
    public string MeleeName { get; init; } = "";
    public IReadOnlyList<QuakeWeaponId> StartingWeapons { get; init; } = [];
    public string PassiveName { get; init; } = "";
    public string ActiveAbilityName { get; init; } = "";
    public float ActiveCooldown { get; init; }
    public float ActiveDuration { get; init; }
    public QuakeChampionFlags Flags { get; init; }

    public bool Has(QuakeChampionFlags flag) => (Flags & flag) != 0;
}

/// <summary>Every champion of the modpack.</summary>
public static class QuakeChampions
{
    private static readonly QuakeChampionDef[] Entries =
    [
        new(QuakeChampionId.Ranger, "ranger", "Ranger",
            "Ranger is a marine in the special forces and leader of Operation Counterstrike, a mission to locate and destroy an interdimensional enemy, code-named \"Quake\"\nThe standard experience, no additional abilities")
        {
            Model = "progs/player.mdl",
        },
        new(QuakeChampionId.Banjo, "banjo", "Banjo",
            "A simple adventurous bear from Spiral Mountain, Banjo (alongside his fiendly feathered companion Kazooie) protects his friends from the evil witch Gruntilda\nHold the ability button to glide\n+20% jump height\nWields weapon: Breegull Blaster\n- secondary fire cycles between eggs")
        {
            JumpScale = 1.2f,
            Model = "progs/player_banjo.mdl",
            StartingWeapons = [QuakeWeaponId.Breegullblaster],
            PassiveName = "Rucksack Wings",
            ActiveAbilityName = "Red Feather Glide",
            Flags = QuakeChampionFlags.Jetpack | QuakeChampionFlags.HoldAbility,
        },
        new(QuakeChampionId.Bean, "bean", "Mr. Bean",
            "A child in a grown man's body, Mr. Bean is a goofy self-centered troublemaker. His only real friend is a teddy bear, whom he relies on during emergencies\nPress the ability button to throw Teddy\n- Teddy shields all damage while standing nearby")
        {
            Model = "progs/player_bean.mdl",
            FacePrefix = "gfx/quake/bean_",
            PassiveName = "Friendship",
            ActiveAbilityName = "Throw Teddy",
            ActiveCooldown = 10f,
            ActiveDuration = 4f,
        },
        new(QuakeChampionId.BigJohn, "bigjohn", "Big John",
            "Defacto leader of Dusk's possessed military forces, Big John is a lumbering action antihero with explosive tendencies\n+30% damage resistance\n-15% movement speed\n-20% health regeneration\nPress the ability button to run faster briefly\nExplosives expert (+50% damage, -80% self damage)")
        {
            SpeedScale = 0.85f, ActiveSpeedScale = 1.33f, DamageTaken = 0.7f, RegenInterval = 1.2f, ViewHeight = 26f, MeleeRate = 0.6f,
            Model = "progs/player_bigjohn.mdl",
            FacePrefix = "gfx/quake/bigjohn_",
            MeleeName = "gaunt",
            PassiveName = "Demolitions Expert",
            ActiveAbilityName = "Adrenaline Rush",
            ActiveCooldown = 3.25f,
            ActiveDuration = 3.25f,
        },
        new(QuakeChampionId.Caleb, "caleb", "Caleb",
            "Caleb... has no sense of morality... You're not a hero, you're not a 'good guy'. Caleb is a monster... Caleb is Blood\nIncreased melee range with pitchfork\nDying sends Caleb into a Blood Rage\n- Kill enemies to live again before hearts run out\nPress the ability button to summon a swarm of vampire bats")
        {
            MeleeRange = 2.5f,
            Model = "progs/player_caleb.mdl",
            FacePrefix = "gfx/quake/caleb_",
            MeleeName = "ptchfrk",
            PassiveName = "Blood Rage",
            ActiveAbilityName = "Bat Swarm",
            ActiveCooldown = 10f,
            ActiveDuration = 10f,
        },
        new(QuakeChampionId.Chief, "chief", "Chief",
            "Commando of the UNSC Halo forces, Master Chief is a \"Spartan\" supersoldier, utilizing advanced technology to fight against genocidal alien empires\nHas a short range X-RAY that reveals enemies behind walls\nPicked up armor grants a temporary force field\nEnergy weapons expert (+50% damage)\n+25% weapon fire rate")
        {
            AttackInterval = 0.75f,
            Model = "progs/player_chief.mdl",
            MeleeName = "mcsword",
            PassiveName = "Energy Shield",
        },
        new(QuakeChampionId.Clippy, "clippy", "Clippy",
            "It looks like you're having trouble choosing a champion, let me help you!")
        {
            Model = "progs/player_clippy.mdl",
            StartingWeapons = [QuakeWeaponId.Plane],
            PassiveName = "Office Assistant",
            Flags = QuakeChampionFlags.Hidden | QuakeChampionFlags.AutoHop,
        },
        new(QuakeChampionId.Corrupted, "corrupted", "Corrupted",
            "You are transformed!")
        {
            SpeedScale = 1.5f, JumpScale = 1.5f, DamageTaken = 0.2f, RegenInterval = 0f, ViewHeight = 28f,
            Model = "progs/player_corrupted.mdl",
            FacePrefix = "gfx/quake/dryad_",
            StartingWeapons = [QuakeWeaponId.CorruptedClaws],
            PassiveName = "Creeping Corruption",
            ActiveAbilityName = "Return to Dryad",
            ActiveCooldown = 1f,
            Flags = QuakeChampionFlags.Hidden | QuakeChampionFlags.NotSelectable | QuakeChampionFlags.LockedWeapon,
        },
        new(QuakeChampionId.CrazyDave, "crazydave", "Crazy Dave",
            "Greetings, neighbor! The name's Crazy Dave. But you can just call me Crazy Dave. TAKE THIS WALL-NUT!! Why'd I put a wall-nut in your hand? Because I'm CRAAAZY!!!!!\n+50% damage resistance\nPress the ability button to draw attention to yourself\nWields weapon: Taco\n- Heals by 5 instantly\n- Doubles health regeneration for 10 seconds\n- Cures poison on consumption\n- Boosts damage resistance to +70%. Taco Power")
        {
            DamageTaken = 0.5f,
            Model = "progs/player_crazydave.mdl",
            FacePrefix = "gfx/quake/crazydave_",
            MeleeName = "crazypot",
            StartingWeapons = [QuakeWeaponId.Taco],
            PassiveName = "Taco Power",
            ActiveAbilityName = "Because I'm Crazy!",
            ActiveCooldown = 5f,
        },
        new(QuakeChampionId.Demon, "demon", "Demon",
            "You are transformed!")
        {
            BaseHealth = 300f, MaxHealth = 300f, SpeedScale = 0.5f, RegenInterval = 2f, RotMax = 3f, JumpScale = 0f,
            Model = "progs/demon.mdl",
            MeleeName = "sorclaw",
            PassiveName = "Fiendish Claws",
            ActiveAbilityName = "Leap",
            ActiveDuration = 20f,
            Flags = QuakeChampionFlags.NotSelectable | QuakeChampionFlags.Hidden | QuakeChampionFlags.NoWeapons | QuakeChampionFlags.ThirdPerson,
        },
        new(QuakeChampionId.Dingus, "dingus", "Dingus",
            "Timey Wimey")
        {
            ViewHeight = 20f,
            Model = "progs/player_dingus.mdl",
            PassiveName = "Crushing Presence",
            Flags = QuakeChampionFlags.Hidden | QuakeChampionFlags.Listed,
        },
        new(QuakeChampionId.Doom, "doom", "Doom",
            "The Doom Slayer is a name feared by all of Hell's denizens\n+300% melee damage\n+50% shotgun damage\n+20% chance to not consume ammo\nAlways gibs slain monsters. Rip & Tear")
        {
            Model = "progs/player_doom.mdl",
            FacePrefix = "gfx/quake/doom_",
            MeleeName = "punch",
            PassiveName = "Rip and Tear",
        },
        new(QuakeChampionId.Dryad, "dryad", "Dryad",
            "The Dryad is a physical manifestation of the will of Terraria itself\nPossesses an aura of leaves that deal damage to nearby enemies\nWields weapon: Blade of Grass\n- Hit enemies are barraged with leaves\n+10% damage resistance\n+200% health regeneration\nPress the ability button to become Corrupted:\n- Can only use claws to attack\n- +50% jump height and movement speed\n- +80% damage resistance\nCaution: Staying Corrupted too long is lethal, press the ability button again to purify")
        {
            DamageTaken = 0.9f, RegenInterval = 0.5f,
            Model = "progs/player_dryad.mdl",
            FacePrefix = "gfx/quake/dryad_",
            StartingWeapons = [QuakeWeaponId.Bladeofgrass],
            PassiveName = "Living Leaves",
            ActiveAbilityName = "Corruption",
            ActiveCooldown = 1f,
        },
        new(QuakeChampionId.Duck, "duck", "Duck",
            "Got any grapes?")
        {
            SwimScale = 5f, ViewHeight = 20f,
            Model = "progs/player_duck.mdl",
            PassiveName = "Waterfowl",
            ActiveAbilityName = "Got Any Grapes?",
            ActiveCooldown = 2.5f,
            ActiveDuration = 1.25f,
            Flags = QuakeChampionFlags.Hidden,
        },
        new(QuakeChampionId.Duke, "duke", "Duke Nukem",
            "Kicks ass, chews bubble gum\nHold the ability button to use jet pack")
        {
            Model = "progs/player_duke.mdl",
            MeleeName = "mfoot",
            PassiveName = "Trash Talk",
            ActiveAbilityName = "Jetpack",
            Flags = QuakeChampionFlags.Jetpack | QuakeChampionFlags.HoldAbility,
        },
        new(QuakeChampionId.Dusk, "dusk", "Dusk",
            "Also known as The Intruder, he is a man who collects treasures while exploring facilities and barns in the town of Dusk\nPress the ability button to Reap nearby fallen, costs 25 health:\n- Revives recently deceased monsters as servants, fresh enough souls have a ghost lingering above their corpse\n- Respawns nearby non-health items\nPlayers revive near Dusk")
        {
            Model = "progs/player_dusk.mdl",
            MeleeName = "sickles",
            PassiveName = "Soul Wisps",
            ActiveAbilityName = "Reap",
            ActiveCooldown = 5f,
        },
        new(QuakeChampionId.Enyo, "enyo", "Enyo",
            "The elite assassin Enyo is armed to the teeth and on a warpath to take down the most formidable Slaves Sovereign Khan has to offer\nFlight meter charges with kills, when charged press the ability button to fly:\n- Wields a pair of SMGs\n- +66% damage resistance")
        {
            ViewHeight = 30f,
            Model = "progs/player_enyo.mdl",
            MeleeName = "enyosword",
            PassiveName = "Wing Charge",
            ActiveAbilityName = "Valkyrie Form",
            ActiveCooldown = 20f,
            ActiveDuration = 15f,
        },
        new(QuakeChampionId.Erebus, "erebus", "Erebus",
            "Possesses enhanced mobility")
        {
            Model = "progs/player_erebus.mdl",
            PassiveName = "Warsow Movement",
            Flags = QuakeChampionFlags.Hidden | QuakeChampionFlags.AutoHop,
        },
        new(QuakeChampionId.Floyd, "floyd", "Floyd",
            "You are transformed!")
        {
            BaseHealth = 200f, MaxHealth = 200f, SpeedScale = 0.5f, RegenInterval = 2f, RotMax = 3f, JumpScale = 0.5f,
            Model = "progs/floyd.mdl",
            MeleeName = "laserg",
            PassiveName = "Triple Lasers",
            ActiveAbilityName = "Thrusters",
            ActiveDuration = 20f,
            Flags = QuakeChampionFlags.NotSelectable | QuakeChampionFlags.Hidden | QuakeChampionFlags.NoWeapons | QuakeChampionFlags.Jetpack | QuakeChampionFlags.HoldAbility | QuakeChampionFlags.ThirdPerson,
        },
        new(QuakeChampionId.Galena, "galena", "Galena",
            "Galena is an Unholy Paladin of Volkerh, skilled in both giving and taking life\n-10% movement speed\nPress the ability button to dodge attacks, providing brief immunity\nWields weapon: Sword\n- secondary fire charges at foes with devastating damage\nAlways carries Shield\nWhile blocking with secondary fire:\n- +75% damage resistance\n- -75% movement speed\n- Can be timed to parry attacks")
        {
            SpeedScale = 0.9f,
            Model = "progs/player_galena.mdl",
            FacePrefix = "gfx/quake/katria_",
            StartingWeapons = [QuakeWeaponId.Sword, QuakeWeaponId.Shield],
            PassiveName = "Shield Block",
            ActiveAbilityName = "Dodge",
            ActiveCooldown = 1f,
            ActiveDuration = 0.33f,
        },
        new(QuakeChampionId.Goat, "goat", "Goat",
            "BAAAAAAAHHHHH")
        {
            SpeedScale = 0.9f, ViewHeight = 24f,
            Model = "progs/player_goat.mdl",
            FacePrefix = "gfx/quake/goat_",
            PassiveName = "Thick Skull",
            ActiveAbilityName = "Goat Bonk",
            ActiveDuration = 1f,
            Flags = QuakeChampionFlags.Hidden | QuakeChampionFlags.Listed,
        },
        new(QuakeChampionId.Gordon, "gordon", "Gordon Freeman",
            "Dr. Gordon Freeman is a theoretical physicist, forced to defend himself and the human race in conflicts against hostile aliens and other enemies\n+200% damage to armored and metal enemies\nWields weapon: Crowbar\nWields weapon: Gravity Gun\n- Able to move some items and enemies")
        {
            Model = "progs/player_gordon.mdl",
            StartingWeapons = [QuakeWeaponId.Crowbar, QuakeWeaponId.GravityGun],
            PassiveName = "Anti-Armor",
        },
        new(QuakeChampionId.Grinch, "grinch", "The Grinch",
            "He's a mean one\nCarries snowballs\nPress the ability button to belch\nStuns and poisons enemies\nHas loyal companion Max")
        {
            Model = "progs/player_grinch.mdl",
            FacePrefix = "gfx/quake/grinch_",
            StartingWeapons = [QuakeWeaponId.Snowball],
            PassiveName = "Pet Max",
            ActiveAbilityName = "Belch",
            ActiveCooldown = 3f,
            Flags = QuakeChampionFlags.Hidden,
        },
        new(QuakeChampionId.Jester, "jester", "Jester",
            "A sly trickster born in a whimsical realm of chaos, the Jester's true motives are shrouded in mystery\n+20% movement speed\n+15% jump height\nMagic proficiency (-20% cost, +50% damage)\nPress the ability button to activate Wheel o' Fortuna:\n- Certain combinations can have crazy effects!\n+25% weapon fire rate")
        {
            SpeedScale = 1.2f, JumpScale = 1.15f, ManaCost = 0.8f, AttackInterval = 0.75f,
            Model = "progs/player_jester.mdl",
            MeleeName = "squireaxe",
            StartingWeapons = [QuakeWeaponId.Bishop],
            PassiveName = "Arcane Fool",
            ActiveAbilityName = "Wheel o' Fortuna",
            ActiveCooldown = 33f,
        },
        new(QuakeChampionId.Katria, "katria", "Katria",
            "Part of the special forces sent on Operation Counterstrike and presumed dead, Katria continues the interdimensional hunt for an elusive enemy, code-named \"Quake\"\nThe standard experience, no additional abilities")
        {
            Model = "progs/player_katria.mdl",
            FacePrefix = "gfx/quake/katria_",
        },
        new(QuakeChampionId.Keen, "keen", "Keen",
            "Billy Blaze, better known as Commander Keen, is an 8 year old genius defending Earth and the galaxy from alien threats with his homemade spaceship, rayguns, and a pogo stick\nSmall, fits through tight spaces\n-25% jump height while moving\n+250% jump height while stationary\n+100% fall damage resistance\nWields weapon: Pogo Stick\n- Automatically jumps, able to bounce on enemies")
        {
            FallDamage = 0f, JumpScale = 0.75f, ViewHeight = 8f, HullMins = new(-8f, -8f, -24f), HullMaxs = new(8f, 8f, 14f),
            Model = "progs/player_keen.mdl",
            FacePrefix = "gfx/quake/keen_",
            MeleeName = "pogo",
            StartingWeapons = [QuakeWeaponId.Pogo],
            PassiveName = "Impossible Pogo Trick",
        },
        new(QuakeChampionId.Keyleth, "keyleth", "Keyleth",
            "An unassuming half-elf druid and member of Vox Machina, Keyleth wields nature and wild shapes with frightening ferocity\nPress the ability button to transform into a terrifying Demon for 20 seconds\nMagic proficiency (-20% cost, +50% damage)\n+10% movement speed\n+15% jump height\nWields weapon: Mushroom\n- May distract nearby enemies\n- Heals allies close by\nWields weapon: Spire of Conflux\n- secondary fire cycles between spells")
        {
            SpeedScale = 1.1f, JumpScale = 1.15f, ManaCost = 0.8f, ViewHeight = 30f,
            Model = "progs/player_keyleth.mdl",
            FacePrefix = "gfx/quake/katria_",
            MeleeName = "keypunch",
            StartingWeapons = [QuakeWeaponId.Mushroom, QuakeWeaponId.Staff],
            PassiveName = "Arcane Mastery",
            ActiveAbilityName = "Demon Form",
            ActiveCooldown = 30f,
            ActiveDuration = 20f,
        },
        new(QuakeChampionId.Kirby, "kirby", "Kirby",
            "The Star Warrior and protector of Dream Land, Kirby is a cheerful, food-loving ball of innocence and potential\nDouble jump to fly briefly\nPress the ability button while on the ground to dash forward, hurting enemies\nCannot wield weapons\nHold fire to inhale enemies, press again to spit them out\nPress secondary fire to swallow inhaled enemies:\n- Heals for 5 per enemy eaten\n- Copies the last enemy's ability, replacing fire with a unique attack\nHold secondary fire to discard current ability")
        {
            FallDamage = 0f, JumpScale = 1.15f, ViewHeight = 10f, HullMins = new(-10f, -10f, -24f), HullMaxs = new(10f, 10f, 11f),
            Model = "progs/player_kirby.mdl",
            FacePrefix = "gfx/quake/kirby_",
            StartingWeapons = [QuakeWeaponId.Star],
            PassiveName = "Copy Ability",
            ActiveAbilityName = "Slide Kick",
            ActiveDuration = 1f,
            Flags = QuakeChampionFlags.LockedWeapon,
        },
        new(QuakeChampionId.Kiwi, "kiwi", "Kiwi",
            "You are transformed!")
        {
            BaseHealth = 120f, MaxHealth = 120f, SpeedScale = 0.8f, RegenInterval = 2f, RotMax = 3f,
            Model = "progs/player_kiwi.mdl",
            MeleeName = "laserg",
            PassiveName = "Kiwi Calls",
            ActiveDuration = 20f,
            Flags = QuakeChampionFlags.NotSelectable | QuakeChampionFlags.Hidden | QuakeChampionFlags.NoWeapons | QuakeChampionFlags.AutoHop | QuakeChampionFlags.ThirdPerson,
        },
        new(QuakeChampionId.Mario, "mario", "Mario",
            "It's-a Me, Mario!")
        {
            JumpScale = 1.3f, ViewHeight = 20f,
            Model = "progs/player_mario.mdl",
            PassiveName = "Stomp",
            Flags = QuakeChampionFlags.Hidden | QuakeChampionFlags.Listed,
        },
        new(QuakeChampionId.Mermaid, "mermaid", "Mermaid",
            "You are transformed!")
        {
            BaseHealth = 150f, MaxHealth = 150f, JumpScale = 0.7f, SpeedScale = 0.3f, SwimScale = 5f, RegenInterval = 2f, RotMax = 1.5f,
            Model = "progs/mermaid.mdl",
            MeleeName = "sorclaw",
            StartingWeapons = [QuakeWeaponId.Magic],
            PassiveName = "Bubble Shot",
            ActiveAbilityName = "Return to Shantae",
            ActiveCooldown = 1f,
            Flags = QuakeChampionFlags.NotSelectable | QuakeChampionFlags.Hidden | QuakeChampionFlags.NoWeapons | QuakeChampionFlags.NoDrown | QuakeChampionFlags.ThirdPerson,
        },
        new(QuakeChampionId.Mime, "mime", "Mime",
            "Mr. Mime!")
        {
            ViewHeight = 20f,
            Model = "progs/player_mime.mdl",
            PassiveName = "Silent Treatment",
            ActiveAbilityName = "Invisible Ball",
            ActiveCooldown = 0.7f,
            Flags = QuakeChampionFlags.Hidden | QuakeChampionFlags.Listed,
        },
        new(QuakeChampionId.Monkey, "monkey", "Monkey",
            "You are transformed!")
        {
            BaseHealth = 70f, MaxHealth = 70f, JumpScale = 1.5f, RegenInterval = 2f, RotMax = 0.7f, FallDamage = 0f, ViewHeight = 8f,
            Model = "progs/monkey.mdl",
            MeleeName = "sorclaw",
            StartingWeapons = [QuakeWeaponId.Magic],
            PassiveName = "Wall Climb",
            ActiveAbilityName = "Return to Shantae",
            ActiveCooldown = 1f,
            Flags = QuakeChampionFlags.NotSelectable | QuakeChampionFlags.Hidden | QuakeChampionFlags.NoWeapons | QuakeChampionFlags.WallClimb | QuakeChampionFlags.ThirdPerson,
        },
        new(QuakeChampionId.MasterShake, "mshake", "Master Shake",
            "Press the ability button to forbid dancing\nDrops healing fluid when hurt")
        {
            Model = "progs/player_mshake.mdl",
            PassiveName = "Spilled Milk",
            ActiveAbilityName = "Mind Freeze",
            ActiveCooldown = 10f,
            ActiveDuration = 3f,
            Flags = QuakeChampionFlags.Hidden | QuakeChampionFlags.AutoHop,
        },
        new(QuakeChampionId.Nyx, "nyx", "Nyx",
            "One of the Melem's most skilled assassins, Nyx is an incredibly adept Ghost Walker, able to slip in and out of the Dreamlands to surprise attack her foes\nPress the ability button to Ghost Walk:\n- Pass through monsters in this state\n- Cannot attack or interact with objects\nAble to wall jump")
        {
            Model = "progs/player_nyx.mdl",
            FacePrefix = "gfx/quake/katria_",
            MeleeName = "nxsword",
            PassiveName = "Wall Jump",
            ActiveAbilityName = "Ghost Walk",
            ActiveCooldown = 1f,
        },
        new(QuakeChampionId.Papyrus, "papyrus", "Papyrus",
            "Papyrus is Sans's younger brother, an egotistical skeleton with aspirations to join the Royal Guard, a nobility protecting all monsters living in the Underground\n+0.5 seconds invincibility time after taking damage\nPress the ability button to throw a bone\n- Sometimes Sans helps out and fires a 50 damage Gaster Blaster instead")
        {
            ViewHeight = 30f,
            Model = "progs/player_papyrus.mdl",
            FacePrefix = "gfx/quake/papyrus_",
            PassiveName = "Bone Guard",
            ActiveAbilityName = "Blaster",
            ActiveCooldown = 1f,
            ActiveDuration = 0.7f,
        },
        new(QuakeChampionId.Pepsiman, "pepsiman", "Pepsiman",
            "PEPSIMAAAAAAAN\nPress the ability button for a drink\n+33% movement speed")
        {
            SpeedScale = 1.33f,
            Model = "progs/player_pepsiman.mdl",
            PassiveName = "Refreshing Speed",
            ActiveAbilityName = "Rolling Can",
            ActiveCooldown = 2f,
        },
        new(QuakeChampionId.PoopHead, "poop", "Poop Head",
            "Better hold it in")
        {
            Model = "progs/player_poop.mdl",
            ActiveAbilityName = "Splatter",
            ActiveCooldown = 1.3f,
            ActiveDuration = 0.64f,
            Flags = QuakeChampionFlags.Hidden | QuakeChampionFlags.AutoHop,
        },
        new(QuakeChampionId.Shantae, "shantae", "Shantae",
            "Protector of Sequin Land, Shantae is the half-genie hero with a knack for hair whipping and transformative dances!\nPress the ability button to transform:\n- Monkey normally (climbs walls, jumps high)\n- Mermaid while in water (shoots bubbles, swims fast)\nMagic proficiency (-20% cost, +50% damage)\nMelee hair whip has double range\n+15% jump height\nWields weapon: Genie Magic\n- secondary fire cycles between spells")
        {
            JumpScale = 1.15f, ManaCost = 0.8f, MeleeRange = 2f,
            Model = "progs/player_shantae.mdl",
            FacePrefix = "gfx/quake/shantae_",
            MeleeName = "hair",
            StartingWeapons = [QuakeWeaponId.Magic],
            PassiveName = "Genie Magic",
            ActiveAbilityName = "Belly Dance",
            ActiveCooldown = 1f,
        },
        new(QuakeChampionId.Sorlag, "sorlag", "Sorlag",
            "A Sorg warrior from Tau Ceti F, Sorlag earned the title \"Sorg Flesh-Trader\" for her prowess at hunting warmbloods\n+200% swimming speed\nImmune to slime damage\n+33% underwater breath time\nPress the ability button to spit acid, applying Corrosion to enemies for 30 seconds:\n- Strips any unique resistances (Shamblers will take full damage from explosions)\n- Reduces armor protection by 30%")
        {
            SwimScale = 2f, SlimeDamage = 0f, BreathScale = 1.33f,
            Model = "progs/player_sorlag.mdl",
            MeleeName = "sorclaw",
            PassiveName = "Swamp Dweller",
            ActiveAbilityName = "Acid Spit",
            ActiveCooldown = 1.3f,
            ActiveDuration = 0.64f,
        },
        new(QuakeChampionId.Squire, "squire", "Squire",
            "A brave knight‐in‐training and Dungeon Defender, the Squire upholds the honor and nobility of his kingdom with every slice of his blade\n-20% movement speed\n+25% damage resistance\n+15% jump height\nPress the ability button to Rage:\n- +200% movement speed\n- +50% damage\n- Killing replenishes Rage\n- 20 second cooldown when the effect ends")
        {
            SpeedScale = 0.8f, ActiveSpeedScale = 1.33f, JumpScale = 1.15f, DamageTaken = 0.75f,
            Model = "progs/player_squire.mdl",
            MeleeName = "squireaxe",
            PassiveName = "Iron Will",
            ActiveAbilityName = "Rage",
            ActiveCooldown = 20f,
            ActiveDuration = 20f,
        },
        new(QuakeChampionId.Steve, "steve", "Steve",
            "I AM STEVE\nPress the ability button to place blocks:\n- Question blocks contain a friendly surprise\nHold Jump to bunnyhop\n+500% fall damage\n+33% damage resistance while armored\n-15% movement speed while walking")
        {
            SpeedScale = 0.85f, FallDamage = 5f,
            Model = "progs/player_steve.mdl",
            FacePrefix = "gfx/quake/steve_",
            MeleeName = "mcaxe",
            PassiveName = "Block Armor",
            ActiveAbilityName = "Place Block",
            ActiveCooldown = 0.33f,
            Flags = QuakeChampionFlags.AutoHop,
        },
        new(QuakeChampionId.V1, "v1", "V1",
            "V1 is a Supreme Machine left to roam the Earth after the extinction of mankind. It fights in Hell for its own desperate survival after blood ran out on the surface\nHold the ability button while moving on the ground to slide\n- Timing jumps while sliding will provide great height\nPress the ability button in the air to ground slam\n+100% fall damage resistance\nWields weapon: Katana\nCannot regenerate health normally\n- Health refills by killing enemies")
        {
            FallDamage = 0f, RegenInterval = 0f, AirControl = 0f,
            Model = "progs/player_v1.mdl",
            FacePrefix = "gfx/quake/v1_",
            StartingWeapons = [QuakeWeaponId.Katana],
            PassiveName = "Blood Is Fuel",
            ActiveAbilityName = "Slide and Slam",
            Flags = QuakeChampionFlags.HoldAbility | QuakeChampionFlags.NoHealthPickups,
        },
        new(QuakeChampionId.Valkyrie, "valkyrie", "Valkyrie",
            "You are transformed!")
        {
            RegenInterval = 0.5f, RotMax = 3f, DamageTaken = 0.33f, JumpScale = 0f, GravityScale = 0.05f,
            Model = "progs/player_valkyrie.mdl",
            MeleeName = "enyosword",
            StartingWeapons = [QuakeWeaponId.Smg],
            PassiveName = "Flight",
            ActiveAbilityName = "Descend",
            ActiveDuration = 15f,
            Flags = QuakeChampionFlags.NotSelectable | QuakeChampionFlags.Hidden | QuakeChampionFlags.LockedWeapon | QuakeChampionFlags.Flying | QuakeChampionFlags.HoldAbility | QuakeChampionFlags.ThirdPerson,
        },
    ];

    public static IReadOnlyList<QuakeChampionDef> All => Entries;

    /// <summary>The champion with this id, or Ranger when there is none.</summary>
    public static QuakeChampionDef Get(QuakeChampionId id)
    {
        int index = (int)id - 1;
        return (uint)index < (uint)Entries.Length ? Entries[index] : Entries[0];
    }

    /// <summary>Finds a champion by its console name or display name, ignoring case.</summary>
    public static QuakeChampionDef? Find(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        name = name.Trim();
        foreach (QuakeChampionDef def in Entries)
            if (def.NetName.Equals(name, StringComparison.OrdinalIgnoreCase) || def.DisplayName.Equals(name, StringComparison.OrdinalIgnoreCase)) return def;
        return null;
    }
}
