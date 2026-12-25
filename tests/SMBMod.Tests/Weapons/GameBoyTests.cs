using System.Text;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;
using Xunit;
using static SMBMod.Tests.Weapons.Arena;

namespace SMBMod.Tests.Weapons;

internal sealed class RecordingChannel : IServerModChannel
{
    public readonly List<(int Peer, int Event, byte[] Data)> Sent = [];

    public bool SendToClient(int peerId, int eventId, ReadOnlySpan<byte> payload)
    {
        Sent.Add((peerId, eventId, payload.ToArray()));
        return true;
    }

    public int BroadcastToClients(int eventId, ReadOnlySpan<byte> payload)
    {
        Sent.Add((-1, eventId, payload.ToArray()));
        return 1;
    }

    public List<byte[]> To(Player p, int eventId) => [.. Sent.Where(m => m.Peer == p.PlayerId && m.Event == eventId).Select(m => m.Data)];
}

[Collection("Quake arsenal")]
public sealed class GameBoyTests : IDisposable
{
    private const byte Equipped = 1, Active = 2, Watching = 4, Broadcast = 8;
    private readonly Arena _arena = new();
    private readonly RecordingChannel _channel = new();
    private readonly GameBoyServerSync _sync;
    private readonly Player _holder, _viewer;

    public GameBoyTests()
    {
        _holder = _arena.Player();
        _viewer = _arena.Player(300f, 500f);
        _viewer.IsObserver = true;
        _viewer.Spectatee = _holder;
        _sync = new GameBoyServerSync(_channel, p => p.PlayerId, () => [_holder, _viewer]);
        Arm(_holder, QuakeWeaponId.Gameboy);
    }

    public void Dispose() => _arena.Dispose();

    private static byte[] Text(byte opcode, string text, params byte[] before)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        return [opcode, .. before, (byte)bytes.Length, (byte)(bytes.Length >> 8), .. bytes];
    }

    private void Playing(string cart = "Tetris") => Assert.True(_sync.HandlePacket(_holder, Text(SmbNetEvents.C2S_GameBoyActive, cart, 1)));

    [Fact]
    public void TheTriggerThrowsACartridgeThatBursts()
    {
        Entity target = _arena.Monster(300f);
        _arena.Pull(_holder, QuakeWeaponId.Gameboy);
        Entity cart = Assert.Single(Live(GameBoyWeapon.CartClass));
        Assert.Equal(_holder, cart.Owner);
        Assert.InRange(cart.Velocity.X, 900f, 940f);
        _arena.Run(1f);
        Assert.True(cart.IsFreed);
        Assert.True(1000f - Health(target) >= 48f);
    }

    [Fact]
    public void ACartridgeThatHitsNothingStillGoesOff()
    {
        _arena.Pull(_holder, QuakeWeaponId.Gameboy);
        Entity cart = Assert.Single(Live(GameBoyWeapon.CartClass));
        _arena.Run(5f);
        Assert.True(cart.IsFreed);
    }

    [Fact]
    public void NothingIsThrownWhileTheScreenIsUp()
    {
        _arena.Hold(_holder, QuakeWeaponId.Gameboy, 0.1f, fire: false);
        _arena.Hold(_holder, QuakeWeaponId.Gameboy, 0.1f, fire: false, alt: true);
        Assert.True(GameBoy.Of(_holder).Active);
        _arena.Hold(_holder, QuakeWeaponId.Gameboy, 1f);
        Assert.Empty(Live(GameBoyWeapon.CartClass));
    }

    [Fact]
    public void HolderAndSpectatorBothHearAboutTheState()
    {
        Playing();
        _sync.HandlePacket(_holder, [SmbNetEvents.C2S_GameBoyButtonSync, 0x11, 0x22]);
        _arena.Run(0.1f);
        _sync.Tick();
        byte[] own = _channel.To(_holder, SmbNetEvents.GameBoyState)[^1], seen = _channel.To(_viewer, SmbNetEvents.GameBoyState)[^1];
        Assert.Equal(Equipped | Active, own[1]);
        Assert.Equal(Equipped | Active | Watching | Broadcast, seen[1]);
        Assert.Equal([0x11, 0x22], seen[2..4]);
        Assert.Equal(6, seen[4] | seen[5] << 8);
        Assert.Equal("Tetris", Encoding.UTF8.GetString(seen, 6, 6));
        Assert.Equal(_holder.NetName, Encoding.UTF8.GetString(seen, 14, seen[12] | seen[13] << 8));
    }

    [Fact]
    public void NothingIsSentAgainUntilSomethingChanges()
    {
        Playing();
        _arena.Run(0.1f);
        _sync.Tick();
        _channel.Sent.Clear();
        _arena.Run(0.2f);
        _sync.Tick();
        Assert.Empty(_channel.Sent);
    }

    [Fact]
    public void FramesGoOnlyToSpectatorsAndAreLimited()
    {
        _sync.HandlePacket(_holder, [SmbNetEvents.C2S_GameBoyScreenFrame, 1, 2, 3]);
        Assert.Empty(_channel.Sent); // the screen is not up
        Playing();
        for (int i = 0; i < 5; i++) _sync.HandlePacket(_holder, [SmbNetEvents.C2S_GameBoyScreenFrame, 1, 2, 3]);
        Assert.Equal([1, 1, 2, 3], Assert.Single(_channel.To(_viewer, SmbNetEvents.GameBoyScreenDelta)));
        Assert.Empty(_channel.To(_holder, SmbNetEvents.GameBoyScreenDelta));
        _arena.Run(0.1f);
        _sync.HandlePacket(_holder, [SmbNetEvents.C2S_GameBoyScreenFrame, 4]);
        Assert.Equal(2, _channel.To(_viewer, SmbNetEvents.GameBoyScreenDelta).Count);
    }

    [Fact]
    public void PuttingItAwayOrDyingLowersTheScreen()
    {
        Playing();
        QuakeWeaponRegistry.Give(_holder, QuakeWeaponId.Axe);
        QuakeWeaponRegistry.Select(_holder, QuakeWeaponId.Axe, true);
        Assert.False(GameBoy.Of(_holder).Active);

        QuakeWeaponRegistry.Select(_holder, QuakeWeaponId.Gameboy, true);
        _arena.Run(2f);
        Playing();
        Assert.True(GameBoy.Of(_holder).Active);
        _holder.SetResourceExplicit(ResourceType.Health, 0f);
        _sync.Tick();
        Assert.False(GameBoy.Of(_holder).Active);
    }

    [Fact]
    public void ASpectatorWhoStopsWatchingIsTold()
    {
        Playing();
        _sync.Tick();
        _viewer.Spectatee = null;
        _channel.Sent.Clear();
        _sync.Tick();
        byte[] last = Assert.Single(_channel.To(_viewer, SmbNetEvents.GameBoyState));
        Assert.Equal(0, last[1] & (Watching | Broadcast | Active));
    }

    [Fact]
    public void MalformedMessagesAreIgnored()
    {
        Assert.True(_sync.HandlePacket(_holder, [SmbNetEvents.C2S_GameBoyActive]));
        Assert.True(_sync.HandlePacket(_holder, [SmbNetEvents.C2S_GameBoyActive, 1, 200, 0, 65]));
        Assert.True(_sync.HandlePacket(_holder, Text(SmbNetEvents.C2S_GameBoyLaunchCart, new string('x', 65))));
        Assert.True(_sync.HandlePacket(_holder, [SmbNetEvents.C2S_GameBoyButtonSync, 1]));
        Assert.False(GameBoy.Of(_holder).Active);
        Assert.Equal("", GameBoy.Of(_holder).Cart);
        Assert.False(_sync.HandlePacket(_holder, []));
        Assert.False(_sync.HandlePacket(_holder, [250]));
    }

    [Fact]
    public void CommandsWorkForPlayersAndSpectators()
    {
        _sync.Command(_viewer, "gameboy");
        Assert.True(GameBoy.Of(_viewer).Active);
        _sync.Command(_viewer, "gameboy_spec_free");
        Assert.Null(_viewer.Spectatee);
        _sync.Command(_viewer, "gameboy_spec_next");
        Assert.Equal(_holder, _viewer.Spectatee);
        QuakeWeaponRegistry.Clear(_holder);
        _sync.Command(_holder, "gameboy");
        Assert.Equal(QuakeWeaponId.Gameboy, _holder.Smb().Selected);
        Assert.False(_sync.Command(_holder, "something_else"));
    }
}
