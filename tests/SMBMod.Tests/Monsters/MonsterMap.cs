using System.Numerics;
using SMBMod.Server.Monsters;
using SMBMod.Shared.Catalogs;
using SMBMod.Tests.Core;
using VortexArena.Common.Diagnostics;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;
using Xunit;

namespace SMBMod.Tests.Monsters;

/// <summary>A server in single-player mode with the monsters module, on a flat floor.</summary>
public sealed class MonsterMap : IDisposable
{
    private readonly List<string> _mistakes = [];

    public MonsterMap(Action<QuakeTestMap>? prepare = null, params (string Name, string Value)[] cvars)
    {
        Log.EntryRecorded += Listen;
        Map = new QuakeTestMap(map =>
        {
            map.Mod.Modules.Add(new QuakeMonstersModule());
            map.Cvars["deathmatch"] = "0";
            map.Cvars["sv_quake_season"] = "0";
            // The host has its own use for this one: how good the bots are, 8 without a setting.
            map.Cvars["skill"] = "1";
            foreach ((string name, string value) in cvars) map.Cvars[name] = value;
            prepare?.Invoke(map);
        }, registerContent: true);
    }

    public QuakeTestMap Map { get; }

    /// <summary>Exceptions that the mod has caught and reported.</summary>
    public IReadOnlyList<string> Mistakes => _mistakes;

    private void Listen(LogEntry entry)
    {
        if (entry.Message.Contains("Exception", StringComparison.Ordinal)) _mistakes.Add(entry.Message);
    }

    public void Run(float seconds)
    {
        Map.Run(seconds);
        Assert.Empty(_mistakes);
    }

    /// <summary>Runs until something happens; false when it has not after some seconds.</summary>
    public bool RunUntil(Func<bool> done, float atMost)
    {
        float end = QuakeTestMap.Now + atMost;
        while (QuakeTestMap.Now < end)
        {
            if (done()) return true;
            Run(1f / 72f);
        }
        return done();
    }

    internal Ent Spawn(QuakeMonsterId id, Vector3 origin, float yaw = 0f, Entity? enemy = null)
        => Ent.Of(QuakeMonsterRegistry.Spawn(id, origin, new Vector3(0f, yaw, 0f), enemy)!);

    /// <summary>The one living or dead monster of a kind.</summary>
    internal static Ent Only(QuakeMonsterId id) => Assert.Single(Every(id));

    internal static List<Ent> Every(QuakeMonsterId id)
        => [.. Api.Entities.All!.Where(static e => e is { IsFreed: false }).Where(e => e.ClassName != "bossbar" && QuakeMonsterRegistry.Of(e)?.Id == id).Select(Ent.Of)];

    internal static List<Entity> OfClass(string name) => [.. Api.Entities.All!.Where(e => e is { IsFreed: false } && e.ClassName == name)];

    internal static void Hurt(Ent target, float damage, Entity? attacker = null, string deathType = "")
    {
        Ent by = attacker is null ? Ent.World : Ent.Of(attacker);
        MonsterRuntime.TDamage(target, by, by, damage, deathType);
    }

    public void Dispose()
    {
        Log.EntryRecorded -= Listen;
        Map.Dispose();
    }
}
