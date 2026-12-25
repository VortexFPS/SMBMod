using SMBMod.Server.Gametypes;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;

namespace SMBMod.Server.Turrets;

/// <summary>What comes in a wave when the map does not say (<c>td_SetMonsters</c>), and what monsters drop.</summary>
public static class TowerDefenseWaves
{
    private const string Last = "3 knight 4 ogre 1 hknight 1 demon";

    /// <summary>By skill, then by wave from 1 to 7; later waves are like the seventh. Bars separate alternatives.</summary>
    private static readonly string[][] Lists =
    [
        [
            "15 grunt 2 enforcer|13 grunt 2 enforcer 2 knight", "1 ogre 3 knight|2 ogre", "2 ogre 1 hknight|4 enforcer 1 hknight",
            "1 shalrath", "2 ogre 1 hknight 4 wizard 1 demon", "1 shambler 1 demon", Last,
        ],
        [
            "12 grunt 2 enforcer 1 ogre", "1 hknight 2 ogre 4 knight", "8 grunt 2 enforcer", "8 grunt 2 enforcer",
            "8 grunt 4 wizard 1 jim 2 enforcer 1 bambler 1 demon", "2 shambler 2 demon", Last,
        ],
        [
            "12 grunt 2 enforcer 1 ogre", "1 ogre 3 knight", "8 grunt 2 enforcer", "8 grunt 2 enforcer",
            "12 grunt 8 wizard 2 jim 2 enforcer 1 shambler", "1 shambler 1 demon", "3 knight 5 ogre 3 hknight 2 demon",
        ],
        [
            "24 grunt 6 enforcer 3 axegrunt 2 ogre 1 bambler|10 knight 6 ogre 3 knight 2 hknight 1 hogremac|10 knight 2 hknight 1 demon 1 shambler"
                + "|10 knight 2 sam 6 enforcer 2 grunt 3 hogreham|5 knight 1 shambler 2 cacodemon 1 mutant",
            "1 ogre 3 knight 2 edie 1 minotaur", "1 juggernaut 2 minotaur 1 arachnofloyd 3 demon 1 tortoise 5 boil",
            "2 dfury 1 gug 1 biter 3 octa 2 wizard 2 gaunt 1 justice",
            "4 dknight 3 mutant 10 wizard 4 jim 3 bambler 1 amalgam 1 shambler 2 hogreham 1 hogremac 1 justice",
            "1 edie 2 mancubus 2 dknight 2 shalrath", "8 grunt 2 enforcer",
        ],
    ];

    /// <summary>One of the lists for this wave.</summary>
    public static string For(int skill, int wave)
    {
        string[] choices = Lists[Math.Clamp(skill, 0, 3)][Math.Clamp(wave, 1, 7) - 1].Split('|');
        return choices[Qc.RandomInt(choices.Length)];
    }

    /// <summary>Reads "12 grunt 2 enforcer"; names nobody knows are left out.</summary>
    public static List<(QuakeMonsterDef Monster, int Count)> Parse(string list)
    {
        List<(QuakeMonsterDef, int)> found = [];
        string[] words = list.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        for (int i = 0; i + 1 < words.Length; i += 2)
            if (int.TryParse(words[i], out int count) && count > 0 && WaveMonsters.Find(words[i + 1]) is { } monster) found.Add((monster, count));
        return found;
    }

    /// <summary><c>td_GetLoot</c>: the class name of an item, or of a weapon.</summary>
    public static string Loot(int wave)
    {
        List<(string, float)> choices =
        [
            ("shells", 2.5f), ("nails", 4f), ("rockets", 2.5f), ("cells", 2.5f), ("lava_nails", 2.5f), ("multi_rockets", 2.5f), ("plasma", 2.5f), ("drills", 2.5f),
            ("item_armor1", 0.5f), ("item_armor2", 0.5f), ("item_health_rotten", 1.5f), ("item_health", 1f), ("item_health_mega", 0.5f),
        ];
        if (wave >= 3) choices.Add(("item_armorInv", 0.5f));
        if (wave >= 5) choices.AddRange([("item_armor_mage", 0.5f), ("item_armor_tech", 0.5f), ("item_armor_heavy", 0.5f)]);
        int best = Math.Clamp(wave, 2, 9);
        foreach (QuakeWeaponDef def in QuakeWeapons.All)
        {
            if (def.Impulse <= 0 || def.Impulse > best || def.Impulse == 1 && wave < 5 || def.ClassNames.Length == 0) continue;
            if (def.Has(QuakeWeaponFlags.Rogue) || def.Has(QuakeWeaponFlags.Champion)) continue;
            if (def.Id is QuakeWeaponId.Ball or QuakeWeaponId.BerserkerFists or QuakeWeaponId.Axe or QuakeWeaponId.Shotgun or QuakeWeaponId.Driller
                or QuakeWeaponId.Cannon or QuakeWeaponId.Invoker) continue;
            choices.Add((def.ClassNames[0], def.Has(QuakeWeaponFlags.Melee) || def.Has(QuakeWeaponFlags.Music) ? 0.5f : 1f));
        }
        return Waves.Weighted(choices);
    }

    /// <summary>What a pack of ammunition holds; none for anything else.</summary>
    public static (QuakeAmmo Kind, float Amount) Ammo(string loot) => loot switch
    {
        "shells" => (QuakeAmmo.Shells, 20f), "nails" => (QuakeAmmo.Nails, 50f), "rockets" => (QuakeAmmo.Rockets, 10f), "cells" => (QuakeAmmo.Cells, 20f),
        "lava_nails" => (QuakeAmmo.LavaNails, 50f), "multi_rockets" => (QuakeAmmo.MultiRockets, 10f), "plasma" => (QuakeAmmo.Plasma, 20f),
        "drills" => (QuakeAmmo.Drills, 10f), _ => (QuakeAmmo.None, 0f),
    };
}
