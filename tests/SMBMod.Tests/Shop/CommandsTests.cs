using System.Numerics;
using SMBMod.Server.Champions;
using SMBMod.Server.Core;
using SMBMod.Server.Items;
using SMBMod.Server.Shop;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using SMBMod.Tests.Core;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Gameplay.Waypoints;
using VortexArena.Common.Services;
using Xunit;

namespace SMBMod.Tests.Shop;

[Collection("GlobalState")]
public sealed class CommandsTests
{
    // ---- ring menus ---------------------------------------------------------------------------------------------------

    private static RadialMenuMessage Ring(CommandsFixture f)
    {
        RadialMenuMessage menu = new();
        Assert.True(menu.TryRead(f.Last(0, SmbNetEvents.RadialMenuState)));
        return menu;
    }

    private static void Choose(CommandsFixture f, int menu, int entry)
    {
        PacketWriter w = new(new byte[16]);
        SmbClientMessages.RadialSelect(ref w, menu, entry);
        f.Receive(0, w);
    }

    [Theory]
    [InlineData(QuakeWeaponId.Breegullblaster, QuakeRadialMenus.Egg, 6)]
    [InlineData(QuakeWeaponId.Magic, QuakeRadialMenus.MagicKind, 3)]
    [InlineData(QuakeWeaponId.Spellbook, QuakeRadialMenus.SpellPage, 8)]
    [InlineData(QuakeWeaponId.Staff, QuakeRadialMenus.StaffKind, 3)]
    public void WeaponInHandHasItsRing(QuakeWeaponId weapon, int id, int count)
    {
        using CommandsFixture f = new();
        f.Hold(weapon);
        RadialMenuMessage ring = Ring(f);
        Assert.Equal((id, count, 0), (ring.MenuId, ring.Count, ring.Current));
        SmbState s = f.Player.Smb();
        for (int i = count - 1; i >= 0; i--)
        {
            Assert.NotEqual("", ring.Entries[i].Label.ToString());
            Choose(f, id, i);
            Assert.Equal(i, id switch { QuakeRadialMenus.Egg => s.EggType, QuakeRadialMenus.MagicKind => s.MagicType, QuakeRadialMenus.SpellPage => s.CurrentSpell, _ => s.StaffType });
            Assert.Equal(i, Ring(f).Current);
        }
        // Another weapon's menu, an entry that is not there, and "closed without a choice".
        Choose(f, id, 2);
        Choose(f, id % 5 + 1, 1);
        Choose(f, id, count);
        Choose(f, id, 255);
        Assert.Equal(2, Ring(f).Current);

        f.Hold(QuakeWeaponId.Axe);
        Assert.Equal(0, Ring(f).Count);
        Choose(f, id, 1);
        Assert.Equal(2, id switch { QuakeRadialMenus.Egg => s.EggType, QuakeRadialMenus.MagicKind => s.MagicType, QuakeRadialMenus.SpellPage => s.CurrentSpell, _ => s.StaffType });
    }

    [Fact]
    public void BuildToolRingBelongsToTheTowerBuilder()
    {
        using CommandsFixture f = new();
        int tool = 0;
        var before = (QuakeRadialMenus.HoldsBuildTool, QuakeRadialMenus.BuildTool, QuakeRadialMenus.SetBuildTool);
        try
        {
            (QuakeRadialMenus.HoldsBuildTool, QuakeRadialMenus.BuildTool, QuakeRadialMenus.SetBuildTool) = (p => p == f.Player, _ => tool, (_, i) => tool = i);
            f.Map.Run(0.05f);
            Assert.Equal(3, Ring(f).Count);
            Choose(f, QuakeRadialMenus.Tool, 2);
            Assert.Equal(2, tool);
        }
        finally
        {
            (QuakeRadialMenus.HoldsBuildTool, QuakeRadialMenus.BuildTool, QuakeRadialMenus.SetBuildTool) = before;
        }
    }

    [Fact]
    public void RingWorksFromTheConsoleToo()
    {
        using CommandsFixture f = new();
        Assert.Contains("no menu", f.Type(0, "radial"));
        f.Hold(QuakeWeaponId.Magic);
        Assert.Contains("2 Storm Cloud", f.Type(0, "radial"));
        f.Type(0, "radial 2");
        Assert.Equal(1, f.Player.Smb().MagicType);
        Assert.Contains("no such entry", f.Type(0, "radial 9"));
    }

    // ---- challenges ---------------------------------------------------------------------------------------------------

    [Fact]
    public void BonkLeavesOnlyTheHammer()
    {
        using CommandsFixture f = new(1, m => { m.Cvars["coop"] = "1"; m.Cvars["sv_quake_challenge"] = "bonk"; });
        Assert.True(QuakeChallenges.Active(QuakeChallenge.Bonk));
        Assert.Equal([QuakeWeaponId.Hammer], f.Player.Smb().Owned);
        Assert.Equal(QuakeWeaponId.Hammer, f.Player.Smb().Selected);
        QuakeWeaponRegistry.Give(f.Player, QuakeWeaponId.RocketLauncher);
        f.Map.Run(0.05f);
        Assert.Equal([QuakeWeaponId.Hammer], f.Player.Smb().Owned);
        // The choice is kept for the next map; until then nobody changes.
        f.Champions.Select(f.Player, QuakeChampionId.Kirby);
        f.Map.Run(0.05f);
        Assert.Equal(QuakeChampionId.Ranger, f.Champions.Of(f.Player).Id);
        Assert.Equal([QuakeWeaponId.Hammer], f.Player.Smb().Owned);
    }

    [Fact]
    public void OneHealthKeepsPlayersAtOnePoint()
    {
        using CommandsFixture f = new(1, m => { m.Cvars["coop"] = "1"; m.Cvars["sv_quake_challenge"] = "onehp"; });
        Assert.Equal((1f, 1f), (Qc.Health(f.Player), f.Player.MaxHealth));
        Assert.False(Qc.Heal(f.Player, 50f, ignoreMax: true));
        Assert.Equal(1f, Qc.Health(f.Player));
    }

    [Theory]
    [InlineData("", QuakeChallenge.None)]
    [InlineData("nonsense", QuakeChallenge.None)]
    [InlineData("BONK", QuakeChallenge.Bonk)]
    [InlineData("onehp bonk", QuakeChallenge.Bonk | QuakeChallenge.OneHealth)]
    public void ChallengeNames(string words, QuakeChallenge expected) => Assert.Equal(expected, QuakeChallenges.Parse(words));

    // ---- jokes --------------------------------------------------------------------------------------------------------

    [Fact]
    public void DadJokes()
    {
        Assert.Equal(460, QuakeDadJokes.All.Count);
        Assert.All(QuakeDadJokes.All, joke => Assert.False(string.IsNullOrWhiteSpace(joke)));
        using CommandsFixture f = new();
        string joke = f.Type(0, "dadjoke");
        Assert.StartsWith(QuakeDadJokes.Prefix, joke);
        Assert.Contains(joke[QuakeDadJokes.Prefix.Length..], QuakeDadJokes.All);
        Assert.Empty(f.Type(0, "dadjoke"));
        f.Map.Run(5.1f);
        Assert.NotEmpty(f.Type(0, "dadjoke"));
    }

    // ---- Christmas ----------------------------------------------------------------------------------------------------

    private static Entity[] Of(string className) => [.. Api.Entities.All!.Where(e => !e.IsFreed && e.ClassName == className)];

    private static void Boxes(QuakeTestMap m)
    {
        for (int i = 0; i < 100; i++) m.Add("item_shells", new Vector3(-1500f + i % 10 * 100f, -1500f + i / 10 * 100f, 24f), ("target", i < 50 ? "door" : ""));
    }

    [Theory]
    [InlineData("christmas", "testmap", true)]
    [InlineData("none", "testmap", false)]
    [InlineData("none", "xm01", true)]
    public void ChristmasWrapsSomeAmmunition(string season, string map, bool presents)
    {
        using CommandsFixture f = new(1, m =>
        {
            m.MapName = map;
            m.Cvars["sv_quake_season"] = season;
            Boxes(m);
        });
        Entity[] gifts = Of(QuakePresents.PresentClass), trees = Of(QuakePresents.TreeClass);
        if (!presents)
        {
            Assert.Empty(gifts);
            Assert.Empty(trees);
            return;
        }
        Assert.InRange(gifts.Length + trees.Length, 20, 75);
        Assert.All(trees, t => Assert.Equal("", t.Target));
        Assert.Contains(gifts, g => g.Target == "door");
        Assert.Equal(trees.Length, Of("xmas_decoration").Length);
        Entity gift = gifts[0];
        f.Map.Place(f.Player, gift.Origin);
        gift.Touch!(gift, f.Player);
        f.Map.Run(0.05f);
        Assert.True(gift.IsFreed || gift.Touch is null);
    }

    [Fact]
    public void PresentsHoldHealthWeaponsAmmunitionAndElves()
    {
        using CommandsFixture f = new();
        Player p = f.Player;
        Entity Gift() => QuakePresents.PlacePresent(Qc.Spawn("x", new Vector3(500f, 500f, 0f)), new Vector3(500f, 500f, 0f));

        float health = Qc.Health(p);
        QuakePresents.Open(Gift(), p, 0.1f);
        Assert.Equal(health + 50f, Qc.Health(p));

        int weapons = p.Smb().Owned.Count;
        QuakePresents.Open(Gift(), p, 0.3f);
        Assert.Equal(weapons + 1, p.Smb().Owned.Count);
        Assert.Contains(p.Smb().Owned, id => QuakeWeapons.Get(id).Has(QuakeWeaponFlags.Mana));

        float rockets = p.GetResource(ResourceType.Rockets);
        QuakePresents.Open(Gift(), p, 0.6f);
        Assert.True(p.GetResource(ResourceType.Rockets) > rockets);

        string? asked = null;
        QuakePresents.SpawnMonster = (name, at) => Qc.Spawn(asked = name, at);
        try { QuakePresents.Open(Gift(), p, 0.9f); }
        finally { QuakePresents.SpawnMonster = null; }
        Assert.Equal(QuakePresents.ElfClass, asked);
    }

    [Fact]
    public void SeasonFollowsTheDate()
    {
        Assert.Equal(QuakeSeason.Christmas, QuakeSeasons.ByDate(new DateTime(2026, 12, 25)));
        Assert.Equal(QuakeSeason.Halloween, QuakeSeasons.ByDate(new DateTime(2026, 10, 1)));
        Assert.Equal(QuakeSeason.None, QuakeSeasons.ByDate(new DateTime(2026, 6, 1)));
        Assert.True(QuakeSeasons.ChristmasMap("bored2_e1"));
    }

    // ---- impulses -----------------------------------------------------------------------------------------------------

    private static bool Press(CommandsFixture f, int impulse) => GameHooks.FirePlayerImpulse(f.Player, impulse);

    [Fact]
    public void EveryWeaponHasItsNumber()
    {
        using CommandsFixture f = new();
        foreach (QuakeWeaponBase weapon in QuakeWeaponRegistry.All) QuakeWeaponRegistry.Give(f.Player, weapon.Id);
        foreach (QuakeWeaponBase weapon in QuakeWeaponRegistry.All.Where(w => w.Usable(f.Player)))
        {
            Assert.True(Press(f, QuakeImpulses.FirstWeapon + (int)weapon.Id - 1), weapon.Id.ToString());
            Assert.Equal(weapon.Id, f.Player.Smb().Selected);
        }
        Assert.False(Press(f, 200));
        Assert.False(Press(f, 250));
    }

    [Fact]
    public void WeaponsByStrength()
    {
        using CommandsFixture f = new();
        QuakeWeaponRegistry.Clear(f.Player);
        foreach (QuakeWeaponId id in (QuakeWeaponId[])[QuakeWeaponId.Axe, QuakeWeaponId.Shotgun, QuakeWeaponId.RocketLauncher]) QuakeWeaponRegistry.Give(f.Player, id);
        Qc.GiveAmmo(f.Player, SMBMod.Shared.Catalogs.QuakeAmmo.Shells, 50f);
        foreach (int impulse in (int[])[60, 65, 69])
        {
            QuakeWeaponRegistry.Select(f.Player, QuakeWeaponId.Axe);
            Press(f, impulse);
            Assert.Equal(QuakeWeaponId.RocketLauncher, f.Player.Smb().Selected);
        }
        foreach ((int impulse, QuakeWeaponId id) in ((int, QuakeWeaponId)[])
            [(15, QuakeWeaponId.Shotgun), (70, QuakeWeaponId.Axe), (79, QuakeWeaponId.RocketLauncher), (16, QuakeWeaponId.Axe), (50, QuakeWeaponId.Shotgun), (59, QuakeWeaponId.RocketLauncher),
             (19, QuakeWeaponId.Shotgun), (18, QuakeWeaponId.RocketLauncher)])
        {
            Assert.True(Press(f, impulse));
            Assert.Equal(id, f.Player.Smb().Selected);
        }
        f.Hold(QuakeWeaponId.Spellbook);
        Assert.True(Press(f, QuakeImpulses.Reload));
        Assert.True(f.Player.Smb().SpellAlternate);
    }

    [Fact]
    public void CheatsNeedCheats()
    {
        using CommandsFixture f = new();
        f.Set("sv_cheats", "0");
        int before = f.Player.Smb().Owned.Count;
        foreach (int impulse in (int[])[99, 100, 101, 102]) Assert.False(Press(f, impulse));
        Assert.Equal(before, f.Player.Smb().Owned.Count);

        f.Set("sv_cheats", "1");
        foreach (int impulse in (int[])[99, 100, 101, 102]) Assert.True(Press(f, impulse));
        SmbState s = f.Player.Smb();
        Assert.All(QuakeWeaponRegistry.All, w => Assert.Equal(!w.Def.Has(QuakeWeaponFlags.Champion) && w.Id is not (QuakeWeaponId.Ball or QuakeWeaponId.BerserkerFists), s.Owned.Contains(w.Id)));
        Assert.NotEmpty(s.Dual);
        Assert.Equal(200f, f.Player.GetResource(ResourceType.Armor));
        Assert.True(StatusEffectManager.IsActive(f.Player, QuakeStatusEffectId.Quad));
        Assert.True(StatusEffectManager.IsActive(f.Player, QuakeStatusEffectId.SharpShooter));
    }

    [Fact]
    public void Waypoints()
    {
        using CommandsFixture f = new(1, m => m.Cvars["coop"] = "1");
        int Count() => WaypointSprites.Active.Count;
        f.Player.DeathOrigin = default;
        int none = Count();
        foreach (int impulse in (int[])[32, 36, 39]) Assert.True(Press(f, impulse));
        Assert.Equal(none, Count());
        f.Player.DeathOrigin = new Vector3(10f, 20f, 30f);
        foreach (int impulse in (int[])[30, 31, 32, 33, 34, 35, 36, 37, 38, 39])
        {
            Assert.True(Press(f, impulse));
            Assert.True(Count() > none, impulse.ToString());
        }
        int all = Count();
        Assert.True(Press(f, 47));
        Assert.True(Count() < all);
        Assert.True(Press(f, 48));
        Assert.Equal(none, Count());
    }

    // ---- operator commands --------------------------------------------------------------------------------------------

    [Fact]
    public void OperatorCommands()
    {
        using CommandsFixture f = new(1, m => m.Add("trigger_relay", new Vector3(5f, 5f, 5f), ("targetname", "here"), ("target", "there")));
        QuakeServerCommands c = f.Module.Commands;
        Entity marked = Qc.Spawn("marked", default);
        Assert.Contains("(marked)", c.Run("find marked"));
        (marked.TargetName, marked.Target, marked.Target2) = ("t1", "t2", "t3");
        Assert.Contains("(marked)", c.Run("findtarget t1"));
        Assert.Contains("target: ", c.Run("findtargets t2"));
        Assert.Contains("target2: ", c.Run("findtargets t3"));
        Assert.Empty(c.Run("find nothing"));
        Assert.Contains("not enabled", c.Run("stuffto 1 quit"));
        Assert.Contains("not enabled", c.Run("stufftoall quit"));
        Assert.Contains("Unknown", c.Run("quit"));

        List<string> said = [];
        f.Map.Game.Announced += said.Add;
        c.Run("ircmsg hello from irc");
        c.Run("discordsay \"hello from discord\" more");
        Assert.Equal(["hello from irc", "hello from discord"], said);

        // The operator's way in: a setting that runs once.
        f.Set("sv_quake_command", "ircmsg through the setting");
        f.Map.Run(0.1f);
        Assert.Equal("through the setting", said[^1]);
        Assert.Equal(3, said.Count);
        Assert.Equal("", f.Cvar("sv_quake_command"));
        // A client has no way to any of them.
        Assert.Contains("Unknown command", f.Type(0, "gotorandom"));
    }

    [Fact]
    public void GoToRandomPicksFromTheListOrTheExits()
    {
        using (CommandsFixture f = new(1, m => m.Cvars["sv_quake_maplist"] = "testmap dm4 bad;name"))
            Assert.EndsWith("to dm4", f.Module.Commands.GoToRandom());
        using (CommandsFixture f = new(1, m =>
        {
            m.Cvars["coop"] = "1";
            m.Cvars["sv_quake_maplist_exclude"] = "e1m2";
            m.Add("trigger_changelevel", new Vector3(900f, 900f, 0f), ("map", "e1m1"));
            m.Add("trigger_changelevel", new Vector3(900f, 900f, 0f), ("map", "e1m2"));
        }))
            Assert.EndsWith("to e1m1", f.Module.Commands.GoToRandom());
        using (CommandsFixture f = new(1, m => m.Cvars["coop"] = "1"))
            Assert.Contains("only works", f.Module.Commands.GoToRandom());
    }

    // ---- editor -------------------------------------------------------------------------------------------------------

    [Fact]
    public void MapEditor()
    {
        using CommandsFixture f = new();
        f.Set("sv_cheats", "0");
        Assert.Contains("is off", f.Type(0, "editor list"));
        f.Set("sv_quake_editor", "1");
        f.Map.Place(f.Player, new Vector3(100f, 200f, 24f));
        Assert.Contains("Spawning monster_ogre (1)", f.Type(0, "editor spawn monster_ogre"));
        f.Type(0, "editor target 1 door1");
        f.Type(0, "editor targetname 1 ogre");
        f.Type(0, "editor spawnflags 1 6");
        f.Type(0, "editor spawnflags 1 add 1");
        f.Type(0, "editor spawnflags 1 remove 2");
        f.Type(0, "editor count 1 3");
        Assert.Contains("target door1", f.Type(0, "editor info 1"));
        Assert.Contains("Invalid entity", f.Type(0, "editor info 99"));
        Assert.Contains("Possible commands", f.Type(0, "editor"));
        f.Type(0, "editor path road");
        f.Type(0, "editor path");
        Assert.Contains("Finished path", f.Type(0, "editor path end"));
        f.Type(0, "editor spawn light");
        Assert.Contains("Deleting light", f.Type(0, "editor remove 4"));

        string text = f.Module.Editor.Export();
        Assert.StartsWith("{\n\"classname\" \"monster_ogre\"\n\"origin\" \"100 200 24\"", text);
        Assert.Contains("\"spawnflags\" \"5\"", text);
        Assert.Contains("\"count\" \"3\"", text);
        Assert.Contains("\"targetname\" \"road1\"\n\"target\" \"road2\"", text);
        Assert.DoesNotContain("light", text);
        f.Map.Run(2f);
    }

    // ---- log, relay, host commands ------------------------------------------------------------------------------------

    [Fact]
    public void RelayPassesOnPublicChatOnly()
    {
        using CommandsFixture f = new(1, m => m.Cvars["chat_dest_udp"] = "127.0.0.1:9");
        List<string> sent = [];
        f.Module.Relay.SendOverride = (_, text) => sent.Add(text);
        f.Type(0, "say hello there");
        f.Type(0, "say_team secret plan");
        Assert.Contains(sent, s => s.Contains("hello there") && s.Contains("playerA"));
        Assert.DoesNotContain(sent, s => s.Contains("secret"));
        f.Join("luigi");
        Assert.Contains(sent, s => s.Contains("luigi") && s.Contains("joined"));
    }

    [Fact]
    public void HostKeepsItsBanAndCommandList()
    {
        using CommandsFixture f = new();
        foreach (string verb in (string[])["ban", "banlist", "kickban", "mute", "unmute", "playban", "unplayban", "unban", "voteban", "unvoteban",
            "settemp", "settemp_restore", "addtolist", "removefromlist", "cointoss", "info", "cvar_changes", "cvar_purechanges"])
            Assert.True(f.Map.Host.Commands.Has(verb), verb);
        foreach (string verb in QuakeCommandsModule.ClientCommands)
            Assert.DoesNotContain("Unknown command", f.Type(0, verb));
    }

    [Fact]
    public void AllModulesRunTogether()
    {
        // The setup the finished mod will have: every part in one server.
        using CommandsFixture f = new(2, m => m.Mod.Modules.Add(new QuakeShopModule(m.Mod.Modules.OfType<QuakeChampionsModule>().Single())));
        Assert.Equal(3, f.Map.Mod.Modules.Count);
        Assert.True(f.Champions.Select(f.Player, QuakeChampionId.Kirby));
        f.Type(0, "callvote champions off");
        f.Type(1, "vote yes");
        f.Map.Run(1f);
        Assert.Equal(QuakeVoteResult.Accepted, f.Votes.Last);
        Assert.Equal(QuakeChampionId.Ranger, f.Champions.Of(f.Player).Id);
        Assert.Equal(3, f.Map.Mod.Modules.Count);
    }
}
