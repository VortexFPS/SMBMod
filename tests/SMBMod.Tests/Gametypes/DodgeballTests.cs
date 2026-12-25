using System.Numerics;
using SMBMod.Server.Gametypes;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using SMBMod.Tests.Core;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using Xunit;

namespace SMBMod.Tests.Gametypes;

[Collection("GlobalState")]
public sealed class DodgeballTests
{
    private static readonly Vector3 GoldBase = new(-500f, 0f, 32f), GreenBase = new(500f, 0f, 32f), GoldPrison = new(-500f, 2000f, 32f), GreenPrison = new(500f, 2000f, 32f);

    private static QuakeTestMap Start(QuakeGametypesModule m, params (string Name, string Value)[] cvars) => ModeFixture.Start(m, map =>
    {
        map.Cvars["g_quake_worldtype"] = "6";
        foreach ((string name, string value) in cvars) map.Cvars[name] = value;
        map.Add("info_player_team1", GoldBase).Add("info_player_team2", GreenBase).Add("info_player_prison1", GoldPrison).Add("info_player_prison2", GreenPrison)
            .Add("info_ball_spot", new Vector3(0f, -900f, 40f));
    });

    private static (Player Gold, Player Green) Teams(QuakeTestMap map, QuakeGametypesModule m)
    {
        Player a = map.Join().Player, b = map.Join("luigi").Player;
        Assert.NotEqual(m.Dodgeball.TeamOf(a), m.Dodgeball.TeamOf(b));
        return m.Dodgeball.TeamOf(a) == DodgeTeam.Gold ? (a, b) : (b, a);
    }

    private static void Begin(QuakeTestMap map, QuakeGametypesModule m)
    {
        for (float t = 0f; t < 20f && m.Dodgeball.Ceasefire; t += 0.25f) map.Run(0.25f);
        Assert.False(m.Dodgeball.Ceasefire);
        Assert.True(m.Dodgeball.Started);
    }

    /// <summary>A ball of the match flies at somebody; the thrower stands behind it.</summary>
    private static void ThrowAt(QuakeTestMap map, QuakeGametypesModule m, Player thrower, Player target, bool power = false)
    {
        map.Place(thrower, target.Origin - new Vector3(200f, 0f, 0f));
        map.Inputs[thrower].ViewAngles = thrower.ViewAngles = thrower.Angles = Vector3.Zero;
        thrower.Smb().HasBall = true;
        if (power) Assert.Null(m.Dodgeball.PowerThrow(thrower));
        else
        {
            m.Dodgeball.Balls.PowerThrow(thrower, sprinting: false);
        }
        Assert.False(thrower.Smb().HasBall);
    }

    [Fact]
    public void Players_are_split_into_teams_with_nothing_but_a_ball()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m);
        Assert.Equal(QuakeGametypeId.Dodgeball, m.Gametype);
        (Player gold, Player green) = Teams(map, m);
        Assert.Equal([QuakeWeaponId.Ball], gold.Smb().Owned);
        Assert.InRange((gold.Origin - GoldBase).Length(), 0f, 40f);
        Assert.InRange((green.Origin - GreenBase).Length(), 0f, 40f);
        Assert.True(m.Dodgeball.Ceasefire);
        map.Run(3f);
        Assert.Single(m.Dodgeball.Balls.Loose);
        Begin(map, m);
    }

    [Fact]
    public void A_ball_that_lies_around_is_picked_up_and_thrown()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m);
        (Player gold, _) = Teams(map, m);
        Begin(map, m);
        Entity ball = m.Dodgeball.Balls.Loose.Single();
        for (float t = 0f; t < 15f && !gold.Smb().HasBall; t += 0.1f)
        {
            if (m.Dodgeball.Balls.Loose.FirstOrDefault() is { } loose && loose.OnGround) map.Place(gold, new Vector3(loose.Origin.X - 40f, loose.Origin.Y, 26f));
            map.Inputs[gold].MoveValues = new Vector3(300f, 0f, 0f);
            map.Run(0.3f);
        }
        map.Inputs[gold].MoveValues = Vector3.Zero;
        Assert.True(gold.Smb().HasBall);
        Assert.True(ball.IsFreed);
        Assert.Empty(m.Dodgeball.Balls.Loose);
        map.Place(gold, GoldBase);
        // The weapon itself: hold and release.
        map.Inputs[gold].ButtonAttack1 = true;
        map.Run(1f);
        map.Inputs[gold].ButtonAttack1 = false;
        map.Run(0.5f);
        Assert.False(gold.Smb().HasBall);
        Assert.Single(m.Dodgeball.Balls.Loose);
    }

    [Fact]
    public void A_hit_player_goes_to_prison_and_a_beaten_team_loses_the_round()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m);
        Player a = map.Join().Player, b = map.Join("luigi").Player, c = map.Join("peach").Player;
        Assert.Equal(m.Dodgeball.TeamOf(a), m.Dodgeball.TeamOf(c));
        Begin(map, m);
        DodgeTeam losers = m.Dodgeball.TeamOf(a);
        map.Place(a, new Vector3(0f, -600f, 32f)); // out of the line of fire
        c.Health = 1f;
        ThrowAt(map, m, b, c, power: true);
        map.Run(0.6f);
        Assert.True(c.IsDead);
        Assert.True(m.Dodgeball.IsOut(c));
        b.Smb().HasBall = true;
        Assert.Contains("Wait", m.Dodgeball.PowerThrow(b)!, StringComparison.Ordinal);
        map.Run(3f);
        Assert.False(c.IsDead);
        Assert.InRange((c.Origin - (losers == DodgeTeam.Gold ? GoldPrison : GreenPrison)).Length(), 0f, 60f);
        Assert.Equal(0, m.Dodgeball.GoldScore + m.Dodgeball.GreenScore);

        ModeFixture.Kill(a, b);
        map.Run(0.2f);
        Assert.Equal(1, losers == DodgeTeam.Gold ? m.Dodgeball.GreenScore : m.Dodgeball.GoldScore);
        Assert.Equal(1, m.Dodgeball.GoldScore + m.Dodgeball.GreenScore);
        Assert.True(m.Dodgeball.Ceasefire && m.Dodgeball.CountingDown);
        map.Run(2f);
        Assert.False(m.Dodgeball.IsOut(a) || m.Dodgeball.IsOut(c));
        Assert.InRange((c.Origin - (losers == DodgeTeam.Gold ? GoldBase : GreenBase)).Length(), 0f, 60f);
        map.Run(9f);
        Assert.False(m.Dodgeball.Ceasefire);
    }

    [Fact]
    public void Team_mates_do_not_hurt_each_other()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m);
        Player a = map.Join().Player, b = map.Join("luigi").Player, c = map.Join("peach").Player;
        Begin(map, m);
        ModeFixture.Hurt(c, a, 30f);
        Assert.Equal(100f, c.Health);
        ModeFixture.Hurt(c, b, 30f);
        Assert.Equal(70f, c.Health);
    }

    [Fact]
    public void A_catch_keeps_the_ball_and_by_classic_rules_frees_a_mate()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m, ("sv_quake_dodgeball_classic", "1"));
        Player a = map.Join().Player, b = map.Join("luigi").Player, c = map.Join("peach").Player;
        Begin(map, m);
        ModeFixture.Kill(c, b);
        map.Run(3f);
        Assert.True(m.Dodgeball.IsOut(c));
        a.Angles = a.ViewAngles = map.Inputs[a].ViewAngles = new Vector3(0f, 180f, 0f);
        a.Smb().CatchingUntil = QuakeTestMap.Now + 2f;
        ThrowAt(map, m, b, a);
        map.Run(0.5f);
        Assert.True(a.Smb().HasBall);
        Assert.False(a.IsDead);
        Assert.False(m.Dodgeball.IsOut(c));
    }

    [Fact]
    public void A_deflected_ball_does_no_harm()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m);
        (Player gold, Player green) = Teams(map, m);
        Begin(map, m);
        green.Smb().DeflectingUntil = QuakeTestMap.Now + 2f;
        ThrowAt(map, m, gold, green);
        map.Run(0.5f);
        Assert.Equal(100f, green.Health);
        Assert.False(green.Smb().HasBall);
    }

    [Fact]
    public void Harder_throws_do_more_damage()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m);
        float[] average = [.. Enum.GetValues<BallThrow>().Select(static k => Enumerable.Range(0, 200).Average(_ => DodgeballBalls.RollDamage(k).Damage))];
        Assert.InRange(average[(int)BallThrow.Plain], 20f, 50f);
        Assert.True(average[(int)BallThrow.Plain] < average[(int)BallThrow.Sprint]);
        Assert.True(average[(int)BallThrow.Sprint] < average[(int)BallThrow.Power]);
        Assert.True(average[(int)BallThrow.Power] < average[(int)BallThrow.PowerSprint]);
    }

    [Fact]
    public void Special_balls_do_what_their_names_say()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m);
        (Player gold, Player green) = Teams(map, m);
        Begin(map, m);
        m.Dodgeball.Balls.Offer(SpecialBall.Ice, gold.Origin + new Vector3(0f, 0f, 10f), Vector3.Zero, 5f);
        map.Run(0.2f);
        Assert.Equal(SpecialBall.Ice, m.Dodgeball.Balls.HeldSpecial(gold));
        Assert.NotNull(m.Dodgeball.PowerThrow(gold));

        m.Dodgeball.Balls.ThrowSpecial(gold, SpecialBall.Ice, green.Origin - new Vector3(80f, 0f, 0f), new Vector3(800f, 0f, 0f));
        map.Run(0.3f);
        Assert.True(map.Game.Players.Of(green).FrozenUntil > QuakeTestMap.Now);
        Assert.Equal(90f, green.Health);
        m.Dodgeball.Balls.ThrowSpecial(gold, SpecialBall.Fire, green.Origin - new Vector3(80f, 0f, 0f), new Vector3(800f, 0f, 0f));
        map.Run(0.2f);
        Assert.True(StatusEffectManager.IsActive(green, QuakeStatusEffectId.Burning));

        m.Dodgeball.Balls.ThrowSpecial(gold, SpecialBall.Roflcopter, gold.Origin, Vector3.Zero);
        map.Run(1f);
        Assert.Single(m.Dodgeball.Balls.Copters);
        map.Run(8f);
        Assert.Empty(m.Dodgeball.Balls.Copters);
        m.Dodgeball.Balls.ThrowSpecial(gold, SpecialBall.Sentry, gold.Origin, Vector3.Zero);
        map.Run(3f);
        Assert.Single(m.Dodgeball.Balls.Sentries);
        map.Run(14f);
        Assert.Empty(m.Dodgeball.Balls.Sentries);
    }

    [Fact]
    public void Enough_rounds_end_the_match()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m, ("sv_quake_dodgeball_pointlimit", "1"));
        (Player gold, Player green) = Teams(map, m);
        List<string> levels = [];
        map.Game.LevelChangeRequested += levels.Add;
        Begin(map, m);
        ModeFixture.Kill(green, gold);
        map.Run(0.2f);
        Assert.Equal(1, m.Dodgeball.GoldScore);
        Assert.Equal(["dodgestart"], levels);
    }

    [Fact]
    public void Sprinting_costs_stamina()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m);
        (Player gold, _) = Teams(map, m);
        map.Run(1f);
        map.Inputs[gold].ButtonCrouch = true;
        map.Inputs[gold].MoveValues = new Vector3(400f, 0f, 0f);
        map.Run(0.5f);
        Assert.True(m.Dodgeball.IsSprinting(gold));
        Assert.InRange(m.Dodgeball.StaminaOf(gold), 5f, 25f);
        map.Run(1.5f);
        Assert.False(m.Dodgeball.IsSprinting(gold));
    }
}
