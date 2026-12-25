using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Gametypes;
using SMBMod.Server.Items;
using SMBMod.Server.Triggers;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using SMBMod.Tests.Core;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using Xunit;

namespace SMBMod.Tests.Gametypes;

[Collection("GlobalState")]
public sealed class HordeTests
{
    private static QuakeTestMap Start(QuakeGametypesModule m, Action<QuakeTestMap>? more = null, string manager = "horde_manager") => ModeFixture.Start(m, map =>
    {
        map.Cvars["deathmatch"] = "1";
        map.Add(manager, new Vector3(0f, 0f, 300f))
            .Add("info_monster_start", new Vector3(1200f, 0f, 30f)).Add("info_monster_start", new Vector3(1200f, 600f, 30f))
            .Add("info_monster_start_boss", new Vector3(1200f, -600f, 30f))
            .Add("info_horde_ammo", new Vector3(-600f, 0f, 30f)).Add("info_horde_item", new Vector3(-600f, 300f, 30f))
            .Add("info_horde_key", new Vector3(-600f, 600f, 30f)).Add("info_horde_shop", new Vector3(-600f, -600f, 40f));
        more?.Invoke(map);
    });

    /// <summary>Nothing hurts the player, who is far away from everything.</summary>
    private static Player Join(QuakeTestMap map, string name = "mario")
    {
        Player player = map.Join(name).Player;
        map.Place(player, new Vector3(-2000f, 0f, 32f));
        player.Flags |= EntFlags.GodMode;
        return player;
    }

    private static void Until(QuakeTestMap map, Func<bool> done, float seconds, bool kill = false)
    {
        QuakeGametypesModule m = map.Mod.Modules.OfType<QuakeGametypesModule>().Single();
        for (float t = 0f; t < seconds && !done(); t += 0.25f)
        {
            if (kill)
                foreach (Entity monster in m.Horde.Monsters.ToArray()) ModeFixture.Kill(monster, PlayerRespawn.Playing().First());
            map.Run(0.25f);
        }
        Assert.True(done(), $"phase {m.Horde.Phase}, wave {m.Horde.Wave}, {m.Horde.MonstersAlive} alive, squads left {m.Horde.SquadsLeft}");
    }

    [Theory]
    [InlineData(1, 1, 1, 3, 0, 0)]
    [InlineData(3, 1, 1, 2, 1, 1)]
    public void Waves_are_composed_as_in_the_source(int wave, int skill, int players, int fodder, int elites, int bosses)
        => Assert.Equal((fodder, elites, bosses), Horde.Compose(wave, skill, players, 1));

    [Fact]
    public void Waves_grow_with_the_wave_the_players_and_the_skill()
    {
        static int Total((int A, int B, int C) w) => w.A + w.B + w.C;
        Assert.True(Total(Horde.Compose(7, 1, 1, 1)) > Total(Horde.Compose(1, 1, 1, 1)));
        Assert.True(Total(Horde.Compose(4, 1, 4, 1)) > Total(Horde.Compose(4, 1, 1, 1)));
        Assert.True(Total(Horde.Compose(1, 3, 1, 1)) > Total(Horde.Compose(1, 1, 1, 1)));
        Assert.Equal(2, Horde.Compose(9, 1, 1, 2).Bosses);
        Assert.True(Horde.DifficultyOf(9, 3) > Horde.DifficultyOf(9, 1));
    }

    [Fact]
    public void A_manager_turns_a_deathmatch_server_into_a_team()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m);
        Player player = Join(map);
        Assert.Equal(QuakeGametypeId.Horde, m.Gametype);
        Assert.True(SmbRules.Horde && SmbRules.Coop);
        Assert.Equal(0, SmbRules.Deathmatch);
        Assert.Equal([QuakeWeaponId.Chainsaw, QuakeWeaponId.Shotgun], player.Smb().Owned.Order());
        Assert.NotNull(QuakeItemManager.ReviveAll);
    }

    [Fact]
    public void The_switch_leaves_horde_maps_ordinary()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m, x => x.Cvars["sv_quake_horde"] = "0");
        Join(map);
        map.Run(25f);
        Assert.False(m.Horde.HasManager);
        Assert.Equal(0, m.Horde.Wave);
    }

    [Fact]
    public void Three_waves_lead_to_a_boss_a_key_and_the_shop()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m);
        Player player = Join(map);
        Until(map, () => m.Horde.Phase == HordePhase.Countdown, 20f);
        Assert.Equal(1, m.Horde.Wave);
        Assert.False(m.Horde.Active);
        Until(map, () => m.Horde.Monsters.Any(), 10f);
        Assert.True(m.Horde.Active);
        Until(map, () => m.Horde.Wave == 2, 60f, kill: true);
        Assert.True(m.Horde.MonstersKilled >= 3);
        Until(map, () => m.Horde.Wave == 3, 90f, kill: true);
        Assert.True(m.Horde.IsBossWave);
        Until(map, () => m.Horde.Phase == HordePhase.Shop, 120f, kill: true);
        Assert.True(QuakeShopkeeper.IsOpen);
        Assert.False(m.Horde.Active);
        map.Run(1f);
        Assert.Contains(VortexArena.Common.Services.Api.Entities.All!, e => !e.IsFreed && e.Smb().Item?.Def?.Kind == QuakeItemKind.Key);
        Until(map, () => m.Horde.Wave == 4, 30f);
        Assert.True(player.Frags != 0f || PlayerRespawn.Playing().Any());

        List<HordeWaveMessage> states = ModeFixture.WaveStates(map);
        Assert.Equal([0, 1, 2, 3, 4], states.Select(static s => (int)s.Wave).Distinct().Order());
        Assert.Contains(states, static s => (s.Flags & WaveFlags.Boss) != 0 && s.BossHealthMax > 0f && s.BossName.ToString().Length > 0 && s.BossHealth <= s.BossHealthMax);
        Assert.Contains(states, static s => s.Phase == WavePhase.Combat && s.MonstersRemaining > 0);
        Assert.Contains(states, static s => s.Phase == WavePhase.Build && s.PhaseTimeLeft > 15f);
        Assert.DoesNotContain(states, static s => (s.Flags & WaveFlags.TowerDefence) != 0);
    }

    [Fact]
    public void The_dead_wait_for_the_end_of_the_wave()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m);
        Player mario = Join(map), luigi = Join(map, "luigi");
        Until(map, () => m.Horde.Monsters.Any(), 30f);
        luigi.Flags &= ~EntFlags.GodMode;
        ModeFixture.Kill(luigi, m.Horde.Monsters.First());
        Assert.True(luigi.IsDead);
        map.Run(6f);
        Assert.True(luigi.IsDead);
        Until(map, () => m.Horde.Wave == 2, 60f, kill: true);
        map.Run(1f);
        Assert.False(luigi.IsDead);
        Assert.False(mario.IsDead);
    }

    [Fact]
    public void A_revival_brings_everybody_back_during_the_wave()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m);
        Join(map);
        Player luigi = Join(map, "luigi");
        Until(map, () => m.Horde.Monsters.Any(), 30f);
        luigi.Flags &= ~EntFlags.GodMode;
        ModeFixture.Kill(luigi, m.Horde.Monsters.First());
        map.Run(2f);
        Assert.True(luigi.IsDead);
        QuakeItemManager.ReviveAll!();
        map.Run(0.2f);
        Assert.False(luigi.IsDead);
    }

    [Fact]
    public void When_all_are_dead_another_map_follows()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m, x => x.Cvars["sv_quake_horde_hub"] = "hordehub");
        Player player = Join(map);
        List<string> levels = [];
        map.Game.LevelChangeRequested += levels.Add;
        Until(map, () => m.Horde.Monsters.Any(), 30f);
        player.Flags &= ~EntFlags.GodMode;
        ModeFixture.Kill(player, m.Horde.Monsters.First());
        map.Run(9f);
        Assert.Empty(levels);
        map.Run(2f);
        Assert.Equal(["hordehub"], levels);
        Assert.Equal(HordePhase.Lost, m.Horde.Phase);
        for (int i = 0; i < 30; i++) Assert.NotEqual("horde3", Horde.NextMap("horde3", ""));
    }

    [Fact]
    public void Supplies_appear_and_come_back()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m);
        Player player = Join(map);
        Until(map, () => m.Horde.Wave == 1, 25f);
        map.Run(3f);
        Entity[] Lying(Vector3 at) => [.. Qc.InRadius(at, 100f).Where(static e => e.ClassName.StartsWith("item_", StringComparison.Ordinal) && e.Solid == Solid.Trigger)];
        Entity ammo = Assert.Single(Lying(new Vector3(-600f, 0f, 30f)));
        Assert.Single(Lying(new Vector3(-600f, 300f, 30f)));
        map.Place(player, ammo.Origin);
        map.Run(0.3f);
        Assert.DoesNotContain(ammo, Lying(new Vector3(-600f, 0f, 30f)));
        map.Place(player, new Vector3(-2000f, 0f, 32f));
        map.Run(22f);
        Assert.Single(Lying(new Vector3(-600f, 0f, 30f)));
    }

    [Fact]
    public void A_dropped_powerup_fades_away()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m);
        Join(map);
        Entity quad = m.Horde.DropPowerup(QuakeItemId.Quad, new Vector3(0f, 900f, 40f))!;
        map.Run(9f);
        Assert.False(quad.IsFreed);
        map.Run(6f);
        Assert.True(quad.IsFreed);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Qonquer_turns_an_ordinary_map_into_horde(bool managerFirst)
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m, x =>
        {
            x.Cvars["deathmatch"] = "1";
            if (managerFirst) x.Add("info_qonquer", new Vector3(0f, 0f, 200f));
            x.Add("info_qonquer_wave", Vector3.Zero, ("targetstart", "gate"), ("targetend", "vault"))
                .Add("item_shells", new Vector3(600f, 0f, 30f)).Add("monster_ogre", new Vector3(900f, 0f, 30f), ("spawnflags", "8"))
                .Add("func_door", Vector3.Zero, ("targetname", "gate")).Add("func_door", Vector3.Zero, ("targetname", "vault"));
            if (!managerFirst) x.Add("info_qonquer", new Vector3(0f, 0f, 200f));
        });
        Join(map);
        Assert.True(m.Horde.IsQonquer);
        Door[] doors = [.. map.World.OfType<Door>()];
        Assert.Contains(doors, static d => d.TargetName == "horde_event" && d.Keys == Shared.QuakeItems.None);
        Assert.Contains(doors, static d => d.TargetName == "" && d.Keys == Shared.QuakeItems.KeySilver);
        Assert.DoesNotContain(VortexArena.Common.Services.Api.Entities.All!, static e => !e.IsFreed && e.ClassName is "item_shells" or "monster_ogre");
        Until(map, () => m.Horde.Monsters.Any(), 30f); // at the ogre's place, the only one there is
    }

    [Fact]
    public void The_map_may_bring_its_own_squads()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m, x => x.Add("info_horde_squad", Vector3.Zero, ("netname", "1 dog"), ("spawnflags", $"{(int)HordeSquadFlags.Fodder}")));
        Join(map);
        HordeSquad own = Assert.Single(m.Horde.Squads, static s => (s.Flags & HordeSquadFlags.Fodder) != 0 && (s.Flags & HordeSquadFlags.Army) == 0);
        Assert.Equal("1 dog", own.Monsters);
        Assert.Contains(m.Horde.Squads, static s => (s.Flags & HordeSquadFlags.Boss) != 0);
    }

    [Fact]
    public void Every_squad_names_known_monsters()
    {
        foreach (HordeSquad squad in HordeSquads.Defaults.Concat(HordeSquads.Christmas))
        {
            string[] words = squad.Monsters.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            Assert.True(words.Length % 2 == 0, squad.Monsters);
            for (int i = 0; i < words.Length; i += 2)
            {
                Assert.True(int.TryParse(words[i], out int count) && count > 0, squad.Monsters);
                Assert.True(WaveMonsters.Find(words[i + 1]) is not null, words[i + 1]);
            }
        }
    }

    [Fact]
    public void The_wave_state_survives_the_wire()
    {
        HordeWaveMessage sent = new()
        {
            Flags = WaveFlags.Active | WaveFlags.Boss | WaveFlags.BossFrozen, Phase = WavePhase.Combat, Wave = 12, WaveCount = 0, MonstersRemaining = 17, MonstersTotal = 40,
            Lives = 3, PhaseTimeLeft = 12.5f, BossHealth = 750f, BossHealthMax = 1750f,
        };
        sent.BossName.Set("Shambler");
        byte[] buffer = new byte[512];
        PacketWriter w = new(buffer);
        sent.Write(ref w);
        HordeWaveMessage read = new();
        Assert.True(read.TryRead(w.Written));
        Assert.Equal((sent.Flags, sent.Phase, sent.Wave, sent.MonstersRemaining, sent.MonstersTotal, sent.Lives),
            (read.Flags, read.Phase, read.Wave, read.MonstersRemaining, read.MonstersTotal, read.Lives));
        Assert.Equal((12.5f, 750f, 1750f, "Shambler"), (read.PhaseTimeLeft, read.BossHealth, read.BossHealthMax, read.BossName.ToString()));
        Assert.False(new HordeWaveMessage().TryRead(w.Written[..^1]));
    }
}
