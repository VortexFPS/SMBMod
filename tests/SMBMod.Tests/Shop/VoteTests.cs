using SMBMod.Server.Shop;
using SMBMod.Shared;
using SMBMod.Tests.Core;
using VortexArena.Common.Gameplay;
using Xunit;

namespace SMBMod.Tests.Shop;

[Collection("GlobalState")]
public sealed class VoteTests
{
    private static void Cast(CommandsFixture f, int player, int vote)
    {
        PacketWriter w = new(new byte[16]);
        SmbClientMessages.VoteCast(ref w, vote);
        f.Receive(player, w);
    }

    [Fact]
    public void VotePassesOnceTheMajorityAgrees()
    {
        using CommandsFixture f = new(4);
        Assert.Empty(f.Type(0, "callvote skill nightmare"));
        f.Map.Run(0.05f);
        VoteStateMessage window = f.Window(1);
        Assert.True(window.Active);
        Assert.Equal((1, 0, 2, 0), (window.Yes, window.No, window.Needed, window.MyVote));
        Assert.Contains("skill 3", window.Prompt.ToString());
        Assert.InRange(window.TimeLeft, 1f, window.Duration);
        Assert.Equal(1, f.Window(0).MyVote);
        Assert.Equal("1", f.Cvar("g_quake_skill"));

        Cast(f, 2, 1);
        f.Map.Run(0.1f);
        Assert.Equal(QuakeVoteResult.Accepted, f.Votes.Last);
        Assert.Equal("3", f.Cvar("g_quake_skill"));
        Assert.False(f.Window(1).Active);
    }

    [Fact]
    public void VoteFailsWhenTheMajorityRefuses()
    {
        using CommandsFixture f = new(3);
        f.Type(0, "vote call champions off");
        Cast(f, 1, -1);
        Assert.True(f.Votes.Active);
        Assert.Equal((1, 1, 2), (f.Votes.Yes, f.Votes.No, f.Votes.Needed));
        Assert.Equal(-1, f.Window(1).MyVote);
        Cast(f, 2, -1);
        Assert.Equal(QuakeVoteResult.Rejected, f.Votes.Last);
        Assert.Equal("1", f.Cvar("g_quake_champions"));
    }

    [Theory]
    [InlineData("1", 0, QuakeVoteResult.TimedOut)]
    [InlineData("0.5", 0, QuakeVoteResult.Accepted)]
    [InlineData("0.5", -1, QuakeVoteResult.Accepted)]
    [InlineData("0.8", -1, QuakeVoteResult.Rejected)]
    public void TimeDecidesWithTheVotesThatWereCast(string ofVoted, int second, QuakeVoteResult expected)
    {
        using CommandsFixture f = new(5, m =>
        {
            m.Cvars["sv_vote_timeout"] = "2";
            // Zero leaves a vote without a majority undecided.
            m.Cvars["sv_vote_majority_factor_of_voted"] = expected == QuakeVoteResult.TimedOut ? "0" : ofVoted;
        });
        f.Type(0, "callvote champions off");
        if (second != 0) Cast(f, 1, second);
        f.Map.Run(1f);
        Assert.True(f.Votes.Active);
        f.Map.Run(1.5f);
        Assert.Equal(expected, f.Votes.Last);
        Assert.Equal(expected == QuakeVoteResult.Accepted ? "0" : "1", f.Cvar("g_quake_champions"));
    }

    [Fact]
    public void AbstainingLowersTheQuorum()
    {
        using CommandsFixture f = new(4);
        f.Type(0, "callvote champions off");
        Assert.Contains("abstained", f.Type(1, "vote abstain"));
        Assert.Equal(2, f.Votes.Needed);
        f.Type(2, "vote abstain");
        Assert.Equal(QuakeVoteResult.Accepted, f.Votes.Last);
    }

    [Fact]
    public void ALonePlayerDecidesAlone()
    {
        using CommandsFixture f = new();
        f.Type(0, "callvote champions");
        f.Map.Run(0.05f);
        Assert.Equal("0", f.Cvar("g_quake_champions"));
    }

    [Fact]
    public void RulesOfCallingAndAnswering()
    {
        using CommandsFixture f = new(5);
        Assert.Contains("No vote called", f.Type(1, "vote yes"));
        f.Type(0, "callvote champions off");
        Assert.Contains("already a vote called", f.Type(1, "callvote restart"));
        Assert.Contains("accepted", f.Type(1, "vote yes"));
        Assert.Contains("already voted", f.Type(1, "vote no"));
        Assert.Contains("not allowed to stop", f.Type(1, "vote stop"));
        Assert.Contains("champions off", f.Type(1, "vote status"));
        f.Type(0, "vote stop");
        Assert.Equal(QuakeVoteResult.Stopped, f.Votes.Last);
        Assert.Contains("have to wait", f.Type(0, "callvote restart"));
        Assert.Contains("vote call", f.Type(0, "vote help"));

        f.Set("sv_vote_call", "0");
        Assert.Contains("not allowed", f.Type(1, "callvote restart"));
        f.Set("sv_vote_call", "1");
        f.Set("sv_vote_change", "1");
        f.Type(1, "callvote champions off");
        f.Type(2, "vote yes");
        f.Type(2, "vote no");
        Assert.Equal((1, 1), (f.Votes.Yes, f.Votes.No));
    }

    [Fact]
    public void NoVotesRightAfterTheMapStarts()
    {
        using CommandsFixture f = new(2, m => m.Cvars["sv_vote_gamestart"] = "0");
        Assert.Contains("10 seconds", f.Type(0, "callvote restart"));
        f.Map.Run(10.2f);
        f.Type(0, "callvote champions off");
        Assert.Equal(QuakeVoteResult.Accepted, f.Votes.Last);
    }

    [Theory]
    [InlineData("callvote \"map x;quit\"")]
    [InlineData("callvote map x$rcon_password")]
    [InlineData("callvote rcon_password secret")]
    [InlineData("callvote quit")]
    [InlineData("callvote map ../x")]
    [InlineData("callvote map")]
    [InlineData("callvote skill 9")]
    [InlineData("callvote gametype nonsense")]
    [InlineData("callvote kick nobody")]
    [InlineData("callvote")]
    public void DangerousAndMeaninglessVotesAreRefused(string line)
    {
        using CommandsFixture f = new(2);
        Assert.NotEmpty(f.Type(0, line));
        Assert.False(f.Votes.Active);
        Assert.NotEqual(QuakeVoteResult.Accepted, f.Votes.Last);
    }

    [Theory]
    [InlineData("coop", "1", "0", "")]
    [InlineData("dm", "0", "1", "")]
    [InlineData("slide", "1", "0", "slide")]
    [InlineData("skate", "1", "0", "skate")]
    [InlineData("jdw", "1", "0", "jdw")]
    public void GameTypeVoteSetsTheMode(string name, string coop, string deathmatch, string mode)
    {
        using CommandsFixture f = new();
        f.Type(0, "callvote gametype " + name);
        f.Map.Run(0.05f);
        Assert.Equal((coop, deathmatch, mode), (f.Cvar("coop"), f.Cvar("deathmatch"), f.Cvar("g_quake_mode")));
    }

    [Fact]
    public void KickVoteRemovesThePlayerWhateverTheirName()
    {
        using CommandsFixture f = new(2);
        Player rude = f.Join("a\";quit");
        f.Type(0, $"callvote kick #{rude.PlayerId}");
        Assert.True(f.Votes.Active);
        f.Type(1, "vote yes");
        f.Map.Run(0.1f);
        Assert.Equal($"player{rude.PlayerId}", rude.NetName);
        Assert.DoesNotContain(rude, f.Map.Host.Clients.Players);
        Assert.Contains(f.Players[1], f.Map.Host.Clients.Players);
    }

    [Fact]
    public void VoteBannedPlayersNeitherCallNorVote()
    {
        using CommandsFixture f = new(3);
        f.Players[2].PersistentId = "abcdef0123456789";
        f.Set("g_voteban_list", "abcdef0123456789");
        Assert.Contains("banned from calling", f.Type(2, "callvote champions off"));
        f.Type(0, "callvote champions off");
        Assert.Contains("banned from voting", f.Type(2, "vote yes"));
        Assert.Equal((1, 0), (f.Votes.Yes, f.Votes.No));
    }
}
