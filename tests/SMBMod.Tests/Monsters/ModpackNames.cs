namespace SMBMod.Tests.Monsters;

/// <summary>Names read from the QuakeC sources of the modpack, to compare with what the mod knows.</summary>
internal static class ModpackNames
{
    /// <summary>Every <c>CLASS(name, Monster)</c> in <c>common/monsters/monster/</c>.</summary>
    internal static readonly string[] Monsters =
    [
        "Amalgam", "Arachnofloyd", "Armagon", "AxeGrunt", "Bambler", "Bee", "Bender", "Biter", "Blaze", "Blister", "Blud", "BogLord",
        "Boil", "Brain", "BrainCreeper", "Breeze", "BulletKin", "Cacodemon", "Centroid", "CheddarGoblin", "Chicken", "Chthon", "Cook",
        "Creeper", "Cthulhu", "Dalek", "DarkKnight", "Decoy", "DemonEye", "Destroyer", "Devourer", "Dragon", "Drole", "EaterOfWorlds",
        "EaterPart", "Edie", "Eel", "Eidolon", "Elf", "Empress", "Enderman", "Endermite", "Enforcer", "EyeOfCthulhu", "Fiend", "Floyd",
        "FuryKnight", "Gargoyle", "Gaunt", "Ghast", "Goatling", "GolemHead", "Goroth", "Gremlin", "Grenling", "Grunt", "Guardian", "Gug",
        "HammerOgre", "HellKnight", "IceGolem", "IceQueen", "Ithagnal", "Jim", "Judicator", "Juggernaut", "JungleGolem", "Justice",
        "KamikazeGrunt", "Kangaroo", "KingSlime", "Kiwi", "Knight", "LavaMan", "Legond", "LightningEnforcer", "LostSoul", "MCGoat",
        "MCGuardian", "MCSlime", "MCSpider", "MCZombie", "MaceOgre", "MagmaCube", "Mancubus", "Minotaur", "MourningWood", "Mummy",
        "Mutant", "Norb", "Octa", "Ogre", "Overlord", "Phantom", "PhantomSwordsman", "Piglin", "Plantera", "Probe", "Pumpking", "PvZombie",
        "PvZombieBalloon", "PvZombieYeti", "QueenBee", "Raindeer", "RedstoneCube", "RedstoneMonstrosity", "Retinazer", "Rotfish",
        "Rottweiler", "Sam", "Santa", "Scrag", "Shambler", "Shub", "Shulker", "Skaarj", "Skeleton", "Skeletron", "SkeletronPrime",
        "SkullWizard", "Slime", "Snowman", "Spawn", "Spazmatism", "SpiderDroid", "Squeak", "SuperChicken", "Swarmer", "Tentacle", "Thomas",
        "Tortoise", "TrueDevourer", "Twins", "Vampire", "Vex", "Vindicator", "Volkerh", "Vore", "Voreling", "Warden", "Wither",
        "WitherSkeleton", "Wrath", "Zerstorer", "Zombie",
    ];

    /// <summary>Every <c>spawnfunc(name)</c> in <c>common/monsters/</c>, <c>server/monsters/</c> and <c>common/waypoints/</c>.</summary>
    internal static readonly string[] MapClassnames =
    [
        "dragon_corner", "event_lightning", "info_overlord_destination", "info_skullwiz_destination", "legond_teledes", "monster_acolyte",
        "monster_amalgam", "monster_arachnofloyd", "monster_archer", "monster_archer_lord", "monster_armagon", "monster_army",
        "monster_army_axe", "monster_army_pistol", "monster_army_rocket", "monster_ax", "monster_axegrunt", "monster_axeman",
        "monster_bambler", "monster_banshee", "monster_baron", "monster_bee", "monster_bender", "monster_biter", "monster_blaze",
        "monster_blud", "monster_bob", "monster_boglord", "monster_boil", "monster_boss", "monster_brain", "monster_breeze",
        "monster_bulletkin", "monster_cacodemon", "monster_centurion", "monster_cheddar_goblin", "monster_chicken", "monster_cook",
        "monster_creeper", "monster_cthulhu", "monster_cyberdemon", "monster_dalek", "monster_decoy", "monster_demon1",
        "monster_demon_eye", "monster_destroyer", "monster_devourer", "monster_dfury", "monster_dknight", "monster_dog", "monster_dragon",
        "monster_dreadnaught", "monster_drole", "monster_drone", "monster_edie", "monster_eel", "monster_eidolon",
        "monster_eidolon_wavetrig", "monster_empress", "monster_enderman", "monster_endermite", "monster_enforcer", "monster_eoc",
        "monster_eow", "monster_fiend", "monster_firetopboss", "monster_fish", "monster_floyd", "monster_flyer", "monster_fragwiz",
        "monster_freddie", "monster_frogman", "monster_gargoyle", "monster_gaunt", "monster_ghast", "monster_goat", "monster_goatling",
        "monster_golem", "monster_goroth", "monster_gremlin", "monster_gren", "monster_grenling", "monster_gug", "monster_headless",
        "monster_hell_knight", "monster_hogre", "monster_hogreham", "monster_hogremac", "monster_hunter", "monster_ice_queen",
        "monster_icegolem", "monster_icegolem_wavetrig", "monster_imp", "monster_imp_fire", "monster_imp_ice", "monster_imp_lord",
        "monster_ithagnal", "monster_jim", "monster_judicator", "monster_juggernaut", "monster_juggernaut2", "monster_jungle_golem",
        "monster_justice", "monster_kamikaze", "monster_kangaroo", "monster_king_slime", "monster_kiwi", "monster_knight",
        "monster_lava_man", "monster_legond", "monster_lenforcer", "monster_lostsoul", "monster_magmacube", "monster_mancubus",
        "monster_mcguardian", "monster_mcslime", "monster_mcspider", "monster_mczombie", "monster_me", "monster_meatwad",
        "monster_minotaur", "monster_morph", "monster_mourning_wood", "monster_mummy", "monster_mutant", "monster_nailgrunt",
        "monster_necromancer", "monster_nemesant", "monster_newone", "monster_nuker", "monster_nukermad", "monster_octa", "monster_ogre",
        "monster_ogre_marksman", "monster_ogreb", "monster_oldone", "monster_orb", "monster_phantom", "monster_piglin", "monster_pinky",
        "monster_plane", "monster_plantera", "monster_polyp", "monster_pumpking", "monster_pvzombie", "monster_pvzombie_balloon",
        "monster_pvzombie_yeti", "monster_queen_bee", "monster_ranger", "monster_redstone_cube", "monster_redstone_monstrosity",
        "monster_rider", "monster_sam", "monster_scourge", "monster_shalrath", "monster_shambler", "monster_shotgunguy",
        "monster_shuffler", "monster_shulker", "monster_skaarj", "monster_skeleton", "monster_skeletron", "monster_skeletron_prime",
        "monster_skull_wizard_boss", "monster_skull_wizard_lord", "monster_skullwiz", "monster_slime", "monster_snapper",
        "monster_sorcerer", "monster_sorceror", "monster_spawn", "monster_spider", "monster_spiderbot", "monster_spikemine",
        "monster_sploder", "monster_squeak", "monster_super_chicken", "monster_super_enforcer", "monster_super_wrath", "monster_swarmer",
        "monster_sword", "monster_tarbaby", "monster_tentacle", "monster_thomas", "monster_thug", "monster_tormentor", "monster_tortoise",
        "monster_trogboss", "monster_troglodyte", "monster_turret", "monster_twins", "monster_vampire", "monster_vex",
        "monster_vindicator", "monster_volkerh", "monster_vomit", "monster_vomitus", "monster_voreling", "monster_warden",
        "monster_warlock", "monster_wither", "monster_wither_skeleton", "monster_wizard", "monster_wrath", "monster_x", "monster_xmas_elf",
        "monster_xmas_raindeer", "monster_xmas_santa", "monster_xmas_snowman", "monster_yakman", "monster_zer", "monster_zombie",
        "monster_zombie2", "monster_zombieman", "path_angry", "path_corner", "path_follow", "path_follow2", "target_cancelpause",
        "target_switchpath", "trigger_change_path", "trigger_dragon",
    ];
}
