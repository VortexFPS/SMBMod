using System.Numerics;
using SMBMod.Server.Monsters;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;

namespace SMBMod.Server.Gametypes;

public static class WaveMonsters
{
    public static IReadOnlyList<QuakeMonsterDef> All => QuakeMonsterRegistry.All;
    public static QuakeMonsterDef? Find(string name) => QuakeMonsterRegistry.Find(name);

    // Keep map-authored and multi-monster squads intact. Fill missing ranks from the registry.
    internal static HordeSquad? ForWave(int wave, int skill, HordeSquadFlags rank)
    {
        var tier = rank switch
        {
            HordeSquadFlags.Fodder => QuakeHordeTier.Fodder,
            HordeSquadFlags.Elite => QuakeHordeTier.Elite,
            _ => QuakeHordeTier.Boss,
        };
        var pool = QuakeMonsterRegistry.ForWave(wave, skill)
            .Where(m => QuakeMonsterRegistry.HordeTier(m) == tier).ToArray();
        if (pool.Length == 0) return null;
        var monster = pool[Qc.RandomInt(pool.Length)];
        return new HordeSquad($"1 {monster.NetName}", (HordeSpawnKind)QuakeMonsterRegistry.HordeSpot(monster), rank);
    }
}

public sealed class WaveSpawner
{
    public static bool IsAlive(Entity monster) => !monster.IsFreed && monster.Health > 0f && monster.DeadState == DeadFlag.No;

    public Entity? Spawn(QuakeMonsterDef monster, Vector3 origin, float yaw, object? group = null, float healthScale = 1f,
        float leastHealth = 0f, Entity? enemy = null)
    {
        Entity? body = QuakeMonsterRegistry.SpawnForWave(monster.Id, origin, new Vector3(0f, yaw, 0f), enemy);
        if (body is null) return null;
        body.Health = body.MaxHealth = MathF.Max(leastHealth, monster.Health * healthScale);
        if (group is not null) body.Smb().ClipGroup = group;
        return body;
    }
}
