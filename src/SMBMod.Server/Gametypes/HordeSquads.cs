using F = SMBMod.Server.Gametypes.HordeSquadFlags;

namespace SMBMod.Server.Gametypes;

/// <summary>Which spawn points a squad uses (<c>HORDE_SQUAD_TYPE_*</c>).</summary>
public enum HordeSpawnKind : byte { Normal, Ranged, Flying, Boss }

/// <summary>When a squad may come (the spawnflags of <c>info_horde_squad</c>).</summary>
[Flags]
public enum HordeSquadFlags
{
    None = 0,
    Fodder = 1,
    /// <summary>Only in army waves, and nothing else comes in those.</summary>
    Army = 2,
    Elite = 4, Boss = 8,
    /// <summary>Only on easy and normal skill.</summary>
    Easy = 16,
    /// <summary>Only on nightmare.</summary>
    Hard = 32,
    /// <summary>Only in the last wave of a cycle.</summary>
    FinalBoss = 64,
}

/// <summary>Monsters that arrive together, as "count name" pairs.</summary>
public sealed record HordeSquad(string Monsters, HordeSpawnKind Kind, HordeSquadFlags Flags);

public static class HordeSquads
{
    /// <summary>What comes when the map has no squads of its own (<c>Horde_SetupSquads</c>).</summary>
    public static IReadOnlyList<HordeSquad> Defaults { get; } =
    [
        new("1 dog", HordeSpawnKind.Normal, F.Army | F.Fodder | F.Easy),
        new("2 grunt", HordeSpawnKind.Normal, F.Army | F.Fodder | F.Easy),
        new("3 grunt", HordeSpawnKind.Normal, F.Army | F.Fodder),
        new("2 grunt 1 dog", HordeSpawnKind.Normal, F.Army | F.Fodder),
        new("2 dog", HordeSpawnKind.Normal, F.Army | F.Fodder),
        new("1 enforcer", HordeSpawnKind.Ranged, F.Army | F.Fodder),
        new("1 axegrunt", HordeSpawnKind.Normal, F.Army | F.Fodder),
        new("1 kamikaze", HordeSpawnKind.Normal, F.Army | F.Fodder),
        new("1 gremlin", HordeSpawnKind.Normal, F.Army | F.Fodder),
        new("1 cheddar_goblin", HordeSpawnKind.Normal, F.Army | F.Fodder),
        new("1 bulletkin", HordeSpawnKind.Ranged, F.Army | F.Fodder),
        new("1 jim", HordeSpawnKind.Flying, F.Army | F.Fodder),
        new("2 enforcer", HordeSpawnKind.Ranged, F.Army | F.Elite),
        new("1 hogreham", HordeSpawnKind.Normal, F.Army | F.Elite),
        new("1 hogremac", HordeSpawnKind.Normal, F.Army | F.Elite),
        new("1 ogre", HordeSpawnKind.Ranged, F.Army | F.Elite),
        new("1 mancubus", HordeSpawnKind.Ranged, F.Army | F.Elite),
        new("1 scourge", HordeSpawnKind.Ranged, F.Army | F.Elite),
        new("1 sword", HordeSpawnKind.Normal, F.Army | F.Elite),
        new("1 lenforcer", HordeSpawnKind.Ranged, F.Army | F.Elite),
        new("1 cook", HordeSpawnKind.Normal, F.Army | F.Elite),
        new("1 boil", HordeSpawnKind.Normal, F.Army | F.Elite),
        new("1 floyd", HordeSpawnKind.Ranged, F.Army | F.Elite),
        new("1 edie", HordeSpawnKind.Ranged, F.Army | F.Elite),
        new("1 bender", HordeSpawnKind.Ranged, F.Army | F.Elite),
        new("1 skaarj", HordeSpawnKind.Ranged, F.Army | F.Elite),
        new("1 dalek", HordeSpawnKind.Ranged, F.Army | F.Elite),
        new("1 arachnofloyd", HordeSpawnKind.Ranged, F.Army | F.Elite),
        new("1 norb", HordeSpawnKind.Ranged, F.Army | F.Elite),
        new("2 knight", HordeSpawnKind.Normal, F.Fodder),
        new("2 zombie", HordeSpawnKind.Normal, F.Fodder),
        new("1 wizard", HordeSpawnKind.Flying, F.Fodder),
        new("1 hknight", HordeSpawnKind.Normal, F.Elite | F.Easy),
        new("1 dfury", HordeSpawnKind.Normal, F.Elite | F.Easy),
        new("2 wizard", HordeSpawnKind.Flying, F.Elite | F.Easy),
        new("1 gargoyle", HordeSpawnKind.Flying, F.Elite | F.Easy),
        new("1 octa", HordeSpawnKind.Flying, F.Elite | F.Easy),
        new("1 gaunt", HordeSpawnKind.Flying, F.Elite | F.Easy),
        new("2 demon_eye", HordeSpawnKind.Flying, F.Elite | F.Easy),
        new("2 knight 1 dknight", HordeSpawnKind.Normal, F.Elite | F.Hard),
        new("2 knight 1 justice", HordeSpawnKind.Normal, F.Elite | F.Hard),
        new("2 grenling", HordeSpawnKind.Flying, F.Elite | F.Hard),
        new("2 cacodemon", HordeSpawnKind.Flying, F.Elite | F.Hard),
        new("2 hknight", HordeSpawnKind.Normal, F.Elite),
        new("2 dfury", HordeSpawnKind.Normal, F.Elite),
        new("2 knight 1 hknight", HordeSpawnKind.Normal, F.Elite),
        new("2 knight 1 dfury", HordeSpawnKind.Normal, F.Elite),
        new("1 hogreham", HordeSpawnKind.Normal, F.Elite),
        new("1 hogremac", HordeSpawnKind.Normal, F.Elite),
        new("1 ogre", HordeSpawnKind.Ranged, F.Elite),
        new("1 mancubus", HordeSpawnKind.Ranged, F.Elite),
        new("3 wizard", HordeSpawnKind.Flying, F.Elite),
        new("1 cacodemon", HordeSpawnKind.Flying, F.Elite),
        new("2 demon_eye", HordeSpawnKind.Flying, F.Elite),
        new("2 gargoyle", HordeSpawnKind.Flying, F.Elite),
        new("2 gaunt", HordeSpawnKind.Flying, F.Elite),
        new("2 octa", HordeSpawnKind.Flying, F.Elite),
        new("1 wrath", HordeSpawnKind.Normal, F.Elite),
        new("1 dknight", HordeSpawnKind.Normal, F.Elite),
        new("1 mutant", HordeSpawnKind.Normal, F.Elite),
        new("1 cook", HordeSpawnKind.Ranged, F.Elite),
        new("1 bambler", HordeSpawnKind.Normal, F.Elite),
        new("2 kangaroo", HordeSpawnKind.Normal, F.Elite),
        new("1 drole", HordeSpawnKind.Normal, F.Elite),
        new("1 skullwiz", HordeSpawnKind.Normal, F.Elite),
        new("1 justice", HordeSpawnKind.Normal, F.Elite),
        new("1 biter", HordeSpawnKind.Normal, F.Elite),
        new("1 demon", HordeSpawnKind.Normal, F.Boss | F.Easy),
        new("1 sam", HordeSpawnKind.Normal, F.Boss | F.Easy),
        new("1 arachnofloyd", HordeSpawnKind.Normal, F.Boss | F.Easy),
        new("2 shambler", HordeSpawnKind.Normal, F.Boss | F.Hard),
        new("2 minotaur", HordeSpawnKind.Normal, F.Boss | F.Hard),
        new("1 juggernaut", HordeSpawnKind.Boss, F.Boss | F.Hard),
        new("1 gug", HordeSpawnKind.Boss, F.Boss | F.Hard),
        new("1 shambler", HordeSpawnKind.Boss, F.Boss),
        new("1 minotaur", HordeSpawnKind.Boss, F.Boss),
        new("1 tortoise", HordeSpawnKind.Normal, F.Boss),
        new("2 demon", HordeSpawnKind.Normal, F.Boss),
        new("1 arachnofloyd", HordeSpawnKind.Normal, F.Boss),
        new("1 shalrath", HordeSpawnKind.Boss, F.Boss),
        new("2 wrath", HordeSpawnKind.Boss, F.Boss),
        new("2 grenling", HordeSpawnKind.Flying, F.Boss),
        new("1 demon 1 mutant", HordeSpawnKind.Normal, F.Boss),
        new("1 floyd 1 sam", HordeSpawnKind.Normal, F.Boss),
        new("2 grunt 1 arachnofloyd", HordeSpawnKind.Normal, F.Boss),
        new("2 grunt 1 norb", HordeSpawnKind.Normal, F.Boss),
        new("2 bulletkin", HordeSpawnKind.Normal, F.Boss),
        new("2 bambler", HordeSpawnKind.Boss, F.Boss),
        new("1 mutant 1 drole", HordeSpawnKind.Boss, F.Boss),
        new("1 justice 1 hknight", HordeSpawnKind.Boss, F.Boss),
        new("1 thomas", HordeSpawnKind.Boss, F.FinalBoss),
        new("1 super_chicken", HordeSpawnKind.Boss, F.FinalBoss),
        new("1 guardian", HordeSpawnKind.Boss, F.FinalBoss),
        new("1 legond", HordeSpawnKind.Boss, F.FinalBoss),
        new("1 overlord", HordeSpawnKind.Boss, F.FinalBoss),
        new("1 goroth", HordeSpawnKind.Boss, F.FinalBoss),
        new("1 blud", HordeSpawnKind.Boss, F.FinalBoss),
        new("1 eidolon", HordeSpawnKind.Boss, F.FinalBoss),
        new("1 armagon", HordeSpawnKind.Boss, F.FinalBoss),
        new("1 judicator", HordeSpawnKind.Boss, F.FinalBoss),
        new("1 boglord", HordeSpawnKind.Boss, F.FinalBoss),
        new("1 ithagnal", HordeSpawnKind.Boss, F.FinalBoss),
        new("1 icegolem", HordeSpawnKind.Boss, F.FinalBoss),
        new("1 cthulhu", HordeSpawnKind.Boss, F.FinalBoss),
        new("1 king_slime", HordeSpawnKind.Boss, F.FinalBoss),
        new("1 mourning_wood", HordeSpawnKind.Boss, F.FinalBoss),
        new("1 jungle_golem", HordeSpawnKind.Boss, F.FinalBoss),
        new("1 zerstorer", HordeSpawnKind.Boss, F.FinalBoss),
        new("1 volkerh", HordeSpawnKind.Flying, F.FinalBoss),
        new("1 eoc", HordeSpawnKind.Flying, F.FinalBoss),
        new("1 queen_bee", HordeSpawnKind.Flying, F.FinalBoss),
        new("1 pumpking", HordeSpawnKind.Flying, F.FinalBoss),
        new("1 ice_queen", HordeSpawnKind.Flying, F.FinalBoss),
        new("1 plantera", HordeSpawnKind.Flying, F.FinalBoss),
        new("1 skeletron", HordeSpawnKind.Flying, F.FinalBoss),
        new("1 skeletron_prime", HordeSpawnKind.Flying, F.FinalBoss),
    ];

    /// <summary>These join the army elites in December.</summary>
    public static IReadOnlyList<HordeSquad> Christmas { get; } =
    [
        new("2 elf 1 santa", HordeSpawnKind.Normal, F.Army | F.Elite),
        new("2 raindeer 1 santa", HordeSpawnKind.Normal, F.Army | F.Elite),
    ];
}
