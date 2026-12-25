using System.Numerics;
using SMBMod.Server.Champions;
using SMBMod.Server.Gametypes;
using SMBMod.Server.Shop;
using SMBMod.Server.Turrets;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using SMBMod.Tests.Core;
using VortexArena.Common.Math;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using Xunit;

namespace SMBMod.Tests.Gametypes;

[Collection("GlobalState")]
public sealed class TowerDefenseTests
{
    private static QuakeTestMap Start(QuakeTurretsModule m, string waves = "1", string monsters = "2 grunt", string delay = "3", float tower = -600f, string spawnTime = "0.2", params (string, string)[] keys)
        => ModeFixture.Start(m, x => x
            .Add("td_manager", new Vector3(0f, 0f, 500f), [("delay", delay), ("count", waves), ("spawnflags", "3"), ("cnt", "1"), ("spawntime", spawnTime), .. keys])
            .Add("td_wave", new Vector3(0f, 0f, 500f), ("wave", "1"), ("netname", monsters))
            .Add("td_spawnpoint", new Vector3(900f, 0f, 40f), ("target", "keep"), ("angle", "180"))
            .Add("td_spawnpoint_boss", new Vector3(900f, 600f, 40f))
            .Add("td_tower", new Vector3(tower, 0f, 25f), ("targetname", "keep"), ("health", "1000"))
            .Add("td_chest", new Vector3(0f, 800f, 1f), ("count", "40")));

    private static void Until(QuakeTestMap map, TowerDefense td, TowerDefensePhase phase, float seconds = 30f)
    {
        for (float t = 0f; t < seconds && td.Phase != phase; t += 0.1f) map.Run(0.1f);
        Assert.Equal(phase, td.Phase);
    }

    [Fact]
    public void BuilderFollowsTheCurrentChampionEvenWhenItsEnumNameDiffers()
    {
        using var fixture = new Champions.ChampionFixture();
        TurretBuilder builder = fixture.Map.Mod.Modules.OfType<QuakeTurretsModule>().Single().Builder;
        fixture.Champion.Transform(QuakeChampionId.PoopHead, 0f, 100f);
        Assert.Equal(QuakeTurretId.Potty, builder.Selected(fixture.Player).Id);
        fixture.Champion.EndForm();
        Assert.Equal("Ranger", builder.Selected(fixture.Player).Champion);
    }

    [Fact]
    public void Nothing_happens_without_a_manager()
    {
        QuakeTurretsModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m);
        map.Join();
        map.Run(3f);
        Assert.Null(m.Turrets.Defense);
        Assert.Empty(ModeFixture.WaveStates(map));
    }

    [Fact]
    public void A_wave_is_built_for_fought_and_won()
    {
        QuakeTurretsModule m = new();
        using QuakeTestMap map = Start(m);
        var (player, _, _) = map.Join();
        TowerDefense td = m.Defense;
        Assert.Equal(TowerDefensePhase.Init, td.Phase);
        Until(map, td, TowerDefensePhase.Build);
        Assert.Equal(1, td.Wave);
        Assert.Equal(2, td.MonstersTotal);
        Assert.InRange(td.TimeLeft, 5f, 6f); // twice as long before the first wave
        Until(map, td, TowerDefensePhase.Combat);
        map.Run(2f);
        Entity[] monsters = [.. td.Monsters];
        Assert.Equal(2, monsters.Length);
        map.Run(2.5f); // they are safe right after they come in
        foreach (Entity monster in monsters) ModeFixture.Kill(monster, player);
        Until(map, td, TowerDefensePhase.Win);
        Assert.Equal(2, td.ScoreOf(player).Kills);
        Assert.True(m.Turrets.Fuel.LooseAmount > 0);

        string? next = null;
        map.Game.LevelChangeRequested += level => next = level;
        map.Run(11f);
        Assert.Equal("td", next);
        List<HordeWaveMessage> sent = ModeFixture.WaveStates(map);
        Assert.All(sent, s => Assert.True(s.Flags.HasFlag(WaveFlags.TowerDefence | WaveFlags.Active)));
        Assert.Contains(sent, s => s.Phase == WavePhase.Build && s.PhaseTimeLeft > 0f);
        Assert.Contains(sent, s => s.Phase == WavePhase.Combat && s.MonstersRemaining == 2 && s.MonstersTotal == 2 && s.Lives == 1);
        Assert.Contains(sent, s => s.Phase == WavePhase.Victory && s.MonstersRemaining == 0);
    }

    [Fact]
    public void Monsters_walk_to_the_tower_and_the_game_is_lost_when_it_falls()
    {
        QuakeTurretsModule m = new();
        // A short spawn interval would overlap the grunts and block the entire line.
        using QuakeTestMap map = Start(m, monsters: "3 grunt", tower: 400f, spawnTime: "0.001");
        var (player, _, _) = map.Join();
        map.Place(player, new Vector3(-3000f, 3000f, 25f));
        TowerDefense td = m.Defense;
        Until(map, td, TowerDefensePhase.Combat);
        DefenseTower tower = td.Towers[0];
        ModeFixture.Hurt(tower.Edict, player, 100f);
        Assert.Equal(1000f, tower.Edict.Health); // players do it no harm
        for (int i = 0; i < 400 && tower.Edict.Health >= 1000f; i++) map.Run(0.1f);
        Assert.True(tower.Edict.Health < 1000f, "no monster reached the tower");
        ModeFixture.Kill(tower.Edict, td.Monsters.First());
        Assert.Equal(TowerDefensePhase.Lose, td.Phase);
        string? next = null;
        map.Game.LevelChangeRequested += level => next = level;
        map.Run(6f);
        Assert.Equal("td", next);
    }

    [Fact]
    public void Players_build_repair_upgrade_and_sell_with_fuel()
    {
        QuakeTurretsModule m = new();
        using QuakeTestMap map = Start(m, delay: "200");
        var (player, _, input) = map.Join();
        TowerDefense td = m.Defense;
        TurretBuilder builder = m.Builder;
        map.Place(player, new Vector3(0f, -600f, 25f));
        QuakeTurretDef def = builder.Selected(player);
        Assert.Equal("Ranger", def.Champion);
        builder.SetMode(player, BuildMode.Build);
        Assert.Equal(BuildResult.WrongPhase, builder.Build(player, def));
        Until(map, td, TowerDefensePhase.Build);
        Assert.Equal(BuildResult.NoFuel, builder.Build(player, def));

        m.Turrets.Fuel.Give(player, 1000);
        input.ButtonAttack1 = true;
        map.Run(0.1f);
        input.ButtonAttack1 = false;
        map.Run(0.7f);
        QuakeTurret turret = Assert.Single(m.Turrets.All);
        Assert.Same(player, turret.Builder);
        Assert.Equal(1000 - def.Cost, m.Turrets.Fuel.Of(player));
        Assert.Equal(def.Units, td.Units);
        Assert.True(builder.IsBadPlace(turret.Edict.Origin, def));
        Assert.False(builder.IsBadPlace(turret.Edict.Origin + new Vector3(200f, 0f, 0f), def));

        TurretBuilder tool = builder;
        tool.SetMode(player, BuildMode.Tool);
        input.ViewAngles = player.ViewAngles = QMath.FixedVecToAngles(turret.Edict.Origin - player.Origin - player.ViewOfs);
        Assert.Same(turret, tool.LookingAt(player));
        Assert.Equal(BuildResult.FullHealth, tool.Use(player));
        turret.Edict.Health = turret.Edict.MaxHealth * 0.5f;
        map.Run(0.5f);
        Assert.Equal(BuildResult.Done, tool.Use(player));
        Assert.Equal(turret.Edict.MaxHealth * 0.6f, turret.Edict.Health, 0.5f);

        QuakeRadialMenu menu = Assert.IsType<QuakeRadialMenu>(QuakeRadialMenus.For(player));
        Assert.Equal(QuakeRadialMenus.Tool, menu.Id);
        menu.Choose(player, (int)BuildTool.Upgrade);
        Assert.Equal((int)BuildTool.Upgrade, menu.Current(player));
        map.Run(0.5f);
        int fuel = m.Turrets.Fuel.Of(player);
        Assert.Equal(BuildResult.Done, tool.Use(player));
        Assert.Equal(1, turret.Level);
        Assert.Equal(fuel - QuakeTurrets.UpgradeCost(0), m.Turrets.Fuel.Of(player));

        JesterBehavior.ChangeTowerLevel!(player, -1);
        Assert.Equal(0, turret.Level);
        JesterBehavior.ChangeTowerLevel!(player, 1);
        Assert.Equal(1, turret.Level);
        tool.Select(player, (int)BuildTool.Sell);
        map.Run(0.7f);
        int worth = TurretBuilder.Worth(turret);
        fuel = m.Turrets.Fuel.Of(player);
        Assert.Equal(BuildResult.Done, tool.Use(player));
        Assert.Equal(fuel + worth, m.Turrets.Fuel.Of(player));
        Assert.Empty(m.Turrets.All);
        Assert.Equal(1, td.ScoreOf(player).Built);
        Assert.Equal(1, td.ScoreOf(player).Upgrades);
    }

    [Fact]
    public void There_is_a_limit_to_the_units_and_no_room_next_to_the_tower()
    {
        QuakeTurretsModule m = new();
        using QuakeTestMap map = Start(m, delay: "200", keys: ("currentammo", "3"));
        var (player, _, _) = map.Join();
        Until(map, m.Defense, TowerDefensePhase.Build);
        m.Turrets.Fuel.Give(player, 2000);
        QuakeTurretDef def = QuakeTurrets.All.ToArray().MinBy(d => d.Units)!;
        map.Place(player, new Vector3(-480f, 0f, 25f));
        Assert.Equal(BuildResult.NoPlace, m.Builder.Build(player, def));
        map.Place(player, new Vector3(0f, -600f, 25f));
        Assert.Equal(BuildResult.Done, m.Builder.Build(player, def));
        map.Place(player, new Vector3(0f, -1000f, 25f));
        Assert.Equal(BuildResult.NoUnits, m.Builder.Build(player, def));
    }

    [Fact]
    public void A_chest_holds_fuel_once_per_wave_and_the_ready_shorten_the_wait()
    {
        QuakeTurretsModule m = new();
        using QuakeTestMap map = Start(m, delay: "200");
        var (player, _, _) = map.Join();
        Until(map, m.Defense, TowerDefensePhase.Build);
        map.Place(player, new Vector3(-41f, 800f, 25f));
        Entity chest = VortexArena.Common.Services.Api.Entities.FindByClass("td_chest").First();
        chest.Touch!(chest, player);
        int there = m.Turrets.Fuel.LooseAmount + m.Turrets.Fuel.Of(player);
        Assert.Equal(80, there); // 40, twice for the skill
        chest.Touch!(chest, player);
        Assert.Equal(there, m.Turrets.Fuel.LooseAmount + m.Turrets.Fuel.Of(player));

        Assert.True(m.Defense.SetReady(player));
        Assert.False(m.Defense.SetReady(player));
        Assert.InRange(m.Defense.TimeLeft, 0f, 5f);
    }

    [Fact]
    public void The_dead_leave_half_their_fuel_in_a_fight()
    {
        QuakeTurretsModule m = new();
        using QuakeTestMap map = Start(m, monsters: "1 grunt", delay: "1");
        var (player, _, _) = map.Join();
        map.Place(player, new Vector3(-3000f, 0f, 25f));
        Until(map, m.Defense, TowerDefensePhase.Combat);
        m.Turrets.Fuel.Give(player, 200);
        ModeFixture.Kill(player, player);
        Assert.Equal(100, m.Turrets.Fuel.Of(player));
        Assert.Equal(100, m.Turrets.Fuel.LooseAmount);
    }

    [Fact]
    public void The_last_wave_brings_a_boss_that_cannot_hurt_the_tower()
    {
        QuakeTurretsModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m, x => x
            .Add("td_manager", new Vector3(0f, 0f, 500f), ("delay", "1"), ("count", "1"), ("cnt", "1"))
            .Add("td_spawnpoint", new Vector3(900f, 0f, 40f)).Add("td_spawnpoint_boss", new Vector3(900f, 600f, 60f))
            .Add("td_tower", new Vector3(-600f, 0f, 25f)));
        map.Join();
        Until(map, m.Defense, TowerDefensePhase.Combat);
        Assert.True(m.Defense.IsBossWave);
        map.Run(2f);
        HordeWaveMessage last = ModeFixture.WaveStates(map)[^1];
        Assert.True(last.Flags.HasFlag(WaveFlags.Boss));
        Assert.NotEqual("", last.BossName.ToString());
        Assert.True(last.BossHealth > 0f && last.BossHealthMax >= last.BossHealth);
        Entity boss = m.Defense.Monsters.First(e => (e.Smb().Traits & TargetTraits.Boss) != 0);
        Entity tower = m.Defense.Towers[0].Edict;
        ModeFixture.Hurt(tower, boss, 50f);
        Assert.Equal(1500f, tower.Health);
    }

    [Fact]
    public void Wave_lists_only_name_known_monsters()
    {
        for (int skill = 0; skill < 4; skill++)
            for (int wave = 1; wave <= 7; wave++)
            {
                string list = TowerDefenseWaves.For(skill, wave);
                Assert.Equal(list.Split(' ').Length / 2, TowerDefenseWaves.Parse(list).Count);
            }
        Assert.NotNull(WaveMonsters.Find("super_chicken"));
        Assert.NotNull(WaveMonsters.Find("boglord"));
    }
}
