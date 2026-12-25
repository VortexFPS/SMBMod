namespace SMBMod.Shared.Catalogs;

/// <summary>Every item, pickup, powerup, key and rune a map or the game can place.</summary>
public enum QuakeItemId : byte
{
    None = 0,
    Health,
    HealthRotten,
    MegaHealth,
    ArmorGreen,
    ArmorYellow,
    ArmorRed,
    ArmorMage,
    ArmorTech,
    ArmorHeavy,
    Shells,
    Nails,
    Rockets,
    Cells,
    LavaNails,
    MultiRockets,
    PlasmaCells,
    Drills,
    LegacyAmmo,
    SilverKey,
    GoldKey,
    PlatinumKey,
    Sigil,
    Invulnerability,
    Biosuit,
    Invisibility,
    Quad,
    FieldGenerator,
    PowerShield,
    AntigravBelt,
    Wetsuit,
    EmpathyShields,
    JumpBoots,
    DoubleJumpBoots,
    SharpShooter,
    Vampirism,
    Berserk,
    HornOfConjuring,
    VengeanceSphere,
    Revival,
    Trifecta,
    RandomPowerup,
    ArmorLaserSystem,
    Backpack,
    BonusPoint,
}

public enum QuakeItemKind : byte
{
    Health, Armor, Ammo, Key, Sigil, Powerup, Random, Passive, Backpack, Bonus,
}

/// <summary>The six armours, with the strength (share of the damage taken) in <see cref="QuakeItems.ArmorStrength"/>.</summary>
public enum QuakeArmor : byte
{
    None, Green, Yellow, Red, Mage, Tech, Heavy,
}

/// <param name="ClassName">The map entity classname.</param>
/// <param name="Aliases">Other classnames that spawn the same item.</param>
/// <param name="Amount">Health, armour value or ammo given; powerups: seconds; keys: the item bit.</param>
/// <param name="BigModel">Ammo: the model of the large box (spawnflag 1).</param>
/// <param name="Effect">Powerups: the status effect the item applies.</param>
public sealed record QuakeItemDef(
    QuakeItemId Id, string ClassName, string[] Aliases, QuakeItemKind Kind, string Name, string Model, string Sound, float Amount,
    float MinX, float MinY, float MinZ, float MaxX, float MaxY, float MaxZ,
    QuakeAmmo Ammo = QuakeAmmo.None, string BigModel = "", float BigAmount = 0f, QuakeArmor Armor = QuakeArmor.None, int Skin = 0,
    QuakeStatusEffectId Effect = QuakeStatusEffectId.None);

public static class QuakeItems
{
    private static readonly QuakeItemDef[] Entries =
    [
        new(QuakeItemId.Health, "item_health", ["medikit"], QuakeItemKind.Health, "health", "maps/b_bh25.bsp", "items/health1.wav", 25f, 0f, 0f, 0f, 32f, 32f, 56f),
        new(QuakeItemId.HealthRotten, "item_health_rotten", ["stimpack", "health_bonus"], QuakeItemKind.Health, "rotten health", "maps/b_bh10.bsp", "items/r_item1.wav", 15f, 0f, 0f, 0f, 32f, 32f, 56f),
        new(QuakeItemId.MegaHealth, "item_health_mega", ["soulsphere"], QuakeItemKind.Health, "megahealth", "maps/b_bh100.bsp", "items/r_item2.wav", 100f, 0f, 0f, 0f, 32f, 32f, 56f),
        new(QuakeItemId.ArmorGreen, "item_armor1", ["item_armor_light"], QuakeItemKind.Armor, "green armor", "progs/armor.mdl", "items/armor1.wav", 100f, -16f, -16f, 0f, 16f, 16f, 56f, Armor: QuakeArmor.Green),
        new(QuakeItemId.ArmorYellow, "item_armor2", ["green_armor"], QuakeItemKind.Armor, "yellow armor", "progs/armor.mdl", "items/armor1.wav", 150f, -16f, -16f, 0f, 16f, 16f, 56f, Armor: QuakeArmor.Yellow, Skin: 1),
        new(QuakeItemId.ArmorRed, "item_armorInv", [], QuakeItemKind.Armor, "red armor", "progs/armor.mdl", "items/armor1.wav", 200f, -16f, -16f, 0f, 16f, 16f, 56f, Armor: QuakeArmor.Red, Skin: 2),
        new(QuakeItemId.ArmorMage, "item_armor_mage", [], QuakeItemKind.Armor, "mage armor", "progs/armor_mage.mdl", "items/armor_mage.wav", 200f, -16f, -16f, 0f, 16f, 16f, 56f, Armor: QuakeArmor.Mage),
        new(QuakeItemId.ArmorTech, "item_armor_tech", [], QuakeItemKind.Armor, "tech armor", "progs/armor_tech.mdl", "items/armor_tech.wav", 200f, -16f, -16f, 0f, 16f, 16f, 56f, Armor: QuakeArmor.Tech),
        new(QuakeItemId.ArmorHeavy, "item_armor_heavy", [], QuakeItemKind.Armor, "heavy armor", "progs/item_armor_heavy.mdl", "items/armor_heavy.wav", 250f, -16f, -16f, 0f, 16f, 16f, 56f, Armor: QuakeArmor.Heavy),
        new(QuakeItemId.Shells, "item_shells", ["item_armor_shard"], QuakeItemKind.Ammo, "shells", "maps/b_shell1.bsp", "weapons/lock4.wav", 20f, 0f, 0f, 0f, 32f, 32f, 56f, Ammo: QuakeAmmo.Shells, BigModel: "maps/b_shell0.bsp", BigAmount: 40f),
        new(QuakeItemId.Nails, "item_spikes", [], QuakeItemKind.Ammo, "nails", "maps/b_nail1.bsp", "weapons/lock4.wav", 25f, 0f, 0f, 0f, 32f, 32f, 56f, Ammo: QuakeAmmo.Nails, BigModel: "maps/b_nail0.bsp", BigAmount: 50f),
        new(QuakeItemId.Rockets, "item_rockets", [], QuakeItemKind.Ammo, "rockets", "maps/b_rock0.bsp", "weapons/lock4.wav", 5f, 0f, 0f, 0f, 32f, 32f, 56f, Ammo: QuakeAmmo.Rockets, BigModel: "maps/b_rock1.bsp", BigAmount: 10f),
        new(QuakeItemId.Cells, "item_cells", [], QuakeItemKind.Ammo, "cells", "maps/b_batt0.bsp", "weapons/lock4.wav", 6f, 0f, 0f, 0f, 32f, 32f, 56f, Ammo: QuakeAmmo.Cells, BigModel: "maps/b_batt1.bsp", BigAmount: 12f),
        new(QuakeItemId.LavaNails, "item_lava_spikes", [], QuakeItemKind.Ammo, "lava nails", "maps/b_lnail0.bsp", "weapons/lock4.wav", 25f, 0f, 0f, 0f, 32f, 32f, 56f, Ammo: QuakeAmmo.LavaNails, BigModel: "maps/b_lnail1.bsp", BigAmount: 50f),
        new(QuakeItemId.MultiRockets, "item_multi_rockets", [], QuakeItemKind.Ammo, "multi rockets", "maps/b_mrock0.bsp", "weapons/lock4.wav", 5f, 0f, 0f, 0f, 32f, 32f, 56f, Ammo: QuakeAmmo.MultiRockets, BigModel: "maps/b_mrock1.bsp", BigAmount: 10f),
        new(QuakeItemId.PlasmaCells, "item_plasma", [], QuakeItemKind.Ammo, "plasma", "maps/b_plas0.bsp", "weapons/lock4.wav", 6f, 0f, 0f, 0f, 32f, 32f, 56f, Ammo: QuakeAmmo.Plasma, BigModel: "maps/b_plas1.bsp", BigAmount: 12f),
        new(QuakeItemId.Drills, "item_drills", [], QuakeItemKind.Ammo, "drills", "progs/m_drill1.mdl", "weapons/lock4.wav", 5f, 0f, 0f, 0f, 32f, 32f, 56f, Ammo: QuakeAmmo.Drills, BigModel: "progs/m_drill2.mdl", BigAmount: 10f),
        new(QuakeItemId.LegacyAmmo, "item_weapon", [], QuakeItemKind.Ammo, "ammo", "maps/b_shell0.bsp", "", 20f, 0f, 0f, 0f, 32f, 32f, 56f),
        new(QuakeItemId.SilverKey, "item_key1", ["red_item_keycard", "blue_item_keycard"], QuakeItemKind.Key, "silver key", "progs/w_s_key.mdl", "misc/medkey.wav", 256f, -16f, -16f, -24f, 16f, 16f, 32f),
        new(QuakeItemId.GoldKey, "item_key2", ["yellow_item_keycard"], QuakeItemKind.Key, "gold key", "progs/w_g_key.mdl", "misc/medkey.wav", 512f, -16f, -16f, -24f, 16f, 16f, 32f),
        new(QuakeItemId.PlatinumKey, "item_key3", [], QuakeItemKind.Key, "platinum key", "progs/w_p_key.mdl", "misc/medkey.wav", 32768f, -16f, -16f, -24f, 16f, 16f, 32f),
        new(QuakeItemId.Sigil, "item_sigil", [], QuakeItemKind.Sigil, "rune", "progs/end1.mdl", "misc/runekey.wav", 1f, -16f, -16f, -24f, 16f, 16f, 32f),
        new(QuakeItemId.Invulnerability, "item_artifact_invulnerability", [], QuakeItemKind.Powerup, "Pentagram of Protection", "progs/invulner.mdl", "items/protect.wav", 30f, -16f, -16f, -24f, 16f, 16f, 32f, Effect: QuakeStatusEffectId.Invulnerability),
        new(QuakeItemId.Biosuit, "item_artifact_envirosuit", [], QuakeItemKind.Powerup, "Biosuit", "progs/suit.mdl", "items/suit.wav", 30f, -16f, -16f, -24f, 16f, 16f, 32f, Effect: QuakeStatusEffectId.Biosuit),
        new(QuakeItemId.Invisibility, "item_artifact_invisibility", [], QuakeItemKind.Powerup, "Ring of Shadows", "progs/invisibl.mdl", "items/inv1.wav", 30f, -16f, -16f, -24f, 16f, 16f, 32f, Effect: QuakeStatusEffectId.Invisibility),
        new(QuakeItemId.Quad, "item_artifact_super_damage", [], QuakeItemKind.Powerup, "Quad Damage", "progs/quaddama.mdl", "items/damage.wav", 30f, -16f, -16f, -24f, 16f, 16f, 32f, Effect: QuakeStatusEffectId.Quad),
        new(QuakeItemId.FieldGenerator, "item_artifact_field_generator", [], QuakeItemKind.Powerup, "Force Field Generator", "progs/fieldgen.mdl", "weapons/field/genactiv.wav", 30f, -16f, -16f, -24f, 16f, 16f, 32f, Effect: QuakeStatusEffectId.FieldGen),
        new(QuakeItemId.PowerShield, "item_powerup_shield", [], QuakeItemKind.Powerup, "Power Shield", "progs/shield.mdl", "shield/pickup.wav", 30f, -16f, -16f, -24f, 16f, 16f, 32f, Effect: QuakeStatusEffectId.PowerShield),
        new(QuakeItemId.AntigravBelt, "item_powerup_belt", [], QuakeItemKind.Powerup, "Anti-Grav Belt", "progs/beltup.mdl", "belt/pickup.wav", 45f, -16f, -16f, -24f, 16f, 16f, 32f, Effect: QuakeStatusEffectId.Antigrav),
        new(QuakeItemId.Wetsuit, "item_artifact_wetsuit", [], QuakeItemKind.Powerup, "Wetsuit", "progs/wetsuit.mdl", "misc/weton.wav", 30f, -16f, -16f, -24f, 16f, 16f, 32f, Effect: QuakeStatusEffectId.Wetsuit),
        new(QuakeItemId.EmpathyShields, "item_artifact_empathy_shields", [], QuakeItemKind.Powerup, "Empathy Shields", "progs/empathy.mdl", "hipitems/empathy.wav", 30f, -16f, -16f, 0f, 16f, 16f, 32f, Effect: QuakeStatusEffectId.EmpathyShields),
        new(QuakeItemId.JumpBoots, "item_jboots", [], QuakeItemKind.Powerup, "Jump Boots", "progs/jumpblue.mdl", "items/jboots_got_timed.wav", 30f, -16f, -16f, 0f, 16f, 16f, 32f, Effect: QuakeStatusEffectId.JumpBoots),
        new(QuakeItemId.DoubleJumpBoots, "item_jboots_timed", [], QuakeItemKind.Powerup, "Double Jump Boots", "progs/jumpgold.mdl", "items/jboots_got_timed.wav", 666f, -16f, -16f, 0f, 16f, 16f, 32f, Effect: QuakeStatusEffectId.DoubleJumpBoots),
        new(QuakeItemId.SharpShooter, "item_artifact_sharp_shooter", [], QuakeItemKind.Powerup, "Sharp Shooter", "progs/artifact_sharp.mdl", "items/sharp.wav", 30f, -16f, -16f, -24f, 16f, 16f, 32f, Effect: QuakeStatusEffectId.SharpShooter),
        new(QuakeItemId.Vampirism, "item_artifact_vampirism", [], QuakeItemKind.Powerup, "Vampiric Blood", "progs/item_vamp.mdl", "items/vampstart.wav", 60f, -16f, -16f, -24f, 16f, 16f, 32f, Effect: QuakeStatusEffectId.Vampirism),
        new(QuakeItemId.Berserk, "item_artifact_berserk", [], QuakeItemKind.Powerup, "Berserk", "progs/item_berserk.mdl", "items/berserk_pickup.wav", 30f, -16f, -16f, -24f, 16f, 16f, 32f, Effect: QuakeStatusEffectId.Berserk),
        new(QuakeItemId.HornOfConjuring, "item_hornofconjuring", [], QuakeItemKind.Powerup, "Horn of Conjuring", "progs/horn.mdl", "hipitems/horn.wav", 0f, -16f, -16f, 0f, 16f, 16f, 32f),
        new(QuakeItemId.VengeanceSphere, "item_sphere", [], QuakeItemKind.Powerup, "Vengeance Sphere", "progs/sphere.mdl", "sphere/sphere.wav", 30f, -8f, -8f, -8f, 8f, 8f, 8f),
        new(QuakeItemId.Revival, "item_revival", [], QuakeItemKind.Powerup, "Revival", "progs/revival.mdl", "items/revival.wav", 0f, -16f, -16f, 0f, 16f, 16f, 32f),
        new(QuakeItemId.Trifecta, "item_artifact_trifecta", [], QuakeItemKind.Random, "Trifecta", "", "", 0f, -16f, -16f, -24f, 16f, 16f, 32f),
        new(QuakeItemId.RandomPowerup, "item_random_powerup", [], QuakeItemKind.Random, "Powerup", "", "", 0f, -16f, -16f, -24f, 16f, 16f, 32f),
        new(QuakeItemId.ArmorLaserSystem, "weapon_rifle", [], QuakeItemKind.Passive, "Armor Laser System", "progs/g_tek.mdl", "weapons/pulse/install.wav", 24f, -16f, -16f, 0f, 16f, 16f, 56f),
        new(QuakeItemId.Backpack, "item_backpack", ["doombackpack"], QuakeItemKind.Backpack, "backpack", "progs/backpack.mdl", "weapons/lock4.wav", 0f, -16f, -16f, 0f, 16f, 16f, 56f),
        new(QuakeItemId.BonusPoint, "item_bonus", [], QuakeItemKind.Bonus, "Bonus Point", "progs/bonus2.mdl", "whoosh.wav", 1f, -16f, -16f, -24f, 16f, 16f, 24f),
    ];

    public static ReadOnlySpan<QuakeItemDef> All => Entries;

    public static QuakeItemDef Get(QuakeItemId id) => Entries[(int)id - 1];

    /// <summary>The item a map classname spawns, or null.</summary>
    public static QuakeItemDef? Find(string className)
    {
        foreach (QuakeItemDef def in Entries)
            if (def.ClassName.Equals(className, StringComparison.OrdinalIgnoreCase)
                || Array.Exists(def.Aliases, a => a.Equals(className, StringComparison.OrdinalIgnoreCase)))
                return def;
        return null;
    }

    public static float ArmorStrength(QuakeArmor armor) => armor switch
    {
        QuakeArmor.Green => 0.3f,
        QuakeArmor.Yellow => 0.5f,
        QuakeArmor.Red => 0.8f,
        QuakeArmor.Mage => 0.6f,
        QuakeArmor.Tech => 0.7f,
        QuakeArmor.Heavy => 1f,
        _ => 0f,
    };

    public static float ArmorValue(QuakeArmor armor) => armor switch
    {
        QuakeArmor.Green => 100f,
        QuakeArmor.Yellow => 150f,
        QuakeArmor.Red or QuakeArmor.Mage or QuakeArmor.Tech => 200f,
        QuakeArmor.Heavy => 250f,
        _ => 0f,
    };

    /// <summary>How much of an ammo type a player carries; the Ammo Pouch doubles it.</summary>
    public static float AmmoLimit(QuakeAmmo ammo, bool pouch = false)
    {
        float limit = ammo is QuakeAmmo.Nails or QuakeAmmo.LavaNails ? 200f : ammo == QuakeAmmo.None ? 0f : 100f;
        return pouch ? limit * 2f : limit;
    }
}
