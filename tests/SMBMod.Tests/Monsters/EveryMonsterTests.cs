using System.Numerics;
using SMBMod.Server.Monsters;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using Xunit;

namespace SMBMod.Tests.Monsters;

/// <summary>Each monster in turn is placed by its map entity, meets a player, fights and dies.</summary>
[Collection("GlobalState")]
public class EveryMonsterTests
{
    public static TheoryData<QuakeMonsterId> Ids => [.. QuakeMonsterRegistry.All.Select(static def => def.Id)];

    [Theory]
    [MemberData(nameof(Ids))]
    public void LivesAndDies(QuakeMonsterId id)
    {
        QuakeMonsterDef def = QuakeMonsterRegistry.ById(id)!;
        using var map = new MonsterMap(m => m.Add(def.MapClassname, new Vector3(400f, 0f, 1f - def.Mins.Z), ("angle", "180")));

        // Some map entities pick between several monsters.
        Ent[] built = [.. MonsterRuntime.MonsterEnts()];
        Assert.NotEmpty(built);
        Ent self = MonsterMap.Every(id).FirstOrDefault() ?? built[0];
        bool counts = !self.Monsterdef.Def.Has(QuakeMonsterFlags.Decoy);
        Assert.Equal(counts ? 1 : 0, map.Map.Game.MonstersTotal);

        (Player player, _, _) = map.Map.Join();
        map.Map.Place(player, new Vector3(20f, 45f, 24f));
        for (int i = 0; i < 40; i++)
        {
            player.SetResourceExplicit(ResourceType.Health, 900f);
            map.Run(0.2f);
        }

        if (!counts) return;
        // Whatever takes damage goes, parts included; the ones that hold a fight together go with the last part.
        for (int i = 0; i < 80 && map.Map.Game.MonstersKilled == 0; i++)
        {
            player.SetResourceExplicit(ResourceType.Health, 900f);
            foreach (Ent monster in MonsterRuntime.MonsterEnts().ToArray())
                if (monster && monster.Health > 0f) MonsterMap.Hurt(monster, 100000f, player);
            map.Run(0.5f);
        }
        map.Run(3f);
        Assert.True(map.Map.Game.MonstersKilled >= 1, $"{def.MapClassname} does not die: {self.MonsterState}, {self.Health} health");
        Assert.True(map.Map.Game.MonstersKilled <= map.Map.Game.MonstersTotal, $"{map.Map.Game.MonstersKilled} of {map.Map.Game.MonstersTotal} killed");
        Assert.True(!self || self.Health <= 0f || self.MonsterState is QuakeMonsterState.Death or QuakeMonsterState.Gib);
    }
}
