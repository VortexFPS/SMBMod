// Generated from the QuakeC sources of the SMB modpack (common/monsters/monster/*.qh, *.qc). Do not edit by hand.
using System.Numerics;

namespace SMBMod.Shared.Catalogs;

/// <summary>Every monster of the modpack, in the order the modpack registers them.</summary>
public enum QuakeMonsterId : byte
{
    None,
    Amalgam,
    Arachnofloyd,
    Armagon,
    AxeGrunt,
    Bambler,
    Bee,
    Bender,
    Biter,
    Blaze,
    Blister,
    Blud,
    BogLord,
    Boil,
    Brain,
    BrainCreeper,
    Breeze,
    BulletKin,
    Cacodemon,
    Centroid,
    CheddarGoblin,
    Chicken,
    Chthon,
    Cook,
    Creeper,
    Cthulhu,
    Dalek,
    DarkKnight,
    Decoy,
    DemonEye,
    Destroyer,
    Devourer,
    TrueDevourer,
    Dragon,
    Drole,
    Edie,
    Eel,
    Eidolon,
    Elf,
    Empress,
    Enderman,
    Endermite,
    Enforcer,
    EyeOfCthulhu,
    EaterPart,
    EaterOfWorlds,
    Fiend,
    Floyd,
    FuryKnight,
    Gargoyle,
    Gaunt,
    Ghast,
    MCGoat,
    Goatling,
    GolemHead,
    Goroth,
    Gremlin,
    Grenling,
    Grunt,
    Guardian,
    Gug,
    HammerOgre,
    HellKnight,
    IceGolem,
    IceQueen,
    Ithagnal,
    Jim,
    Judicator,
    Juggernaut,
    JungleGolem,
    Justice,
    KamikazeGrunt,
    Kangaroo,
    KingSlime,
    Kiwi,
    Knight,
    LavaMan,
    Legond,
    LightningEnforcer,
    LostSoul,
    MaceOgre,
    MagmaCube,
    Mancubus,
    MCGuardian,
    MCSlime,
    MCSpider,
    MCZombie,
    Minotaur,
    MourningWood,
    Mummy,
    Mutant,
    Norb,
    Octa,
    Ogre,
    Overlord,
    Phantom,
    PhantomSwordsman,
    Piglin,
    Plantera,
    Probe,
    Pumpking,
    PvZombie,
    PvZombieBalloon,
    PvZombieYeti,
    QueenBee,
    Raindeer,
    RedstoneCube,
    RedstoneMonstrosity,
    Retinazer,
    Rotfish,
    Rottweiler,
    Sam,
    Santa,
    Scrag,
    Shambler,
    Shub,
    Shulker,
    Skaarj,
    Skeleton,
    Skeletron,
    SkeletronPrime,
    SkullWizard,
    Slime,
    Snowman,
    Spawn,
    Spazmatism,
    SpiderDroid,
    Squeak,
    SuperChicken,
    Swarmer,
    Tentacle,
    Thomas,
    Tortoise,
    Twins,
    Vampire,
    Vex,
    Vindicator,
    Volkerh,
    Vore,
    Voreling,
    Warden,
    Wither,
    WitherSkeleton,
    Wrath,
    Zerstorer,
    Zombie,
}

/// <summary>What sets a monster apart. The first 24 bits are the modpack's own (<c>MON_FLAG_*</c>, <c>MONSTER_TYPE_*</c>).</summary>
[Flags]
public enum QuakeMonsterFlags
{
    None = 0,
    /// <summary>Fades in with an effect when it is set off instead of standing there from the start.</summary>
    Appear = 1 << 0,
    /// <summary>Being hit does not make it turn on the attacker.</summary>
    NoAggro = 1 << 4,
    Fly = 1 << 5,
    Swim = 1 << 6,
    /// <summary>Has a health bar on the players' screens.</summary>
    Boss = 1 << 7,
    /// <summary>Takes half damage from explosions.</summary>
    ExplosionResistant = 1 << 8,
    /// <summary>Never moves.</summary>
    Stationary = 1 << 9,
    /// <summary>A machine: sparks instead of blood.</summary>
    Metal = 1 << 10,
    /// <summary>Fights even its own kind.</summary>
    Infight = 1 << 11,
    /// <summary>Runs right through its target instead of stopping in front of it.</summary>
    PassTarget = 1 << 12,
    /// <summary>Other monsters leave it alone.</summary>
    NoTarget = 1 << 13,
    /// <summary>A dummy that only looks like something.</summary>
    Decoy = 1 << 14,
    /// <summary>Gets up again unless it is blown to pieces.</summary>
    Undead = 1 << 15,
    /// <summary>Left out when a monster is picked at random.</summary>
    Hidden = 1 << 16,
    /// <summary>Only around Christmas.</summary>
    Xmas = 1 << 17,
    /// <summary>Attacks when it is looked at.</summary>
    LookAt = 1 << 18,
    /// <summary>Leaves players alone until it is attacked.</summary>
    IgnorePlayer = 1 << 19,
    /// <summary>From a blocky world: only mixes with its own.</summary>
    Blocky = 1 << 20,
    /// <summary>An invisible entity that runs a fight with several monsters.</summary>
    Controller = 1 << 21,
    /// <summary>Belongs to a larger monster and does not stand alone.</summary>
    Part = 1 << 22,
    /// <summary>Made of many parts.</summary>
    MultiPart = 1 << 23,
    /// <summary>As tough as a boss, without the health bar.</summary>
    Miniboss = 1 << 24,
    /// <summary>Can be called to fight for a player and be put into a wave.</summary>
    Summonable = 1 << 25,
    /// <summary>Its attack or its death is an explosion.</summary>
    Explosive = 1 << 26,
    /// <summary>Metal, or shrugs off part of some ammunition.</summary>
    Armored = 1 << 27,
}

/// <summary>The game or map pack a monster comes from, as far as its map name and the sources tell.</summary>
public enum QuakeMonsterPack : byte { Quake, Hipnotic, Rogue, ArcaneDimensions, Quoth, Terraria, Minecraft, PlantsVsZombies, Christmas, Doom, Unreal, Smb }

/// <summary>What the modpack declares about a monster.</summary>
/// <param name="NetName">The short name wave lists use, such as <c>demon</c>.</param>
/// <param name="MapClassname">The map entity that places it.</param>
/// <param name="Health">What it starts with; its script can change that for a skill, a map or a variant.</param>
/// <param name="Speed">Average chasing speed in units per second; 0 when its script moves it another way or not at all.</param>
/// <param name="MeleeRange">How close it has to be to attack by hand; 0 without such an attack.</param>
/// <param name="AttackRange">How far away it attacks from; 0 without such an attack.</param>
/// <param name="GibModel">The head (or first piece) left when it is blown apart.</param>
/// <param name="ScoreReward">What killing it is worth: 25 for a boss, 10 for one nearly as tough, else 1 per 100 health.</param>
/// <param name="PainChance">Chance that a hit of 25 points makes it flinch.</param>
/// <param name="SkillScaling">Its script behaves differently on other skill levels.</param>
public sealed record QuakeMonsterDef(
    QuakeMonsterId Id, string NetName, string MapClassname, string DisplayName, float Health, float Speed, float MeleeRange,
    float AttackRange, Vector3 Mins, Vector3 Maxs, string Model, string GibModel, int Skin, int ScoreReward,
    QuakeMonsterFlags Flags, float PainChance, bool SkillScaling, QuakeMonsterPack Pack)
{
    /// <summary>Other map entities that place it, some of them as a variant.</summary>
    public string[] Aliases { get; init; } = [];

    public string Description { get; init; } = "";

    /// <summary>Health bar colour; zero for the usual one.</summary>
    public Vector3 Color { get; init; }

    /// <summary>From how far away the health bar shows.</summary>
    public float BarDistance { get; init; } = 2048f;

    /// <summary>Fog during the fight, as the <c>fog</c> command writes it; empty for none.</summary>
    public string Fog { get; init; } = "";

    /// <summary>Where its health bar floats; zero for just above it.</summary>
    public Vector3 ViewOffset { get; init; }

    public string HeadModel { get; init; } = "";

    /// <summary>The hands shown while a player borrows its attack with the Star; null when the Star has no use for it.</summary>
    public string? StarViewModel { get; init; }

    /// <summary>The Star shows both hands.</summary>
    public bool StarHandy { get; init; }

    /// <summary>The line printed when it kills a player: the two placeholders take the name and what is added to it.</summary>
    public string? Obituary { get; init; }

    public bool Has(QuakeMonsterFlags flag) => (Flags & flag) != 0;
}

public static class QuakeMonsters
{
    private static readonly QuakeMonsterDef[] Entries =
    [
        new(QuakeMonsterId.None, "", "", "", 0, 0, 0, 0, default, default, "", "", 0, 0, QuakeMonsterFlags.None, 0, false, QuakeMonsterPack.Smb),
        new(QuakeMonsterId.Amalgam, "amalgam", "monster_amalgam", "Amalgam", 400, 0, 0, 1000, new(-32, -32, -32), new(32, 32, 72), "progs/toothy_qbj.mdl", "", 0, 4, QuakeMonsterFlags.Fly | QuakeMonsterFlags.Summonable, 1, true, QuakeMonsterPack.Smb) { StarViewModel = "star_amalgam", Obituary = "^BG%s%s^K1 was shlorped by the Amalgam" },
        new(QuakeMonsterId.Arachnofloyd, "arachnofloyd", "monster_arachnofloyd", "Arachnofloyd", 600, 0, 120, 1000, new(-32, -32, -24), new(32, 32, 64), "progs/arachnofloyd.mdl", "progs/h_arach.mdl", 0, 6, QuakeMonsterFlags.Metal | QuakeMonsterFlags.ExplosionResistant | QuakeMonsterFlags.Summonable | QuakeMonsterFlags.Armored, 0.125f, false, QuakeMonsterPack.Smb) { Obituary = "^BG%s%s^K1 was disintegrated by an Arachnofloyd" },
        new(QuakeMonsterId.Armagon, "armagon", "monster_armagon", "Armagon", 3000, 140, 120, 1000, new(-48, -48, -24), new(48, 48, 84), "progs/armalegs.mdl", "progs/gib1.mdl", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Infight, 1, true, QuakeMonsterPack.Hipnotic) { Description = "Biomechanical monstrosity", Color = new(0.71f, 0.25f, 0.05f), Obituary = "^BG%s%s^K1 outgunned by Armagon" },
        new(QuakeMonsterId.AxeGrunt, "axegrunt", "monster_axegrunt", "Axe Grunt", 75, 183, 120, 0, new(-16, -16, -24), new(16, 16, 40), "progs/axegrunt.mdl", "progs/h_guard.mdl", 0, 1, QuakeMonsterFlags.Infight | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.ArcaneDimensions) { Aliases = ["monster_zombieman", "monster_thug", "monster_army_axe", "monster_axeman", "monster_ax"], Obituary = "^BG%s%s^K1 got the chop from an Axe Grunt" },
        new(QuakeMonsterId.Bambler, "bambler", "monster_bambler", "Bambler", 450, 213, 120, 0, new(-32, -32, -24), new(32, 32, 64), "progs/bambler.mdl", "progs/h_bams.mdl", 0, 4, QuakeMonsterFlags.ExplosionResistant | QuakeMonsterFlags.Summonable, 0.062f, true, QuakeMonsterPack.Smb) { Obituary = "^BG%s%s^K1 was brutally bashed by a Bambler" },
        new(QuakeMonsterId.Bee, "bee", "monster_bee", "Bee", 25, 240, 120, 0, new(-8, -8, -8), new(8, 8, 8), "progs/bee.mdl", "", 0, 1, QuakeMonsterFlags.Fly | QuakeMonsterFlags.Hidden, 1, false, QuakeMonsterPack.Terraria) { HeadModel = "", Obituary = "^BG%s%s^K1 was stung by a Bee" },
        new(QuakeMonsterId.Bender, "bender", "monster_bender", "Bender", 250, 137, 120, 1000, new(-12, -14, -24), new(12, 14, 26), "progs/bender.mdl", "progs/h_bender.mdl", 0, 2, QuakeMonsterFlags.Metal | QuakeMonsterFlags.Summonable | QuakeMonsterFlags.Armored, 1, false, QuakeMonsterPack.Smb) { StarViewModel = "star_bender", StarHandy = true, Obituary = "^BG%s%s^K1 bit Bender's shiny metal ass" },
        new(QuakeMonsterId.Biter, "biter", "monster_biter", "Biter", 150, 35, 120, 1000, new(-16, -16, -24), new(16, 16, 16), "progs/biter.mdl", "progs/h_biter.mdl", 0, 2, QuakeMonsterFlags.Summonable, 0.125f, false, QuakeMonsterPack.Smb) { Obituary = "^BG%s%s^K1 was chomped by a Biter" },
        new(QuakeMonsterId.Blaze, "blaze", "monster_blaze", "Blaze", 200, 20, 0, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/blaze_head.mdl", "progs/h_blaze.mdl", 0, 2, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.Metal | QuakeMonsterFlags.Fly | QuakeMonsterFlags.Summonable | QuakeMonsterFlags.Armored, 1, true, QuakeMonsterPack.Minecraft) { Obituary = "^BG%s%s^K1 was burnt to a crisp by a Blaze" },
        new(QuakeMonsterId.Blister, "blister", "monster_sploder", "Blister", 40, 0, 0, 0, new(-16, -16, -24), new(16, 16, 24), "progs/sploder_qbj.mdl", "progs/gib3.mdl", 0, 1, QuakeMonsterFlags.Summonable, 1, true, QuakeMonsterPack.ArcaneDimensions) { HeadModel = "", StarViewModel = "star_boil", Obituary = "^BG%s%s^K1 was popped by a Blister" },
        new(QuakeMonsterId.Blud, "blud", "monster_blud", "Blud", 3000, 210, 120, 1000, new(-16, -16, -48), new(16, 16, 48), "progs/blud.mdl", "progs/xtragib.mdl", 0, 25, QuakeMonsterFlags.Boss, 1, true, QuakeMonsterPack.Smb) { Description = "Amalgamated horror", Color = new(0.33f, 0.31f, 0.11f), Obituary = "^BG%s%s^K1 was hemorrhaged by Blud" },
        new(QuakeMonsterId.BogLord, "boglord", "monster_boglord", "Bog Lord", 2000, 213, 120, 1000, new(-32, -32, -24), new(32, 32, 80), "progs/mon_bossboglord.mdl", "progs/proj_blord1s.mdl", 1, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.ExplosionResistant, 0.062f, true, QuakeMonsterPack.ArcaneDimensions) { Description = "Lord of the swamp", Color = new(0.47f, 0.43f, 0.07f), Obituary = "^BG%s%s^K1 was obliterated by The Bog Lord" },
        new(QuakeMonsterId.Boil, "boil", "monster_boil", "Boil", 40, 80, 120, 0, new(-16, -16, -24), new(16, 16, 32), "progs/mon_boil.mdl", "progs/gib_p3.mdl", 0, 1, QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.ArcaneDimensions) { StarViewModel = "star_boil", Obituary = "^BG%s%s^K1 was blown away by a Boil" },
        new(QuakeMonsterId.Brain, "brain", "monster_brain", "Brain of Cthulhu", 1000, 0, 0, 1000, new(-48, -48, -24), new(48, 48, 32), "progs/brain_phase1.mdl", "", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Fly, 1, false, QuakeMonsterPack.Terraria) { Color = new(0.81f, 0.16f, 0.08f), Obituary = "^BG%s%s^K1 was chopped up by Brain of Cthulhu" },
        new(QuakeMonsterId.BrainCreeper, "brain_creeper", "monster_brain_creeper", "Brain Creeper", 100, 0, 0, 1000, new(-16, -16, -24), new(16, 16, 16), "progs/brain_creeper.mdl", "", 0, 1, QuakeMonsterFlags.Fly | QuakeMonsterFlags.Hidden, 1, false, QuakeMonsterPack.Terraria) { Color = new(0.81f, 0.16f, 0.08f), Obituary = "^BG%s%s^K1's entrails were ripped out by Brain of Cthulhu" },
        new(QuakeMonsterId.Breeze, "breeze", "monster_breeze", "Breeze", 200, 20, 0, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/breeze_head.mdl", "", 0, 2, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.Metal | QuakeMonsterFlags.Summonable | QuakeMonsterFlags.Armored, 1, false, QuakeMonsterPack.Smb) { Obituary = "^BG%s%s^K1 was blown away by a Breeze" },
        new(QuakeMonsterId.BulletKin, "bulletkin", "monster_bulletkin", "Bullet Kin", 70, 0, 0, 1000, new(-16, -16, -24), new(16, 16, 24), "progs/mon_bulletkin.mdl", "progs/bullet_casing.mdl", 0, 1, QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Smb) { Obituary = "^BG%s%s^K1 bit the Bullet Kin" },
        new(QuakeMonsterId.Cacodemon, "cacodemon", "monster_cacodemon", "Cacodemon", 120, 120, 0, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/cacodemon.mdl", "progs/h_cacodemon.mdl", 0, 1, QuakeMonsterFlags.Fly | QuakeMonsterFlags.Summonable, 0.357f, false, QuakeMonsterPack.Doom) { Obituary = "^BG%s%s^K1 was ripped and torn by a Cacodemon" },
        new(QuakeMonsterId.Centroid, "scourge", "monster_scourge", "Centroid", 300, 147, 120, 1000, new(-32, -32, -24), new(32, 32, 64), "progs/scor.mdl", "progs/h_scourg.mdl", 0, 3, QuakeMonsterFlags.Summonable, 0.5f, false, QuakeMonsterPack.Hipnotic) { Obituary = "^BG%s%s^K1 stung by a Centroid" },
        new(QuakeMonsterId.CheddarGoblin, "cheddar_goblin", "monster_cheddar_goblin", "Cheddar Goblin", 110, 0, 120, 0, new(-16, -16, -24), new(16, 16, 16), "progs/cheddar_goblin.mdl", "progs/h_grem.mdl", 0, 1, QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Smb) { StarViewModel = "star_cheddar_goblin", Obituary = "^BG%s%s^K1 had their macaroni eaten by Cheddar Goblin" },
        new(QuakeMonsterId.Chicken, "chicken", "monster_chicken", "Chicken", 60, 150, 120, 0, new(-16, -16, -4), new(16, 16, 32), "progs/chicken.mdl", "progs/gib1.mdl", 0, 1, QuakeMonsterFlags.Summonable, 0, false, QuakeMonsterPack.Smb) { Obituary = "^BG%s%s^K1 was pecked by a Chicken" },
        new(QuakeMonsterId.Chthon, "chthon", "monster_boss", "Chthon", 3000, 0, 0, 0, new(-128, -128, -24), new(128, 128, 256), "progs/boss.mdl", "progs/gib1.mdl", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Hidden | QuakeMonsterFlags.Stationary | QuakeMonsterFlags.NoTarget | QuakeMonsterFlags.ExplosionResistant | QuakeMonsterFlags.Appear, 0, true, QuakeMonsterPack.Quake) { Aliases = ["monster_firetopboss"], Description = "Demon lord of the underworld", StarViewModel = "star_chthon", Obituary = "^BG%s%s^K1 becomes one with Chthon" },
        new(QuakeMonsterId.Cook, "cook", "monster_cook", "Cook", 280, 135, 120, 0, new(-32, -32, -24), new(32, 32, 64), "progs/cook.mdl", "progs/h_ogre.mdl", 0, 3, QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Smb) { StarViewModel = "star_cook", Obituary = "^BG%s%s^K1 becomes the Cook's next dish" },
        new(QuakeMonsterId.Creeper, "creeper", "monster_creeper", "Creeper", 100, 60, 120, 0, new(-16, -16, -24), new(16, 16, 40), "progs/creeper.mdl", "", 1, 1, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Minecraft) { StarViewModel = "star_boil", Obituary = "^BG%s%s^K1 was blown up by a Creeper" },
        new(QuakeMonsterId.Cthulhu, "cthulhu", "monster_cthulhu", "Cthulhu", 4000, 100, 120, 1000, new(-128, -128, -8), new(128, 128, 424), "progs/cthulhu.mdl", "progs/gib1.mdl", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Appear, 0.125f, true, QuakeMonsterPack.Terraria) { Description = "Priest of the Great Old Ones", Color = new(0.01f, 0.45f, 0.05f), Obituary = "^BG%s%s^K1 was sublimated by Cthulhu" },
        new(QuakeMonsterId.Dalek, "dalek", "monster_dalek", "Dalek", 200, 50, 0, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/dalek.mdl", "progs/daltop.mdl", 0, 2, QuakeMonsterFlags.Infight | QuakeMonsterFlags.Metal | QuakeMonsterFlags.Summonable | QuakeMonsterFlags.Armored, 0, false, QuakeMonsterPack.Smb) { Obituary = "^BG%s%s^K1 was exterminated by a Dalek" },
        new(QuakeMonsterId.DarkKnight, "dknight", "monster_dknight", "Dark Knight", 200, 300, 120, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/dknight.mdl", "progs/h_dkni.mdl", 0, 2, QuakeMonsterFlags.Metal | QuakeMonsterFlags.Summonable | QuakeMonsterFlags.Armored, 1, false, QuakeMonsterPack.ArcaneDimensions) { StarViewModel = "star_knight", Obituary = "^BG%s%s^K1 was surgically sliced by a Dark Knight" },
        new(QuakeMonsterId.Decoy, "decoy", "monster_decoy", "Decoy", 3e+06f, 0, 0, 1000, new(-16, -16, -24), new(16, 16, 32), "progs/player.mdl", "", 0, 10, QuakeMonsterFlags.Decoy | QuakeMonsterFlags.Miniboss, 1, false, QuakeMonsterPack.Hipnotic),
        new(QuakeMonsterId.DemonEye, "demon_eye", "monster_demon_eye", "Demon Eye", 75, 0, 0, 0, new(-16, -16, -24), new(16, 16, 8), "progs/demon_eye.mdl", "progs/gib1.mdl", 0, 1, QuakeMonsterFlags.Fly | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Terraria) { Obituary = "^BG%s%s^K1's flailing about was finally stopped by a Demon Eye" },
        new(QuakeMonsterId.Destroyer, "destroyer", "monster_destroyer", "The Destroyer", 20000, 0, 0, 0, new(-32, -32, -24), new(32, 32, 32), "progs/destroyer_head.mdl", "", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Fly | QuakeMonsterFlags.ExplosionResistant | QuakeMonsterFlags.Metal | QuakeMonsterFlags.MultiPart | QuakeMonsterFlags.Armored, 1, true, QuakeMonsterPack.Terraria) { Color = new(0.81f, 0.08f, 0.16f), BarDistance = 4096, ViewOffset = new(0, 0, 16), Obituary = "^BG%s%s^K1's bones were shattered by The Destroyer" },
        new(QuakeMonsterId.Devourer, "devourer", "monster_devourer", "The Devourer of Gods", 30000, 0, 0, 0, new(-36, -36, -24), new(36, 36, 24), "progs/devourer_head.mdl", "", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Fly | QuakeMonsterFlags.ExplosionResistant | QuakeMonsterFlags.Metal | QuakeMonsterFlags.MultiPart | QuakeMonsterFlags.Armored, 1, true, QuakeMonsterPack.Terraria) { Color = new(0.25f, 0, 1), BarDistance = 4096, Fog = "0.04 0.26 0.16 0.6", ViewOffset = new(0, 0, 8), Obituary = "^BG%s%s^K1 was torn in half by The Devourer of Gods" },
        new(QuakeMonsterId.TrueDevourer, "truedevourer", "monster_truedevourer", "The Devourer of Gods", 30000, 0, 0, 0, new(-36, -36, -24), new(36, 36, 24), "progs/devourer_head.mdl", "", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Fly | QuakeMonsterFlags.ExplosionResistant | QuakeMonsterFlags.Metal | QuakeMonsterFlags.MultiPart | QuakeMonsterFlags.Hidden | QuakeMonsterFlags.Armored, 1, true, QuakeMonsterPack.Terraria) { Color = new(0.25f, 0, 1), BarDistance = 4096, Fog = "0.04 0.6 0 0.4", ViewOffset = new(0, 0, 8) },
        new(QuakeMonsterId.Dragon, "dragon", "monster_dragon", "Dragon", 2000, 100, 0, 0, new(-32, -32, -24), new(32, 32, 64), "progs/dragon.mdl", "progs/drggib01.mdl", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Fly | QuakeMonsterFlags.Hidden, 1, true, QuakeMonsterPack.Rogue) { Description = "Winged Source of Evil", Obituary = "^BG%s%s^K1 was annihilated by the Dragon" },
        new(QuakeMonsterId.Drole, "drole", "monster_drole", "Drole", 500, 202, 120, 1000, new(-24, -24, -24), new(24, 24, 40), "progs/mon_drole.mdl", "progs/h_drole.mdl", 0, 5, QuakeMonsterFlags.Summonable, 0.417f, true, QuakeMonsterPack.Quoth) { Obituary = "^BG%s%s^K1 was decimated by a Drole" },
        new(QuakeMonsterId.Edie, "edie", "monster_edie", "Edie", 500, 0, 120, 1000, new(-32, -32, -24), new(32, 32, 64), "progs/edie.mdl", "progs/h_ogre.mdl", 0, 5, QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Quoth) { Aliases = ["monster_banshee", "monster_freddie"], Obituary = "^BG%s%s^K1 was violently gunned down by an Edie" },
        new(QuakeMonsterId.Eel, "eel", "monster_eel", "Eel", 60, 100, 120, 0, new(-16, -16, -24), new(16, 16, 32), "progs/eel2.mdl", "progs/eelgib.mdl", 0, 1, QuakeMonsterFlags.Swim | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Rogue) { Obituary = "^BG%s%s^K1 was electrified by an Eel" },
        new(QuakeMonsterId.Eidolon, "eidolon", "monster_eidolon", "Eidolon", 50000, 60, 0, 0, new(-32, -32, -24), new(32, 32, 64), "progs/mon_bosseidolon.mdl", "progs/proj_golemrock1.mdl", 1, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Appear, 0.062f, true, QuakeMonsterPack.ArcaneDimensions) { Description = "King of the Goats", Obituary = "^BG%s%s^K1 was pulverized by the Sculptor" },
        new(QuakeMonsterId.Elf, "elf", "monster_xmas_elf", "Elf", 75, 87, 120, 1000, new(-16, -16, -24), new(16, 16, 16), "progs/xmas/mon_elf.mdl", "progs/xmas/h_elf.mdl", 2, 1, QuakeMonsterFlags.Xmas | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Christmas) { Obituary = "^BG%s%s^K1 was magically broken by an Elf" },
        new(QuakeMonsterId.Empress, "empress", "monster_empress", "Empress of Light", 6000, 0, 0, 0, new(-32, -32, -24), new(32, 32, 64), "progs/empress.mdl", "progs/rawbone.mdl", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Fly, 1, true, QuakeMonsterPack.Terraria) { Color = new(0.71f, 0.2f, 0.86f), Obituary = "^BG%s%s^K1's parts were misplaced by Empress of Light" },
        new(QuakeMonsterId.Enderman, "enderman", "monster_enderman", "Enderman", 200, 150, 120, 0, new(-24, -24, -24), new(24, 24, 64), "progs/enderman.mdl", "progs/h_enderman.mdl", 0, 2, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.LookAt | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Minecraft) { Obituary = "^BG%s%s^K1 was displaced by an Enderman" },
        new(QuakeMonsterId.Endermite, "endermite", "monster_endermite", "Endermite", 25, 100, 120, 0, new(-8, -8, -8), new(8, 8, 8), "progs/endermite.mdl", "", 0, 1, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Minecraft) { Obituary = "^BG%s%s^K1 was nibbled by an Endermite" },
        new(QuakeMonsterId.Enforcer, "enforcer", "monster_enforcer", "Enforcer", 80, 121, 0, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/enforcer.mdl", "progs/h_mega.mdl", 0, 1, QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Quake) { Aliases = ["monster_dreadnaught", "monster_centurion", "monster_me", "monster_super_enforcer", "monster_shotgunguy", "monster_imp", "monster_archer", "monster_archer_lord", "monster_nuker"], Obituary = "^BG%s%s^K1 was blasted by an Enforcer" },
        new(QuakeMonsterId.EyeOfCthulhu, "eoc", "monster_eoc", "Eye of Cthulhu", 3640, 0, 0, 0, new(-32, -32, -24), new(32, 32, 48), "progs/eoc.mdl", "progs/rawbone.mdl", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Fly, 1, true, QuakeMonsterPack.Terraria) { Color = new(0.66f, 0.11f, 0.11f), Obituary = "^BG%s%s^K1's innards were made outward by Eye of Cthulhu" },
        new(QuakeMonsterId.EaterPart, "eow_part", "monster_eow_part", "Eater of Worlds", 100, 0, 0, 0, new(-32, -32, -32), new(32, 32, 32), "progs/eow_head.mdl", "", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Part | QuakeMonsterFlags.Fly | QuakeMonsterFlags.ExplosionResistant, 1, true, QuakeMonsterPack.Terraria) { Color = new(0.51f, 0.08f, 0.51f), ViewOffset = new(0, 0, 16) },
        new(QuakeMonsterId.EaterOfWorlds, "eow", "monster_eow", "Eater of Worlds", 2500, 0, 0, 0, new(0, 0, 0), new(0, 0, 0), "", "", 0, 10, QuakeMonsterFlags.Hidden | QuakeMonsterFlags.Controller | QuakeMonsterFlags.Miniboss, 0, true, QuakeMonsterPack.Terraria) { Color = new(0.51f, 0.08f, 0.51f), BarDistance = 4096, Obituary = "^BG%s%s^K1 was turned into monster food by the Eater of Worlds" },
        new(QuakeMonsterId.Fiend, "demon", "monster_demon1", "Fiend", 300, 237, 120, 1000, new(-32, -32, -24), new(32, 32, 64), "progs/demon.mdl", "progs/h_demon.mdl", 0, 3, QuakeMonsterFlags.Summonable, 0.125f, false, QuakeMonsterPack.Quake) { Aliases = ["monster_pinky", "monster_cyberdemon", "monster_fiend", "monster_snapper"], Obituary = "^BG%s%s^K1 was eviscerated by a Fiend" },
        new(QuakeMonsterId.Floyd, "floyd", "monster_floyd", "Floyd", 75, 38, 0, 1000, new(-16, -16, -24), new(16, 16, 64), "progs/floyd.mdl", "", 0, 1, QuakeMonsterFlags.Metal | QuakeMonsterFlags.ExplosionResistant | QuakeMonsterFlags.Summonable | QuakeMonsterFlags.Armored, 0.167f, false, QuakeMonsterPack.Smb) { StarViewModel = "", Obituary = "^BG%s%s^K1 was made obsolete by an Automaton" },
        new(QuakeMonsterId.FuryKnight, "dfury", "monster_dfury", "Fury Knight", 400, 208, 120, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/mon_dfury.mdl", "progs/h_dfury.mdl", 0, 4, QuakeMonsterFlags.Metal | QuakeMonsterFlags.Summonable | QuakeMonsterFlags.Armored, 1, false, QuakeMonsterPack.ArcaneDimensions) { StarViewModel = "star_knight", Obituary = "^BG%s%s^K1 was sliced by a Fury Knight" },
        new(QuakeMonsterId.Gargoyle, "gargoyle", "monster_gargoyle", "Gargoyle", 120, 60, 0, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/mon_gargoyle.mdl", "progs/h_gargoyle.mdl", 1, 1, QuakeMonsterFlags.Fly | QuakeMonsterFlags.Summonable, 0.125f, true, QuakeMonsterPack.ArcaneDimensions) { Obituary = "^BG%s%s^K1 was burned by a Gargoyle" },
        new(QuakeMonsterId.Gaunt, "gaunt", "monster_gaunt", "Gaunt", 120, 80, 0, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/mon_gaunt.mdl", "progs/h_gaunt.mdl", 0, 1, QuakeMonsterFlags.Fly | QuakeMonsterFlags.Summonable, 0.125f, true, QuakeMonsterPack.Quoth) { Aliases = ["monster_polyp", "monster_imp_fire", "monster_imp_ice", "monster_imp_lord"], Obituary = "^BG%s%s^K1 was blasted by a Gaunt" },
        new(QuakeMonsterId.Ghast, "ghast", "monster_ghast", "Ghast", 80, 131, 0, 1000, new(-40, -40, -24), new(40, 40, 48), "progs/ghast.mdl", "", 0, 1, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.Fly | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Minecraft) { Obituary = "^BG%s%s^K1 was exploded by the Ghast" },
        new(QuakeMonsterId.MCGoat, "goat", "monster_goat", "Goat", 100, 100, 120, 1000, new(-24, -24, -24), new(24, 24, 16), "progs/goat.mdl", "", 0, 1, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.Infight | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Minecraft) { StarViewModel = "", Obituary = "^BG%s%s^K1 was rammed by a Goat" },
        new(QuakeMonsterId.Goatling, "goatling", "monster_goatling", "Goatling", 15, 70, 0, 1000, new(-16, -16, -12), new(16, 16, 12), "progs/player_goat.mdl", "", 0, 1, QuakeMonsterFlags.Hidden, 1, false, QuakeMonsterPack.Smb) { StarViewModel = "", Obituary = "^BG%s%s^K1 was pounced on by a Goatling" },
        new(QuakeMonsterId.GolemHead, "golem_head", "monster_golem_head", "Golem", 1000, 120, 0, 1000, new(-32, -32, -24), new(32, 32, 72), "progs/golem_head.mdl", "", 0, 10, QuakeMonsterFlags.Fly | QuakeMonsterFlags.Hidden | QuakeMonsterFlags.Miniboss, 1, false, QuakeMonsterPack.Terraria) { Obituary = "^BG%s%s^K1 was zapped by the Golem" },
        new(QuakeMonsterId.Goroth, "goroth", "monster_goroth", "Goroth", 2000, 250, 120, 1000, new(-192, -192, -48), new(192, 192, 576), "progs/goroth.mdl", "", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Appear, 1, false, QuakeMonsterPack.Smb) { Description = "Elder God of strength and submission", Color = new(0.21f, 0.01f, 0.05f), Obituary = "^BG%s%s^K1 was dominated by Goroth" },
        new(QuakeMonsterId.Gremlin, "gremlin", "monster_gremlin", "Gremlin", 100, 10, 120, 1000, new(-16, -16, -24), new(16, 16, 32), "progs/grem.mdl", "progs/h_grem.mdl", 0, 1, QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Hipnotic) { Obituary = "^BG%s%s^K1 was outsmarted by a Gremlin" },
        new(QuakeMonsterId.Grenling, "grenling", "monster_grenling", "Grenling", 130, 194, 120, 0, new(-26, -26, -25), new(15, 28, 20), "progs/grenling.mdl", "progs/h_gren.mdl", 0, 1, QuakeMonsterFlags.Fly | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Smb) { Aliases = ["monster_gren", "monster_plane"], Obituary = "^BG%s%s^K1 received a nasty bite from a Grenling" },
        new(QuakeMonsterId.Grunt, "grunt", "monster_army", "Grunt", 30, 0, 0, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/soldier.mdl", "progs/h_guard.mdl", 0, 1, QuakeMonsterFlags.Infight | QuakeMonsterFlags.Summonable, 1, true, QuakeMonsterPack.Quake) { Aliases = ["monster_nailgrunt", "monster_ranger", "monster_army_rocket", "monster_army_pistol", "monster_headless"], Obituary = "^BG%s%s^K1 was shot by a Grunt" },
        new(QuakeMonsterId.Guardian, "guardian", "monster_morph", "Guardian", 200, 126, 0, 0, new(-16, -16, -24), new(16, 16, 32), "progs/morph_az.mdl", "", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Hidden | QuakeMonsterFlags.Appear, 0, true, QuakeMonsterPack.Rogue) { Aliases = ["monster_guardian"], Obituary = "^BG%s%s^K1 was sent to the tombs by the Guardian" },
        new(QuakeMonsterId.Gug, "gug", "monster_gug", "Gug", 800, 190, 120, 1000, new(-32, -32, -24), new(32, 32, 64), "progs/gug.mdl", "progs/gib1.mdl", 0, 8, QuakeMonsterFlags.Summonable, 0.062f, false, QuakeMonsterPack.Quoth) { Obituary = "^BG%s%s^K1 was hawk tuah'd by a Gug" },
        new(QuakeMonsterId.HammerOgre, "hogreham", "monster_hogreham", "Hammer Ogre", 300, 128, 120, 1000, new(-32, -32, -24), new(32, 32, 64), "progs/mon_hogreham.mdl", "progs/h_hogreham.mdl", 1, 3, QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.ArcaneDimensions) { Obituary = "^BG%s%s^K1 was pulverized by a Hammer Ogre" },
        new(QuakeMonsterId.HellKnight, "hknight", "monster_hell_knight", "Hell Knight", 250, 190, 120, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/hknight.mdl", "progs/h_hellkn.mdl", 0, 2, QuakeMonsterFlags.Metal | QuakeMonsterFlags.Summonable | QuakeMonsterFlags.Armored, 1, true, QuakeMonsterPack.Quake) { Aliases = ["monster_golem"], StarViewModel = "star_knight", Obituary = "^BG%s%s^K1 was slain by a Hell Knight" },
        new(QuakeMonsterId.IceGolem, "icegolem", "monster_icegolem", "Ice Golem", 2500, 0, 0, 0, new(-32, -32, -24), new(32, 32, 128), "progs/mon_bossicegolem.mdl", "progs/proj_golemrock1.mdl", 0, 25, QuakeMonsterFlags.Boss, 0, true, QuakeMonsterPack.ArcaneDimensions) { Description = "Frozen sentry", Color = new(0.23f, 0.21f, 0.78f), Obituary = "^BG%s%s^K1 was shattered by the Ice Golem" },
        new(QuakeMonsterId.IceQueen, "ice_queen", "monster_ice_queen", "Ice queen", 2200, 120, 0, 1000, new(-24, -24, -24), new(24, 24, 128), "progs/ice_queen.mdl", "progs/xtragib.mdl", 0, 25, QuakeMonsterFlags.Fly | QuakeMonsterFlags.Boss, 1, true, QuakeMonsterPack.Terraria) { Obituary = "^BG%s%s^K1 was frozen solid by the Ice Queen" },
        new(QuakeMonsterId.Ithagnal, "ithagnal", "monster_ithagnal", "Ithagnal", 3000, 200, 0, 1000, new(-32, -32, -24), new(32, 32, 64), "progs/ithagnal.mdl", "progs/gib1.mdl", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.ExplosionResistant, 1, true, QuakeMonsterPack.Smb) { Description = "Shadow God of the Netherworld", Color = new(0.81f, 0.58f, 0.46f), ViewOffset = new(0, 0, 436), Obituary = "^BG%s%s^K1's soul was flayed by the madness of Ithagnal" },
        new(QuakeMonsterId.Jim, "jim", "monster_jim", "Jim", 50, 160, 0, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/mon_jim.mdl", "", 0, 1, QuakeMonsterFlags.Fly | QuakeMonsterFlags.Metal | QuakeMonsterFlags.Summonable | QuakeMonsterFlags.Armored, 1, true, QuakeMonsterPack.ArcaneDimensions) { Aliases = ["monster_bob", "monster_drone", "monster_turret"], Obituary = "^BG%s%s^K1 is dead Jim" },
        new(QuakeMonsterId.Judicator, "judicator", "monster_judicator", "Judicator", 50000, 120, 120, 1000, new(-32, -32, -24), new(32, 32, 64), "progs/mon_judge.mdl", "progs/h_judge.mdl", 1, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Appear | QuakeMonsterFlags.Armored, 1, true, QuakeMonsterPack.ArcaneDimensions) { Obituary = "^BG%s%s^K1 was judged unworthy by The Judicator" },
        new(QuakeMonsterId.Juggernaut, "juggernaut", "monster_juggernaut", "Juggernaut", 1000, 60, 120, 1000, new(-32, -32, -24), new(32, 32, 68), "progs/jugg.mdl", "progs/h_jugg.mdl", 0, 10, QuakeMonsterFlags.Metal | QuakeMonsterFlags.Miniboss | QuakeMonsterFlags.Summonable | QuakeMonsterFlags.Armored, 1, true, QuakeMonsterPack.ArcaneDimensions) { Aliases = ["monster_juggernaut2", "monster_hunter", "monster_tormentor"], Obituary = "^BG%s%s^K1 was destroyed by a Juggernaut" },
        new(QuakeMonsterId.JungleGolem, "jungle_golem", "monster_jungle_golem", "Golem", 2000, 0, 0, 0, new(-64, -64, -24), new(64, 64, 150), "progs/golem_phase1.mdl", "", 0, 25, QuakeMonsterFlags.Boss, 1, false, QuakeMonsterPack.Terraria) { Color = new(0.81f, 0.08f, 0.16f), Obituary = "^BG%s%s^K1 was stomped by the Golem" },
        new(QuakeMonsterId.Justice, "justice", "monster_justice", "Sword of Justice", 600, 260, 120, 1000, new(-16, -16, -24), new(16, 16, 56), "progs/mon_justice.mdl", "progs/h_justice.mdl", 0, 6, QuakeMonsterFlags.Metal | QuakeMonsterFlags.Summonable | QuakeMonsterFlags.Armored, 1, true, QuakeMonsterPack.ArcaneDimensions) { Aliases = ["monster_baron"], Obituary = "^BG%s%s^K1 was cut down by The Sword of Justice" },
        new(QuakeMonsterId.KamikazeGrunt, "kamikaze", "monster_kamikaze", "Kamikaze Grunt", 40, 0, 0, 0, new(-16, -16, -24), new(16, 16, 24), "progs/kamikaze_grunt_small.mdl", "progs/h_guard.mdl", 0, 1, QuakeMonsterFlags.Explosive | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Smb) { Obituary = "^BG%s%s^K1 had an unfortunate encounter with a Kamikaze Grunt" },
        new(QuakeMonsterId.Kangaroo, "kangaroo", "monster_kangaroo", "Kangaroo", 120, 0, 0, 0, new(-16, -16, -48), new(16, 16, 8), "progs/kangaroo.mdl", "progs/gib1.mdl", 0, 1, QuakeMonsterFlags.Infight | QuakeMonsterFlags.PassTarget | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Smb) { StarViewModel = "star_kangaroo", Obituary = "^BG%s%s^K1 was brutally kicked by a Kangaroo" },
        new(QuakeMonsterId.KingSlime, "king_slime", "monster_king_slime", "King Slime", 2000, 40, 120, 1000, new(-116, -116, -24), new(116, 116, 48), "progs/king_slime.mdl", "progs/king_slime_crown.mdl", 0, 25, QuakeMonsterFlags.Boss, 1, false, QuakeMonsterPack.Terraria) { Obituary = "^BG%s%s^K1 was consumed by King Slime" },
        new(QuakeMonsterId.Kiwi, "kiwi", "monster_kiwi", "Kiwi", 120, 60, 0, 0, new(-16, -16, -24), new(16, 16, 32), "progs/kiwi.mdl", "", 0, 1, QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Smb) { StarViewModel = "", Obituary = "^BG%s%s^K1 was kibbled by a Kiwi" },
        new(QuakeMonsterId.Knight, "knight", "monster_knight", "Knight", 75, 140, 120, 0, new(-16, -16, -24), new(16, 16, 40), "progs/knight.mdl", "progs/h_knight.mdl", 0, 1, QuakeMonsterFlags.Metal | QuakeMonsterFlags.Summonable | QuakeMonsterFlags.Armored, 1, true, QuakeMonsterPack.Quake) { StarViewModel = "star_knight", Obituary = "^BG%s%s^K1 was slashed by a Knight" },
        new(QuakeMonsterId.LavaMan, "lavaman", "monster_lava_man", "LavaMan", 1500, 20, 0, 0, new(-32, -32, -24), new(32, 32, 64), "progs/lavaman.mdl", "", 0, 10, QuakeMonsterFlags.Hidden | QuakeMonsterFlags.Miniboss, 0, true, QuakeMonsterPack.Rogue) { Obituary = "^BG%s%s^K1 fries in Hephaestus' fury" },
        new(QuakeMonsterId.Legond, "legond", "monster_legond", "Legond", 2000, 174, 120, 1000, new(-5, -14, -1), new(11, 14, 53), "progs/legond.mdl", "progs/gib1.mdl", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.ExplosionResistant, 1, false, QuakeMonsterPack.Smb) { Description = "The Dark Reaver", Obituary = "^BG%s%s^K1 lost their duel against Legond" },
        new(QuakeMonsterId.LightningEnforcer, "lenforcer", "monster_lenforcer", "Lightning Enforcer", 120, 121, 0, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/enforcer.mdl", "progs/h_mega.mdl", 1, 1, QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.ArcaneDimensions) { Aliases = ["monster_x", "monster_nukermad"] },
        new(QuakeMonsterId.LostSoul, "lostsoul", "monster_lostsoul", "Lost Soul", 30, 80, 0, 1000, new(-16, -16, -24), new(16, 16, 16), "progs/mon_lostsoul.mdl", "", 0, 1, QuakeMonsterFlags.Fly | QuakeMonsterFlags.Hidden, 1, true, QuakeMonsterPack.ArcaneDimensions) { Obituary = "^BG%s%s^K1 was found by a Lost Soul" },
        new(QuakeMonsterId.MaceOgre, "hogremac", "monster_hogremac", "Mace Ogre", 200, 128, 120, 1000, new(-32, -32, -24), new(32, 32, 64), "progs/mon_hogremac.mdl", "progs/h_hogre.mdl", 1, 2, QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.ArcaneDimensions) { Obituary = "^BG%s%s^K1 was smashed by a Mace Ogre" },
        new(QuakeMonsterId.MagmaCube, "magmacube", "monster_magmacube", "Magma Cube", 70, 0, 0, 0, new(-32, -32, -24), new(32, 32, 60), "progs/magmacube.mdl", "", 0, 1, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Minecraft) { Obituary = "^BG%s%s^K1 was frizzled by a Magma Cube" },
        new(QuakeMonsterId.Mancubus, "mancubus", "monster_mancubus", "Mancubus", 300, 135, 120, 1000, new(-32, -32, -24), new(32, 32, 64), "progs/mon_mancubus.mdl", "progs/h_mancubus.mdl", 0, 3, QuakeMonsterFlags.Summonable, 1, true, QuakeMonsterPack.Doom) { Obituary = "^BG%s%s^K1 was devoured by a Mancubus" },
        new(QuakeMonsterId.MCGuardian, "mcguardian", "monster_mcguardian", "Guardian", 75, 120, 0, 1000, new(-16, -16, -24), new(16, 16, 24), "progs/mcguardian.mdl", "", 0, 1, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.Swim | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Minecraft) { Obituary = "^BG%s%s^K1 was sentry-lasered by a Guardian" },
        new(QuakeMonsterId.MCSlime, "mcslime", "monster_mcslime", "Slime", 70, 0, 0, 0, new(-32, -32, -24), new(32, 32, 60), "progs/slime.mdl", "", 0, 1, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Minecraft) { Obituary = "^BG%s%s^K1 was slimed by a Slime" },
        new(QuakeMonsterId.MCSpider, "mcspider", "monster_mcspider", "Spider", 100, 160, 120, 0, new(-24, -24, -24), new(24, 24, 24), "progs/mcspider.mdl", "", 1, 1, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Minecraft) { Obituary = "^BG%s%s^K1 was eaten by a Spider" },
        new(QuakeMonsterId.MCZombie, "mczombie", "monster_mczombie", "Zombie", 100, 40, 120, 0, new(-16, -16, -24), new(16, 16, 40), "progs/mczombie.mdl", "progs/h_mczombie.mdl", 1, 1, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Minecraft) { Obituary = "^BG%s%s^K1 was slain by a Zombie" },
        new(QuakeMonsterId.Minotaur, "minotaur", "monster_minotaur", "Minotaur", 500, 160, 120, 1000, new(-24, -24, -24), new(24, 24, 48), "progs/mon_minotaur.mdl", "progs/h_minotaur.mdl", 1, 5, QuakeMonsterFlags.Summonable | QuakeMonsterFlags.Armored, 0.125f, true, QuakeMonsterPack.ArcaneDimensions) { Aliases = ["monster_yakman", "monster_shuffler"], Obituary = "^BG%s%s^K1 was gored by a Minotaur" },
        new(QuakeMonsterId.MourningWood, "mourning_wood", "monster_mourning_wood", "Mourning Wood", 2500, 210, 120, 0, new(-32, -32, -24), new(32, 32, 48), "progs/mourning_wood.mdl", "progs/xtragib.mdl", 0, 25, QuakeMonsterFlags.Boss, 1, true, QuakeMonsterPack.Terraria) { Color = new(0.66f, 0.11f, 0.11f), Obituary = "^BG%s%s^K1 was deboned by Mourning Wood" },
        new(QuakeMonsterId.Mummy, "mummy", "monster_mummy", "Mummy", 1000, 53, 0, 1000, new(-16, -16, -24), new(16, 16, 32), "progs/mummy.mdl", "progs/h_zombie.mdl", 0, 10, QuakeMonsterFlags.Undead | QuakeMonsterFlags.Miniboss | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Rogue) { Obituary = "^BG%s%s^K1 was Mummified" },
        new(QuakeMonsterId.Mutant, "mutant", "monster_mutant", "Mutant", 220, 237, 120, 1000, new(-32, -32, -24), new(32, 32, 64), "progs/mutant.mdl", "progs/h_mutant.mdl", 0, 2, QuakeMonsterFlags.Summonable, 0.125f, false, QuakeMonsterPack.Smb) { Obituary = "^BG%s%s^K1 was mutilated by a Mutant" },
        new(QuakeMonsterId.Norb, "norb", "monster_orb", "Norb", 150, 128, 120, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/nail_orb.mdl", "progs/h_mega.mdl", 0, 2, QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Smb) { Obituary = "^BG%s%s^K1 was Norbed" },
        new(QuakeMonsterId.Octa, "octa", "monster_octa", "Octa", 120, 103, 120, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/madfox/mon_octa_extra.mdl", "progs/gib1.mdl", 0, 1, QuakeMonsterFlags.Fly | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Smb) { Obituary = "^BG%s%s^K1 was inked by an Octa" },
        new(QuakeMonsterId.Ogre, "ogre", "monster_ogre", "Ogre", 200, 135, 120, 1000, new(-32, -32, -24), new(32, 32, 64), "progs/ogre.mdl", "progs/h_ogre.mdl", 1, 2, QuakeMonsterFlags.Summonable, 1, true, QuakeMonsterPack.Quake) { Aliases = ["monster_ogre_marksman", "monster_ogreb", "monster_hogre"], StarViewModel = "star_ogre", Obituary = "^BG%s%s^K1 was destroyed by an Ogre" },
        new(QuakeMonsterId.Overlord, "overlord", "monster_super_wrath", "Overlord", 1000, 120, 120, 1000, new(-16, -16, -24), new(16, 16, 32), "progs/s_wrath.mdl", "", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Fly, 1, false, QuakeMonsterPack.Rogue) { Aliases = ["monster_overlord"], Description = "Leader of the Wrath", Obituary = "^BG%s%s^K1 was obliterated by an Overlord" },
        new(QuakeMonsterId.Phantom, "phantom", "monster_phantom", "Phantom", 70, 194, 120, 0, new(-12, -12, -12), new(12, 12, 8), "progs/phantom.mdl", "", 0, 1, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.Fly | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Smb) { Obituary = "^BG%s%s^K1 was annoyingly bitten by a Phantom" },
        new(QuakeMonsterId.PhantomSwordsman, "sword", "monster_sword", "Phantom Swordsman", 150, 140, 120, 0, new(-16, -16, -24), new(16, 16, 40), "progs/sword.mdl", "", 0, 2, QuakeMonsterFlags.Metal | QuakeMonsterFlags.Summonable | QuakeMonsterFlags.Armored, 1, false, QuakeMonsterPack.Rogue) { StarViewModel = "star_knight" },
        new(QuakeMonsterId.Piglin, "piglin", "monster_piglin", "Piglin", 100, 50, 120, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/piglin.mdl", "", 0, 1, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Minecraft) { Obituary = "^BG%s%s^K1 was killed by Piglin magic" },
        new(QuakeMonsterId.Plantera, "plantera", "monster_plantera", "Plantera", 5000, 0, 0, 1000, new(-48, -48, -24), new(48, 48, 32), "progs/plantera_phase1.mdl", "progs/gib1.mdl", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Fly, 1, true, QuakeMonsterPack.Terraria) { Color = new(0.08f, 0.81f, 0.16f), Obituary = "^BG%s%s^K1's head was severed by Plantera" },
        new(QuakeMonsterId.Probe, "probe", "monster_probe", "Probe", 100, 0, 0, 1000, new(-16, -16, -24), new(16, 16, 16), "progs/probe.mdl", "", 0, 1, QuakeMonsterFlags.Fly | QuakeMonsterFlags.Hidden, 1, false, QuakeMonsterPack.Terraria) { Color = new(0.81f, 0.16f, 0.08f), Obituary = "^BG%s%s^K1 was removed from Quakenotic by Probe" },
        new(QuakeMonsterId.Pumpking, "pumpking", "monster_pumpking", "Pumpking", 4000, 120, 0, 0, new(-64, -64, -24), new(64, 64, 150), "progs/pumpking_body.mdl", "progs/gib1.mdl", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Fly, 1, false, QuakeMonsterPack.Terraria) { Color = new(0.81f, 0.08f, 0.16f), Obituary = "^BG%s%s^K1's head was severed by the Pumpking" },
        new(QuakeMonsterId.PvZombie, "pvzombie", "monster_pvzombie", "Zombie", 100, 58, 120, 0, new(-16, -16, -24), new(16, 16, 32), "progs/pvz_worker.mdl", "progs/gib3.mdl", 1, 1, QuakeMonsterFlags.Hidden | QuakeMonsterFlags.Armored, 1, false, QuakeMonsterPack.PlantsVsZombies) { Obituary = "^BG%s%s^K1's brain was devoured by a Zombie" },
        new(QuakeMonsterId.PvZombieBalloon, "pvzombie_balloon", "monster_pvzombie_balloon", "Balloon Zombie", 110, 40, 0, 0, new(-16, -16, -24), new(16, 16, 32), "progs/pvz_balloon.mdl", "progs/h_pvz_worker.mdl", 0, 1, QuakeMonsterFlags.Hidden | QuakeMonsterFlags.Fly, 1, false, QuakeMonsterPack.PlantsVsZombies) { Obituary = "^BG%s%s^K1's was deflated by a Balloon Zombie" },
        new(QuakeMonsterId.PvZombieYeti, "pvzombie_yeti", "monster_pvzombie_yeti", "Zombie Yeti", 600, 101, 120, 0, new(-32, -32, -24), new(32, 32, 64), "progs/pvz_yeti.mdl", "progs/h_pvz_worker.mdl", 0, 6, QuakeMonsterFlags.Hidden | QuakeMonsterFlags.ExplosionResistant, 1, false, QuakeMonsterPack.PlantsVsZombies) { Obituary = "^BG%s%s^K1 was mooshed by a Zombie Yeti" },
        new(QuakeMonsterId.QueenBee, "queen_bee", "monster_queen_bee", "Queen Bee", 3640, 210, 120, 1000, new(-26, -26, -24), new(26, 26, 60), "progs/queen_bee.mdl", "progs/xtragib.mdl", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Fly, 1, false, QuakeMonsterPack.Terraria) { Color = new(0.66f, 0.11f, 0.11f), Obituary = "^BG%s%s^K1's extremities were detached by the Queen Bee" },
        new(QuakeMonsterId.Raindeer, "raindeer", "monster_xmas_raindeer", "Raindeer", 200, 150, 120, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/xmas/mon_raindeer.mdl", "progs/xmas/h_raindeer.mdl", 0, 2, QuakeMonsterFlags.Xmas | QuakeMonsterFlags.Summonable, 0.25f, true, QuakeMonsterPack.Christmas) { Obituary = "^BG%s%s^K1 was trampled by a Raindeer" },
        new(QuakeMonsterId.RedstoneCube, "redstone_cube", "monster_redstone_cube", "Redstone Cube", 80, 203, 120, 0, new(-13, -13, -13), new(13, 13, 13), "progs/redstone_cube.mdl", "progs/redstone_cube.mdl", 0, 1, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Minecraft) { Obituary = "^BG%s%s^K1 was pummeled by a Redstone Cube" },
        new(QuakeMonsterId.RedstoneMonstrosity, "redstone_monstrosity", "monster_redstone_monstrosity", "Redstone Monstrosity", 2500, 0, 120, 0, new(-48, -48, -24), new(48, 48, 128), "progs/redstone_monstrosity.mdl", "progs/redstone_cube.mdl", 0, 25, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.Boss | QuakeMonsterFlags.ExplosionResistant | QuakeMonsterFlags.Appear, 1, true, QuakeMonsterPack.Minecraft) { Color = new(1, 0.11f, 0.11f), Obituary = "^BG%s%s^K1 was slammed by the Redstone Monstrosity" },
        new(QuakeMonsterId.Retinazer, "retinazer", "monster_retinazer", "Retinazer", 3000, 0, 0, 0, new(-32, -32, -24), new(32, 32, 48), "progs/eoc.mdl", "progs/xtragib.mdl", 1, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Fly | QuakeMonsterFlags.Hidden | QuakeMonsterFlags.Part, 1, false, QuakeMonsterPack.Terraria) { Color = new(0.66f, 0.11f, 0.11f), Obituary = "^BG%s%s^K1 was laser-burned by Retinazer" },
        new(QuakeMonsterId.Rotfish, "rotfish", "monster_fish", "Rotfish", 25, 120, 120, 0, new(-16, -16, -24), new(16, 16, 24), "progs/fish.mdl", "progs/gib1.mdl", 0, 1, QuakeMonsterFlags.Swim | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Quake) { Aliases = ["monster_frogman"], Obituary = "^BG%s%s^K1 was fed to the Rotfish" },
        new(QuakeMonsterId.Rottweiler, "dog", "monster_dog", "Rottweiler", 25, 327, 120, 1000, new(-32, -32, -24), new(32, 32, 40), "progs/dog.mdl", "progs/gibs/gibhead_dog.mdl", 0, 1, QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Quake) { Obituary = "^BG%s%s^K1 was mauled by a Rottweiler" },
        new(QuakeMonsterId.Sam, "sam", "monster_sam", "Sam", 350, 237, 120, 1000, new(-32, -32, -24), new(32, 32, 64), "progs/mon_sam.mdl", "progs/h_sam.mdl", 0, 4, QuakeMonsterFlags.Summonable, 0.125f, false, QuakeMonsterPack.Smb) { Obituary = "^BG%s%s^K1 was hooked like ham by Sam" },
        new(QuakeMonsterId.Santa, "santa", "monster_xmas_santa", "Santa", 600, 213, 120, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/xmas/mon_santa.mdl", "progs/xmas/h_santa.mdl", 1, 6, QuakeMonsterFlags.Xmas | QuakeMonsterFlags.Summonable | QuakeMonsterFlags.Armored, 0.125f, false, QuakeMonsterPack.Christmas) { Obituary = "^BG%s%s^K1 was on Santa's naughty list" },
        new(QuakeMonsterId.Scrag, "wizard", "monster_wizard", "Scrag", 80, 120, 0, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/wizard.mdl", "progs/h_wizard.mdl", 0, 1, QuakeMonsterFlags.Fly | QuakeMonsterFlags.Summonable, 0.357f, false, QuakeMonsterPack.Quake) { Obituary = "^BG%s%s^K1 was scragged by a Scrag" },
        new(QuakeMonsterId.Shambler, "shambler", "monster_shambler", "Shambler", 600, 213, 120, 1000, new(-32, -32, -24), new(32, 32, 64), "progs/shambler.mdl", "progs/h_shams.mdl", 0, 6, QuakeMonsterFlags.ExplosionResistant | QuakeMonsterFlags.Summonable, 0.062f, true, QuakeMonsterPack.Quake) { StarViewModel = "star_shambler", Obituary = "^BG%s%s^K1 was smashed by a Shambler" },
        new(QuakeMonsterId.Shub, "shub", "monster_oldone", "Shub-Niggurath", 4000, 0, 0, 0, new(-160, -128, -24), new(160, 128, 256), "progs/oldone.mdl", "progs/gib1.mdl", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Hidden | QuakeMonsterFlags.Stationary | QuakeMonsterFlags.NoTarget | QuakeMonsterFlags.NoAggro, 1, true, QuakeMonsterPack.Quake) { Aliases = ["monster_newone"], Description = "The All Mother", Color = new(0.87f, 0.72f, 0.52f) },
        new(QuakeMonsterId.Shulker, "shulker", "monster_shulker", "Shulker", 100, 0, 0, 0, new(-16, -16, -24), new(16, 16, 16), "progs/shulker.mdl", "", 0, 1, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.Stationary | QuakeMonsterFlags.Metal | QuakeMonsterFlags.Summonable | QuakeMonsterFlags.Armored, 1, false, QuakeMonsterPack.Minecraft) { Obituary = "^BG%s%s^K1 was levitated by a Shulker" },
        new(QuakeMonsterId.Skaarj, "skaarj", "monster_skaarj", "Skaarj", 500, 0, 0, 0, new(-16, -16, -38), new(16, 16, 26), "progs/skaarj.mdl", "progs/gib3.mdl", 0, 5, QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Unreal) { Obituary = "^BG%s%s^K1 was riddled full of holes by a Skaarj" },
        new(QuakeMonsterId.Skeleton, "skeleton", "monster_skeleton", "Skeleton", 100, 80, 120, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/skeleton.mdl", "", 0, 1, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.Infight | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Minecraft) { Obituary = "^BG%s%s^K1 was shot by a Skeleton" },
        new(QuakeMonsterId.Skeletron, "skeletron", "monster_skeletron", "Skeletron", 5000, 120, 0, 0, new(-32, -32, -24), new(32, 32, 32), "progs/skeletron_head.mdl", "progs/gib1.mdl", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Fly, 1, true, QuakeMonsterPack.Terraria) { Color = new(1, 0, 0), Obituary = "^BG%s%s^K1 was torn in half by Skeletron" },
        new(QuakeMonsterId.SkeletronPrime, "skeletron_prime", "monster_skeletron_prime", "Skeletron Prime", 6000, 120, 0, 0, new(-32, -32, -24), new(32, 32, 32), "progs/skeletron_prime.mdl", "progs/rawbone.mdl", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Fly, 1, true, QuakeMonsterPack.Terraria) { Color = new(1, 0, 0), Obituary = "^BG%s%s^K1 had an unfortunate encounter with Skeletron Prime" },
        new(QuakeMonsterId.SkullWizard, "skullwiz", "monster_skullwiz", "Skull Wizard", 120, 36, 120, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/mon_skullwiz.mdl", "progs/h_skullwiz.mdl", 2, 1, QuakeMonsterFlags.Summonable, 0.25f, true, QuakeMonsterPack.ArcaneDimensions) { Aliases = ["monster_necromancer", "monster_acolyte", "monster_sorcerer", "monster_warlock", "monster_fragwiz", "monster_sorceror", "monster_skull_wizard_boss", "monster_skull_wizard_lord", "monster_nemesant", "monster_trogboss", "monster_troglodyte"], Obituary = "^BG%s%s^K1 was blown apart by a Skull Wizard" },
        new(QuakeMonsterId.Slime, "slime", "monster_slime", "Slime", 90, 0, 0, 0, new(-16, -16, 0), new(16, 16, 24), "progs/mon_slime.mdl", "", 0, 1, QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Terraria) { Obituary = "^BG%s%s^K1 had both kidneys stolen by a Slime" },
        new(QuakeMonsterId.Snowman, "snowman", "monster_xmas_snowman", "Snowman", 125, 0, 120, 1000, new(-16, -16, -24), new(16, 16, 32), "progs/xmas/mon_snowman.mdl", "progs/xmas/h_snowman.mdl", 0, 1, QuakeMonsterFlags.Stationary | QuakeMonsterFlags.Xmas | QuakeMonsterFlags.Summonable, 0.25f, false, QuakeMonsterPack.Christmas) { Obituary = "^BG%s%s^K1 did not want to build a Snowman" },
        new(QuakeMonsterId.Spawn, "spawn", "monster_tarbaby", "Spawn", 80, 20, 120, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/tarbaby.mdl", "", 2, 1, QuakeMonsterFlags.Summonable, 1, true, QuakeMonsterPack.Quake) { Aliases = ["monster_vomit", "monster_vomitus", "monster_meatwad", "monster_spawn", "monster_flyer"], StarViewModel = "star_boil", Obituary = "^BG%s%s^K1 was slimed by a Spawn" },
        new(QuakeMonsterId.Spazmatism, "spazmatism", "monster_spazmatism", "Spazmatism", 3200, 0, 0, 0, new(-32, -32, -24), new(32, 32, 48), "progs/eoc.mdl", "progs/xtragib.mdl", 2, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Fly | QuakeMonsterFlags.Hidden | QuakeMonsterFlags.Part, 1, true, QuakeMonsterPack.Terraria) { Color = new(0.66f, 0.11f, 0.11f), Obituary = "^BG%s%s^K1 was fumigated by Spazmatism" },
        new(QuakeMonsterId.SpiderDroid, "spider_droid", "monster_spider", "Spider Droid", 50, 169, 120, 0, new(-10, -16, -1), new(8, 16, 24), "progs/spid.mdl", "progs/spidgib.mdl", 0, 1, QuakeMonsterFlags.Metal | QuakeMonsterFlags.Summonable | QuakeMonsterFlags.Armored, 0, false, QuakeMonsterPack.ArcaneDimensions) { Aliases = ["monster_spiderbot"], Obituary = "^BG%s%s^K1 was tripped up by a Spider Droid" },
        new(QuakeMonsterId.Squeak, "squeak", "monster_squeak", "Squeak", 50, 140, 120, 0, new(-12, -12, -12), new(12, 12, 12), "progs/squeak.mdl", "", 0, 1, QuakeMonsterFlags.Hidden, 1, false, QuakeMonsterPack.Smb) { Obituary = "^BG%s%s^K1 was covered in snarky goo by a Squeak" },
        new(QuakeMonsterId.SuperChicken, "super_chicken", "monster_super_chicken", "Super Chicken", 1500, 320, 120, 1000, new(-32, -32, 0), new(32, 32, 84), "progs/chcknbig.mdl", "progs/gib1.mdl", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.ExplosionResistant, 0, false, QuakeMonsterPack.Smb) { Description = "Big Mother Clucker", Color = new(1, 1, 1), Obituary = "^BG%s%s^K1 was zapped by the Super Chicken" },
        new(QuakeMonsterId.Swarmer, "swarmer", "monster_swarmer", "Swarmer", 10, 0, 120, 0, new(-6, -6, -24), new(6, 6, 32), "progs/swarmer_qbj.mdl", "progs/gibs/gibhead_swarmer.mdl", 0, 1, QuakeMonsterFlags.Summonable, 1, true, QuakeMonsterPack.Smb) { Obituary = "^BG%s%s^K1 was swarmed by a Swarmer" },
        new(QuakeMonsterId.Tentacle, "tentacle", "monster_tentacle", "Tentacle", 135, 0, 120, 0, new(-12, -12, -24), new(12, 12, 60), "progs/oldone_tent.mdl", "progs/gib3.mdl", 0, 1, QuakeMonsterFlags.Stationary | QuakeMonsterFlags.Hidden, 1, false, QuakeMonsterPack.Terraria) { Obituary = "^BG%s%s^K1 was thrashed by Shub-Niggurath" },
        new(QuakeMonsterId.Thomas, "thomas", "monster_thomas", "Thomas", 2000, 237, 0, 1000, new(-16, -16, -24), new(16, 16, 16), "progs/thomas.mdl", "", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.PassTarget | QuakeMonsterFlags.Metal | QuakeMonsterFlags.Armored, 0.125f, false, QuakeMonsterPack.Smb) { Description = "Crazy Train", Color = new(0.1f, 0.1f, 1), Obituary = "^BG%s%s^K1 likes trains" },
        new(QuakeMonsterId.Tortoise, "tortoise", "monster_tortoise", "Tortoise", 350, 60, 120, 1000, new(-32, -32, -24), new(32, 32, 64), "progs/tortoise.mdl", "progs/h_tortoise.mdl", 1, 4, QuakeMonsterFlags.Summonable, 0.125f, false, QuakeMonsterPack.Smb) { Obituary = "^BG%s%s^K1 was impacted by a Tortoise" },
        new(QuakeMonsterId.Twins, "twins", "monster_twins", "The Twins", 6000, 0, 0, 0, new(0, 0, 0), new(0, 0, 0), "", "", 0, 10, QuakeMonsterFlags.Hidden | QuakeMonsterFlags.Controller | QuakeMonsterFlags.Miniboss, 0, false, QuakeMonsterPack.Terraria) { Color = new(0.66f, 0.11f, 0.11f) },
        new(QuakeMonsterId.Vampire, "vampire", "monster_vampire", "Sanguine Evoker", 200, 100, 120, 1000, new(-24, -24, -24), new(24, 24, 60), "progs/vampire.mdl", "", 0, 2, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Smb) { Obituary = "^BG%s%s^K1's blood was drained by a Sanguine Evoker" },
        new(QuakeMonsterId.Vex, "vex", "monster_vex", "Vex", 50, 160, 120, 0, new(-12, -12, -12), new(12, 12, 8), "progs/vex.mdl", "", 0, 1, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.Fly | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Minecraft) { Obituary = "^BG%s%s^K1 was vexxed by a Vex" },
        new(QuakeMonsterId.Vindicator, "vindicator", "monster_vindicator", "Vindicator", 150, 160, 120, 0, new(-16, -16, -24), new(16, 16, 40), "progs/vindicator.mdl", "progs/h_vindicator.mdl", 0, 2, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.Summonable, 0.125f, false, QuakeMonsterPack.Minecraft) { Obituary = "^BG%s%s^K1 was slain by a Vindicator" },
        new(QuakeMonsterId.Volkerh, "volkerh", "monster_volkerh", "Volkerh", 3000, 70, 0, 1000, new(-83, -94, 0), new(83, 94, 582), "progs/volkerh.mdl", "", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Fly | QuakeMonsterFlags.Appear, 1, true, QuakeMonsterPack.Smb) { Description = "Ethereal ruler of chaos and dreams", Color = new(0.6f, 0.6f, 0.6f), Obituary = "^BG%s%s^K1's blood was feasted upon by Volkerh" },
        new(QuakeMonsterId.Vore, "shalrath", "monster_shalrath", "Vore", 400, 29, 0, 1000, new(-32, -32, -24), new(32, 32, 64), "progs/shalrath.mdl", "progs/h_shal.mdl", 0, 4, QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Quake) { Aliases = ["monster_rider"], StarViewModel = "star_shalrath", Obituary = "^BG%s%s^K1 was exploded by a Vore" },
        new(QuakeMonsterId.Voreling, "voreling", "monster_voreling", "Voreling", 10, 75, 0, 1000, new(-16, -16, -24), new(16, 16, 24), "progs/voreling.mdl", "", 0, 1, QuakeMonsterFlags.Hidden, 1, false, QuakeMonsterPack.Quoth) { Obituary = "^BG%s%s^K1 was pounced on by a Voreling" },
        new(QuakeMonsterId.Warden, "warden", "monster_warden", "Warden", 600, 60, 120, 1000, new(-24, -24, -24), new(24, 24, 60), "progs/warden.mdl", "", 0, 6, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.ExplosionResistant | QuakeMonsterFlags.Summonable, 0.062f, false, QuakeMonsterPack.Minecraft) { Obituary = "^BG%s%s^K1 could not hide from the Warden" },
        new(QuakeMonsterId.Wither, "wither", "monster_wither", "Wither", 1200, 131, 0, 1000, new(-24, -24, -24), new(24, 24, 48), "progs/wither.mdl", "", 2, 25, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.Fly | QuakeMonsterFlags.Boss | QuakeMonsterFlags.ExplosionResistant, 1, false, QuakeMonsterPack.Minecraft) { Color = new(1, 0, 1), Obituary = "^BG%s%s^K1 was blasted by the Wither" },
        new(QuakeMonsterId.WitherSkeleton, "wither_skeleton", "monster_wither_skeleton", "Wither Skeleton", 120, 80, 120, 0, new(-16, -16, -24), new(16, 16, 48), "progs/wither_skeleton.mdl", "", 0, 1, QuakeMonsterFlags.Blocky | QuakeMonsterFlags.Infight | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Minecraft) { Obituary = "^BG%s%s^K1 was desecrated by a Wither Skeleton" },
        new(QuakeMonsterId.Wrath, "wrath", "monster_wrath", "Wrath", 400, 120, 0, 1000, new(-16, -16, -24), new(16, 16, 32), "progs/wrath.mdl", "progs/wrthgib1.mdl", 0, 4, QuakeMonsterFlags.Fly | QuakeMonsterFlags.Summonable, 1, true, QuakeMonsterPack.Rogue) { Obituary = "^BG%s%s^K1 was disintegrated by a Wrath" },
        new(QuakeMonsterId.Zerstorer, "zerstorer", "monster_zer", "Zerstorer", 1500, 100, 0, 1000, new(-32, -32, -24), new(32, 32, 64), "progs/zer.mdl", "progs/h_zer.mdl", 0, 25, QuakeMonsterFlags.Boss | QuakeMonsterFlags.Fly | QuakeMonsterFlags.Armored, 1, true, QuakeMonsterPack.Smb) { Description = "Destroyer from the Mirror Dimension", Color = new(0.21f, 0.01f, 0.05f), Obituary = "^BG%s%s^K1 was obliterated by Zerstorer" },
        new(QuakeMonsterId.Zombie, "zombie", "monster_zombie", "Zombie", 60, 0, 0, 1000, new(-16, -16, -24), new(16, 16, 40), "progs/zombie.mdl", "progs/h_zombie.mdl", 0, 1, QuakeMonsterFlags.Undead | QuakeMonsterFlags.Summonable, 1, false, QuakeMonsterPack.Quake) { Aliases = ["monster_zombie2"], Obituary = "^BG%s%s^K1 joins the Zombies" },
    ];

    /// <summary>Every monster, without the empty entry.</summary>
    public static ReadOnlySpan<QuakeMonsterDef> All => Entries.AsSpan(1);

    public static QuakeMonsterDef Get(QuakeMonsterId id) => (int)id < Entries.Length ? Entries[(int)id] : Entries[0];
}
