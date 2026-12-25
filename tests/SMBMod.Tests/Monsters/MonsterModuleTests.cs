using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Monsters;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using SMBMod.Tests.Core;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;
using Xunit;

namespace SMBMod.Tests.Monsters;

/// <summary>Friends, forms, what clients are told, and a match that starts again.</summary>
[Collection("GlobalState")]
public class MonsterModuleTests
{
    private static QuakeMonstersModule Module(MonsterMap map) => map.Map.Mod.Modules.OfType<QuakeMonstersModule>().Single();

    private static Player Join(MonsterMap map, Vector3 at)
    {
        (Player player, _, _) = map.Map.Join();
        map.Map.Place(player, at);
        return player;
    }

    // ---- friends ----

    [Theory]
    [InlineData("monster_goatling")]
    [InlineData("monster_voreling")]
    [InlineData("monster_squeak")]
    [InlineData("monster_shambler")]
    [InlineData("")]
    public void AWeaponSummonsAFriend(string name)
    {
        using var map = new MonsterMap();
        Player player = Join(map, new Vector3(0f, 0f, 24f));
        Entity? host = Qc.SummonAlly!(name, new Vector3(200f, 0f, 24f), player);
        Assert.NotNull(host);
        Ent ally = Ent.Of(host);
        if (name.Length != 0) Assert.Equal(QuakeMonsterRegistry.Find(name)!.Id, QuakeMonsterRegistry.Of(host)!.Id);
        Assert.True(ally.Charmed);
        Assert.Same(player, ally.Charmer.Host);
        Assert.Same(player, ally.Owner.Host);
        Assert.Equal((0, 0), (map.Map.Game.MonstersKilled, map.Map.Game.MonstersTotal));
        map.Run(2f);
        Assert.False(ally && ally.Enemy.HostOrNull == player, "it is a friend");
    }

    [Fact]
    public void AFriendFightsForItsOwner()
    {
        using var map = new MonsterMap(m => m.Add("monster_ogreb", new Vector3(500f, 0f, 25f), ("angle", "180")));
        Player player = Join(map, new Vector3(0f, 45f, 24f));
        player.SetResourceExplicit(ResourceType.Health, 900f);
        Ent ally = Ent.Of(Qc.SummonAlly!("monster_shambler", new Vector3(150f, 0f, 24f), player)!);
        Ent ogre = MonsterMap.Only(QuakeMonsterId.Ogre);
        Assert.True(map.RunUntil(() => ally.Enemy == ogre, 10f), $"{ally.MonsterState}");
        Assert.True(map.RunUntil(() => map.Map.Game.MonstersKilled == 1, 40f), $"ogre {ogre.Health}");
        Assert.NotSame(player, ally.Enemy.HostOrNull);
        MonsterMap.Hurt(ally, 5000f);
        Assert.Equal(1, map.Map.Game.MonstersKilled);
    }

    [Fact]
    public void NothingIsSummonedForAnUnknownName()
    {
        using var map = new MonsterMap();
        Assert.Null(Qc.SummonAlly!("monster_nobody", new Vector3(200f, 0f, 24f), Join(map, new Vector3(0f, 0f, 24f))));
    }

    [Fact]
    public void TheHookGoesAwayWithTheModule()
    {
        using var map = new MonsterMap();
        Assert.NotNull(Qc.SummonAlly);
        Module(map).OnUnload();
        Assert.Null(Qc.SummonAlly);
        map.Map.Mod.Modules.Clear();
    }

    // ---- forms ----

    [Theory]
    [InlineData("floyd", "floyd")]
    [InlineData("kiwi", "kiwi")]
    public void APlayerBecomesAMonsterForAWhile(string name, string model)
    {
        using var map = new MonsterMap();
        Player player = Join(map, new Vector3(0f, 0f, 24f));
        map.Run(0.5f);
        float health = player.Health;
        string before = player.Model;
        QuakeMonsterTransformations forms = Module(map).Transformations;
        Assert.True(forms.Become(player, name, 3f, 300f));
        Assert.Equal(name, forms.FormOf(player));
        Assert.Equal(300f, player.Health);
        Assert.Contains(model, player.Model, StringComparison.OrdinalIgnoreCase);
        Assert.False(forms.Become(player, "floyd", 3f, 300f), "one form at a time");
        map.Run(3.2f);
        Assert.Null(forms.FormOf(player));
        Assert.Equal(before, player.Model);
        Assert.InRange(player.Health, health - 1f, health + 1f);
    }

    [Fact]
    public void ADeadlyHitOnlyEndsTheForm()
    {
        using var map = new MonsterMap();
        Player player = Join(map, new Vector3(0f, 0f, 24f));
        map.Run(0.5f);
        QuakeMonsterTransformations forms = Module(map).Transformations;
        Assert.True(forms.Become(player, "kiwi", 0f, 200f));
        MonsterMap.Hurt(Ent.Of(player), 2000f);
        Assert.Null(forms.FormOf(player));
        Assert.True(player.Health > 0f);
        Assert.False(forms.Become(player, "goomba", 0f, 200f));
    }

    [Fact]
    public void FloydShootsThreeLasersAndFlies()
    {
        using var map = new MonsterMap();
        (Player player, _, TestInput input) = map.Map.Join();
        map.Map.Place(player, new Vector3(0f, 0f, 24f));
        Ent ogre = map.Spawn(QuakeMonsterId.Ogre, new Vector3(300f, 0f, 0f), 0f);
        map.Run(0.7f);
        QuakeMonsterTransformations forms = Module(map).Transformations;
        Assert.True(forms.Become(player, "floyd", 0f, 300f));
        input.ButtonAttack1 = true;
        Assert.True(map.RunUntil(() => ogre.Health < ogre.MaxHealth, 3f), "a laser hits");
        input.ButtonAttack1 = false;
        input.ButtonCrouch = true;
        map.Run(1f);
        Assert.True(player.Origin.Z > 60f, $"at {player.Origin}");
        Assert.InRange(forms.FuelOf(player), 0f, 99f);
    }

    // ---- what clients see ----

    private static T? Last<T>(MonsterMap map, int kind, Func<byte[], T> read) where T : class
        => map.Map.Transport.Sent.LastOrDefault(sent => sent.Event == kind).Payload is { } payload ? read(payload) : null;

    private static HordeWaveMessage Bar(byte[] payload)
    {
        var message = new HordeWaveMessage();
        Assert.True(message.TryRead(payload));
        return message;
    }

    private static NameplatesMessage Plates(byte[] payload)
    {
        var message = new NameplatesMessage();
        Assert.True(message.TryRead(payload));
        return message;
    }

    private static void Listen(MonsterMap map)
    {
        map.Map.Host.PeerIdProvider = static _ => 7;
        map.Map.Transport.Peers.Add(7);
    }

    [Fact]
    public void AClientSeesTheHealthOfTheBossThatFightsThem()
    {
        using var map = new MonsterMap();
        Listen(map);
        Player player = Join(map, new Vector3(0f, 45f, 24f));
        player.SetResourceExplicit(ResourceType.Health, 9000f);
        Ent boss = map.Spawn(QuakeMonsterId.Armagon, new Vector3(700f, 0f, 0f), 180f, player);
        map.Run(1.5f);
        HordeWaveMessage bar = Last(map, SmbNetEvents.HordeWaveState, Bar)!;
        Assert.NotNull(bar);
        Assert.True(bar.Has(WaveFlags.Boss));
        Assert.Equal((3500f, 3500f), (bar.BossHealth, bar.BossHealthMax));
        Assert.Contains("Armagon", bar.BossName.ToString());

        MonsterMap.Hurt(boss, 1000f, player);
        map.Run(0.3f);
        Assert.Equal(boss.Health, Last(map, SmbNetEvents.HordeWaveState, Bar)!.BossHealth);
        MonsterMap.Hurt(boss, 9000f, player);
        map.Run(1f);
        Assert.False(Last(map, SmbNetEvents.HordeWaveState, Bar)!.Has(WaveFlags.Boss));
    }

    [Fact]
    public void AClientSeesTheNamesOfMonstersInView()
    {
        using var map = new MonsterMap(m => m.Block(new Vector3(-216f, -300f, 0f), new Vector3(-200f, 300f, 300f)));
        Listen(map);
        Player player = Join(map, new Vector3(0f, 45f, 24f));
        Ent ogre = map.Spawn(QuakeMonsterId.Ogre, new Vector3(500f, 0f, 0f)), hidden = map.Spawn(QuakeMonsterId.Knight, new Vector3(-500f, 0f, 0f));
        Entity friend = Qc.SummonAlly!("monster_army", new Vector3(100f, 200f, 24f), player)!;
        map.Run(0.7f);
        ogre.Health = ogre.MaxHealth * 0.5f;
        map.Run(0.3f);
        NameplatesMessage plates = Last(map, SmbNetEvents.Nameplates, Plates)!;
        Assert.NotNull(plates);
        Nameplate[] shown = plates.Plates[..plates.Count];
        Nameplate plate = Assert.Single(shown, p => p.EntityIndex == ogre.Host.Index);
        Assert.Equal((50, NameplateFlags.Monster), (plate.Health, plate.Flags));
        Assert.Equal(QuakeMonsters.Get(QuakeMonsterId.Ogre).DisplayName, plate.Name.ToString());
        Assert.True(Assert.Single(shown, p => p.EntityIndex == friend.Index).Flags.HasFlag(NameplateFlags.Friend));
        Assert.DoesNotContain(shown, p => p.EntityIndex == hidden.Host.Index);
    }

    // ---- the match ----

    [Fact]
    public void ARestartBringsTheMonstersOfTheMapBack()
    {
        using var map = new MonsterMap(m => m
            .Add("monster_knight", new Vector3(400f, 0f, 25f))
            .Add("monster_ogreb", new Vector3(400f, 300f, 25f)));
        map.Run(0.7f);
        map.Spawn(QuakeMonsterId.Shambler, new Vector3(800f, 0f, 0f));
        map.Run(0.7f);
        Ent knight = MonsterMap.Only(QuakeMonsterId.Knight);
        MonsterMap.Hurt(knight, 500f);
        Assert.Equal((1, 3), (map.Map.Game.MonstersKilled, map.Map.Game.MonstersTotal));

        Restart(map);
        Assert.Equal([QuakeMonsterId.Knight, QuakeMonsterId.Ogre], MonsterRuntime.MonsterEnts().Select(static e => QuakeMonsterRegistry.Of(e.Host)!.Id).Order());
        Assert.Equal(75f, MonsterMap.Only(QuakeMonsterId.Knight).Health);
        MonsterMap.Hurt(MonsterMap.Only(QuakeMonsterId.Knight), 500f);
        Assert.Equal(2, MonsterRuntime.MonsterEnts().Count(static e => e.Health > 0f) + 1);
    }

    private static void Restart(MonsterMap map)
    {
        Api.Entities.All!.Single(static e => e is { IsFreed: false, ClassName: "smb_quake_monster_anchor" }).Reset!(null!);
        map.Run(1f);
    }

    [Fact]
    public void AWaveMonsterGoesForItsEnemyWithNoMoreHealthThanAllowed()
    {
        using var map = new MonsterMap();
        Player player = Join(map, new Vector3(-1500f, 45f, 24f));
        Entity manager = Api.Entities.Spawn();
        Ent shambler = Ent.Of(QuakeMonsterRegistry.SpawnForWave(QuakeMonsterId.Shambler, new Vector3(400f, 0f, 0f), default, player, 250f, manager)!);
        map.Run(1f);
        Assert.Equal((250f, 250f), (shambler.Health, shambler.MaxHealth));
        Assert.Same(player, shambler.Enemy.Host);
        Assert.Same(manager, shambler.Owner.Host);
        Assert.Null(QuakeMonsterRegistry.SpawnForWave(QuakeMonsterId.Decoy, default, default, player));
    }

    [Fact]
    public void AMonsterLeavesItsDeadVictimAlone()
    {
        using var map = new MonsterMap();
        Player player = Join(map, new Vector3(0f, 45f, 24f));
        Ent knight = map.Spawn(QuakeMonsterId.Knight, new Vector3(100f, 0f, 0f), 180f, player);
        player.SetResourceExplicit(ResourceType.Health, 5f);
        Assert.True(map.RunUntil(() => !QuakeGame.IsAlive(player), 10f));
        map.Run(2f);
        Assert.NotSame(player, knight.Enemy.HostOrNull);
    }
}
