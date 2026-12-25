using System.Globalization;
using SMBMod.Server.Core;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;
using Bans = VortexArena.Server.Bans;

namespace SMBMod.Server.Shop;

public enum QuakeVoteResult { None, Running, Accepted, Rejected, TimedOut, Stopped }

/// <summary>
/// Voting (server/vote.qc). A player calls a vote for a server command from a fixed list, the others answer, and the command
/// runs once enough agree. The host has the same rules; this version adds what only the mod knows (skill, champions, the
/// movement modes) and shows the vote in the mod's own window. The host's <c>sv_vote_*</c> settings rule here too.
/// </summary>
public sealed class QuakeVotes(QuakeGame game, IServerModContext context, Action<string> log, Func<string> goToRandom)
{
    internal static readonly QuakeCvar Commands = new("sv_quake_vote_commands", "map kick gametype skill restart champions gotorandom endmatch",
        "Votes the Quake mod adds to those in sv_vote_commands");
    private const float QuietStart = 10f;
    private const string Bullet = "^2* ";

    /// <summary>What a vote will do: the words players see, and the work itself.</summary>
    internal sealed record Ballot(string Display, Action Run);

    private readonly Dictionary<Player, int> _choices = [];
    private readonly Dictionary<Player, float> _wait = [];
    private readonly Dictionary<Player, (int, int, int, int, int)> _sent = [];
    private Ballot? _ballot, _passed;
    private Player? _caller;
    private float _ends, _duration, _mapStart;
    private int _number;

    public bool Active => _ballot is not null;
    public string Prompt => _ballot?.Display ?? "";
    public int Yes { get; private set; }
    public int No { get; private set; }
    public int Abstained { get; private set; }
    public int Needed { get; private set; }
    public QuakeVoteResult Last { get; private set; }

    // ---- commands -----------------------------------------------------------------------------------------------------

    /// <summary>The <c>vote</c> command. False for the parts the host does: becoming vote master.</summary>
    public bool Vote(ClientCommandContext c)
    {
        string verb = c.Args.Count > 0 ? c.Args[0].ToLowerInvariant() : "help";
        switch (verb)
        {
            case "master" or "do" or "login": return false;
            case "call": Say(c, Call(c.Player, [.. c.Args.Skip(1)])); return true;
            case "yes" or "y" or "accept": Say(c, Cast(c.Player, 1)); return true;
            case "no" or "n" or "reject": Say(c, Cast(c.Player, -1)); return true;
            case "abstain": Say(c, Cast(c.Player, 0)); return true;
            case "stop": Say(c, Stop(c.Player)); return true;
            case "status":
                c.Reply(Active ? $"^7Vote for {Prompt}^7 called by ^7{_caller?.NetName ?? "nobody"}^7: ^1{Yes}^7 yes, ^1{No}^7 no, ^1{Needed}^7 needed." : "^1No vote called.");
                return true;
            default:
                c.Reply($"vote call <command> | yes | no | abstain | stop | status. You can call a vote for: {string.Join(' ', Allowed())}");
                return true;
        }
    }

    private static void Say(ClientCommandContext c, string? text)
    {
        if (text is not null) c.Reply(text);
    }

    /// <summary>Calls a vote; returns what to tell the caller, or null when the vote stands.</summary>
    public string? Call(Player caller, IReadOnlyList<string> words)
    {
        if (Number("sv_vote_call", 1f) == 0f) return "^1Vote calling is not allowed.";
        if (Number("sv_vote_gamestart", 0f) == 0f && Qc.Time < _mapStart + QuietStart) return "^1Vote calling is not allowed within 10 seconds of the map loading.";
        if (Active || _passed is not null) return "^1There is already a vote called.";
        if (Bans.IsVoteBanned(caller)) return "^1You are banned from calling a vote.";
        if (!IsVoter(caller)) return "^1Only players can call a vote.";
        if (_wait.TryGetValue(caller, out float until) && until > Qc.Time)
            return $"^1You have to wait ^2{MathF.Ceiling(until - Qc.Time)}^1 seconds before you can again call a vote.";
        string? problem = Read(words, out Ballot? ballot);
        if (ballot is null) return problem;

        _choices.Clear();
        _sent.Clear();
        _number++;
        (_ballot, _caller, Last) = (ballot, caller, QuakeVoteResult.Running);
        _duration = MathF.Max(1f, Number("sv_vote_timeout", 24f));
        _ends = Qc.Time + _duration;
        _wait[caller] = Qc.Time + Number("sv_vote_wait", 120f);
        _choices[caller] = 1;
        game.Announce($"{Bullet}^3{caller.NetName}^2 calls a vote for ^1{ballot.Display}");
        log($":vote:vcall:{caller.PlayerId}:{ballot.Display}");
        Count();
        return null;
    }

    /// <summary>Answers the running vote with 1 (yes), -1 (no) or 0 (abstain).</summary>
    public string? Cast(Player player, int choice)
    {
        if (Bans.IsVoteBanned(player)) return "^1You are banned from voting.";
        if (!Active) return "^1No vote called.";
        if (!IsVoter(player)) return "^1Only players can vote.";
        if (_choices.ContainsKey(player) && Number("sv_vote_change", 0f) == 0f) return "^1You have already voted.";
        if (choice < 0 && player == _caller && Number("sv_vote_no_stops_vote", 1f) != 0f) return Stop(player);
        _choices[player] = Math.Sign(choice);
        Count();
        return choice switch { > 0 => "^1You accepted the vote.", < 0 => "^1You rejected the vote.", _ => "^1You abstained from your vote." };
    }

    public string? Stop(Player player)
    {
        if (!Active) return "^1No vote called.";
        if (player != _caller) return "^1You are not allowed to stop that vote.";
        game.Announce($"{Bullet}^3{player.NetName}^2 stopped ^3their^2 vote");
        log($":vote:vstop:{player.PlayerId}");
        _wait[player] = Qc.Time + Number("sv_vote_stop", 15f);
        End(QuakeVoteResult.Stopped);
        return null;
    }

    // ---- counting -----------------------------------------------------------------------------------------------------

    private static bool IsVoter(Player p) => !p.IsBot && !p.IsFreed && (Number("sv_vote_nospectators", 0f) == 0f || !p.IsObserver);

    private static IEnumerable<Player> Voters() => Qc.Players().OfType<Player>().Where(IsVoter);

    private void Count()
    {
        if (_ballot is null) return;
        Player[] voters = [.. Voters()];
        int Chose(int choice) => voters.Count(p => _choices.TryGetValue(p, out int c) && c == choice);
        (Yes, No, Abstained) = (Chose(1), Chose(-1), Chose(0));
        Needed = (int)MathF.Ceiling((voters.Length - Abstained) * Math.Clamp(Number("sv_vote_majority_factor", 0.5f), 0.5f, 1f));
        if (voters.Length == 0) End(QuakeVoteResult.TimedOut);
        // When everybody abstains nothing is needed, but nobody asked for it either.
        else if (Yes > 0 && Yes >= Needed) End(QuakeVoteResult.Accepted);
        else if (No > 0 && No >= Needed) End(QuakeVoteResult.Rejected);
        else if (Qc.Time > _ends)
        {
            float ofVoted = Number("sv_vote_majority_factor_of_voted", 0.5f);
            if (ofVoted == 0f || Yes + No == 0) End(QuakeVoteResult.TimedOut);
            else End(Yes > 0 && Yes >= (int)MathF.Ceiling((Yes + No) * Math.Clamp(ofVoted, 0.5f, 1f)) ? QuakeVoteResult.Accepted : QuakeVoteResult.Rejected);
        }
    }

    private void End(QuakeVoteResult result)
    {
        if (_ballot is not { } ballot) return;
        _ballot = null;
        Last = result;
        if (result != QuakeVoteResult.Stopped)
        {
            int silent = Math.Max(0, Voters().Count() - Yes - No - Abstained);
            string word = result switch { QuakeVoteResult.Accepted => "accepted", QuakeVoteResult.Rejected => "rejected", _ => "timed out" };
            game.Announce($"{Bullet}^2vote results: ^1{Yes}^2:^1{No}^2, ^1{Abstained}^2 abstained, ^1{silent}^2 didn't vote");
            game.Announce($"{Bullet}^3{_caller?.NetName ?? "Somebody"}^2's vote for ^1{ballot.Display}^2 {(result == QuakeVoteResult.TimedOut ? "" : "was ")}{word}");
            string tag = result switch { QuakeVoteResult.Accepted => "vyes", QuakeVoteResult.Rejected => "vno", _ => "vtimeout" };
            log($":vote:{tag}:{Yes}:{No}:{Abstained}:{silent}:{Needed}");
        }
        // The command may change the map, so it waits for the next frame.
        if (result == QuakeVoteResult.Accepted) _passed = ballot;
        _caller = null;
        _choices.Clear();
    }

    public void Tick()
    {
        if (_passed is { } passed)
        {
            _passed = null;
            passed.Run();
        }
        Count();
        foreach (Player player in Qc.Players().OfType<Player>())
            if (!player.IsBot) Send(player);
    }

    private void Send(Player player)
    {
        int peer = context.PeerIdOf(player), mine = _choices.GetValueOrDefault(player);
        if (peer < 0) return;
        (int, int, int, int, int) now = Active ? (_number, Yes, No, Needed, mine) : default;
        if (_sent.GetValueOrDefault(player) == now) return;
        _sent[player] = now;
        VoteStateMessage message = new() { Active = Active };
        if (Active)
        {
            (message.Yes, message.No, message.Needed, message.MyVote) = (Yes, No, Needed, mine);
            (message.TimeLeft, message.Duration) = (MathF.Max(0f, _ends - Qc.Time), _duration);
            message.Prompt.Set(Prompt);
        }
        PacketWriter writer = new(new byte[SmbPackets.MaxServerPayload]);
        message.Write(ref writer);
        context.Channel.SendToClient(peer, SmbNetEvents.VoteState, writer.Written);
    }

    public void Forget(Player player)
    {
        _choices.Remove(player);
        _wait.Remove(player);
        _sent.Remove(player);
        if (_caller == player) _caller = null;
    }

    public void Reset()
    {
        _ballot = _passed = null;
        _caller = null;
        _choices.Clear();
        _wait.Clear();
        _sent.Clear();
        Last = QuakeVoteResult.None;
        _mapStart = Qc.Time;
    }

    // ---- what can be voted for ----------------------------------------------------------------------------------------

    private static string[] Words(string list) => list.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static string[] Allowed() => [.. Words(Commands.Text).Concat(Words(Api.Cvars.GetString("sv_vote_commands") ?? "")).Select(static w => w.ToLowerInvariant()).Distinct()];

    private static bool IsPlainWord(string word)
        => word.Length != 0 && word[0] != '-' && word.All(static c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or '+' or '.');

    /// <summary>
    /// Turns a player's words into a ballot. Everything that will reach the server console is checked against a short list of
    /// harmless characters or replaced by the server's own words, because the console runs it with full rights.
    /// </summary>
    internal string? Read(IReadOnlyList<string> words, out Ballot? ballot)
    {
        ballot = null;
        if (words.Count == 0) return $"^1Your vote is empty. You can call a vote for: {string.Join(' ', Allowed())}";
        string line = string.Join(' ', words), verb = words[0].ToLowerInvariant();
        if (line.IndexOfAny([';', '\n', '\r', '$', '"']) >= 0) return "^1This vote has characters that are not allowed.";
        if (Number("sv_vote_limit", 160f) is > 0f and var limit && line.Length > limit) return "^1This vote is too long.";
        bool allowed = Allowed() is var list && (list.Contains(verb) || verb is "chmap" or "gotomap" && list.Contains("map") || verb == "map" && list.Contains("gotomap"));
        if (!allowed) return $"^1You can not call a vote for this. Allowed: {string.Join(' ', list)}";
        string first = words.Count > 1 ? words[1] : "";
        switch (verb)
        {
            case "map" or "chmap" or "gotomap" or "nextmap":
                if (!IsPlainWord(first)) return "^1You have to name a map.";
                if (!MapExists(first)) return $"^1The map {first} is not available on this server.";
                // The host has no chmap of its own.
                ballot = Server($"{(verb == "chmap" ? "map" : verb)} {first}");
                return null;
            case "kick" or "kickban": return ReadKick(verb, words, out ballot);
            case "gametype": return ReadGameType(first.ToLowerInvariant(), out ballot);
            case "skill":
                int skill = first.ToLowerInvariant() switch { "0" or "easy" => 0, "1" or "normal" => 1, "2" or "hard" => 2, "3" or "nightmare" => 3, _ => -1 };
                if (skill < 0) return "^1The skill is 0 (easy), 1 (normal), 2 (hard) or 3 (nightmare).";
                ballot = new Ballot($"skill {skill} ({(QuakeSkill)skill})", () =>
                {
                    QuakeCvars.Skill.Set(skill.ToString(CultureInfo.InvariantCulture));
                    Reload();
                });
                return null;
            case "restart":
                ballot = new Ballot("restart", () => context.ServerCommand("defer 1 restart"));
                return null;
            case "champions":
                bool? on = first.ToLowerInvariant() switch { "1" or "on" => true, "0" or "off" => false, "" => !Champions.ChampionCvars.Enabled.Bool, _ => null };
                if (on is not { } wanted) return "^1Vote for champions on or champions off.";
                ballot = new Ballot($"champions {(wanted ? "on" : "off")}", () => Champions.ChampionCvars.Enabled.Set(wanted ? "1" : "0"));
                return null;
            case "gotorandom":
                ballot = new Ballot("gotorandom", () => context.LogInfo(goToRandom()));
                return null;
            default:
                if (!words.All(IsPlainWord)) return "^1This vote has characters that are not allowed.";
                ballot = Server(line);
                return null;
        }
    }

    private Ballot Server(string line) => new(line, () => context.ServerCommand(line));

    private void Reload()
    {
        if (IsPlainWord(game.MapName)) context.ServerCommand("map " + game.MapName);
    }

    private string? ReadGameType(string name, out Ballot? ballot)
    {
        ballot = null;
        string[] host = Words((Api.Cvars.GetString("sv_vote_gametype_options") ?? "").ToLowerInvariant());
        (string Coop, string Mode)? own = name switch
        {
            "coop" => ("1", ""), "dm" or "deathmatch" => ("0", ""), "slide" => ("1", "slide"), "skate" => ("1", "skate"), "jdw" or "jumpsdonewell" => ("1", "jdw"), _ => null,
        };
        if (own is null && (!IsPlainWord(name) || !host.Contains(name)))
            return $"^1Vote for one of these game types: {string.Join(' ', ((string[])["dm", "coop", "slide", "skate", "jdw"]).Union(host))}";
        ballot = new Ballot("gametype " + name, () =>
        {
            (string coop, string mode) = own ?? ("0", "");
            QuakeCvars.Coop.Set(coop);
            QuakeCvars.Deathmatch.Set(coop == "1" ? "0" : "1");
            QuakeCvars.Mode.Set(mode);
            // The Quake modes are played on the host's deathmatch.
            context.ServerCommand("gametype " + (own is null ? name : "dm"));
            Reload();
        });
        return null;
    }

    private string? ReadKick(string verb, IReadOnlyList<string> words, out Ballot? ballot)
    {
        ballot = null;
        if (words.Count < 2) return "^1You have to name a player.";
        string who = string.Join(' ', words.Skip(1));
        Player[] all = [.. Qc.Players().OfType<Player>()];
        Player[] found = who[0] == '#' && int.TryParse(who.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out int id)
            ? [.. all.Where(p => p.PlayerId == id)]
            : [.. all.Where(p => QuakeChatRelay.Plain(p.NetName).Equals(QuakeChatRelay.Plain(who), StringComparison.OrdinalIgnoreCase))];
        if (found.Length == 0) return $"^1There is no player {who}.";
        if (found.Length > 1) return "^1Several players have that name: use # and the player's number.";
        Player target = found[0];
        ballot = new Ballot($"{verb} {target.NetName}", () =>
        {
            if (target.IsFreed || !Qc.Players().Contains(target)) return;
            // The console finds a player by name only, and a name is free text: one that could mean more than a name goes first.
            if (!IsPlainWord(target.NetName) || Qc.Players().OfType<Player>().Any(p => p != target && p.NetName.StartsWith(target.NetName, StringComparison.OrdinalIgnoreCase)))
                target.NetName = $"player{target.PlayerId}";
            context.ServerCommand($"{verb} {target.NetName}");
        });
        return null;
    }

    private bool MapExists(string map)
    {
        string listing = QuakeChatRelay.Plain(context.ServerCommand("lsmaps"));
        int start = listing.IndexOf(':');
        if (start < 0) return true;
        string[] maps = listing[(start + 1)..].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        // The listing stops at 250 maps, so a full one says nothing about the rest.
        return maps.Length is 0 or >= 250 || maps.Contains(map, StringComparer.OrdinalIgnoreCase);
    }

    private static float Number(string cvar, float fallback) => string.IsNullOrEmpty(Api.Cvars.GetString(cvar)) ? fallback : Api.Cvars.GetFloat(cvar);
}
