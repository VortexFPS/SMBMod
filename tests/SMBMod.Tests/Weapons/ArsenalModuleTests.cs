using SMBMod.Server;
using SMBMod.Server.Items;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;
using Xunit;
using static SMBMod.Tests.Weapons.Arena;

namespace SMBMod.Tests.Weapons;

/// <summary>The module on the host's real hooks, with a context that records instead of talking to a network.</summary>
[Collection("Quake arsenal")]
public sealed class ArsenalModuleTests : IDisposable
{
    private sealed class Context(Func<IEnumerable<Player>> players) : IServerModContext, IDisposable
    {
        private readonly List<Action> _undo = [];
        public readonly RecordingChannel Recorded = new();
        public readonly Dictionary<string, Func<MapEntitySpawnContext, bool>> Spawners = [];
        public readonly Dictionary<string, Func<ClientCommandContext, bool>> Commands = [];
        public string? ModDirectory => null;
        public IServerModChannel Channel => Recorded;
        public ICvarService Cvars => Api.Cvars;
        public void RegisterMapEntitySpawner(string classname, Func<MapEntitySpawnContext, bool> handler) => Spawners.Add(classname, handler);
        public void RegisterClientCommand(string name, Func<ClientCommandContext, bool> handler, string help = "") => Commands.Add(name, handler);
        public void RegisterImpulse(int impulse, Func<Player, bool> handler) { }
        public void RegisterCvar(string name, string defaultValue, string help = "", CvarFlags flags = CvarFlags.None) => Cvars.Register(name, defaultValue, flags);
        public void AddHook<TArgs>(HookChain<TArgs> chain, HookHandler<TArgs> handler, HookOrder order = HookOrder.Any) where TArgs : struct
        {
            chain.Add(handler, order);
            _undo.Add(() => chain.Remove(handler));
        }
        public int PeerIdOf(Player player) => player.PlayerId;
        public Player? PlayerOf(int peerId) => players().FirstOrDefault(p => p.PlayerId == peerId);
        public string ServerCommand(string line) => "";
        public void LogInfo(string message) { }
        public void LogWarning(string message) => Assert.Fail(message);
        public void Dispose() => _undo.ForEach(static u => u());
    }

    private readonly Arena _arena = new();
    private readonly Context _context;
    private readonly QuakeArsenalModule _module = new();
    private readonly Player _p;

    public ArsenalModuleTests()
    {
        _context = new Context(() => _arena.Loop.Clients.OfType<Player>());
        _module.Install(_context);
        _p = _arena.Player();
        GameHooks.FirePlayerSpawn(_p);
    }

    public void Dispose()
    {
        _module.Uninstall();
        _context.Dispose();
        _arena.Dispose();
    }

    private void Run(float seconds) => _arena.Run(seconds, () => GameHooks.FireServerTick(_arena.Loop.FrameTime, _arena.Loop.Time));

    [Fact]
    public void PlayersStartWithAxeShotgunAndTwentyFiveShells()
    {
        Assert.Equal([QuakeWeaponId.Axe, QuakeWeaponId.Shotgun], _p.Smb().Owned.Order());
        Assert.Equal(QuakeWeaponId.Shotgun, _p.Smb().Selected);
        Assert.Equal(25f, Qc.Ammo(_p, QuakeAmmo.Shells));
        Assert.Equal(0f, Qc.Ammo(_p, QuakeAmmo.Rockets));
    }

    [Fact]
    public void EveryItemClassNameIsRegistered()
    {
        foreach (string name in QuakeItemManager.ClassNames.Concat(MapItems.ClassNames)) Assert.Contains(name, _context.Spawners.Keys);
    }

    [Fact]
    public void TheServerTickRunsEffectsOnPlayersAndMonsters()
    {
        Entity monster = _arena.Monster(300f);
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.Poisoned, 30f);
        StatusEffectManager.Apply(monster, QuakeStatusEffectId.Poisoned, 30f);
        Run(2.5f);
        Assert.Equal(97f, Health(_p));
        Assert.Equal(985f, Health(monster));
    }

    [Fact]
    public void EffectsAreSentOnChangeAndRepeated()
    {
        Run(0.1f);
        _context.Recorded.Sent.Clear();
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.Quad, 2f);
        Run(0.1f);
        byte[] first = Assert.Single(_context.Recorded.To(_p, SmbNetEvents.StatusEffectsSync));
        Assert.True(StatusEffectManager.TryDeserialize(first, out var effects));
        Assert.Equal(QuakeStatusEffectId.Quad, Assert.Single(effects).Id);
        Run(3f);
        List<byte[]> all = _context.Recorded.To(_p, SmbNetEvents.StatusEffectsSync);
        Assert.InRange(all.Count, 3, 4);
        Assert.Equal(0, all[^1][1]);
    }

    [Fact]
    public void ASpectatorReceivesTheGameBoyThroughTheModule()
    {
        Player viewer = _arena.Player(200f);
        viewer.IsObserver = true;
        viewer.Spectatee = _p;
        Assert.True(_context.Commands["gameboy"](new ClientCommandContext(_p.PlayerId, _p, "gameboy", [], "", static _ => { })));
        Assert.True(_module.HandlePacket(_p, [SmbNetEvents.C2S_GameBoyActive, 1, 1, 0, 1, (byte)'A']));
        Assert.True(_module.HandlePacket(_p, [SmbNetEvents.C2S_GameBoyScreenFrame, 1, 0, 1, 7]));
        Run(0.1f);
        Assert.NotEmpty(_context.Recorded.To(viewer, SmbNetEvents.GameBoyState));
        Assert.Equal([(byte)_p.PlayerId, 1, 0, 1, 7], Assert.Single(_context.Recorded.To(viewer, SmbNetEvents.GameBoyScreenDelta)));
    }

    [Fact]
    public void DeathLeavesABackpackOnlyWithOtherPlayers()
    {
        GameHooks.FirePlayerDeath(_p, null, null, "kill");
        Assert.Empty(Api.Entities.FindByClass("item_backpack"));
        GameHooks.FirePlayerSpawn(_p);
        SmbRules.Deathmatch = 1;
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.Quad, 30f);
        GameHooks.FirePlayerDeath(_p, null, null, "kill");
        Assert.Single(Api.Entities.FindByClass("item_backpack"));
        Assert.Empty(_p.Smb().Owned);
        Assert.Equal(0, _p.Smb().Effects.Count);
    }

    [Fact]
    public void KeysChooseAndDropWeapons()
    {
        Assert.True(GameHooks.FirePlayerImpulse(_p, QuakeWeapons.Get(QuakeWeaponId.Axe).Impulse));
        Assert.Equal(QuakeWeaponId.Axe, _p.Smb().Selected);
        Assert.True(GameHooks.FirePlayerImpulse(_p, 10));
        Assert.Equal(QuakeWeaponId.Shotgun, _p.Smb().Selected);
        Assert.True(GameHooks.FirePlayerImpulse(_p, 17));
        Assert.False(QuakeWeaponRegistry.Has(_p, QuakeWeaponId.Shotgun));
        Assert.Single(Api.Entities.FindByClass("weapon_dropped"));
    }

    [Fact]
    public void EffectsChangeMovement()
    {
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.Slowness, 30f);
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.Antigrav, 30f);
        GameHooks.PlayerPhysicsModifyArgs args = GameHooks.FirePlayerPhysicsModify(_p, 0.01f, false);
        Assert.Equal(0.25f, args.MaxSpeedMultiplier);
        Assert.Equal(0.25f, args.GravityMultiplier);
    }

    [Fact]
    public void TheShopIsAnnouncedAndTakesOrders()
    {
        QuakeShopkeeper.Open(5f);
        QuakeShopkeeper.AddPoints(_p, 100);
        Run(0.1f);
        byte[] state = Assert.Single(_context.Recorded.To(_p, SmbNetEvents.ShopState));
        Assert.Equal(2, state[1] & 3);
        int heal = QuakeShopkeeper.Offers().Single(o => o.Name == "heal").Id;
        Assert.True(_module.HandlePacket(_p, [SmbNetEvents.C2S_ShopPurchase, (byte)heal, (byte)(heal >> 8)]));
        Assert.Equal(200f, Health(_p));
        Run(6f);
        Assert.Equal(0, _context.Recorded.To(_p, SmbNetEvents.ShopState)[^1][1] & 2);
    }

    [Fact]
    public void TheWeaponFiresThroughTheHostsWeaponInterface()
    {
        Entity target = _arena.Monster(60f);
        Weapon host = QuakeWeaponRegistry.HostWeapon(QuakeWeaponId.Shotgun)!;
        WeaponSlot slot = new(0);
        _p.WeaponState(slot).ButtonAttack = true;
        host.WrThink(_p, slot, FireMode.Primary);
        Assert.Equal(24f, Qc.Ammo(_p, QuakeAmmo.Shells));
        _arena.Run(0.2f);
        Assert.True(Health(target) < 1000f);
    }
}
