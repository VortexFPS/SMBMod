using SMBMod.Server.Champions;
using SMBMod.Server.Shop;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using SMBMod.Tests.Core;
using VortexArena.Common.Gameplay;
using Xunit;

namespace SMBMod.Tests.Shop;

/// <summary>A running server with the commands module and as many connected players as a test needs.</summary>
public sealed class CommandsFixture : IDisposable
{
    public const int FirstPeer = 20;

    public CommandsFixture(int players = 1, Action<QuakeTestMap>? prepare = null)
    {
        Champions = new QuakeChampionsModule();
        Module = new QuakeCommandsModule();
        Map = new QuakeTestMap(m =>
        {
            m.Mod.Modules.Add(Champions);
            m.Mod.Modules.Add(Module);
            m.Cvars["sv_quake_season"] = "none";
            m.Cvars["sv_vote_gamestart"] = "1";
            // The host uses the same setting for its bots, at 8.
            m.Cvars["skill"] = "1";
            m.Cvars["sv_eventlog"] = "0";
            prepare?.Invoke(m);
        }, registerContent: true);
        Map.Host.PeerIdProvider = p => Players.IndexOf(p) is >= 0 and var i ? FirstPeer + i : -1;
        for (int i = 0; i < players; i++) Join("player" + (char)('A' + i));
        Map.Run(0.1f);
    }

    public QuakeTestMap Map { get; }
    public QuakeChampionsModule Champions { get; }
    public QuakeCommandsModule Module { get; }
    public QuakeVotes Votes => Module.Votes;
    public List<Player> Players { get; } = [];
    public Player Player => Players[0];

    public Player Join(string name)
    {
        Player player = Map.Join(name).Player;
        Players.Add(player);
        Map.Transport.Peers.Add(FirstPeer + Players.Count - 1);
        return player;
    }

    /// <summary>What a player types in their console, and what they read there.</summary>
    public string Type(int player, string line) => Map.Host.Commands.Execute(line, false, Players[player]).Output.TrimEnd();

    public void Receive(int player, PacketWriter message)
    {
        Map.Transport.Receive(FirstPeer + player, message.Written.ToArray());
        Map.Run(0.05f);
    }

    /// <summary>The last message of this kind a player got.</summary>
    public byte[]? Last(int player, int id)
        => Map.Transport.Sent.LastOrDefault(s => s.Peer == FirstPeer + player && s.Event == id).Payload;

    public VoteStateMessage Window(int player)
    {
        VoteStateMessage vote = new();
        Assert.True(vote.TryRead(Last(player, SmbNetEvents.VoteState)));
        return vote;
    }

    public void Hold(QuakeWeaponId id)
    {
        QuakeWeaponRegistry.Give(Player, id);
        Assert.True(QuakeWeaponRegistry.Select(Player, id, force: true));
        Map.Run(0.05f);
        Assert.Equal(id, Player.Smb().Selected);
    }

    public string Cvar(string name) => Map.Host.Services.Cvars.GetString(name);

    public void Set(string name, string value) => Map.Host.Services.Cvars.Set(name, value);

    public void Dispose() => Map.Dispose();
}
