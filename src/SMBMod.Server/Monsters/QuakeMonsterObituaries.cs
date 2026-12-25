using SMBMod.Server.Core;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay.Damage;

namespace SMBMod.Server.Monsters;

/// <summary>What the server says about players whom a monster has killed.</summary>
public static class QuakeMonsterObituaries
{
    private const string Prefix = "quake_monster_";

    private static readonly Dictionary<string, QuakeMonsterDef> Causes = ByCause();

    private static Dictionary<string, QuakeMonsterDef> ByCause()
    {
        Dictionary<string, QuakeMonsterDef> causes = new(StringComparer.Ordinal);
        foreach (QuakeMonsterDef def in QuakeMonsterRegistry.All)
            causes.TryAdd(Flat(def.Id.ToString()), def);
        return causes;
    }

    /// <summary>The names of the causes have underscores in places the names of the monsters do not.</summary>
    private static string Flat(string name) => name.Replace("_", "").ToLowerInvariant();

    /// <summary>The monster behind a cause of death, or null for any other cause.</summary>
    public static QuakeMonsterDef? MonsterOf(string deathType)
    {
        string cause = DeathTypes.BaseOf(deathType);
        return cause.StartsWith(Prefix, StringComparison.Ordinal) ? Causes.GetValueOrDefault(Flat(cause[Prefix.Length..])) : null;
    }

    /// <summary>The line for the console, or null when no monster did it.</summary>
    public static string? Line(string deathType, string victim)
        => MonsterOf(deathType) is { Obituary.Length: > 0 } def ? Plain(def.Obituary, victim) : null;

    /// <summary>Fills in the name; the second place is for how long the victim's streak was, which the mod does not count here.</summary>
    private static string Plain(string text, string victim)
    {
        int name = text.IndexOf("%s", StringComparison.Ordinal);
        if (name >= 0) text = string.Concat(text.AsSpan(0, name), victim, text.AsSpan(name + 2));
        return text.Replace("%s", "").Replace("^BG", "").Replace("^K1", "").Replace("^K2", "").Replace("^F1", "").Replace("^N", "");
    }
}
