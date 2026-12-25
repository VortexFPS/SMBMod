using System.Numerics;
using SMBMod.Server.Monsters;
using SMBMod.Server.Monsters.Scripts;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using SMBMod.Tests.Core;
using VortexArena.Common.Gameplay;
using Xunit;

namespace SMBMod.Tests.Monsters;

/// <summary>What single monsters are known for.</summary>
[Collection("GlobalState")]
public class SignatureMonsterTests
{
    private static Player Join(MonsterMap map, Vector3 at, float health = 900f)
    {
        (Player player, _, _) = map.Map.Join();
        map.Map.Place(player, at);
        player.SetResourceExplicit(ResourceType.Health, health);
        return player;
    }

    // ---- zombie ----

    [Fact]
    public void AZombieGetsUpAgain()
    {
        using var map = new MonsterMap();
        Player player = Join(map, new Vector3(-400f, 45f, 24f));
        Ent zombie = map.Spawn(QuakeMonsterId.Zombie, new Vector3(400f, 0f, 0f), 180f, player);
        map.Run(0.7f);

        for (int fall = 0; fall < 2; fall++)
        {
            MonsterMap.Hurt(zombie, 40f, player);
            Assert.True(map.RunUntil(() => zombie.MonsterState == QuakeMonsterState.Stunned, 3f), $"{zombie.MonsterState}");
            Assert.Equal(MonsterRuntime.SolidCorpse, zombie.Solid);
            Assert.Equal(60f, zombie.Health);
            float down = MonsterRuntime.Time;
            Assert.True(map.RunUntil(() => zombie.MonsterState != QuakeMonsterState.Stunned, 8f));
            Assert.InRange(MonsterRuntime.Time - down, 4.5f, 6f);
            Assert.Equal(MonsterRuntime.SolidSlidebox, zombie.Solid);
            Assert.Equal(60f, zombie.Health);
            Assert.Equal(0, map.Map.Game.MonstersKilled);
            // It pays no attention to more pain until it has found its feet.
            Assert.True(map.RunUntil(() => zombie.Inpain == 0f, 15f), $"{zombie.MonsterState}");
        }
    }

    [Fact]
    public void SmallHitsNeverAddUpOnAZombie()
    {
        using var map = new MonsterMap();
        Ent zombie = map.Spawn(QuakeMonsterId.Zombie, new Vector3(400f, 0f, 0f));
        map.Run(0.7f);
        Player player = Join(map, new Vector3(2000f, 45f, 24f));
        for (int i = 0; i < 20; i++)
        {
            MonsterMap.Hurt(zombie, 10f, player);
            Assert.Equal(60f, zombie.Health);
            map.Run(0.1f);
        }
        Assert.Equal(0, map.Map.Game.MonstersKilled);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnlyAHitThatTearsAZombieApartKillsIt(bool lying)
    {
        using var map = new MonsterMap();
        Ent zombie = map.Spawn(QuakeMonsterId.Zombie, new Vector3(400f, 0f, 0f));
        map.Run(0.7f);
        Player player = Join(map, new Vector3(2000f, 45f, 24f));
        if (lying)
        {
            MonsterMap.Hurt(zombie, 40f, player);
            Assert.True(map.RunUntil(() => zombie.MonsterState == QuakeMonsterState.Stunned, 3f));
        }
        MonsterMap.Hurt(zombie, 60f, player);
        map.Run(0.5f);
        Assert.False(zombie);
        Assert.Equal(1, map.Map.Game.MonstersKilled);
    }

    // ---- spawn ----

    [Fact]
    public void ADyingSpawnExplodes()
    {
        using var map = new MonsterMap();
        Ent spawn = map.Spawn(QuakeMonsterId.Spawn, new Vector3(400f, 0f, 0f));
        map.Run(0.7f);
        Player player = Join(map, new Vector3(1000f, 0f, 24f));
        Vector3 at = spawn.Origin;
        map.Map.Place(player, at + new Vector3(60f, 0f, 4f));
        MonsterMap.Hurt(spawn, 200f, player);
        Assert.True(map.RunUntil(() => !spawn, 1f));
        Assert.InRange(900f - player.Health, 40f, 121f);
        Assert.Equal(1, map.Map.Game.MonstersKilled);
    }

    [Fact]
    public void AHitSpawnSometimesSplitsWithoutCounting()
    {
        using var map = new MonsterMap(m => m.Add("monster_tarbaby", new Vector3(400f, 0f, 25f), ("spawnflags", "8")));
        Player player = Join(map, new Vector3(3000f, 0f, 24f));
        Ent spawn = MonsterMap.Only(QuakeMonsterId.Spawn);
        map.Run(0.7f);
        int total = map.Map.Game.MonstersTotal;
        for (int i = 0; i < 60 && MonsterMap.Every(QuakeMonsterId.Spawn).Count == 1; i++)
        {
            spawn.Health = 80f;
            MonsterMap.Hurt(spawn, 1f, player);
            map.Run(0.1f);
        }
        Assert.True(MonsterMap.Every(QuakeMonsterId.Spawn).Count > 1);
        Assert.Equal(total, map.Map.Game.MonstersTotal);
    }

    // ---- shambler ----

    [Fact]
    public void AShamblerThrowsLightningFromAfar()
    {
        using var map = new MonsterMap();
        Player player = Join(map, new Vector3(0f, 45f, 24f));
        Ent shambler = map.Spawn(QuakeMonsterId.Shambler, new Vector3(400f, 0f, 0f), 180f, player);
        Assert.True(map.RunUntil(() => shambler.MonsterState == QuakeMonsterState.Missile, 12f));
        float before = player.Health;
        Assert.True(map.RunUntil(() => player.Health <= before - 25f, 6f), $"{before} to {player.Health}");
        Assert.Contains("shambler", DeathType.Shambler);
    }

    [Fact]
    public void ExplosionsHurtAShamblerHalfAsMuch()
    {
        using var map = new MonsterMap();
        Ent shambler = map.Spawn(QuakeMonsterId.Shambler, new Vector3(400f, 0f, 0f)), ogre = map.Spawn(QuakeMonsterId.Ogre, new Vector3(400f, 600f, 0f));
        map.Run(0.7f);
        Player player = Join(map, new Vector3(3000f, 0f, 24f));
        float Take(Ent target)
        {
            Ent bomb = MonsterRuntime.SpawnEntity("bomb");
            MonsterRuntime.SetOrigin(bomb, target.Origin + (target.Mins + target.Maxs) * 0.5f);
            float before = target.Health;
            MonsterRuntime.TRadiusDamage(bomb, Ent.Of(player), 100f, "", Ent.World);
            return before - target.Health;
        }
        float half = Take(shambler), full = Take(ogre);
        Assert.InRange(full, 90f, 100f);
        Assert.InRange(half, full * 0.45f, full * 0.55f);
    }

    // ---- gremlin ----

    [Fact]
    public void AGremlinTakesTheWeaponInHandAndLeavesItWhenItDies()
    {
        using var map = new MonsterMap();
        Player player = Join(map, new Vector3(0f, 0f, 24f));
        Ent gremlin = map.Spawn(QuakeMonsterId.Gremlin, new Vector3(1500f, 0f, 0f));
        map.Run(0.7f);
        Assert.True(QuakeWeaponRegistry.Give(player, QuakeWeaponId.RocketLauncher));
        Assert.True(QuakeWeaponRegistry.Select(player, QuakeWeaponId.RocketLauncher, force: true));
        map.Run(1f);
        Ent victim = Ent.Of(player);
        victim.AmmoRockets = 20f;
        gremlin.Enemy = victim;
        Assert.False(GremlinScript.GremlinAttemptWeaponSteal(gremlin), "it is too far away");

        MonsterRuntime.SetOrigin(gremlin, player.Origin + new Vector3(50f, 0f, 1f));
        bool stolen = false;
        for (int i = 0; i < 60 && !stolen; i++) stolen = GremlinScript.GremlinAttemptWeaponSteal(gremlin);
        Assert.True(stolen);
        Assert.False(QuakeWeaponRegistry.Has(player, QuakeWeaponId.RocketLauncher));
        Assert.Equal((15f, 5f), (victim.AmmoRockets, gremlin.AmmoRockets));
        Assert.False(GremlinScript.GremlinAttemptWeaponSteal(gremlin), "one is enough");

        map.Map.Place(player, new Vector3(-1500f, 0f, 24f));
        MonsterMap.Hurt(gremlin, gremlin.Health + 1f, player);
        map.Run(1.5f);
        Ent pack = Ent.Of(Assert.Single(VortexArena.Common.Services.Api.Entities.All!,
            static e => e is { IsFreed: false } && e.ClassName.Contains("backpack", StringComparison.Ordinal)));
        map.Map.Place(player, pack.Origin + new Vector3(0f, 0f, 8f));
        map.Run(1f);
        Assert.True(QuakeWeaponRegistry.Has(player, QuakeWeaponId.RocketLauncher));
        Assert.Equal(20f, victim.AmmoRockets);
    }

    // ---- vore ----

    [Fact]
    public void AVoresBallFollowsAPlayerAroundACorner()
    {
        using var map = new MonsterMap();
        Player player = Join(map, new Vector3(0f, 45f, 24f));
        Ent vore = map.Spawn(QuakeMonsterId.Vore, new Vector3(700f, 0f, 0f), 180f, player);
        Assert.True(map.RunUntil(() => MonsterMap.OfClass("vore_ball").Count > 0, 15f));
        Ent ball = Ent.Of(MonsterMap.OfClass("vore_ball")[0]);
        Assert.Same(vore, ball.Owner);
        map.Map.Place(player, new Vector3(300f, 700f, 24f));
        float before = player.Health;
        map.Run(0.5f);
        Assert.True(ball.Velocity.Y > 100f, $"it flies {ball.Velocity}");
        Assert.True(map.RunUntil(() => !ball, 8f));
        Assert.InRange(before - player.Health, 15f, 60f);
    }

    // ---- bosses ----

    private static MonsterMap ChthonMap(params (string, string)[] cvars) => new(m =>
    {
        foreach (float y in (ReadOnlySpan<float>)[-300f, 300f])
            m.Add("func_door", new Vector3(800f, y, 64f), ("target", "lightning"), ("targetname", "electrodes"), ("angle", "-1"), ("speed", "400"),
                ("wait", "-1"), ("mins", "-32 -32 -32"), ("maxs", "32 32 32"));
        m.Add("event_lightning", Vector3.Zero, ("targetname", "zap"));
        m.Add("monster_boss", new Vector3(800f, 0f, 24f), ("targetname", "lava"));
    }, cvars);

    private static void Use(string name, Player player)
    {
        foreach (Ent named in MonsterRuntime.Named(name).ToArray()) named.Use!(named, Ent.Of(player), Ent.Of(player));
    }

    [Fact]
    public void ChthonRisesAndFallsToThreeBoltsOfLightning()
    {
        using MonsterMap map = ChthonMap();
        Player player = Join(map, new Vector3(0f, 45f, 24f));
        map.Run(1f);
        Ent boss = MonsterMap.Only(QuakeMonsterId.Chthon);
        Use("lava", player);
        Assert.True(map.RunUntil(() => MonsterMap.OfClass("missile").Count > 0 || boss.MonsterState == QuakeMonsterState.Missile, 10f), "it throws lava");
        Assert.Equal(3000f, boss.Health);

        // The electrodes are down at the start: no lightning reaches it.
        Use("zap", player);
        Assert.Equal(3000f, boss.Health);
        map.Run(2.5f);
        Ent button = MonsterRuntime.SpawnEntity("button");
        button.Target = "electrodes";
        foreach (float left in (ReadOnlySpan<float>)[2000f, 1000f, 0f])
        {
            // Every bolt sends the electrodes back down.
            MonsterRuntime.SubUseTargets(button, Ent.Of(player), Ent.Of(player));
            map.Run(1.5f);
            Use("zap", player);
            Assert.Equal(left, boss.Health);
            Assert.Equal(left > 0f ? QuakeMonsterState.Pain : QuakeMonsterState.Death, boss.MonsterState);
            map.Run(3.5f);
        }
        Assert.True(map.RunUntil(() => map.Map.Game.MonstersKilled == 1, 5f));
    }

    [Fact]
    public void ShubNiggurathThrashesAndEndsTheGame()
    {
        using var map = new MonsterMap(m => m
            .Add("monster_oldone", new Vector3(800f, 0f, 24f), ("targetname", "shub"))
            .Add("info_intermission", new Vector3(0f, 600f, 100f)));
        Player player = Join(map, new Vector3(0f, 45f, 24f));
        map.Run(1f);
        Ent shub = MonsterMap.Only(QuakeMonsterId.Shub);
        Assert.Equal(4000f, shub.Health);
        MonsterMap.Hurt(shub, 5000f, player, DeathType.Telefrag);
        Assert.Equal(1, map.Map.Game.MonstersKilled);
        Assert.True(shub, "it does not just drop dead");
        float frame = shub.Frame;
        map.Run(4f);
        Assert.True(shub.Frame != frame || !shub, "it thrashes");
        Assert.True(map.RunUntil(() => !shub || MonsterRuntime.GameOver, 20f));
    }

    [Theory]
    [InlineData("0", 3000f)]
    [InlineData("1", 3500f)]
    [InlineData("2", 4500f)]
    public void ArmagonFightsFromAfarAndUpCloseAndBlowsUp(string skill, float health)
    {
        using var map = new MonsterMap(null, ("g_quake_skill", skill));
        Player player = Join(map, new Vector3(0f, 45f, 24f), 9000f);
        Ent armagon = map.Spawn(QuakeMonsterId.Armagon, new Vector3(1000f, 0f, 0f), 180f, player);
        map.Run(0.7f);
        Assert.Equal(health, armagon.Health);
        Assert.Single(MonsterMap.OfClass("armagon_body"));
        float before = player.Health;
        Assert.True(map.RunUntil(() => player.Health < before - 5f, 20f), "it shoots");
        MonsterMap.Hurt(armagon, 6000f, player);
        Assert.Equal(1, map.Map.Game.MonstersKilled);
        Assert.True(map.RunUntil(() => MonsterMap.OfClass("armagon_body").Count == 0, 20f), "the body blows up");
    }

    // ---- slimes ----

    [Fact]
    public void ABigSlimeBecomesSmallerOnesUntilNothingIsLeft()
    {
        using var map = new MonsterMap();
        Player player = Join(map, new Vector3(3000f, 0f, 24f));
        Ent slime = MonsterRuntime.SpawnEntity("monster");
        slime.SlimeSize = 1f;
        Assert.True(QuakeMonsterAi.Spawnmonster(slime, new Vector3(400f, 0f, 0f), Vector3.Zero, Server.Monsters.Monsters.MCSlime));
        Assert.Equal(70f, slime.Health);
        map.Run(1f);
        var sizes = new HashSet<float>();
        for (int i = 0; i < 40 && MonsterMap.Every(QuakeMonsterId.MCSlime).Count(static s => s.Health > 0f) > 0; i++)
        {
            foreach (Ent one in MonsterMap.Every(QuakeMonsterId.MCSlime).Where(static s => s.Health > 0f))
            {
                sizes.Add(one.SlimeSize);
                MonsterMap.Hurt(one, 71f, player, DeathType.Knight);
            }
            map.Run(3f);
        }
        Assert.Equal([1f, 2f, 3f], sizes.Order());
        Assert.DoesNotContain(MonsterMap.Every(QuakeMonsterId.MCSlime), static s => s.Health > 0f);
        Assert.Equal(map.Map.Game.MonstersTotal, map.Map.Game.MonstersKilled);
    }

    // ---- shots ----

    /// <summary>A shot that starts inside its target is not reported by the engine.</summary>
    [Fact]
    public void AMonsterHitsAPlayerRightInFrontOfIt()
    {
        using var map = new MonsterMap();
        Player player = Join(map, new Vector3(0f, 0f, 24f));
        Ent enforcer = map.Spawn(QuakeMonsterId.Enforcer, new Vector3(36f, 0f, 0f), 180f, player);
        float before = player.Health;
        Assert.True(map.RunUntil(() => player.Health < before - 10f, 10f), $"{enforcer.MonsterState}");
    }

    [Fact]
    public void AWaveDoesNotShootItself()
    {
        using var map = new MonsterMap();
        Player player = Join(map, new Vector3(0f, 0f, 24f));
        Ent Wave(float x) => Ent.Of(QuakeMonsterRegistry.SpawnForWave(QuakeMonsterId.Enforcer, new Vector3(x, 0f, 0f), new Vector3(0f, 180f, 0f), player)!);
        Ent front = Wave(300f), back = Wave(420f);
        float before = player.Health;
        Assert.True(map.RunUntil(() => player.Health < before - 40f, 20f));
        Assert.Equal((front.MaxHealth, back.MaxHealth), (front.Health, back.Health));
    }
}
