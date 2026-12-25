using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Vehicles;
using SMBMod.Shared;
using SMBMod.Tests.Core;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;
using Xunit;
using Qc = SMBMod.Server.Weapons.Qc;

namespace SMBMod.Tests.Gametypes;

[Collection("GlobalState")]
public sealed class VehicleTests
{
    private static void UseKey(Entity player) => MutatorHooks.FirePlayerUseKey(player);

    private static bool Finite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);

    [Theory]
    [InlineData("triton")]
    [InlineData("hotrod")]
    [InlineData("atv")]
    [InlineData("bulldozer")]
    [InlineData("forklift")]
    [InlineData("apc")]
    public void Every_builtin_vehicle_settles_drives_and_reverses(string name)
    {
        QuakeVehiclesModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m, t => t.Add("func_vehicle_builtins", new Vector3(0f, 0f, 80f), ("netname", name)));
        var (player, _, input) = map.Join();
        map.Place(player, new Vector3(0f, 2000f, 25f));
        map.Run(3f);
        QuakeVehicle car = Assert.Single(m.Vehicles.All);
        Assert.Equal(name, car.Name);
        Assert.True(Finite(car.Origin));
        Assert.InRange(car.Origin.Z, -10f, 120f);
        Assert.True(car.Up.Z > 0.9f, $"lies at {car.Up}");
        // The triton is only four springs and a weight, and keeps bouncing.
        if (name != "triton") Assert.True(car.Velocity.Length() < 20f, $"still moves {car.Velocity}");

        map.Place(player, new Vector3(car.Origin.X, car.Origin.Y + 90f, 25f));
        UseKey(player);
        Assert.Same(player, car.Driver);
        Assert.Same(car, m.Vehicles.VehicleOf(player));
        Vector3 start = car.Origin, ahead = car.Forward;
        input.MoveValues = new Vector3(400f, 0f, 0f);
        map.Run(2f);
        Assert.True(Finite(car.Origin));
        float gone = Vector3.Dot(car.Origin - start, ahead);
        Assert.True(gone > 50f, $"went {gone}");
        Assert.True(Vector3.Distance(player.Origin, car.Origin) < 100f);
        float fast = Vector3.Dot(car.Velocity, car.Forward);
        input.MoveValues = new Vector3(-400f, 0f, 0f);
        map.Run(5f);
        // The original gives the triton no brakes, so it only rolls out.
        Assert.True(Vector3.Dot(car.Velocity, car.Forward) < (name == "triton" ? fast : -10f), $"moves {car.Velocity}");

        input.MoveValues = Vector3.Zero;
        UseKey(player);
        Assert.Null(car.Driver);
        Assert.Equal(MoveType.Walk, player.MoveType);
        Assert.Equal(Solid.SlideBox, player.Solid);
        map.Run(1f);
        Assert.False(Api.Trace.Trace(player.Origin, player.Mins, player.Maxs, player.Origin, MoveFilter.Normal, player).StartSolid);
    }

    [Fact]
    public void Steering_turns_the_car_the_way_the_player_presses()
    {
        QuakeVehiclesModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m, t => t.Add("vehicle_hotrod", new Vector3(0f, 0f, 80f)));
        var (player, _, input) = map.Join();
        map.Place(player, new Vector3(0f, 2000f, 25f));
        map.Run(2f);
        QuakeVehicle car = Assert.Single(m.Vehicles.All);
        map.Place(player, new Vector3(car.Origin.X, car.Origin.Y + 90f, 25f));
        UseKey(player);
        Vector3 before = car.Forward, right = Vector3.Cross(before, Vector3.UnitZ);
        input.MoveValues = new Vector3(400f, 400f, 0f);
        map.Run(1.5f);
        Assert.True(Vector3.Dot(car.Forward, right) > 0.05f, $"{before} to {car.Forward}");
    }

    [Fact]
    public void A_passenger_rides_along_and_a_dead_driver_gets_out()
    {
        QuakeVehiclesModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m, t => t.Add("vehicle_hotrod", new Vector3(0f, 0f, 80f)));
        var (driver, _, _) = map.Join("driver");
        var (friend, _, _) = map.Join("friend");
        var (third, _, _) = map.Join("third");
        foreach (Entity p in new Entity[] { driver, friend, third }) map.Place(p, new Vector3(0f, 2000f, 25f));
        map.Run(1f);
        QuakeVehicle car = Assert.Single(m.Vehicles.All);
        foreach (Entity p in new Entity[] { driver, friend, third }) { map.Place(p, new Vector3(car.Origin.X, car.Origin.Y + 90f, 25f)); UseKey(p); }
        Assert.Same(driver, car.Driver);
        Assert.Same(friend, Assert.Single(car.Passengers));
        Assert.Null(m.Vehicles.VehicleOf(third));
        ModeFixture.Kill(third, third);
        m.Vehicles.Leave(friend);
        Assert.Empty(car.Passengers);
        ModeFixture.Kill(driver, driver);
        Assert.Null(car.Driver);
        Assert.Null(m.Vehicles.VehicleOf(driver));
    }

    [Fact]
    public void A_car_runs_monsters_over()
    {
        QuakeVehiclesModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m, t => t.Add("vehicle_hotrod", new Vector3(0f, 0f, 80f)));
        var (player, _, input) = map.Join();
        map.Place(player, new Vector3(0f, 2000f, 25f));
        map.Run(2f);
        QuakeVehicle car = Assert.Single(m.Vehicles.All);
        map.Place(player, new Vector3(car.Origin.X, car.Origin.Y + 90f, 25f));
        Entity monster = ModeFixture.Monster(car.Origin + car.Forward * 500f + new Vector3(0f, 0f, 10f), 5000f);
        UseKey(player);
        input.MoveValues = new Vector3(400f, 0f, 0f);
        map.Run(4f);
        Assert.True(monster.Health < 5000f);
    }

    [Fact]
    public void The_cvar_leaves_vehicles_out()
    {
        QuakeVehiclesModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m, t =>
        {
            t.Cvars["g_func_vehicle"] = "0";
            t.Add("vehicle_hotrod", new Vector3(0f, 0f, 80f));
        });
        map.Run(0.5f);
        Assert.Empty(m.Vehicles.All);
    }

    // ----- Tank -----

    private static (QuakeTestMap Map, QuakeVehiclesModule Module, Player Player, QuakePlayerState State, TestInput Input) InTank(TankWeapon weapon = TankWeapon.Rockets)
    {
        QuakeVehiclesModule m = new();
        QuakeTestMap map = ModeFixture.Start(m, t => t.Add("item_tank", new Vector3(0f, 0f, 8f), ("target", "x")));
        var (player, state, input) = map.Join();
        map.Place(player, new Vector3(600f, 0f, 25f));
        player.Health = 80f;
        player.SetResourceExplicit(ResourceType.Armor, 40f);
        state.ArmorType = QuakeArmorType.Yellow;
        map.Run(0.1f);
        map.Place(player, new Vector3(0f, 0f, 25f));
        map.Run(0.2f);
        QuakeTank? tank = m.Tanks.Of(player);
        Assert.NotNull(tank);
        tank.Weapon = weapon;
        return (map, m, player, state, input);
    }

    [Fact]
    public void Picking_up_a_tank_and_leaving_it_restores_the_player()
    {
        var (map, m, player, state, _) = InTank();
        using (map)
        {
            Assert.Equal(250f, player.Health);
            Assert.True(state.Items.HasFlag(QuakeItems.Tank));
            Assert.Equal(new Vector3(32f, 32f, 27f), player.Maxs);
            Entity item = Api.Entities.All!.Single(e => !e.IsFreed && e.ClassName == "item_tank");
            Assert.Equal(Solid.Not, item.Solid);
            map.Run(5f);
            Assert.InRange(player.Health, 246f, 249f);
            Entity wreck = m.Tanks.Of(player)!.Edict;
            UseKey(player);
            Assert.Null(m.Tanks.Of(player));
            Assert.InRange(player.Health, 79f, 80f);
            Assert.InRange(player.GetResource(ResourceType.Armor), 39f, 40f);
            Assert.Equal(QuakeArmorType.Yellow, state.ArmorType);
            Assert.False(state.Items.HasFlag(QuakeItems.Tank));
            Assert.True(player.Velocity.Z > 200f);
            Assert.Equal("doomedtank", wreck.ClassName);
            map.Place(player, new Vector3(1500f, 0f, 25f));
            map.Run(3.2f);
            Assert.True(wreck.IsFreed || wreck.ClassName == "deadtank");
            map.Run(17f);
            Assert.Equal(Solid.Trigger, item.Solid);
        }
    }

    [Fact]
    public void Killing_the_tank_throws_the_driver_out_alive()
    {
        var (map, m, player, _, _) = InTank();
        using (map)
        {
            var (enemy, _, _) = map.Join("enemy");
            float before = player.Health;
            ModeFixture.Hurt(player, enemy, 100f);
            Assert.Equal(before - 25f, player.Health, 1f);
            ModeFixture.Kill(player, enemy);
            Assert.True(Qc.IsAlive(player));
            Assert.Equal(20f, player.Health);
            Assert.Null(m.Tanks.Of(player));
        }
    }

    [Theory]
    [InlineData(TankWeapon.BigGun)]
    [InlineData(TankWeapon.AutoCannon)]
    [InlineData(TankWeapon.Rockets)]
    [InlineData(TankWeapon.BigRockets)]
    [InlineData(TankWeapon.GuidedRockets)]
    [InlineData(TankWeapon.Mines)]
    [InlineData(TankWeapon.Plasma)]
    public void Every_tank_weapon_hurts(TankWeapon weapon)
    {
        var (map, m, player, _, input) = InTank(weapon);
        using (map)
        {
            QuakeTank tank = m.Tanks.Of(player)!;
            foreach (TankPlasma plasma in weapon == TankWeapon.Plasma ? Enum.GetValues<TankPlasma>() : [TankPlasma.Normal])
            {
                tank.Plasma = plasma;
                tank.WideCannon = false;
                map.Place(player, new Vector3(0f, 0f, 17f));
                player.Velocity = Vector3.Zero;
                input.ViewAngles = player.ViewAngles = player.Angles = Vector3.Zero;
                map.Run(0.5f);
                Entity monster = ModeFixture.Monster(player.Origin + new Vector3(weapon == TankWeapon.Mines ? 380f : 300f, 0f, 8f), 5000f);
                int shots = tank.ShotsFired;
                input.ButtonAttack1 = true;
                map.Run(0.1f);
                input.ButtonAttack1 = false;
                map.Run(weapon == TankWeapon.Mines ? 9f : 4f);
                Assert.True(tank.ShotsFired > shots);
                Assert.True(monster.Health < 5000f, $"{weapon} {plasma} did nothing");
                Qc.Remove(monster);
            }
        }
    }

    [Fact]
    public void A_tank_rams_monsters_and_other_tanks_and_blows_its_horn()
    {
        var (map, m, player, _, input) = InTank();
        using (map)
        {
            QuakeTank tank = m.Tanks.Of(player)!;
            Entity monster = ModeFixture.Monster(player.Origin + new Vector3(60f, 0f, 0f));
            player.Velocity = new Vector3(400f, 0f, 0f);
            m.Tanks.Touch(tank, monster);
            Assert.Equal(5000f - 20f, monster.Health, 1f);
            Assert.True(monster.Velocity.X > 100f);
            float health = monster.Health;
            input.ButtonCrouch = true;
            map.Run(0.2f);
            input.ButtonCrouch = false;
            Assert.True(monster.Health < health - 20f);

            var (rival, _, _) = map.Join("rival");
            Assert.NotNull(m.Tanks.Enter(rival));
            map.Run(0.2f);
            player.Velocity = new Vector3(400f, 0f, 0f);
            rival.Velocity = Vector3.Zero;
            m.Tanks.Touch(tank, rival);
            Assert.Equal(800f, rival.Velocity.X, 1f);
        }
    }

    [Fact]
    public void Jump_is_a_turbo_and_no_jump()
    {
        var (map, _, player, _, input) = InTank();
        using (map)
        {
            input.ViewAngles = player.ViewAngles = Vector3.Zero;
            map.Run(0.5f);
            float z = player.Origin.Z;
            input.ButtonJump = true;
            map.Run(0.3f);
            Assert.True(player.Velocity.X > 400f, $"{player.Velocity}");
            Assert.Equal(z, player.Origin.Z, 2f);
        }
    }
}
