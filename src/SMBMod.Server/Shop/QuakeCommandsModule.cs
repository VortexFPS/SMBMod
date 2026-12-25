using SMBMod.Server.Champions;
using SMBMod.Server.Core;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;
using Bans = VortexArena.Server.Bans;

namespace SMBMod.Server.Shop;

/// <summary>
/// Everything players and the operator ask of the server beside fighting: ring menus, votes, impulses and commands; and the
/// small extras of the original: challenges, dad jokes, Christmas presents, the chat relay, the event log and the map editor.
/// </summary>
public sealed class QuakeCommandsModule : ISmbServerModule
{
    private const float JokeWait = 5f;
    private static readonly QuakeCvar[] Settings =
    [
        QuakeChallenges.Setting, QuakeDadJokes.Enabled, QuakeDadJokes.Server, QuakeChatRelay.Destination, QuakeChatRelay.ShowId, QuakeChatRelay.ShowMapChange,
        QuakeMapEditor.Enabled, QuakeVotes.Commands, QuakeServerCommands.Line, QuakeServerCommands.MapList, QuakeServerCommands.Excluded,
    ];

    /// <summary>The words this module answers when a client types them.</summary>
    public static IReadOnlyList<string> ClientCommands { get; } = ["vote", "callvote", "vcall", "dadjoke", "editor", "radial"];

    private readonly Dictionary<Player, float> _nextJoke = [];
    private SmbQuakeMod _mod = null!;
    private IServerModContext _context = null!;

    public QuakeVotes Votes { get; private set; } = null!;
    public QuakeRadialMenus Radial { get; private set; } = null!;
    public QuakeImpulses Impulses { get; private set; } = null!;
    public QuakeServerCommands Commands { get; private set; } = null!;
    public QuakeMapEditor Editor { get; private set; } = null!;
    public QuakeDadJokes Jokes { get; private set; } = null!;
    public QuakeChatRelay Relay { get; private set; } = null!;
    public QuakeGameLog Log { get; private set; } = null!;

    public void OnLoad(SmbQuakeMod mod, IServerModContext context)
    {
        (_mod, _context) = (mod, context);
        foreach (QuakeCvar cvar in Settings) context.RegisterCvar(cvar.Name, cvar.Default, cvar.Help);
        QuakeSeasons.Register(context);
        Log = new QuakeGameLog(context);
        Commands = new QuakeServerCommands(mod.Game, context);
        Commands.Install();
        Votes = new QuakeVotes(mod.Game, context, Log.Echo, Commands.GoToRandom);
        Radial = new QuakeRadialMenus(context);
        Impulses = new QuakeImpulses(mod.Game);
        Editor = new QuakeMapEditor(mod.Game, context.ModDirectory);
        Jokes = new QuakeDadJokes(context);
        Relay = new QuakeChatRelay(context);
        QuakeChallenges.Install(mod.Game, context);
        QuakePresents.Install(context);

        mod.RegisterMessage(SmbNetEvents.C2S_RadialSelect, (player, payload) =>
        {
            if (SmbClientMessages.TryReadRadialSelect(payload, out int menu, out int entry)) Radial.Choose(player, menu, entry);
        });
        mod.RegisterMessage(SmbNetEvents.C2S_VoteCast, (player, payload) =>
        {
            if (SmbClientMessages.TryReadVoteCast(payload, out int vote) && Votes.Cast(player, vote) is { } text) mod.Game.CenterPrint(player, text);
        });

        // The host has this word too, and its own votes behind it. Here it belongs to the mod's vote.
        context.AddHook(GameHooks.ClientCommand, (ref GameHooks.ClientCommandArgs args) =>
        {
            if (args.Handled || args.Command != "vote") return false;
            return args.Handled = Votes.Vote(new ClientCommandContext(args.PeerId, args.Player, args.Command, args.Args, args.RawArgs, args.Reply));
        }, HookOrder.First);
        foreach (string name in (string[])["callvote", "vcall"])
            context.RegisterClientCommand(name, c => Answer(c, Votes.Call(c.Player, c.Args)), name + " <command>: call a vote, for example " + name + " map dm4");
        context.RegisterClientCommand("dadjoke", TellJoke, "Tells you a dad joke");
        context.RegisterClientCommand("editor", RunEditor, "editor <command>: place and change map entities, where the server allows it");
        context.RegisterClientCommand("radial", ChooseByName, "radial [number]: show or choose an entry of the ring menu of the weapon in hand");

        context.AddHook(GameHooks.PlayerImpulse, (ref GameHooks.PlayerImpulseArgs args) =>
        {
            if (args.Handled || !Impulses.Handle(args.Player, args.Impulse)) return false;
            return args.Handled = true;
        });
        context.AddHook(GameHooks.ClientConnected, (ref GameHooks.ClientArgs args) =>
        {
            if (args.Player.IsBot) return false;
            Player player = args.Player;
            Relay.Joined(player.NetName);
            if (QuakeDadJokes.Enabled.Bool) Jokes.Tell(text => TellPlayer(player, text));
            return false;
        });
        context.AddHook(GameHooks.ClientDisconnected, (ref GameHooks.ClientArgs args) =>
        {
            if (!args.Player.IsBot) Relay.Left(args.Player.NetName);
            Votes.Forget(args.Player);
            Radial.Forget(args.Player);
            Editor.Forget(args.Player);
            _nextJoke.Remove(args.Player);
            return false;
        });
        // Only what everybody may read leaves the server: no team chat, no private messages, nothing from a muted player.
        context.AddHook(GameHooks.ClientCommand, (ref GameHooks.ClientCommandArgs args) =>
        {
            if (!args.Handled && args.Command == "say" && Relay.On && !Bans.IsChatBanned(args.Player))
                Relay.Said(args.Player.NetName, args.Player.PlayerId, string.Join(' ', args.Args));
            return false;
        }, HookOrder.Last);
    }

    public void OnMapStart(string mapName)
    {
        Log.Dispose();
        QuakePresents.MapStarted();
        Votes.Reset();
        Radial.Clear();
        Editor.Clear();
        Log.Echo($":gamestart:quake_{mapName}:{_mod.Game.Skill}");
        if (QuakeChallenges.Current != QuakeChallenge.None) Log.Echo($":challenge:{QuakeChallenges.Current}");
        Relay.MapStarted(mapName, _mod.Game.Skill, _mod.Game.MapTitle);
    }

    public void OnTick(float dt)
    {
        Commands.Tick();
        QuakeChallenges.Tick(_mod.Game.ActivePlayers);
        Jokes.Tick();
        Editor.Tick();
        foreach (Player player in _mod.Game.ActivePlayers.OfType<Player>()) Radial.Update(player);
        Votes.Tick();
    }

    public void OnUnload()
    {
        QuakeChallenges.Reset();
        Jokes.Dispose();
        Relay.Dispose();
        Editor.Clear();
        Radial.Clear();
        Votes.Reset();
        Log.Echo(":gameover");
        Log.Dispose();
        _nextJoke.Clear();
    }

    // ---- client commands ----------------------------------------------------------------------------------------------

    private static bool Answer(ClientCommandContext c, string? text)
    {
        if (text is not null) c.Reply(text);
        return true;
    }

    private bool TellJoke(ClientCommandContext c)
    {
        if (!_nextJoke.TryGetValue(c.Player, out float next) || Qc.Time >= next)
        {
            _nextJoke[c.Player] = Qc.Time + JokeWait;
            c.Reply(QuakeDadJokes.Prefix + QuakeDadJokes.Random());
        }
        return true;
    }

    private void TellPlayer(Player player, string text)
    {
        if (!player.IsFreed && _context.PeerIdOf(player) >= 0) _mod.Game.CenterPrint(player, text);
    }

    private bool RunEditor(ClientCommandContext c)
    {
        bool allowed = QuakeMapEditor.Enabled.Bool || Api.Cvars.GetFloat("sv_cheats") != 0f;
        c.Reply(!allowed ? "The map editor is off on this server (sv_quake_editor)."
            : c.Player.IsObserver ? "Join the game to edit the map." : Editor.Run(c.Player, c.Args));
        return true;
    }

    /// <summary>The ring menu without the ring, for a key or a client without the mod.</summary>
    private bool ChooseByName(ClientCommandContext c)
    {
        if (QuakeRadialMenus.For(c.Player) is not { } menu) c.Reply("The weapon in your hand has no menu.");
        else if (c.Args.Count == 0) c.Reply($"{menu.Title}: {string.Join(", ", menu.Entries.Select((e, i) => $"{i + 1} {e.Label}"))}");
        else if (!int.TryParse(c.Args[0], out int entry) || !Radial.Choose(c.Player, menu.Id, entry - 1)) c.Reply("The menu has no such entry.");
        return true;
    }
}
