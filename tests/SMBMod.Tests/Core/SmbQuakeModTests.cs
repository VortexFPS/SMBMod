using System.Numerics;
using SMBMod.Server.Champions;
using SMBMod.Server.Core;
using SMBMod.Server.Gametypes;
using SMBMod.Server.Monsters;
using SMBMod.Server.Shop;
using SMBMod.Server.Turrets;
using SMBMod.Server.Vehicles;
using SMBMod.Server.Triggers;
using SMBMod.Shared;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;
using Xunit;

namespace SMBMod.Tests.Core;

/// <summary>The mod inside the host's real mod manager: loading, hooks, messages and unloading.</summary>
[Collection("GlobalState")]
public sealed class SmbQuakeModTests
{
    private static int SubscribedHooks()
        => GameHooks.MapEntitySpawn.Count + GameHooks.ServerTick.Count + GameHooks.PlayerSpawn.Count
            + GameHooks.PlayerPreThink.Count + GameHooks.PlayerPostThink.Count + GameHooks.PlayerDeath.Count
            + GameHooks.PlayerImpulse.Count + GameHooks.ClientConnected.Count + GameHooks.ClientDisconnected.Count
            + GameHooks.ClientCommand.Count + GameHooks.PlayerPhysicsModify.Count
            + GameHooks.PlayerDamageSplitHealthArmor.Count + MutatorHooks.DamageCalculate.Count
            + MutatorHooks.PMPhysics.Count + MutatorHooks.PlayerJump.Count + Combat.Death.Count;

    [Fact]
    public void LoadsAndUnloadsThroughTheModManager()
    {
        int before = 0;
        using var map = new QuakeTestMap(m =>
        {
            before = SubscribedHooks();
            m.Add("trigger_relay", new Vector3(0f, 0f, 64f), ("targetname", "relay"));
        });

        var host = Assert.Single(map.Host.Mods!.Mods);
        Assert.Equal("smb-quake", host.Mod.Id);
        Assert.Equal("SMB Quake Mod", host.Mod.Name);
        Assert.Equal("1.0.0", host.Mod.Version);
        Assert.Empty(map.Host.Mods.Errors);
        Assert.True(SubscribedHooks() > before);
        Assert.Equal("testmap", map.Game.MapName);
        Assert.IsType<RelayTrigger>(Assert.Single(map.World.Entities));
        foreach (QuakeCvar cvar in QuakeCvars.All)
            Assert.NotEqual("", cvar.Text + cvar.Default + cvar.Name);
        Assert.Equal("4", map.Host.Services.Cvars.GetString("g_quake_quad_damage"));

        map.Run(0.5f);
        map.Host.Shutdown();
        Assert.Empty(map.Host.Mods?.Errors ?? []);
        Assert.Empty(map.World.Entities);
        Assert.Empty(map.Game.Players.All);
        Assert.Equal(0, GameHooks.PlayerPhysicsModify.Count);
        Assert.Equal(0, GameHooks.MapEntitySpawn.Count);
    }

    [Fact]
    public void LoadsAsAPluginAssembly()
    {
        string path = typeof(SmbQuakeMod).Assembly.Location;
        using var map = new QuakeTestMap(m => m.Add("trigger_relay", new Vector3(0f, 0f, 64f), ("targetname", "relay")), path);

        Assert.True(map.Host.Mods!.Errors.Count == 0, string.Join("\n", map.Host.Mods.Errors));
        Assert.Equal("smb-quake", Assert.Single(map.Host.Mods.Mods).Id);
        map.Join();
        map.Run(0.5f);
        Assert.NotEmpty(MapMover.FindByTargetName("relay"));
    }

    [Fact]
    public void EveryRegisteredClassNameCanBeBuilt()
    {
        string[] names = [.. QuakeTriggerRegistry.ClassNames.Order(StringComparer.Ordinal)];
        Assert.True(names.Length > 150, $"{names.Length} class names");
        using var map = new QuakeTestMap(m =>
        {
            float x = -3000f;
            foreach (string name in names)
                m.Add(name, new Vector3(x += 24f, 1500f, 200f), ("mins", "-8 -8 -8"), ("maxs", "8 8 8"),
                    ("targetname", "t_" + name), ("target", "t_none"), ("map", "e1m1"), ("angle", "90"));
        });

        var warnings = new List<string>();
        map.World.Warn = warnings.Add;
        Assert.Empty(map.Host.Mods!.Errors);
        map.Join();
        map.Run(1f);
        map.World.Reset();
        Assert.DoesNotContain(warnings, static text => text.Contains("is left out", StringComparison.Ordinal));
        Assert.True(map.World.Entities.Count > names.Length / 2, $"{map.World.Entities.Count} of {names.Length} stand");
    }

    [Fact]
    public void SendsTheStatusBarAndMessagesToModClients()
    {
        using var map = new QuakeTestMap();
        var (player, state, _) = map.Join();
        map.Host.PeerIdProvider = p => p == player ? 7 : -1;
        map.Transport.Peers.Add(7);
        state.Items = QuakeItems.KeySilver;
        state.ArmorType = QuakeArmorType.Yellow;
        player.ArmorValue = 100f;
        state.Gold = 42;
        map.Run(0.2f);

        var hudMessages = map.Transport.Sent.Where(static m => m.Event == SmbNetEvents.HudSnapshot).ToArray();
        Assert.True(SmbHudSnapshot.TryRead(Assert.Single(hudMessages).Payload, out SmbHudSnapshot hud));
        Assert.Equal(42, hud.Gold);
        Assert.Equal(QuakeItems.KeySilver, hud.Items);
        Assert.Equal(QuakeArmorType.Yellow, hud.ArmorType);

        state.Gold = 43;
        map.Run(0.2f);
        Assert.Equal(2, map.Transport.Sent.Count(static m => m.Event == SmbNetEvents.HudSnapshot));

        map.Transport.Sent.Clear();
        map.Game.CenterPrint(player, "You found a secret area!", SmbCenterPrintStyle.Secret);
        map.Game.Particles(SmbParticleKind.Explosion, new Vector3(1f, 2f, 3f));
        Assert.True(SmbCenterPrint.TryRead(map.Transport.Sent.Single(static m => m.Event == SmbNetEvents.CenterPrint).Payload, out SmbCenterPrint print));
        Assert.Equal("You found a secret area!", print.Text);
        Assert.True(SmbParticleEffect.TryRead(map.Transport.Sent.Single(static m => m.Event == SmbNetEvents.ParticleEffect).Payload, out SmbParticleEffect effect));
        Assert.Equal(3f, effect.Z);
    }

    [Fact]
    public void DefaultModulesShareOneChampionAndReleaseTheirCallbacks()
    {
        var champions = new QuakeChampionsModule();
        using (var map = new QuakeTestMap(m =>
        {
            m.Cvars["skill"] = "8";
            m.Mod.Modules.Add(champions);
            m.Mod.Modules.Add(new QuakeChampionsModule());
        }, registerContent: true))
        {
            Assert.Equal(QuakeSkill.Normal, map.Game.Skill);
            Assert.Collection(map.Mod.Modules,
                m => Assert.IsType<QuakeMonstersModule>(m),
                m => Assert.Same(champions, m),
                m => Assert.IsType<QuakeShopModule>(m),
                m => Assert.IsType<QuakeCommandsModule>(m),
                m => Assert.IsType<QuakeTurretsModule>(m),
                m => Assert.IsType<QuakeVehiclesModule>(m),
                m => Assert.IsType<QuakeGametypesModule>(m));
            var elf = QuakePresents.SpawnMonster!(QuakePresents.ElfClass, new Vector3(500f, 0f, 32f));
            Assert.Equal("elf", QuakeMonsterRegistry.Of(elf)?.NetName);
        }
        Assert.Null(QuakePresents.SpawnMonster);
        Assert.Null(JesterBehavior.ChangeTowerLevel);
        Assert.Null(Server.Items.QuakeItemManager.ReviveAll);
    }

    private sealed class ProbeModule : ISmbServerModule
    {
        public const byte MessageId = 249;
        public List<byte[]> Received { get; } = [];
        public string Map { get; private set; } = "";
        public int Ticks { get; private set; }
        public bool Unloaded { get; private set; }

        public void OnLoad(SmbQuakeMod mod, IServerModContext context)
            => mod.RegisterMessage(ProbeModule.MessageId, (_, payload) => Received.Add(payload.ToArray()));

        public void OnMapStart(string mapName) => Map = mapName;
        public void OnTick(float dt) => Ticks++;
        public void OnUnload() => Unloaded = true;
    }

    [Fact]
    public void ModulesTakePartAndGetTheirMessages()
    {
        var probe = new ProbeModule();
        using var map = new QuakeTestMap(m => m.Mod.Modules.Add(probe));
        var (player, _, _) = map.Join();
        map.Host.PeerIdProvider = p => p == player ? 3 : -1;
        map.Transport.Receive(3, ProbeModule.MessageId, 9, 8);
        map.Transport.Receive(3, 250, 1);
        map.Transport.Receive(3);
        map.Transport.Receive(99, ProbeModule.MessageId, 1);
        map.Run(0.2f);

        Assert.Equal("testmap", probe.Map);
        Assert.True(probe.Ticks > 0);
        Assert.Equal([9, 8], Assert.Single(probe.Received));
        map.Host.Shutdown();
        Assert.True(probe.Unloaded);
    }

    [Theory]
    [InlineData("e1m2; quit", false)]
    [InlineData("-bad", false)]
    [InlineData("e1m2", true)]
    public void LevelExitsQueueOnlyRealMapNames(string name, bool accepted)
    {
        using var map = new QuakeTestMap();
        map.Join();
        map.Game.RequestLevel(name);
        Assert.Equal(accepted ? name : null, string.IsNullOrEmpty(map.Host.QueuedNextMap) ? null : map.Host.QueuedNextMap);
    }

    [Fact]
    public void ChatLinesCannotCarryCommands()
    {
        string safe = SmbQuakeOutput.ChatSafe("evil\"; quit\n$rcon_password");
        Assert.Equal("evil', quit _rcon_password", safe);
    }

    [Fact]
    public void AMatchRestartPutsTheMapBack()
    {
        using var map = new QuakeTestMap(m => m.Add("trigger_secret", new Vector3(500f, 0f, 32f), ("mins", "-32 -32 -32"), ("maxs", "32 32 32")));
        var (player, _, _) = map.Join();
        Assert.Equal(1, map.Game.SecretsTotal);
        map.Place(player, new Vector3(500f, 0f, 32f));
        map.Run(0.3f);
        Assert.Equal(1, map.Game.SecretsFound);

        map.Place(player, new Vector3(-500f, 0f, 32f));
        Api.Entities.All!.Single(static entity => entity.ClassName == "smb_quake_anchor").Reset!(null!);
        map.Run(0.1f);
        Assert.Equal(0, map.Game.SecretsFound);
        Assert.Equal(1, map.Game.SecretsTotal);
        map.Single<SecretTrigger>();
    }
}
