using System.Numerics;
using SMBMod.Server.Triggers;
using SMBMod.Server.Weapons;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;
using M = SMBMod.Server.Gametypes.WaveMonsterFlags;

namespace SMBMod.Server.Gametypes;

[Flags]
public enum WaveMonsterFlags
{
    None = 0, Fly = 1, Swim = 2, Boss = 4, Undead = 8,
    /// <summary>Never picked at random.</summary>
    Hidden = 16,
    Stationary = 32,
    /// <summary>A piece of a larger monster.</summary>
    Part = 64,
    /// <summary>Steers other monsters and has no body.</summary>
    Controller = 128,
    Decoy = 256, Metal = 512, ExplosionResistant = 1024, Blocky = 2048,
}

/// <summary>What the wave modes need to know about a monster: its name in wave lists, its map class and its health.</summary>
public sealed record WaveMonster(string NetName, string DisplayName, string ClassName, float Health, WaveMonsterFlags Flags)
{
    public bool Has(WaveMonsterFlags flag) => (Flags & flag) != 0;
}

/// <summary>The monsters of common/monsters, as far as Horde, Tower Defense and presents need them.</summary>
public static class WaveMonsters
{
    public static IReadOnlyList<WaveMonster> All { get; } =
    [
        new("amalgam", "Amalgam", "monster_amalgam", 400, M.Fly),
        new("arachnofloyd", "Arachnofloyd", "monster_arachnofloyd", 600, M.Metal | M.ExplosionResistant),
        new("armagon", "Armagon", "monster_armagon", 3000, M.Boss),
        new("axegrunt", "Axe Grunt", "monster_axegrunt", 75, M.None),
        new("bambler", "Bambler", "monster_bambler", 450, M.ExplosionResistant),
        new("bee", "Bee", "monster_bee", 25, M.Fly | M.Hidden),
        new("bender", "Bender", "monster_bender", 250, M.Metal),
        new("biter", "Biter", "monster_biter", 150, M.None),
        new("blaze", "Blaze", "monster_blaze", 200, M.Fly | M.Metal | M.Blocky),
        new("blister", "Blister", "monster_sploder", 40, M.None),
        new("blud", "Blud", "monster_blud", 3000, M.Boss),
        new("boglord", "Bog Lord", "monster_boglord", 2000, M.Boss | M.ExplosionResistant),
        new("boil", "Boil", "monster_boil", 40, M.None),
        new("brain", "Brain of Cthulhu", "monster_brain", 1000, M.Fly | M.Boss),
        new("brain_creeper", "Brain Creeper", "monster_brain_creeper", 100, M.Fly | M.Hidden),
        new("breeze", "Breeze", "monster_breeze", 200, M.Metal | M.Blocky),
        new("bulletkin", "Bullet Kin", "monster_bulletkin", 70, M.None),
        new("cacodemon", "Cacodemon", "monster_cacodemon", 120, M.Fly),
        new("scourge", "Centroid", "monster_scourge", 100, M.None),
        new("cheddar_goblin", "Cheddar Goblin", "monster_cheddar_goblin", 110, M.None),
        new("chicken", "Chicken", "monster_chicken", 60, M.None),
        new("chthon", "Chthon", "monster_boss", 3000, M.Boss | M.Hidden | M.Stationary | M.ExplosionResistant),
        new("cook", "Cook", "monster_cook", 280, M.None),
        new("creeper", "Creeper", "monster_creeper", 100, M.Blocky),
        new("cthulhu", "Cthulhu", "monster_cthulhu", 4000, M.Boss),
        new("dalek", "Dalek", "monster_dalek", 200, M.Metal),
        new("dknight", "Dark Knight", "monster_dknight", 200, M.Metal),
        new("decoy", "Decoy", "monster_decoy", 3000000, M.Decoy),
        new("demon_eye", "Demon Eye", "monster_demon_eye", 75, M.Fly),
        new("destroyer", "The Destroyer", "monster_destroyer", 20000, M.Fly | M.Boss | M.Metal | M.ExplosionResistant),
        new("devourer", "The Devourer of Gods", "monster_devourer", 30000, M.Fly | M.Boss | M.Metal | M.ExplosionResistant),
        new("truedevourer", "The Devourer of Gods", "monster_devourer", 30000, M.Fly | M.Boss | M.Hidden | M.Metal | M.ExplosionResistant),
        new("dragon", "Dragon", "monster_dragon", 2000, M.Fly | M.Boss | M.Hidden),
        new("drole", "Drole", "monster_drole", 500, M.None),
        new("edie", "Edie", "monster_edie", 500, M.None),
        new("eel", "Eel", "monster_eel", 60, M.Swim),
        new("eidolon", "Eidolon", "monster_eidolon", 50000, M.Boss),
        new("elf", "Elf", "monster_xmas_elf", 75, M.None),
        new("empress", "Empress of Light", "monster_empress", 6000, M.Fly | M.Boss),
        new("enderman", "Enderman", "monster_enderman", 200, M.Blocky),
        new("endermite", "Endermite", "monster_endermite", 25, M.Blocky),
        new("enforcer", "Enforcer", "monster_enforcer", 80, M.None),
        new("eoc", "Eye of Cthulhu", "monster_eoc", 3640, M.Fly | M.Boss),
        new("eow_part", "eow_part", "monster_eow", 100, M.Fly | M.Boss | M.Part | M.ExplosionResistant),
        new("eow", "eow", "monster_eow", 100, M.Hidden | M.Controller),
        new("demon", "Fiend", "monster_demon1", 300, M.None),
        new("floyd", "Floyd", "monster_floyd", 75, M.Metal | M.ExplosionResistant),
        new("dfury", "Fury Knight", "monster_dfury", 400, M.Metal),
        new("gargoyle", "Gargoyle", "monster_gargoyle", 120, M.Fly),
        new("gaunt", "Gaunt", "monster_gaunt", 200, M.Fly),
        new("ghast", "Ghast", "monster_ghast", 80, M.Fly | M.Blocky),
        new("goat", "Goat", "monster_goat", 100, M.Blocky),
        new("goatling", "Goatling", "monster_goatling", 15, M.Hidden),
        new("golem_head", "Golem", "monster_golem_head", 1000, M.Fly | M.Hidden),
        new("goroth", "Goroth", "monster_goroth", 2000, M.Boss),
        new("gremlin", "Gremlin", "monster_gremlin", 5, M.None),
        new("grenling", "Grenling", "monster_grenling", 130, M.Fly),
        new("grunt", "Grunt", "monster_army", 30, M.None),
        new("guardian", "Guardian", "monster_morph", 200, M.Boss | M.Hidden),
        new("gug", "Gug", "monster_gug", 800, M.None),
        new("hogreham", "Hammer Ogre", "monster_hogreham", 300, M.None),
        new("hknight", "Hell Knight", "monster_hell_knight", 250, M.Metal),
        new("icegolem", "Ice Golem", "monster_icegolem", 100, M.Boss),
        new("ice_queen", "Ice queen", "monster_ice_queen", 2200, M.Fly | M.Boss),
        new("ithagnal", "Ithagnal", "monster_ithagnal", 3000, M.Boss | M.ExplosionResistant),
        new("jim", "Jim", "monster_jim", 50, M.Fly | M.Metal),
        new("judicator", "Judicator", "monster_judicator", 50000, M.Boss),
        new("juggernaut", "Juggernaut", "monster_juggernaut", 1000, M.Metal),
        new("jungle_golem", "Golem", "monster_jungle_golem", 2000, M.Boss),
        new("justice", "Sword of Justice", "monster_justice", 600, M.Metal),
        new("kamikaze", "Kamikaze Grunt", "monster_kamikaze", 15, M.None),
        new("kangaroo", "Kangaroo", "monster_kangaroo", 120, M.None),
        new("king_slime", "King Slime", "monster_king_slime", 2000, M.Boss),
        new("kiwi", "Kiwi", "monster_kiwi", 120, M.None),
        new("knight", "Knight", "monster_knight", 75, M.Metal),
        new("lavaman", "LavaMan", "monster_lava_man", 1500, M.Hidden),
        new("legond", "Legond", "monster_legond", 2000, M.Boss | M.ExplosionResistant),
        new("lenforcer", "Lightning Enforcer", "monster_lenforcer", 120, M.None),
        new("lostsoul", "Lost Soul", "monster_lostsoul", 30, M.Fly | M.Hidden),
        new("hogremac", "Mace Ogre", "monster_hogremac", 200, M.None),
        new("magmacube", "Magma Cube", "monster_magmacube", 70, M.Blocky),
        new("mancubus", "Mancubus", "monster_mancubus", 300, M.None),
        new("mcguardian", "Guardian", "monster_mcguardian", 75, M.Swim | M.Blocky),
        new("mcslime", "Slime", "monster_mcslime", 70, M.Blocky),
        new("mcspider", "Spider", "monster_mcspider", 100, M.Blocky),
        new("mczombie", "Zombie", "monster_mczombie", 100, M.Blocky),
        new("minotaur", "Minotaur", "monster_minotaur", 500, M.None),
        new("mourning_wood", "Mourning Wood", "monster_mourning_wood", 2500, M.Boss),
        new("mummy", "Mummy", "monster_mummy", 1000, M.Undead),
        new("mutant", "Mutant", "monster_mutant", 220, M.None),
        new("norb", "Norb", "monster_orb", 150, M.None),
        new("octa", "Octa", "monster_octa", 120, M.Fly),
        new("ogre", "Ogre", "monster_ogre", 200, M.None),
        new("overlord", "Overlord", "monster_super_wrath", 1000, M.Fly | M.Boss),
        new("phantom", "Phantom", "monster_phantom", 70, M.Fly | M.Blocky),
        new("sword", "Phantom Swordsman", "monster_sword", 150, M.Metal),
        new("piglin", "Piglin", "monster_piglin", 100, M.Blocky),
        new("plantera", "Plantera", "monster_plantera", 5000, M.Fly | M.Boss),
        new("probe", "Probe", "monster_probe", 100, M.Fly | M.Hidden),
        new("pumpking", "Pumpking", "monster_pumpking", 4000, M.Fly | M.Boss),
        new("pvzombie", "Zombie", "monster_pvzombie", 100, M.Hidden),
        new("pvzombie_balloon", "Balloon Zombie", "monster_pvzombie_balloon", 110, M.Fly | M.Hidden),
        new("pvzombie_yeti", "Zombie Yeti", "monster_pvzombie_yeti", 600, M.Hidden | M.ExplosionResistant),
        new("queen_bee", "Queen Bee", "monster_queen_bee", 3640, M.Fly | M.Boss),
        new("raindeer", "Raindeer", "monster_xmas_raindeer", 200, M.None),
        new("redstone_cube", "Redstone Cube", "monster_redstone_cube", 80, M.Blocky),
        new("redstone_monstrosity", "Redstone Monstrosity", "monster_redstone_monstrosity", 2500, M.Boss | M.ExplosionResistant | M.Blocky),
        new("retinazer", "Retinazer", "monster_retinazer", 3000, M.Fly | M.Boss | M.Hidden | M.Part),
        new("rotfish", "Rotfish", "monster_fish", 25, M.Swim),
        new("dog", "Rottweiler", "monster_dog", 25, M.None),
        new("sam", "Sam", "monster_sam", 350, M.None),
        new("santa", "Santa", "monster_xmas_santa", 600, M.None),
        new("wizard", "Scrag", "monster_wizard", 80, M.Fly),
        new("shambler", "Shambler", "monster_shambler", 600, M.ExplosionResistant),
        new("shub", "Shub-Niggurath", "monster_oldone", 4000, M.Boss | M.Hidden | M.Stationary),
        new("shulker", "Shulker", "monster_shulker", 100, M.Stationary | M.Metal | M.Blocky),
        new("skaarj", "Skaarj", "monster_skaarj", 500, M.None),
        new("skeleton", "Skeleton", "monster_skeleton", 100, M.Blocky),
        new("skeletron", "Skeletron", "monster_skeletron", 500, M.Fly | M.Boss),
        new("skeletron_prime", "Skeletron Prime", "monster_skeletron_prime", 700, M.Fly | M.Boss),
        new("skullwiz", "Skull Wizard", "monster_skullwiz", 120, M.None),
        new("slime", "Slime", "monster_slime", 90, M.None),
        new("snowman", "Snowman", "monster_xmas_snowman", 125, M.Stationary),
        new("spawn", "Spawn", "monster_tarbaby", 80, M.None),
        new("spazmatism", "Spazmatism", "monster_spazmatism", 3200, M.Fly | M.Boss | M.Hidden | M.Part),
        new("spider_droid", "Spider Droid", "monster_spider", 50, M.Metal),
        new("squeak", "Squeak", "monster_squeak", 50, M.Hidden),
        new("super_chicken", "Super Chicken", "monster_super_chicken", 100, M.Boss | M.ExplosionResistant),
        new("swarmer", "Swarmer", "monster_swarmer", 10, M.None),
        new("tentacle", "Tentacle", "monster_tentacle", 135, M.Hidden | M.Stationary),
        new("thomas", "Thomas", "monster_thomas", 2000, M.Boss | M.Metal),
        new("tortoise", "Tortoise", "monster_tortoise", 350, M.None),
        new("twins", "twins", "monster_twins", 100, M.Hidden | M.Controller),
        new("vampire", "Sanguine Evoker", "monster_vampire", 200, M.Blocky),
        new("vex", "Vex", "monster_vex", 50, M.Fly | M.Blocky),
        new("vindicator", "Vindicator", "monster_vindicator", 150, M.Blocky),
        new("volkerh", "Volkerh", "monster_volkerh", 3000, M.Fly | M.Boss),
        new("shalrath", "Vore", "monster_shalrath", 400, M.None),
        new("voreling", "Voreling", "monster_voreling", 10, M.Hidden),
        new("warden", "Warden", "monster_warden", 600, M.ExplosionResistant | M.Blocky),
        new("wither", "Wither", "monster_wither", 1200, M.Fly | M.Boss | M.ExplosionResistant | M.Blocky),
        new("wither_skeleton", "Wither Skeleton", "monster_wither_skeleton", 120, M.Blocky),
        new("wrath", "Wrath", "monster_wrath", 400, M.Fly),
        new("zerstorer", "Zerstorer", "monster_zer", 1500, M.Fly | M.Boss),
        new("zombie", "Zombie", "monster_zombie", 60, M.Undead),
    ];

    private static readonly Dictionary<string, WaveMonster> ByName = Index(static m => m.NetName);
    private static readonly Dictionary<string, WaveMonster> ByClass = Index(static m => m.ClassName);

    /// <summary>By the name wave lists use, such as "hknight", or by map class.</summary>
    public static WaveMonster? Find(string name) => ByName.GetValueOrDefault(name) ?? ByClass.GetValueOrDefault(name);

    private static Dictionary<string, WaveMonster> Index(Func<WaveMonster, string> key)
    {
        Dictionary<string, WaveMonster> found = new(StringComparer.OrdinalIgnoreCase);
        foreach (WaveMonster monster in All) found.TryAdd(key(monster), monster);
        return found;
    }
}

/// <summary>
/// Creates monsters for the wave modes and remembers which is which. A monster no part of the mod or the host knows gets
/// the body of a similar one, with its own name and health.
/// </summary>
public sealed class WaveSpawner(QuakeTriggerWorld world)
{
    private readonly HashSet<string> _unknown = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<Entity, WaveMonster> _living = new(ReferenceEqualityComparer.Instance);

    public WaveMonster? Of(Entity? monster) => monster is null ? null : _living.GetValueOrDefault(monster);

    public static bool IsAlive(Entity monster) => !monster.IsFreed && monster.Health > 0f && monster.DeadState == DeadFlag.No;

    /// <param name="group">Members of one group do not hurt each other.</param>
    public Entity? Spawn(WaveMonster monster, Vector3 origin, float yaw, object? group = null, float healthScale = 1f, float leastHealth = 0f)
    {
        Forget();
        Entity? body = _unknown.Contains(monster.ClassName) ? null : Create(monster.ClassName, origin, yaw);
        if (body is null)
        {
            if (_unknown.Add(monster.ClassName)) world.Warn($"No {monster.ClassName} is installed; {StandIn(monster)} takes its place.");
            body = Create(StandIn(monster), origin, yaw);
        }
        if (body is null) return null;
        float health = MathF.Max(leastHealth, monster.Health * healthScale);
        body.Health = body.MaxHealth = health;
        // The host only counts down status effects of players, so its shield for new monsters would never end.
        StatusEffectsCatalog.Remove(body, MonsterFramework.SpawnShield);
        if (MonsterAI.StateOf(body) is { } ai)
        {
            ai.MaxHealth = health;
            ai.MoveFlags = MonsterAI.MonsterMove_Wander;
            // Whoever is dead stays dead: a wave has to end. The host's zombie comes back otherwise.
            ai.AlwaysRespawn = false;
            ai.NoRespawn = true;
        }
        body.NetName = monster.DisplayName;
        SmbState s = body.Smb();
        s.ClipGroup = group;
        if (monster.Has(M.Undead)) s.Traits |= TargetTraits.Undead;
        if (monster.Has(M.Metal)) s.Traits |= TargetTraits.Metal;
        if (monster.Has(M.ExplosionResistant)) s.Traits |= TargetTraits.ExplosionResistant;
        if (monster.Has(M.Boss)) s.Traits |= TargetTraits.Boss;
        if (monster.Has(M.Stationary)) s.Traits |= TargetTraits.Stationary;
        _living[body] = monster;
        return body;
    }

    public void Clear() => _living.Clear();

    private static string StandIn(WaveMonster monster)
        => monster.Has(M.Fly) ? monster.Has(M.Boss) ? "monster_demon1" : "monster_wizard"
        : monster.Has(M.Boss) || monster.Health >= 500f ? "monster_shambler"
        : monster.Health >= 180f ? "monster_ogre"
        : monster.Health < 50f && monster.NetName != "grunt" ? "monster_dog"
        : "monster_army";

    private Entity? Create(string className, Vector3 origin, float yaw)
    {
        Action<string> warn = world.Warn;
        // A class nobody knows is expected here, and reported once by the caller.
        world.Warn = static _ => { };
        try
        {
            return world.SpawnEntity(className, origin, new Vector3(0f, yaw, 0f), new Dictionary<string, string> { ["classname"] = className });
        }
        finally
        {
            world.Warn = warn;
        }
    }

    private void Forget()
    {
        foreach (Entity gone in _living.Keys.Where(static it => it.IsFreed).ToArray()) _living.Remove(gone);
    }
}
