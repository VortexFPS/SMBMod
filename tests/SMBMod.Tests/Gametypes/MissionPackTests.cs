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
using VortexArena.Common.Services;
using Xunit;

namespace SMBMod.Tests.Gametypes;

[Collection("GlobalState")]
public sealed class MissionPackTests
{
    private static void Coop(QuakeTestMap map)
    {
        map.Cvars["deathmatch"] = "0";
        map.Cvars["coop"] = "1";
    }

    [Fact]
    public void The_time_machine_falls_apart_and_crashes()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m, x =>
        {
            Coop(x);
            x.Add("item_time_machine", new Vector3(0f, 1500f, 400f), ("target", "shake")).Add("item_time_core", new Vector3(0f, 1500f, 500f));
        });
        Player player = map.Join().Player;
        Entity machine = m.TimeMachine.Machine!;
        Entity core = Api.Entities.All!.Single(static e => e.ClassName == "item_time_core");
        Assert.Equal(TimeMachine.FullHealth, machine.Health);
        ModeFixture.Hurt(machine, player, 200f);
        map.Run(0.1f);
        Assert.Equal(1400f, machine.Health);
        // Four hits out of ten blow a part off, once the last blow is two seconds ago.
        for (int i = 0; i < 80 && machine.Skin == 0f; i++)
        {
            ModeFixture.Hurt(machine, player, 1f);
            map.Run(0.7f);
        }
        Assert.Equal((1f, 1f), (machine.Skin, machine.Frame));
        Assert.False(m.TimeMachine.Crashed);
        List<string> texts = [];
        map.Game.CenterPrinted += (_, print) => texts.Add(print.Text);
        ModeFixture.Hurt(machine, player, 600f);
        Assert.True(m.TimeMachine.Crashed);
        Assert.Contains(texts, static t => t.Contains("Temporal Teleporter", StringComparison.Ordinal));
        float height = machine.Origin.Z;
        map.Run(1f);
        Assert.True(machine.Origin.Z < height - 20f);
        Assert.True(core.IsFreed);
        map.Run(30f);
        Assert.True(machine.IsFreed);
    }

    [Fact]
    public void There_is_no_time_machine_in_deathmatch()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m, x =>
        {
            x.Cvars["deathmatch"] = "1";
            x.Add("item_time_machine", new Vector3(0f, 1500f, 400f));
        });
        Assert.Null(m.TimeMachine.Machine);
        Assert.DoesNotContain(Api.Entities.All!, static e => !e.IsFreed && e.ClassName == "item_time_machine");
    }

    [Fact]
    public void Rogue_spheres_and_random_powerups_can_be_taken()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m, x =>
        {
            x.Cvars["deathmatch"] = "1";
            x.Add("item_sphere", new Vector3(500f, 0f, 30f)).Add("item_random_powerup", new Vector3(900f, 0f, 30f));
        });
        Player player = map.Join().Player;
        Entity sphere = Api.Entities.All!.Single(static e => e.ClassName == "item_sphere"), random = Api.Entities.All!.Single(static e => e.ClassName == "item_random_powerup");
        List<QuakeItem> taken = [];
        Action<QuakeItem, Entity> note = (item, _) => taken.Add(item);
        QuakeItemManager.PickedUp += note;
        try
        {
            map.Run(1f);
            map.Place(player, sphere.Origin + new Vector3(0f, 0f, 8f));
            map.Run(0.3f);
            map.Place(player, random.Origin + new Vector3(0f, 0f, 8f));
            map.Run(0.3f);
        }
        finally
        {
            QuakeItemManager.PickedUp -= note;
        }
        Assert.Contains(taken, i => i.Edict == sphere);
        Assert.Contains(taken, i => i.Edict == random);
    }

    private static readonly Vector3 GoldFlag = new(-800f, 0f, 30f), GreenFlag = new(800f, 0f, 30f);

    private static QuakeTestMap StartCtf(QuakeGametypesModule m) => ModeFixture.Start(m, x =>
    {
        x.Cvars["deathmatch"] = "1";
        x.Cvars["g_rogue_ctf"] = "1";
        x.Add("item_flag_team1", GoldFlag).Add("item_flag_team2", GreenFlag);
    });

    private static void Visit(QuakeTestMap map, Player player, Vector3 at)
    {
        map.Place(player, at + new Vector3(0f, 0f, 2f));
        map.Run(0.2f);
    }

    [Fact]
    public void A_flag_brought_home_scores()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = StartCtf(m);
        Player gold = map.Join().Player, green = map.Join("luigi").Player;
        map.Place(green, new Vector3(0f, 1500f, 32f));
        Assert.Equal(QuakeGametypeId.RogueCtf, m.Gametype);
        Assert.Equal((DodgeTeam.Gold, DodgeTeam.Green), (m.Rogue.TeamOf(gold), m.Rogue.TeamOf(green)));
        Dictionary<Entity, int> points = [];
        map.Game.AddFrags = (e, n) => points[e] = points.GetValueOrDefault(e) + n;
        Visit(map, gold, GoldFlag);
        Assert.Empty(points);
        Visit(map, gold, GreenFlag);
        Assert.Equal(gold, m.Rogue.CarrierOf(DodgeTeam.Green));
        Visit(map, gold, GoldFlag);
        Assert.Null(m.Rogue.CarrierOf(DodgeTeam.Green));
        Assert.Equal(1, m.Rogue.Captures(DodgeTeam.Gold));
        Assert.Equal(RogueTeamplay.CarrierPoints, points[gold]);
        Assert.False(points.ContainsKey(green));
    }

    [Fact]
    public void A_dropped_flag_is_returned_by_its_team_or_by_itself()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = StartCtf(m);
        Player gold = map.Join().Player, green = map.Join("luigi").Player;
        map.Place(green, new Vector3(0f, 1500f, 32f));
        Entity flag = Api.Entities.All!.Single(static e => e.ClassName == "item_flag_team2");
        Visit(map, gold, GreenFlag);
        Visit(map, gold, new Vector3(0f, -900f, 30f));
        ModeFixture.Kill(gold, green);
        map.Run(0.1f);
        Assert.Null(m.Rogue.CarrierOf(DodgeTeam.Green));
        Assert.InRange((flag.Origin - new Vector3(0f, -900f, 30f)).Length(), 0f, 60f);
        Visit(map, green, flag.Origin);
        Assert.InRange((flag.Origin - GreenFlag).Length(), 0f, 1f);
    }

    [Fact]
    public void The_tag_token_makes_kills_count_more()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m, x =>
        {
            x.Cvars["deathmatch"] = "1";
            x.Cvars["g_rogue_tag"] = "1";
            x.Add("dmatch_tag_token", new Vector3(800f, 0f, 30f));
        });
        Player a = map.Join().Player;
        map.Place(a, new Vector3(-500f, 0f, 32f));
        Player b = map.Join("luigi").Player;
        map.Place(b, new Vector3(-900f, 0f, 32f));
        Assert.Equal(QuakeGametypeId.RogueTag, m.Gametype);
        Visit(map, a, new Vector3(800f, 0f, 30f));
        Assert.Equal(a, m.Rogue.TokenHolder);
        Dictionary<Entity, int> extra = [];
        map.Game.AddFrags = (e, n) => extra[e] = extra.GetValueOrDefault(e) + n;
        ModeFixture.Kill(b, a);
        Assert.Equal(RogueTeamplay.HolderKillPoints - 1, extra[a]);
        PlayerRespawn.At(b, 0.01f);
        map.Run(0.3f);
        Assert.False(b.IsDead);
        b.SpawnShieldExpire = 0f;
        ModeFixture.Kill(a, b);
        Assert.Equal(RogueTeamplay.KillHolderPoints - 1, extra[b]);
        Assert.Null(m.Rogue.TokenHolder);
    }

    /// <summary>The hazards of Rubicon 2 and the beams of Dissolution of Eternity are ordinary map entities of the mod.</summary>
    [Fact]
    public void Rubicon2_and_rogue_map_entities_stand_and_run()
    {
        string[] names = ["func_laser", "item_circuitboard", "light_fixture1", "light_beacon", "misc_flag", "misc_sparks", "misc_smoke", "misc_flame", "misc_splash",
            "ltrail_start", "ltrail_relay", "ltrail_end", "rubble_generator", "func_new_plat", "light_lantern", "light_candle"];
        QuakeGametypesModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m, x =>
        {
            Coop(x);
            x.MapName = "rub2m1";
            for (int i = 0; i < names.Length; i++) x.Add(names[i], new Vector3(400f + i * 60f, 700f, 60f), ("targetname", names[i]), ("target", names[(i + 1) % names.Length]));
        });
        Assert.True(m.MissionPack.HasFlag(QuakeMissionPack.Rubicon2));
        Player player = map.Join().Player;
        foreach (string name in names) Assert.True(QuakeTriggerRegistry.Knows(name), name);
        foreach (QuakeTriggerEntity entity in map.World.OfType<QuakeTriggerEntity>().ToArray()) entity.Edict.Use?.Invoke(entity.Edict, player);
        map.Run(5f);
    }

    [Fact]
    public void A_change_of_music_reaches_the_clients()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m);
        map.Join();
        map.World.ChangeMusic(null, new MusicChange("music/track05.ogg", 0.7f, 1f, 2f));
        map.Run(0.1f);
        byte[] payload = Assert.Single(map.Transport.Sent, static s => s.Event == SmbNetEvents.MusicChange && s.Peer == ModeFixture.Peer).Payload;
        Assert.True(SmbMusicChange.TryRead(payload, out SmbMusicChange read));
        Assert.Equal("music/track05.ogg", read.Track);
    }
}
