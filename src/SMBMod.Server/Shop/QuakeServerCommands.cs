using System.Globalization;
using SMBMod.Server.Core;
using SMBMod.Server.Weapons;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;

namespace SMBMod.Server.Shop;

/// <summary>
/// The operator's commands of commands.qc that the host does not have itself. A server mod cannot add console commands, so the
/// operator writes one into a setting (<c>sv_quake_command "gotorandom"</c>, in the console or through rcon) and it runs once.
/// Bans, mutes, votes by the master, settemp, addtolist, cointoss, info and the cvar lists are commands of the host.
/// </summary>
public sealed class QuakeServerCommands(QuakeGame game, IServerModContext context)
{
    internal static readonly QuakeCvar Line = new("sv_quake_command", "", "Runs one command of the Quake mod, then empties itself: gotorandom, ircmsg, discordsay, find, findtarget, findtargets, stuffto, stufftoall"),
        MapList = new("sv_quake_maplist", "", "Maps that gotorandom picks from in deathmatch; empty uses g_maplist"),
        Excluded = new("sv_quake_maplist_exclude", "", "Maps that gotorandom never goes to");
    private const int MaxListed = 200;

    public static IReadOnlyList<string> Names { get; } = ["gotorandom", "ircmsg", "discordsay", "find", "findtarget", "findtargets", "stuffto", "stufftoall"];

    /// <summary>Runs what the operator asked for since the last frame.</summary>
    public void Tick()
    {
        string line = Line.Text.Trim();
        if (line.Length == 0) return;
        // Emptied first, so that a command that fails does not come back every frame.
        Line.Set("");
        string answer = Run(line);
        if (answer.Length != 0) context.LogInfo(answer);
    }

    public string Run(string line)
    {
        string[] words = line.Split(' ', 2, StringSplitOptions.TrimEntries);
        string rest = words.Length > 1 ? words[1] : "", first = rest.Split(' ')[0];
        switch (words[0].ToLowerInvariant())
        {
            case "gotorandom": return GoToRandom();
            case "ircmsg":
                if (rest.Length != 0) game.Announce(rest);
                return "";
            case "discordsay":
                string said = rest.StartsWith('"') ? rest[1..].Split('"')[0] : first;
                if (said.Length != 0) game.Announce(said);
                return "";
            case "find": return Find(("", e => e.ClassName), first);
            case "findtarget": return Find(("", e => e.TargetName), first);
            case "findtargets": return Join(Find(("target: ", e => e.Target), first), Find(("target2: ", e => e.Target2), first));
            // Sending commands into a player's console was off in every build of the original as well.
            case "stuffto" or "stufftoall": return "stuffto command is not enabled on this server.";
            default: return $"Unknown server command \"{words[0]}\". This setting knows: {string.Join(' ', Names)}";
        }
    }

    private static string Join(params string[] parts) => string.Join('\n', parts.Where(static p => p.Length != 0));

    private static string Find((string Label, Func<Entity, string?> Field) by, string name)
    {
        if (name.Length == 0 || Api.Entities.All is not { } all) return "";
        return string.Join('\n', all.Where(e => !e.IsFreed && by.Field(e) == name).Take(MaxListed)
            .Select(e => string.Create(CultureInfo.InvariantCulture, $"{by.Label}{e.Index} ({e.ClassName})")));
    }

    /// <summary>Moves everybody to a random map: one from the list in deathmatch, or one an exit of this map leads to.</summary>
    public string GoToRandom()
    {
        HashSet<string> excluded = new(Words(Excluded.Text), StringComparer.OrdinalIgnoreCase) { game.MapName };
        string[] maps = game.Deathmatch
            ? Words(MapList.Text.Length != 0 ? MapList.Text : Api.Cvars.GetString("g_maplist") ?? "")
            : [.. _exits];
        maps = [.. maps.Where(m => m[0] != '-' && !excluded.Contains(m) && m.All(static c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or '+' or '.')).Distinct()];
        if (maps.Length == 0) return game.Deathmatch ? "There is no map to go to: sv_quake_maplist and g_maplist are empty." : "This command only works in deathmatch and on maps with exits to other maps.";
        string chosen = maps[Qc.RandomInt(maps.Length)];
        context.ServerCommand("map " + chosen);
        return $"Moving everyone 'randomly' to {chosen}";
    }

    private readonly HashSet<string> _exits = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Remembers the maps the exits of this one lead to, as the map is read.</summary>
    internal void Install()
    {
        context.AddHook(GameHooks.MapWorldspawn, (ref GameHooks.MapWorldspawnArgs _) =>
        {
            _exits.Clear();
            return false;
        });
        context.AddHook(GameHooks.MapEntitySpawn, (ref GameHooks.MapEntitySpawnArgs args) =>
        {
            if (args.ClassName == "trigger_changelevel" && args.Fields.TryGetValue("map", out string? map) && map is { Length: > 0 }) _exits.Add(map);
            return false;
        }, HookOrder.First);
    }

    private static string[] Words(string list) => list.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
}
