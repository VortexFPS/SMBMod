using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Triggers;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;
using Xunit;
using Breakable = SMBMod.Server.Triggers.Breakable;

namespace SMBMod.Tests.Core;

/// <summary>Map entities on a running server: chains of targets, movers, locks, counters and filters.</summary>
[Collection("GlobalState")]
public sealed class TriggerTests
{
    private static readonly Vector3 Away = new(-1000f, 0f, 32f);

    private static (string, string)[] Box(Vector3 mins, Vector3 maxs, params (string, string)[] keys)
        => [("mins", FormattableString.Invariant($"{mins.X} {mins.Y} {mins.Z}")),
            ("maxs", FormattableString.Invariant($"{maxs.X} {maxs.Y} {maxs.Z}")), .. keys];

    private static (string, string)[] Volume(params (string, string)[] keys)
        => Box(new Vector3(-32f), new Vector3(32f), keys);

    private static List<string> Prints(QuakeTestMap map)
    {
        var texts = new List<string>();
        map.Game.CenterPrinted += (_, print) => texts.Add(print.Text);
        return texts;
    }

    private static void AssertNear(Vector3 expected, Vector3 actual)
        => Assert.True(Vector3.Distance(expected, actual) < 0.5f, $"expected {expected}, got {actual}");

    // ----- chains -----

    [Fact]
    public void AButtonOpensADoorThroughADelayedRelay()
    {
        using var map = new QuakeTestMap(m => m
            .Add("func_button", new Vector3(300f, 0f, 32f), Volume(("target", "relay"), ("angle", "0"), ("wait", "1"), ("speed", "400")))
            .Add("trigger_relay", new Vector3(0f, 500f, 64f), ("targetname", "relay"), ("target", "door"), ("delay", "0.5"), ("message", "Open sesame"))
            .Add("func_door", new Vector3(800f, 0f, 64f), Volume(("targetname", "door"), ("angle", "-1"), ("speed", "400"), ("wait", "1"))));
        var (player, _, _) = map.Join();
        List<string> prints = Prints(map);
        var door = map.Single<Door>();
        var button = map.Single<Button>();
        map.Place(player, Away);
        map.Run(0.2f);
        Vector3 closed = door.Edict.Origin;
        Assert.Equal(TriggerState.Bottom, door.State);

        button.Touch(player);
        Assert.Equal(TriggerState.Up, button.State);
        map.Run(0.3f);
        Assert.Equal(TriggerState.Top, button.State);
        Assert.Equal(TriggerState.Bottom, door.State);
        map.Run(0.5f);
        Assert.Contains("Open sesame", prints);
        Assert.NotEqual(TriggerState.Bottom, door.State);
        map.Run(0.2f);
        Assert.Equal(TriggerState.Top, door.State);
        AssertNear(closed + new Vector3(0f, 0f, 56f), door.Edict.Origin);

        map.Run(3f);
        Assert.Equal(TriggerState.Bottom, door.State);
        AssertNear(closed, door.Edict.Origin);
        Assert.Equal(TriggerState.Bottom, button.State);
    }

    [Fact]
    public void AKeyDoorOpensOnlyForTheKeyAndStaysOpen()
    {
        using var map = new QuakeTestMap(m => m
            .Add("func_door", new Vector3(800f, 0f, 64f), Volume(("spawnflags", "16"), ("angle", "-1"), ("speed", "400"))));
        var (player, state, _) = map.Join();
        List<string> prints = Prints(map);
        var door = map.Single<Door>();
        map.Place(player, Away);
        map.Run(0.2f);
        Assert.Equal(QuakeItems.KeySilver, door.Keys);

        state.Items = QuakeItems.KeyGold;
        door.Touch(player);
        Assert.Equal(TriggerState.Bottom, door.State);
        Assert.Contains("You need the silver key", prints);

        map.Run(2.1f);
        state.Items |= QuakeItems.KeySilver;
        door.Touch(player);
        Assert.Equal(TriggerState.Up, door.State);
        Assert.Equal(QuakeItems.KeyGold, state.Items & (QuakeItems.KeyGold | QuakeItems.KeySilver));
        map.Run(6f);
        Assert.Equal(TriggerState.Top, door.State);
    }

    [Fact]
    public void DoorsThatTouchMoveTogetherAndNoticePlayers()
    {
        using var map = new QuakeTestMap(m => m
            .Add("func_door", new Vector3(800f, -32f, 64f), Volume(("angle", "270"), ("speed", "400")))
            .Add("func_door", new Vector3(800f, 32f, 64f), Volume(("angle", "90"), ("speed", "400"))));
        var (player, _, _) = map.Join();
        map.Place(player, Away);
        map.Run(0.3f);
        Door[] doors = [.. map.World.OfType<Door>()];
        Assert.Equal(2, doors.Length);
        Assert.All(doors, static door => Assert.Equal(TriggerState.Bottom, door.State));
        map.Single<DoorField>();

        map.Place(player, new Vector3(735f, 0f, 32f));
        map.Run(0.5f);
        Assert.All(doors, static door => Assert.Equal(TriggerState.Top, door.State));
        Assert.True(doors[0].Edict.Origin.Y < -32f && doors[1].Edict.Origin.Y > 32f);
    }

    [Fact]
    public void ACounterFiresOnceAfterAllItsUses()
    {
        using var map = new QuakeTestMap(m => m
            .Add("trigger_counter", new Vector3(0f, 500f, 64f), ("targetname", "count"), ("count", "3"), ("target", "door"))
            .Add("func_door", new Vector3(800f, 0f, 64f), Volume(("targetname", "door"), ("angle", "-1"), ("speed", "400"), ("wait", "-1"))));
        var (player, _, _) = map.Join();
        List<string> prints = Prints(map);
        map.Place(player, Away);
        map.Run(0.2f);
        var counter = map.Single<CounterTrigger>();
        var door = map.Single<Door>();

        QuakeTestMap.Use(counter, player);
        QuakeTestMap.Use(counter, player);
        Assert.Equal(["Only 2 more to go...", "Only 1 more to go..."], prints);
        Assert.Equal(TriggerState.Bottom, door.State);
        QuakeTestMap.Use(counter, player);
        Assert.Contains("Sequence completed!", prints);
        Assert.Equal(TriggerState.Up, door.State);
        int told = prints.Count;
        QuakeTestMap.Use(counter, player);
        Assert.Equal(told, prints.Count);
    }

    [Fact]
    public void KillTargetRemovesInsteadOfUsing()
    {
        using var map = new QuakeTestMap(m => m
            .Add("trigger_relay", new Vector3(0f, 500f, 64f), ("targetname", "relay"), ("killtarget", "wall"))
            .Add("func_wall", new Vector3(800f, 0f, 64f), Volume(("targetname", "wall"))));
        var (player, _, _) = map.Join();
        map.Run(0.2f);
        Assert.NotEmpty(MapMover.FindByTargetName("wall"));
        QuakeTestMap.Use(map.Single<RelayTrigger>(), player);
        map.Run(0.1f);
        Assert.Empty(MapMover.FindByTargetName("wall"));
        Assert.Single(map.World.Entities);
    }

    [Fact]
    public void ARelayCanRunOutOfUses()
    {
        using var map = new QuakeTestMap(m => m
            .Add("trigger_relay", new Vector3(0f, 500f, 64f), ("targetname", "relay"), ("target", "count"), ("count", "2"))
            .Add("trigger_counter", new Vector3(0f, 600f, 64f), ("targetname", "count"), ("count", "5")));
        var (player, _, _) = map.Join();
        var relay = map.Single<RelayTrigger>();
        QuakeTestMap.Use(relay, player);
        Assert.False(relay.IsRemoved);
        QuakeTestMap.Use(relay, player);
        Assert.True(relay.IsRemoved);
        Assert.Equal(2, map.Single<CounterTrigger>().Counted);
    }

    [Fact]
    public void ALockedDoorWaitsForItsLock()
    {
        using var map = new QuakeTestMap(m => m
            .Add("target_lock", new Vector3(0f, 500f, 64f), ("targetname", "lock"), ("target", "door"), ("spawnflags", "1"))
            .Add("func_door", new Vector3(800f, 0f, 64f), Volume(("targetname", "door"), ("angle", "-1"), ("speed", "400"))));
        var (player, _, _) = map.Join();
        map.Place(player, Away);
        map.Run(0.4f);
        var door = map.Single<Door>();
        Assert.True(door.Locked);
        door.Use(player);
        Assert.Equal(TriggerState.Bottom, door.State);

        QuakeTestMap.Use(map.Single<TargetLock>(), player);
        Assert.False(door.Locked);
        door.Use(player);
        Assert.Equal(TriggerState.Up, door.State);
    }

    // ----- volumes -----

    [Fact]
    public void ASecretCountsOncePerMap()
    {
        using var map = new QuakeTestMap(m => m.Add("trigger_secret", new Vector3(500f, 0f, 32f), Volume()));
        var (player, _, _) = map.Join();
        List<string> prints = Prints(map);
        map.Place(player, Away);
        map.Run(0.2f);
        Assert.Equal((0, 1), (map.Game.SecretsFound, map.Game.SecretsTotal));

        map.Place(player, new Vector3(500f, 0f, 32f));
        map.Run(1f);
        Assert.Equal((1, 1), (map.Game.SecretsFound, map.Game.SecretsTotal));
        Assert.Equal(["You found a secret area!"], prints);
        Assert.Empty(map.World.OfType<SecretTrigger>());
    }

    [Theory]
    [InlineData("trigger_once", 1)]
    [InlineData("trigger_multiple", 3)]
    public void VolumesFireOnceOrAgainAndAgain(string className, int expected)
    {
        using var map = new QuakeTestMap(m => m
            .Add(className, new Vector3(500f, 0f, 32f), Volume(("target", "count"), ("wait", "0.5")))
            .Add("trigger_counter", new Vector3(0f, 600f, 64f), ("targetname", "count"), ("count", "50")));
        var (player, _, _) = map.Join();
        map.Place(player, new Vector3(500f, 0f, 32f));
        map.Run(1.25f);
        Assert.Equal(expected, map.Single<CounterTrigger>().Counted);
    }

    [Fact]
    public void ATeleporterSendsPlayersOutFacingTheRightWay()
    {
        using var map = new QuakeTestMap(m => m
            .Add("trigger_teleport", new Vector3(500f, 0f, 32f), Volume(("target", "exit")))
            .Add("info_teleport_destination", new Vector3(-800f, 700f, 32f), ("targetname", "exit"), ("angle", "90")));
        var (player, _, _) = map.Join();
        map.Place(player, new Vector3(500f, 0f, 32f));
        map.Run(1f / 30f);
        Assert.InRange(Vector2.Distance(new Vector2(-800f, 700f), new Vector2(player.Origin.X, player.Origin.Y)), 0f, 60f);
        Assert.InRange(player.Velocity.Y, 150f, 301f);
        Assert.True(player.FixAngle);
        Assert.Equal(90f, player.FixAngleAngles.Y);
    }

    [Fact]
    public void AHurtTriggerHurtsOverAndOver()
    {
        using var map = new QuakeTestMap(m => m.Add("trigger_hurt", new Vector3(500f, 0f, 32f), Volume(("dmg", "7"))));
        var (player, _, _) = map.Join();
        float health = player.Health;
        map.Place(player, new Vector3(500f, 0f, 32f));
        map.Run(0.1f);
        Assert.Equal(health - 7f, player.Health);
        map.Run(1.1f);
        Assert.Equal(health - 14f, player.Health);
    }

    [Fact]
    public void ASkillTriggerSetsTheSkill()
    {
        using var map = new QuakeTestMap(m => m.Add("trigger_setskill", new Vector3(500f, 0f, 32f), Volume(("message", "2"))));
        var (player, _, _) = map.Join();
        map.Place(player, new Vector3(500f, 0f, 32f));
        map.Run(0.2f);
        Assert.Equal((QuakeSkill)2, map.Game.Skill);
    }

    // ----- movers and things that break -----

    [Fact]
    public void APlatformTakesPlayersUpAndComesBack()
    {
        using var map = new QuakeTestMap(m =>
        {
            m.Cvars["g_quake_platform_delay"] = "0.2";
            m.Add("func_plat", new Vector3(500f, 0f, 200f), Box(new Vector3(-64f, -64f, -8f), new Vector3(64f, 64f, 8f), ("height", "180"), ("speed", "300")));
        });
        var (player, _, _) = map.Join();
        map.Place(player, Away);
        map.Run(0.3f);
        var plat = map.Single<Platform>();
        Assert.Equal(TriggerState.Bottom, plat.State);
        AssertNear(new Vector3(500f, 0f, 20f), plat.Edict.Origin);

        map.Place(player, new Vector3(500f, 0f, 60f));
        map.Run(1.5f);
        Assert.Equal(TriggerState.Top, plat.State);
        AssertNear(new Vector3(500f, 0f, 200f), plat.Edict.Origin);
        Assert.True(player.Origin.Z > 200f, $"{player.Origin}");

        map.Place(player, Away);
        map.Run(5f);
        Assert.Equal(TriggerState.Bottom, plat.State);
    }

    [Fact]
    public void ABreakableBreaksWhenItsHealthIsGone()
    {
        using var map = new QuakeTestMap(m => m
            .Add("func_breakable", new Vector3(500f, 0f, 64f), Volume(("health", "30"), ("target", "count")))
            .Add("trigger_counter", new Vector3(0f, 600f, 64f), ("targetname", "count"), ("count", "5")));
        var (player, _, _) = map.Join();
        var wall = map.Single<Breakable>();
        QuakeGame.Hurt(wall.Edict, player, player, 20f, QuakeDeathType.Generic);
        Assert.False(wall.IsRemoved);
        QuakeGame.Hurt(wall.Edict, player, player, 20f, QuakeDeathType.Generic);
        map.Run(0.2f);
        Assert.Empty(map.World.OfType<Breakable>());
        Assert.Equal(1, map.Single<CounterTrigger>().Counted);
    }

    [Fact]
    public void AnExplosiveBoxHurtsAndSetsOffItsNeighbour()
    {
        using var map = new QuakeTestMap(m => m
            .Add("misc_explobox", new Vector3(500f, 0f, 8f))
            .Add("misc_explobox", new Vector3(560f, 0f, 8f)));
        var (player, _, _) = map.Join();
        player.Health = 100f;
        map.Place(player, new Vector3(420f, 0f, 32f));
        map.Run(0.1f);
        ExplosiveBox[] boxes = [.. map.World.OfType<ExplosiveBox>()];
        Assert.Equal(2, boxes.Length);
        QuakeGame.Hurt(boxes[0].Edict, player, player, 25f, QuakeDeathType.Generic);
        Assert.Equal(2, map.World.OfType<ExplosiveBox>().Count());
        map.Run(1f);
        Assert.Empty(map.World.OfType<ExplosiveBox>());
        Assert.True(player.Health < 100f);
    }

    // ----- who is there in which game -----

    [Theory]
    [InlineData("256", "deathmatch", 0, true)]
    [InlineData("256", "deathmatch", 1, true)]
    [InlineData("1024", "deathmatch", 3, true)]
    [InlineData("2048", "deathmatch", 1, false)]
    [InlineData("2048", "coop", 1, true)]
    [InlineData("256", "coop", 0, false)]
    [InlineData("256", "coop", 2, true)]
    [InlineData("512", "coop", 1, false)]
    [InlineData("1024", "coop", 2, false)]
    [InlineData("1024", "coop", 3, false)]
    [InlineData("1024", "coop", 1, true)]
    [InlineData("32768", "coop", 1, true)]
    [InlineData("32768", "single", 1, false)]
    [InlineData("131072", "coop", 1, false)]
    [InlineData("131072", "single", 1, true)]
    public void SpawnflagsChooseSkillAndGameMode(string flags, string mode, int skill, bool stands)
    {
        using var map = new QuakeTestMap(m =>
        {
            m.Cvars["g_quake_skill"] = skill.ToString();
            m.Cvars["coop"] = mode == "coop" ? "1" : "0";
            m.Cvars["deathmatch"] = mode == "deathmatch" ? "1" : "0";
            m.Add("trigger_relay", new Vector3(0f, 0f, 64f), ("targetname", "relay"), ("spawnflags", flags));
        });
        Assert.Equal(stands, map.World.OfType<RelayTrigger>().Any());
    }

    [Fact]
    public void ACircleOfRelaysEnds()
    {
        using var map = new QuakeTestMap(m => m
            .Add("trigger_relay", new Vector3(0f, 0f, 64f), ("targetname", "a"), ("target", "b"), ("killtarget", "nobody"))
            .Add("trigger_relay", new Vector3(0f, 0f, 96f), ("targetname", "b"), ("target", "a")));
        map.World.Warn = static _ => { };
        var (player, _, _) = map.Join();
        QuakeTestMap.Use(map.World.OfType<RelayTrigger>().First(), player);
        map.Run(0.1f);
    }
}
