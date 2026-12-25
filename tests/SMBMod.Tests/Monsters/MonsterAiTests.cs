using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Monsters;
using SMBMod.Shared.Catalogs;
using SMBMod.Tests.Core;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using Xunit;

namespace SMBMod.Tests.Monsters;

/// <summary>What monsters have in common: noticing, chasing, fighting, pain, death and the paths of the map.</summary>
[Collection("GlobalState")]
public class MonsterAiTests
{
    private static readonly Vector3 InFront = new(20f, 45f, 24f);

    [Fact]
    public void AKnightNoticesChasesStrikesFlinchesAndDies()
    {
        using var map = new MonsterMap(m => m.Add("monster_knight", new Vector3(400f, 0f, 25f), ("angle", "180")));
        Ent knight = MonsterMap.Only(QuakeMonsterId.Knight);
        map.Run(1f);
        Assert.Equal(QuakeMonsterState.Idle, knight.MonsterState);
        Assert.False(knight.Enemy);
        Assert.Equal((0, 1), (map.Map.Game.MonstersKilled, map.Map.Game.MonstersTotal));

        (Player player, _, _) = map.Map.Join();
        map.Map.Place(player, InFront);
        Assert.True(map.RunUntil(() => knight.MonsterState == QuakeMonsterState.Run, 2f));
        Assert.Same(player, knight.Enemy.Host);

        float health = player.Health;
        Assert.True(map.RunUntil(() => knight.MonsterState == QuakeMonsterState.Melee, 5f));
        Assert.InRange(Vector3.Distance(knight.Origin, player.Origin), 0f, 200f);
        Assert.True(map.RunUntil(() => player.Health < health - 3f, 3f));

        player.SetResourceExplicit(ResourceType.Health, 900f);
        Assert.True(map.RunUntil(() => knight.PainFinished < MonsterRuntime.Time, 3f));
        MonsterMap.Hurt(knight, 30f, player);
        Assert.Equal(QuakeMonsterState.Pain, knight.MonsterState);
        Assert.Equal(45f, knight.Health);
        Assert.True(map.RunUntil(() => knight.MonsterState is QuakeMonsterState.Run or QuakeMonsterState.Melee, 3f));

        MonsterMap.Hurt(knight, 50f, player);
        Assert.Equal(QuakeMonsterState.Death, knight.MonsterState);
        Assert.Equal(1, map.Map.Game.MonstersKilled);
        map.Run(3f);
        Assert.True(knight, "the body stays");
        Assert.Equal(1, map.Map.Game.MonstersKilled);
    }

    [Fact]
    public void AHardHitBlowsAMonsterToPieces()
    {
        using var map = new MonsterMap(m => m.Add("monster_knight", new Vector3(400f, 0f, 25f)));
        (Player player, _, _) = map.Map.Join();
        Ent knight = MonsterMap.Only(QuakeMonsterId.Knight);
        map.Run(0.7f);
        MonsterMap.Hurt(knight, 500f, player);
        Assert.Equal(QuakeMonsterState.Gib, knight.Phase);
        Assert.Equal(1, map.Map.Game.MonstersKilled);
        map.Run(0.5f);
        Assert.False(knight);
    }

    [Fact]
    public void AGruntShootsFromAfarAndLeavesABackpack()
    {
        using var map = new MonsterMap(m => m.Add("monster_army", new Vector3(400f, 0f, 25f), ("angle", "180")));
        Ent grunt = MonsterMap.Only(QuakeMonsterId.Grunt);
        (Player player, _, _) = map.Map.Join();
        map.Map.Place(player, InFront);
        player.SetResourceExplicit(ResourceType.Health, 900f);
        Assert.True(map.RunUntil(() => grunt.MonsterState == QuakeMonsterState.Missile, 8f));
        MonsterMap.Hurt(grunt, 31f, player);
        map.Run(1.5f);
        Assert.Contains(VortexArena.Common.Services.Api.Entities.All!, static e => e is { IsFreed: false } && e.ClassName.Contains("backpack", StringComparison.Ordinal));
    }

    [Fact]
    public void AMonsterDoesNotSeeThroughWallsOrBehindItself()
    {
        using var map = new MonsterMap(m => m
            .Add("monster_knight", new Vector3(400f, 0f, 25f), ("angle", "180"))
            .Add("monster_ogre_marksman", new Vector3(400f, 800f, 25f), ("angle", "0"))
            .Block(new Vector3(200f, -300f, 0f), new Vector3(216f, 300f, 300f)));
        (Player player, _, _) = map.Map.Join();
        map.Map.Place(player, InFront);
        map.Run(2f);
        Assert.All(MonsterRuntime.MonsterEnts(), static monster => Assert.False(monster.Enemy));
    }

    [Fact]
    public void APainfulSurpriseMakesAMonsterTurnOnTheShooter()
    {
        using var map = new MonsterMap(m => m.Add("monster_knight", new Vector3(400f, 0f, 25f), ("angle", "0")));
        (Player player, _, _) = map.Map.Join();
        map.Map.Place(player, InFront);
        map.Run(1f);
        Ent knight = MonsterMap.Only(QuakeMonsterId.Knight);
        Assert.False(knight.Enemy);
        MonsterMap.Hurt(knight, 5f, player);
        Assert.Same(player, knight.Enemy.Host);
    }

    [Fact]
    public void MonstersFightEachOtherButNotTheirOwnKind()
    {
        using var map = new MonsterMap(m => m
            .Add("monster_knight", new Vector3(300f, 0f, 25f), ("targetname", "knight"))
            .Add("monster_knight", new Vector3(300f, 200f, 25f), ("targetname", "friend"))
            .Add("monster_ogreb", new Vector3(500f, 60f, 25f))
            .Add("monster_army", new Vector3(-500f, 0f, 25f), ("targetname", "grunt"))
            .Add("monster_army", new Vector3(-500f, 200f, 25f), ("targetname", "other")));
        Ent knight = MonsterRuntime.Named("knight").Single(), friend = MonsterRuntime.Named("friend").Single();
        Ent ogre = MonsterMap.Only(QuakeMonsterId.Ogre);
        map.Run(0.7f);
        MonsterMap.Hurt(knight, 5f, friend.Host);
        Assert.False(knight.Enemy);
        MonsterMap.Hurt(knight, 5f, ogre.Host);
        Assert.Same(ogre, knight.Enemy);
        Assert.True(map.RunUntil(() => knight.Health <= 0f || ogre.Health <= 0f, 40f), "nobody won");

        // Soldiers are not so particular.
        Ent grunt = MonsterRuntime.Named("grunt").Single(), other = MonsterRuntime.Named("other").Single();
        MonsterMap.Hurt(grunt, 5f, other.Host);
        Assert.Same(other, grunt.Enemy);
    }

    /// <summary>The original gives everything it summons one classname, so a wave does not turn on itself.</summary>
    [Fact]
    public void SummonedMonstersStickTogether()
    {
        using var map = new MonsterMap();
        Ent knight = map.Spawn(QuakeMonsterId.Knight, new Vector3(300f, 0f, 0f)), ogre = map.Spawn(QuakeMonsterId.Ogre, new Vector3(500f, 60f, 0f));
        map.Run(0.7f);
        MonsterMap.Hurt(knight, 5f, ogre.Host);
        Assert.False(knight.Enemy);
    }

    [Fact]
    public void BossesAreLeftAloneByOtherMonsters()
    {
        using var map = new MonsterMap();
        Ent boss = map.Spawn(QuakeMonsterId.Chthon, new Vector3(600f, 0f, 0f)), ogre = map.Spawn(QuakeMonsterId.Ogre, new Vector3(200f, 0f, 0f));
        map.Run(1f);
        MonsterMap.Hurt(boss, 10f, ogre.Host);
        Assert.NotSame(ogre, boss.Enemy);
    }

    [Fact]
    public void AMonsterWalksItsCornersAndWaitsAtOne()
    {
        using var map = new MonsterMap(m => m
            .Add("monster_knight", new Vector3(400f, 0f, 25f), ("angle", "0"), ("target", "a"))
            .Add("path_corner", new Vector3(500f, 0f, 25f), ("targetname", "a"), ("target", "b"), ("wait", "1"))
            .Add("path_corner", new Vector3(500f, 200f, 25f), ("targetname", "b"), ("target", "a")));
        Ent knight = MonsterMap.Only(QuakeMonsterId.Knight);
        map.Run(1f);
        Assert.Equal(QuakeMonsterState.Patrol, knight.MonsterState);
        Assert.Equal("a", knight.Movetarget.Targetname);
        Assert.True(map.RunUntil(() => knight.Movetarget.Targetname == "b", 10f));
        map.Run(0.5f);
        Assert.Equal(QuakeMonsterState.Idle, knight.MonsterState);
        Assert.True(map.RunUntil(() => knight.Movetarget.Targetname == "a", 15f), $"at {knight.Origin}");
        Assert.InRange(Vector3.Distance(knight.Origin, new Vector3(500f, 200f, 25f)), 0f, 60f);
    }

    [Fact]
    public void ASwitchedPathLeadsElsewhere()
    {
        using var map = new MonsterMap(m => m
            .Add("monster_knight", new Vector3(400f, 0f, 25f), ("target", "a"))
            .Add("path_corner", new Vector3(500f, 0f, 25f), ("targetname", "a"), ("target", "b"))
            .Add("path_corner", new Vector3(500f, 300f, 25f), ("targetname", "b"))
            .Add("path_corner", new Vector3(500f, -300f, 25f), ("targetname", "c"))
            .Add("target_switchpath", new Vector3(0f, 0f, 64f), ("targetname", "switch"), ("target", "a"), ("netname", "c")));
        Ent knight = MonsterMap.Only(QuakeMonsterId.Knight);
        Fire("switch");
        Assert.True(map.RunUntil(() => knight.Movetarget.Targetname == "c", 10f));
        Assert.True(map.RunUntil(() => knight.Origin.Y < -200f, 15f));
    }

    [Fact]
    public void ATriggerGivesAMonsterAnotherPath()
    {
        using var map = new MonsterMap(m => m
            .Add("monster_knight", new Vector3(400f, 0f, 25f), ("target", "a"), ("targetname", "guard"))
            .Add("path_corner", new Vector3(500f, 0f, 25f), ("targetname", "a"))
            .Add("trigger_change_path", new Vector3(0f, 0f, 64f), ("targetname", "change"), ("target", "guard"), ("path", "z")));
        Fire("change");
        Assert.Equal("z", MonsterMap.Only(QuakeMonsterId.Knight).Target);
    }

    [Fact]
    public void APauseCanBeCancelled()
    {
        using var map = new MonsterMap(m => m
            .Add("monster_knight", new Vector3(400f, 0f, 25f), ("angle", "0"), ("target", "a"), ("targetname", "guard"))
            .Add("path_corner", new Vector3(500f, 0f, 25f), ("targetname", "a"), ("target", "b"), ("wait", "-1"))
            .Add("path_corner", new Vector3(500f, 300f, 25f), ("targetname", "b"))
            .Add("target_cancelpause", new Vector3(0f, 0f, 64f), ("targetname", "go"), ("target", "guard")));
        Ent knight = MonsterMap.Only(QuakeMonsterId.Knight);
        Assert.True(map.RunUntil(() => knight.Movetarget.Targetname == "b", 10f));
        map.Run(4f);
        Assert.True(knight.Origin.Y < 50f, "it waits for good");
        Fire("go");
        Assert.True(map.RunUntil(() => knight.Origin.Y > 200f, 15f), $"at {knight.Origin}");
    }

    [Fact]
    public void AnAngryMonsterTakesTheWayOfPathAngry()
    {
        using var map = new MonsterMap(m => m
            .Add("path_angry", new Vector3(300f, 400f, 24f), ("targetname", "round"), ("target", "corner"))
            .Add("path_angry", new Vector3(-300f, 400f, 24f), ("targetname", "corner"))
            .Add("monster_knight", new Vector3(400f, 0f, 25f), ("angle", "180")));
        Ent knight = MonsterMap.Only(QuakeMonsterId.Knight);
        Ent first = MonsterRuntime.Named("round").Single();
        (Player player, _, _) = map.Map.Join();
        map.Map.Place(player, InFront);
        map.Run(0.7f);
        QuakeMonsterAi.FoundTarget(knight);
        knight.Goalentity = first;
        Assert.True(map.RunUntil(() => knight.Goalentity.Targetname == "corner", 10f), $"at {knight.Origin} for {knight.Goalentity.Classname}");
        Assert.Equal(QuakeMonsterState.FollowPath, knight.MonsterState);
        Assert.True(map.RunUntil(() => knight.Goalentity == knight.Enemy, 15f), $"at {knight.Origin}");
        Assert.True(map.RunUntil(() => knight.MonsterState == QuakeMonsterState.Melee, 15f));
    }

    [Theory]
    [InlineData("path_follow", 300f, 200f)]
    [InlineData("path_follow2", 365f, 8f)]
    public void AMonsterIsLedOffByAPathInItsWay(string trigger, float at, float width)
    {
        using var map = new MonsterMap(m => m
            .Add(trigger, new Vector3(at, 0f, 24f), ("target", "a"), ("mins", $"-8 {-width} -24"), ("maxs", $"8 {width} 64"))
            .Add("path_corner", new Vector3(300f, 400f, 25f), ("targetname", "a"))
            .Add("monster_knight", new Vector3(400f, 0f, 25f), ("angle", "180"))
            .Block(new Vector3(100f, -600f, 0f), new Vector3(116f, 600f, 300f)));
        Ent knight = MonsterMap.Only(QuakeMonsterId.Knight);
        (Player player, _, _) = map.Map.Join();
        map.Map.Place(player, InFront);
        map.Run(0.7f);
        MonsterMap.Hurt(knight, 1f, player);
        Assert.Same(player, knight.Enemy.Host);
        Assert.True(map.RunUntil(() => knight.MonsterState == QuakeMonsterState.FollowPath, 6f), $"{knight.MonsterState} at {knight.Origin}");
        Assert.Equal("a", knight.Movetarget.Targetname);
        Assert.False(knight.Enemy);
    }

    [Fact]
    public void ATriggeredMonsterWaitsForItsCall()
    {
        using var map = new MonsterMap(m => m.Add("monster_knight", new Vector3(400f, 0f, 25f), ("angle", "180"), ("targetname", "guard")));
        (Player player, _, _) = map.Map.Join();
        map.Map.Place(player, new Vector3(2000f, 45f, 24f));
        map.Run(1f);
        Ent knight = MonsterMap.Only(QuakeMonsterId.Knight);
        Assert.False(knight.Enemy);
        foreach (Ent named in MonsterRuntime.Named("guard").ToArray()) named.Use!(named, Ent.Of(player), Ent.Of(player));
        map.Run(0.3f);
        Assert.Same(player, knight.Enemy.Host);
    }

    [Fact]
    public void AnimationsRunTenFramesASecond()
    {
        using var map = new MonsterMap();
        Ent knight = map.Spawn(QuakeMonsterId.Knight, new Vector3(400f, 0f, 0f));
        map.Run(1f);
        int changes = 0;
        float frame = knight.Frame;
        for (int i = 0; i < 144; i++)
        {
            map.Run(1f / 72f);
            if (knight.Frame != frame) changes++;
            frame = knight.Frame;
        }
        Assert.InRange(changes, 15, 21);
    }

    [Fact]
    public void TheSizeAScriptGivesIsTheSizeItReads()
    {
        using var map = new MonsterMap();
        Ent self = map.Spawn(QuakeMonsterId.Knight, new Vector3(400f, 0f, 0f));
        Assert.Equal(0f, self.Scale);
        foreach (float size in (float[])[1f, 0.5f, 0f, 1f])
        {
            self.Scale = self.Alpha = size;
            Assert.Equal((size, size), (self.Scale, self.Alpha));
        }
    }

    private static void Fire(string name)
    {
        List<Ent> named = MonsterRuntime.Named(name).ToList();
        Assert.NotEmpty(named);
        foreach (Ent self in named) self.Use!(self, Ent.World, Ent.World);
    }
}
