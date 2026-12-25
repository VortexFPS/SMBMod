using System.Numerics;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Turrets;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using SMBMod.Tests.Core;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using Xunit;

namespace SMBMod.Tests.Gametypes;

[Collection("GlobalState")]
public sealed class TurretTests
{
    private static readonly QuakeTurretId[] Contact =
        [QuakeTurretId.PotatoMine, QuakeTurretId.Barricade, QuakeTurretId.SpikeBlockade, QuakeTurretId.Bouncer, QuakeTurretId.LaserWall, QuakeTurretId.Ufo];

    /// <summary>Those that help, block or surprise, but shoot at nobody.</summary>
    private static readonly QuakeTurretId[] Peaceful =
    [
        QuakeTurretId.Sunflower, QuakeTurretId.Walnut, QuakeTurretId.ConcreteBarrier, QuakeTurretId.WorldTree, QuakeTurretId.Totem, QuakeTurretId.AngelStatue,
        QuakeTurretId.JumpingCastle, QuakeTurretId.Swings, QuakeTurretId.SmallPresent, QuakeTurretId.DeluxePresent, QuakeTurretId.ExtravagantPresent,
        QuakeTurretId.FlyTrap, QuakeTurretId.Frog,
    ];

    public static TheoryData<QuakeTurretId> AllTurrets => [.. QuakeTurrets.All.ToArray().Select(d => d.Id)];
    public static TheoryData<QuakeTurretId> Shooters => [.. QuakeTurrets.All.ToArray().Select(d => d.Id).Except(Contact).Except(Peaceful)];
    public static TheoryData<QuakeTurretId> ContactTurrets => [.. Contact];

    private static QuakeTurret Put(QuakeTurretsModule m, QuakeTurretId id, Entity? builder = null, float height = 1f)
        => m.Turrets.Spawn(id, new Vector3(0f, 0f, height - QuakeTurrets.Get(id).Mins.Z), 0f, builder)!;

    [Fact]
    public void There_are_54_turrets() => Assert.Equal(54, QuakeTurrets.All.Length);

    [Theory, MemberData(nameof(AllTurrets))]
    public void Every_turret_stands_on_a_map_takes_damage_and_breaks(QuakeTurretId id)
    {
        QuakeTurretsModule m = new();
        QuakeTurretDef def = QuakeTurrets.Get(id);
        using QuakeTestMap map = ModeFixture.Start(m, x => x.Add(def.ClassName, new Vector3(0f, 0f, 2f - def.Mins.Z), ("level", "1")));
        QuakeTurret turret = Assert.Single(m.Turrets.All);
        Assert.Equal(id, turret.Def.Id);
        Assert.Equal(1, turret.Level);
        Entity monster = ModeFixture.Monster(new Vector3(1500f, 0f, 24f));
        map.Run(0.2f);
        Entity body = turret.Edict;
        float before = body.Health;
        Assert.True(before > 0f);
        ModeFixture.Hurt(body, monster, 5f);
        Assert.Equal(before - 5f, body.Health, 0.01f);

        QuakeTurret? destroyed = null;
        m.Turrets.Destroyed += (t, by) => { destroyed = t; Assert.Same(monster, by); };
        ModeFixture.Kill(body, monster);
        Assert.Same(turret, destroyed);
        Assert.True(turret.IsRemoved);
        Assert.DoesNotContain(turret, m.Turrets.All);
        map.Run(0.5f);
    }

    [Theory, MemberData(nameof(Shooters))]
    public void Shooters_track_a_monster_and_hurt_it(QuakeTurretId id)
    {
        QuakeTurretsModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m);
        QuakeTurret turret = Put(m, id);
        Entity monster = ModeFixture.Monster(new Vector3(120f, 0f, 24.1f));
        bool tracked = false;
        for (int i = 0; i < 60 && (monster.Health >= 5000f || !tracked); i++)
        {
            map.Run(0.25f);
            tracked |= turret.Enemy == monster;
        }
        Assert.True(tracked, "never took aim");
        Assert.True(monster.Health < 5000f, "never hurt it");
    }

    [Theory, MemberData(nameof(ContactTurrets))]
    public void Contact_turrets_hurt_who_comes_close(QuakeTurretId id)
    {
        QuakeTurretsModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m);
        QuakeTurretDef def = QuakeTurrets.Get(id);
        bool above = id == QuakeTurretId.Ufo;
        QuakeTurret turret = Put(m, id, height: above ? 110f : 1f);
        float x = above || def.Has(QuakeTurretFlags.NonSolid) ? 0f : def.Maxs.X + 20f;
        Entity monster = ModeFixture.Monster(new Vector3(x, 0f, 24.1f));
        map.Run(5f);
        Assert.True(monster.Health < 5000f);
        Assert.False(turret.IsRemoved);
    }

    [Fact]
    public void A_turning_turret_turns_its_head_towards_the_target()
    {
        QuakeTurretsModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m);
        QuakeTurret turret = Put(m, QuakeTurretId.PlasmaCannon);
        ModeFixture.Monster(new Vector3(200f, 100f, 24.1f));
        map.Run(3f);
        Assert.InRange(turret.HeadAngles.Y, 22f, 31f);
        Assert.InRange(turret.Head!.Angles.Y, 22f, 31f);
    }

    [Fact]
    public void Turrets_spare_charmed_monsters_and_do_not_shoot_through_walls()
    {
        QuakeTurretsModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m, x => x.Block(new(60f, -400f, 0f), new(80f, 400f, 400f)));
        QuakeTurret turret = Put(m, QuakeTurretId.PlasmaCannon);
        var (player, _, _) = map.Join();
        Entity behind = ModeFixture.Monster(new Vector3(150f, 0f, 24.1f)), friend = ModeFixture.Monster(new Vector3(45f, 0f, 24.1f));
        friend.Smb().Charmer = player;
        map.Run(3f);
        Assert.Equal(5000f, behind.Health);
        Assert.Equal(5000f, friend.Health);
        Assert.NotSame(friend, turret.Enemy);
    }

    [Fact]
    public void An_upgrade_makes_a_turret_stronger_up_to_the_highest_level()
    {
        QuakeTurretsModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m);
        QuakeTurret turret = Put(m, QuakeTurretId.PlasmaCannon);
        float damage = turret.Damage, health = turret.Edict.MaxHealth;
        for (int i = 0; i < QuakeTurrets.MaxLevel; i++) Assert.True(m.Turrets.Upgrade(turret));
        Assert.False(m.Turrets.Upgrade(turret));
        Assert.True(turret.Damage > damage);
        Assert.True(turret.Edict.MaxHealth > health);
    }

    [Fact]
    public void Helpers_heal_revive_weaken_and_slow()
    {
        QuakeTurretsModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m);
        var (player, _, _) = map.Join();
        map.Place(player, new Vector3(0f, 100f, 25f));
        map.Run(0.1f);
        player.Health = 50f;
        QuakeTurret tree = Put(m, QuakeTurretId.WorldTree);
        map.Run(3f);
        Assert.True(player.Health > 50f);
        m.Turrets.Remove(tree);

        QuakeTurret hurt = m.Turrets.Spawn(QuakeTurretId.Walnut, new Vector3(100f, 0f, 1f - QuakeTurrets.Get(QuakeTurretId.Walnut).Mins.Z), 0f)!;
        hurt.Edict.Health = hurt.Edict.MaxHealth * 0.1f;
        QuakeTurret angel = Put(m, QuakeTurretId.AngelStatue);
        map.Run(1f);
        Assert.True(hurt.Edict.Health > hurt.Edict.MaxHealth * 0.5f);
        Assert.True(angel.Edict.Health < angel.Edict.MaxHealth);
        m.Turrets.Remove(angel);
        m.Turrets.Remove(hurt);

        Entity monster = ModeFixture.Monster(new Vector3(100f, 0f, 24.1f));
        QuakeTurret totem = Put(m, QuakeTurretId.Totem);
        map.Run(2f);
        Assert.True(StatusEffectManager.IsActive(monster, QuakeStatusEffectId.Weakness));
        m.Turrets.Remove(totem);
        Put(m, QuakeTurretId.Frog);
        map.Run(5f);
        Assert.True(StatusEffectManager.IsActive(monster, QuakeStatusEffectId.Slowness));
    }

    [Fact]
    public void Playground_turrets_throw_visitors_about()
    {
        foreach (QuakeTurretId id in new[] { QuakeTurretId.JumpingCastle, QuakeTurretId.Swings })
        {
            QuakeTurretsModule m = new();
            using QuakeTestMap map = ModeFixture.Start(m);
            var (player, _, _) = map.Join();
            Put(m, id);
            map.Place(player, new Vector3(0f, 0f, 30f));
            float fastest = 0f;
            for (int i = 0; i < 40; i++)
            {
                map.Run(0.02f);
                fastest = MathF.Max(fastest, player.Velocity.Length());
            }
            Assert.True(fastest > 100f, id.ToString());
        }
    }

    [Fact]
    public void A_sunflower_makes_fuel_that_players_pick_up()
    {
        QuakeTurretsModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m);
        Put(m, QuakeTurretId.Sunflower);
        for (int i = 0; i < 60 && !m.Turrets.Fuel.Cans.Any(); i++) map.Run(0.5f);
        Entity can = m.Turrets.Fuel.Cans.First();
        var (player, _, _) = map.Join();
        map.Run(2f);
        map.Place(player, can.Origin + new Vector3(0f, 0f, 26f));
        map.Run(1f);
        Assert.True(m.Turrets.Fuel.Of(player) > 0);
    }

    [Fact]
    public void A_flytrap_returns_a_monsters_shot()
    {
        QuakeTurretsModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m);
        QuakeTurret trap = Put(m, QuakeTurretId.FlyTrap);
        Entity monster = ModeFixture.Monster(new Vector3(300f, 0f, 24.1f));
        Entity shot = QuakeProjectileManager.Launch(new Shot(monster, QuakeWeaponId.None, new Vector3(260f, 0f, 30f), new Vector3(-300f, 0f, 0f))
        {
            Damage = 10f, DeathType = "test", Look = QuakeProjectileId.ScragSpike,
        });
        for (int i = 0; i < 100 && !shot.IsFreed && shot.Velocity.X < 0f; i++) map.Run(0.014f);
        Assert.False(shot.IsFreed);
        Assert.Same(trap.Edict, shot.Owner);
        Assert.True(shot.Velocity.X > 0f);
    }

    [Fact]
    public void A_present_leaves_something_behind()
    {
        int turrets = 0, fuel = 0;
        for (int i = 0; i < 12; i++)
        {
            QuakeTurretsModule m = new();
            using QuakeTestMap map = ModeFixture.Start(m);
            m.Turrets.Destroy(Put(m, QuakeTurretId.DeluxePresent), null);
            map.Run(0.1f);
            turrets += m.Turrets.All.Count;
            fuel += m.Turrets.Fuel.Cans.Count();
        }
        Assert.True(turrets > 0);
        Assert.True(turrets + fuel >= 8);
    }
}
