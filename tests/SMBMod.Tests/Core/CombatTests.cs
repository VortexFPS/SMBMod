using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Services;
using VortexArena.Engine.Collision;
using Xunit;

namespace SMBMod.Tests.Core;

/// <summary>Quake's damage rules, first as plain numbers and then through the host's own damage pipeline.</summary>
[Collection("GlobalState")]
public sealed class CombatTests
{
    private static readonly string Generic = QuakeDeath.HostName(QuakeDeathType.Generic);
    private const float Standing = 24.1f;

    private static (QuakeTestMap Map, Entity Player, QuakePlayerState State) Alone(Action<QuakeTestMap>? prepare = null)
    {
        var map = new QuakeTestMap(prepare);
        var (player, state, _) = map.Join();
        player.Health = 100f;
        player.ArmorValue = 0f;
        map.Place(player, new Vector3(0f, 0f, Standing));
        return (map, player, state);
    }

    // ----- armor -----

    [Theory]
    [InlineData(QuakeArmorType.None, 100f, 0f)]
    [InlineData(QuakeArmorType.Green, 70f, 30f)]
    [InlineData(QuakeArmorType.Yellow, 40f, 60f)]
    [InlineData(QuakeArmorType.Red, 20f, 80f)]
    [InlineData(QuakeArmorType.Heavy, 0f, 100f)]
    public void EachArmorTakesItsShare(QuakeArmorType type, float take, float save)
    {
        using var map = new QuakeTestMap();
        Assert.Equal(new QuakeArmorSplit(take, save, false), QuakeArmor.Split(type, 200f, 100f, Generic));
    }

    [Fact]
    public void ArmorBreaksWhenItsPointsAreGoneAndDoesNotHelpAgainstWater()
    {
        using var map = new QuakeTestMap();
        Assert.Equal(new QuakeArmorSplit(90f, 10f, true), QuakeArmor.Split(QuakeArmorType.Red, 10f, 100f, Generic));
        Assert.Equal(new QuakeArmorSplit(50f, 0f, false),
            QuakeArmor.Split(QuakeArmorType.Red, 200f, 50f, QuakeDeath.HostName(QuakeDeathType.Drown)));
        Assert.Equal(new QuakeArmorSplit(60f, 40f, false),
            QuakeArmor.Split(QuakeArmorType.Red, 200f, 100f, DeathTypes.WithHitType(Generic, DeathTypes.ArmorPierce)));
    }

    [Theory]
    [InlineData(QuakeArmorType.Green, 86f, 94f)]
    [InlineData(QuakeArmorType.Yellow, 92f, 88f)]
    [InlineData(QuakeArmorType.Red, 96f, 84f)]
    public void TheHostUsesTheModsArmor(QuakeArmorType type, float health, float armor)
    {
        var (map, player, state) = Alone();
        using (map)
        {
            state.ArmorType = type;
            player.ArmorValue = 100f;
            QuakeGame.Hurt(player, null, null, 20f, QuakeDeathType.Trap);
            Assert.Equal((health, armor), (player.Health, player.ArmorValue));
        }
    }

    // ----- powerups -----

    [Fact]
    public void QuadMultipliesByFourAndPentagramStopsEverything()
    {
        var (map, player, state) = Alone();
        using (map)
        {
            var (attacker, attackerState, _) = map.Join("luigi");
            map.Place(attacker, new Vector3(300f, 0f, Standing));
            attackerState.GivePowerup(QuakePowerups.Quad, QuakeTestMap.Now, 30f);
            QuakeGame.Hurt(player, attacker, attacker, 10f, QuakeDeathType.Trap);
            Assert.Equal(60f, player.Health);

            state.GivePowerup(QuakePowerups.Invulnerability, QuakeTestMap.Now, 30f);
            QuakeGame.Hurt(player, attacker, attacker, 10f, QuakeDeathType.Trap);
            Assert.Equal(60f, player.Health);

            // Telefrags go through it.
            QuakeCombatSystem.Telefrag(player, attacker);
            Assert.False(QuakeGame.IsAlive(player));
        }
    }

    [Fact]
    public void EmpathyShieldsShareThePain()
    {
        var (map, player, state) = Alone();
        using (map)
        {
            var (attacker, _, _) = map.Join("luigi");
            attacker.Health = 100f;
            attacker.ArmorValue = 0f;
            map.Place(attacker, new Vector3(300f, 0f, Standing));
            state.GivePowerup(QuakePowerups.EmpathyShields, QuakeTestMap.Now, 30f);
            QuakeGame.Hurt(player, attacker, attacker, 40f, QuakeDeathType.Trap);
            Assert.Equal((80f, 80f), (player.Health, attacker.Health));
        }
    }

    [Fact]
    public void PowerupsRunOut()
    {
        var (map, _, state) = Alone();
        using (map)
        {
            state.GivePowerup(QuakePowerups.Quad, QuakeTestMap.Now, 0.5f);
            state.GivePowerup(QuakePowerups.Quad, QuakeTestMap.Now, 0.5f);
            Assert.InRange(state.PowerupTimeLeft(QuakePowerups.Quad, QuakeTestMap.Now), 0.99f, 1.01f);
            map.Run(1.1f);
            Assert.Equal(QuakePowerups.None, state.ActivePowerups(QuakeTestMap.Now));
        }
    }

    [Fact]
    public void CoopPlayersCannotHurtEachOther()
    {
        var (map, player, _) = Alone(m =>
        {
            m.Cvars["coop"] = "1";
            m.Cvars["deathmatch"] = "0";
        });
        using (map)
        {
            var (friend, _, _) = map.Join("luigi");
            QuakeGame.Hurt(player, friend, friend, 50f, QuakeDeathType.Trap);
            Assert.Equal(100f, player.Health);
        }
    }

    // ----- explosions -----

    [Fact]
    public void SplashFallsOffWithDistanceAndHalvesOnTheShooter()
    {
        Assert.Equal(120f, QuakeCombatSystem.SplashAt(120f, 0f));
        Assert.Equal(70f, QuakeCombatSystem.SplashAt(120f, 100f));
        Assert.Equal(0f, QuakeCombatSystem.SplashAt(120f, 300f));

        var (map, player, _) = Alone();
        using (map)
        {
            var (other, _, _) = map.Join("luigi");
            other.Health = 100f;
            other.ArmorValue = 0f;
            map.Place(player, new Vector3(-100f, 0f, Standing));
            map.Place(other, new Vector3(100f, 0f, Standing));
            Entity rocket = Api.Entities.Spawn();
            Api.Entities.SetOrigin(rocket, QuakeCombatSystem.CenterOf(player) with { X = 0f });
            map.Game.Combat.SplashDamage(rocket, player, 100f, null, QuakeDeathType.Trap);
            Assert.InRange(other.Health, 49f, 51f);
            Assert.InRange(player.Health, 74f, 76f);
        }
    }

    [Fact]
    public void WallsStopSplash()
    {
        var (map, player, _) = Alone(m => m.Block(new Vector3(40f, -200f, 0f), new Vector3(56f, 200f, 300f)));
        using (map)
        {
            Entity rocket = Api.Entities.Spawn();
            Api.Entities.SetOrigin(rocket, new Vector3(100f, 0f, 30f));
            map.Game.Combat.SplashDamage(rocket, null, 150f, null, QuakeDeathType.Trap);
            Assert.Equal(100f, player.Health);
            Assert.False(QuakeCombatSystem.CanDamage(player, rocket));

            Api.Entities.SetOrigin(rocket, new Vector3(-100f, 0f, 30f));
            map.Game.Combat.SplashDamage(rocket, null, 150f, null, QuakeDeathType.Trap);
            Assert.InRange(player.Health, -5f, 5f);
        }
    }

    // ----- hazards -----

    [Fact]
    public void LavaBurnsAndTheSuitSlowsItDown()
    {
        static void Pool(QuakeTestMap map) => map.Block(new Vector3(-200f, -200f, 0f), new Vector3(200f, 200f, 20f), SuperContents.Lava);
        var (map, player, state) = Alone(Pool);
        using (map)
        {
            // Up to the ankles: ten points, five times a second.
            map.Run(0.1f);
            Assert.Equal(1, player.WaterLevel);
            Assert.Equal(90f, player.Health);
            state.GivePowerup(QuakePowerups.Suit, QuakeTestMap.Now, 30f);
            map.Run(0.3f);
            Assert.Equal(80f, player.Health);
            map.Run(0.6f);
            Assert.Equal(80f, player.Health);
        }
    }

    [Fact]
    public void SlimeBurnsOnceASecondUnlessInASuit()
    {
        var (map, player, state) = Alone(static m =>
            m.Block(new Vector3(-200f, -200f, 0f), new Vector3(200f, 200f, 20f), SuperContents.Slime));
        using (map)
        {
            map.Run(0.5f);
            Assert.Equal(96f, player.Health);
            state.GivePowerup(QuakePowerups.Suit, QuakeTestMap.Now, 30f);
            map.Run(2f);
            Assert.Equal(96f, player.Health);
        }
    }

    [Fact]
    public void DrowningGetsWorseEverySecond()
    {
        Assert.Equal([4f, 6f, 8f, 10f, 12f, 14f, 10f, 12f], Drown());

        var (map, player, state) = Alone(static m =>
            m.Block(new Vector3(-400f, -400f, 0f), new Vector3(400f, 400f, 400f), SuperContents.Water));
        using (map)
        {
            map.Run(QuakeHazards.AirSupply - 0.5f);
            Assert.Equal(3, player.WaterLevel);
            Assert.Equal(100f, player.Health);
            map.Run(1f);
            Assert.Equal(96f, player.Health);
            map.Run(1f);
            Assert.Equal(90f, player.Health);
            state.GivePowerup(QuakePowerups.Wetsuit, QuakeTestMap.Now, 30f);
            map.Run(3f);
            Assert.Equal(90f, player.Health);
        }

        static float[] Drown()
        {
            var steps = new float[8];
            float damage = 2f;
            for (int i = 0; i < steps.Length; i++)
                steps[i] = damage = QuakeHazards.NextDrownDamage(damage);
            return steps;
        }
    }

    [Theory]
    [InlineData(150f, 100f)]
    [InlineData(500f, 95f)]
    public void LongFallsHurt(float height, float health)
    {
        var (map, player, _) = Alone();
        using (map)
        {
            map.Place(player, new Vector3(0f, 0f, height));
            map.Run(2f);
            Assert.True(QuakeGame.OnGround(player));
            Assert.Equal(health, player.Health);
        }
    }

    // ----- health -----

    [Fact]
    public void MegahealthDecaysAndHealingHasLimits()
    {
        var (map, player, state) = Alone();
        using (map)
        {
            Assert.False(map.Game.Combat.Heal(player, 25f));
            Assert.True(map.Game.Combat.Heal(player, 3f, beyondMaximum: true));
            state.Items |= QuakeItems.SuperHealth;
            Assert.Equal(103f, player.Health);
            map.Run(2.2f);
            Assert.InRange(player.Health, 100.5f, 101.5f);
            Assert.True(state.Items.HasFlag(QuakeItems.SuperHealth));
            map.Run(2f);
            Assert.Equal(100f, player.Health);
            Assert.False(state.Items.HasFlag(QuakeItems.SuperHealth));

            player.Health = 90f;
            Assert.True(map.Game.Combat.Heal(player, 25f));
            Assert.Equal(100f, player.Health);
        }
    }

    // ----- grappling hook -----

    [Fact]
    public void TheHookPullsItsOwnerToTheWall()
    {
        var (map, player, state) = Alone(static m =>
        {
            m.Cvars["g_grapple_offhand"] = "1";
            m.Block(new Vector3(600f, -400f, 0f), new Vector3(650f, 400f, 800f));
        });
        using (map)
        {
            TestInput input = map.Inputs[player];
            input.ButtonHook = true;
            map.Run(0.1f);
            Assert.NotNull(state.Grapple.Hook);
            Assert.False(state.Grapple.Attached);
            map.Run(1f);
            Assert.True(state.Grapple.Attached);
            map.Run(1.5f);
            Assert.True(player.Origin.X > 400f, $"{player.Origin}");

            input.ButtonHook = false;
            map.Run(0.1f);
            Assert.Null(state.Grapple.Hook);
            Assert.False(state.Grapple.Attached);
            Assert.DoesNotContain(Api.Entities.All!, static entity => entity.ClassName == "hook" && !entity.IsFreed);
        }
    }

    [Fact]
    public void OnlyWhoeverHasAHookCanUseIt()
    {
        var (map, player, state) = Alone();
        using (map)
        {
            TestInput input = map.Inputs[player];
            input.ButtonHook = true;
            map.Run(0.1f);
            Assert.Null(state.Grapple.Hook);
            state.Items |= QuakeItems.Grapple;
            map.Run(0.1f);
            Assert.NotNull(state.Grapple.Hook);
            QuakeGame.Hurt(player, null, null, 500f, QuakeDeathType.Trap);
            Assert.Null(state.Grapple.Hook);
        }
    }

    // ----- death -----

    [Fact]
    public void ObituariesNameTheKiller()
    {
        Assert.Equal("mario fell to their death", QuakeDeath.Obituary(QuakeDeathType.Fall, "mario", null));
        Assert.Equal("mario was grounded by luigi", QuakeDeath.Obituary(QuakeDeathType.Fall, "mario", "luigi"));
        Assert.Equal("mario met a spike", QuakeDeath.Obituary(QuakeDeathType.HurtTrigger, "mario", null, "met a spike"));
        Assert.Null(QuakeDeath.Obituary(QuakeDeathType.Weapon, "mario", "luigi"));
        foreach (QuakeDeathType type in Enum.GetValues<QuakeDeathType>())
            Assert.Equal(type, QuakeDeath.FromHostName(QuakeDeath.HostName(type)));
    }

    [Fact]
    public void WhoeverPushedAPlayerIntoLavaGetsTheKill()
    {
        var (map, player, _) = Alone();
        using (map)
        {
            var lines = new List<string>();
            map.Game.Announced += lines.Add;
            var (attacker, _, _) = map.Join("luigi");
            map.Place(attacker, new Vector3(300f, 0f, Standing));
            QuakeGame.Hurt(player, attacker, attacker, 1f, QuakeDeathType.Trap);
            map.Game.Combat.HurtByMap(player, 500f, QuakeDeathType.Lava);
            Assert.False(QuakeGame.IsAlive(player));
            Assert.Equal(["mario was cooked by luigi"], lines);
        }
    }

    [Fact]
    public void LagCompensationPutsPlayersBackOnlyForTheShot()
    {
        var (map, player, _) = Alone();
        using (map)
        {
            var (shooter, _, _) = map.Join("luigi");
            map.Run(0.3f);
            Vector3 before = player.Origin;
            float start = QuakeTestMap.Now;
            map.Place(player, before + new Vector3(60f, 0f, 0f));
            map.Run(0.1f);
            Vector3 now = player.Origin;
            Vector3 seen = default;
            QuakeAntilag.Run(map.Game, shooter, QuakeTestMap.Now - start + 0.05f, () => seen = player.Origin);
            Assert.Equal(before.X, seen.X, 1f);
            Assert.Equal(now, player.Origin);
        }
    }
}
