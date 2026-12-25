using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Triggers;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Math;
using VortexArena.Common.Services;
using VortexArena.Engine.Collision;
using VortexArena.Engine.Simulation;
using Xunit;

namespace SMBMod.Tests.Core;

/// <summary>Quake's movement, the slide board, the crouch slide, the skateboard and JumpsDoneWell.</summary>
[Collection("GlobalState")]
public sealed class PhysicsTests
{
    private const float Standing = 24.1f;
    private const float Dt = SimulationLoop.TicRate;

    private static float Horizontal(Vector3 velocity) => new Vector2(velocity.X, velocity.Y).Length();

    private static (QuakeTestMap Map, Entity Player, QuakePlayerState State, TestInput Input) Start(
        string physics = "1", string mode = "", Action<QuakeTestMap>? prepare = null)
    {
        var map = new QuakeTestMap(m =>
        {
            m.Cvars["g_quake_physics"] = physics;
            m.Cvars["g_quake_mode"] = mode;
            prepare?.Invoke(m);
        });
        var (player, state, input) = map.Join();
        player.Health = 100f;
        map.Place(player, new Vector3(0f, 0f, Standing));
        map.Run(0.1f);
        return (map, player, state, input);
    }

    // ----- the numbers -----

    [Fact]
    public void AirAccelerationIsCappedAlongTheWishOnly()
    {
        Vector3 forward = Vector3.UnitX, side = Vector3.UnitY;
        var velocity = new Vector3(320f, 0f, 0f);
        // Straight ahead there is nothing to gain beyond 30.
        Assert.Equal(velocity, QuakeMover.AirAccelerate(velocity, forward, 320f, 30f, 10f, Dt));
        // To the side there are 30, however fast the player already is.
        Vector3 strafed = QuakeMover.AirAccelerate(velocity, side, 320f, 30f, 10f, Dt);
        Assert.Equal(30f, strafed.Y, 3);
        Assert.True(Horizontal(strafed) > 320f);
    }

    [Fact]
    public void TurningWhileStrafingGainsSpeed()
    {
        var velocity = new Vector3(320f, 0f, 0f);
        for (int i = 0; i < 72; i++)
        {
            Vector3 side = Vector3.Normalize(new Vector3(-velocity.Y, velocity.X, 0f));
            velocity = QuakeMover.AirAccelerate(velocity, side, 320f, 30f, 10f, 1f / 72f);
        }
        Assert.InRange(Horizontal(velocity), 400f, 420f);
    }

    [Fact]
    public void GroundAccelerationStopsAtTheWishedSpeed()
    {
        Vector3 velocity = Vector3.Zero;
        for (int i = 0; i < 72; i++)
            velocity = QuakeMover.Accelerate(velocity, Vector3.UnitX, 320f, 10f, 1f / 72f);
        Assert.Equal(320f, velocity.X, 2);
    }

    [Fact]
    public void FrictionDoesNotDependOnTheTickRate()
    {
        var velocity = new Vector3(320f, 0f, -50f);
        Vector3 once = QuakeMover.ApplyFriction(velocity, 4f, 100f, 0.25f);
        Vector3 often = velocity;
        for (int i = 0; i < 25; i++)
            often = QuakeMover.ApplyFriction(often, 4f, 100f, 0.01f);
        Assert.Equal(once.X, often.X, 0.5f);
        Assert.Equal(-50f, once.Z);
        Assert.InRange(once.X, 110f, 125f);
        Assert.Equal(0f, QuakeMover.ApplyFriction(new Vector3(20f, 0f, 0f), 4f, 100f, 0.1f).X);
    }

    [Fact]
    public void VelocityIsClippedAlongWalls()
        => Assert.Equal(new Vector3(0f, 200f, 0f), QuakeMover.Clip(new Vector3(300f, 200f, 0f), -Vector3.UnitX));

    // ----- Quake movement on a server -----

    [Theory]
    [InlineData("1")]
    [InlineData("2")]
    public void PlayersRunAndJumpLikeInQuake(string physics)
    {
        var (map, player, _, input) = Start(physics);
        using (map)
        {
            input.MoveValues = new Vector3(400f, 0f, 0f);
            map.Run(1f);
            Assert.InRange(Horizontal(player.Velocity), 315f, 321f);

            input.ButtonJump = true;
            map.Run(Dt);
            Assert.False(QuakeGame.OnGround(player));
            float highest = 0f;
            for (int i = 0; i < 60; i++)
            {
                map.Run(Dt);
                highest = MathF.Max(highest, player.Origin.Z);
            }
            // 270²/(2·800) = 45.6 units.
            Assert.InRange(highest - Standing, 41f, 48f);
            // Holding the key does not jump again.
            map.Run(0.5f);
            Assert.True(QuakeGame.OnGround(player));
        }
    }

    [Theory]
    [InlineData(16f, true)]
    [InlineData(30f, false)]
    public void PlayersWalkUpStepsButNotWalls(float height, bool climbs)
    {
        var (map, player, _, input) = Start("2", prepare: m =>
            m.Block(new Vector3(100f, -200f, 0f), new Vector3(600f, 200f, height)));
        using (map)
        {
            input.MoveValues = new Vector3(400f, 0f, 0f);
            map.Run(1f);
            Assert.Equal(climbs, player.Origin.X > 150f);
        }
    }

    [Fact]
    public void SwimmersAreSlowerAndRiseWithTheJumpKey()
    {
        var (map, player, _, input) = Start("2", prepare: static m =>
            m.Block(new Vector3(-2000f, -2000f, 0f), new Vector3(2000f, 2000f, 1000f), SuperContents.Water));
        using (map)
        {
            Assert.Equal(3, player.WaterLevel);
            input.MoveValues = new Vector3(400f, 0f, 0f);
            map.Run(1f);
            Assert.InRange(Horizontal(player.Velocity), 120f, 230f);
            input.MoveValues = Vector3.Zero;
            input.ButtonJump = true;
            map.Run(0.5f);
            Assert.True(player.Origin.Z > Standing + 50f, $"{player.Origin}");
        }
    }

    [Fact]
    public void FrozenPlayersStayWhereTheyAre()
    {
        var (map, player, state, input) = Start();
        using (map)
        {
            state.FrozenUntil = QuakeTestMap.Now + 0.5f;
            input.MoveValues = new Vector3(400f, 0f, 0f);
            Vector3 place = player.Origin;
            map.Run(0.4f);
            Assert.Equal(place, player.Origin);
            map.Run(0.6f);
            Assert.NotEqual(place, player.Origin);
        }
    }

    [Fact]
    public void TheHostGetsItsOwnMovementBack()
    {
        var (map, _, _, _) = Start("0");
        using (map)
        {
            string before = Api.Cvars.GetString("sv_maxairspeed");
            Api.Cvars.Set("g_quake_physics", "1");
            map.Run(0.1f);
            Assert.Equal("30", Api.Cvars.GetString("sv_maxairspeed"));
            Api.Cvars.Set("g_quake_physics", "0");
            map.Run(0.1f);
            Assert.Equal(before, Api.Cvars.GetString("sv_maxairspeed"));
        }
    }

    // ----- crouch slide and slide board -----

    [Fact]
    public void ACrouchSlideStartsWithABoostAndKeepsItsSpeed()
    {
        var (map, player, state, input) = Start(prepare: static m => m.Cvars["g_slide_crouch"] = "1");
        using (map)
        {
            input.MoveValues = new Vector3(400f, 0f, 0f);
            map.Run(1f);
            float running = Horizontal(player.Velocity);
            input.ButtonCrouch = true;
            map.Run(0.05f);
            Assert.True(state.Slide.Crouching);
            Assert.InRange(Horizontal(player.Velocity), running + 90f, running + 121f);
            map.Run(0.4f);
            Assert.True(Horizontal(player.Velocity) > running);
            input.ButtonCrouch = false;
            map.Run(1f);
            Assert.False(state.Slide.Crouching);
            Assert.InRange(Horizontal(player.Velocity), 300f, 325f);
        }
    }

    [Fact]
    public void SlopesPushDownhill()
    {
        Assert.Equal(Vector3.Zero, SlideMovement.SlopeAcceleration(Vector3.UnitZ, 800f));
        Vector3 slope = SlideMovement.SlopeAcceleration(Vector3.Normalize(new Vector3(1f, 0f, 1f)), 800f);
        Assert.Equal(400f, slope.X, 2);
        Assert.Equal(0f, slope.Z);
    }

    [Fact]
    public void TheSlideBoardGlidesAndComesOffWithTheCrouchKey()
    {
        var (map, player, state, input) = Start(mode: "slide");
        using (map)
        {
            if (!state.Slide.Active)
                SlideMovement.UpdateBoard(map.Game, state, crouch: true, QuakeTestMap.Now);
            Assert.True(state.Slide.Active);
            input.MoveValues = new Vector3(400f, 0f, 0f);
            map.Run(1f);
            Assert.True(state.MovedByMod);
            float speed = Horizontal(player.Velocity);
            Assert.True(speed > 150f, $"{speed}");

            // No friction: letting go of the keys costs hardly any speed.
            input.MoveValues = Vector3.Zero;
            map.Run(0.5f);
            Assert.InRange(Horizontal(player.Velocity), speed * 0.9f, speed * 1.01f);

            map.Run(1f);
            input.ButtonCrouch = true;
            map.Run(0.1f);
            Assert.False(state.Slide.Active);
        }
    }

    // ----- skateboard -----

    [Fact]
    public void KeysChooseTheTrick()
    {
        Assert.Equal(SkateTrick.Kickflip, SkateMovement.TrickFor(new QuakeMoveInput()));
        Assert.Equal(SkateTrick.IndyGrab, SkateMovement.TrickFor(new QuakeMoveInput { Attack2 = true }));
        Assert.Equal(SkateTrick.PopShoveIt, SkateMovement.TrickFor(new QuakeMoveInput { Attack = true }));
        Assert.Equal(SkateTrick.ShoveIt360, SkateMovement.TrickFor(new QuakeMoveInput { Crouch = true }));
        Assert.Equal(SkateTrick.Backside360, SkateMovement.TrickFor(new QuakeMoveInput { Attack = true, Attack2 = true }));
        Assert.True(SkateMovement.TurnTime(SkateTrick.ShoveIt360) > SkateMovement.TurnTime(SkateTrick.Kickflip));
    }

    [Theory]
    [InlineData(SkateTrick.None, SkateTrick.None, 0, "")]
    [InlineData(SkateTrick.Kickflip, SkateTrick.None, 1, "Kickflip")]
    [InlineData(SkateTrick.ShoveIt360, SkateTrick.None, 2, "Shoveit 360")]
    [InlineData(SkateTrick.Kickflip, SkateTrick.Kickflip, 2, "Double Kickflip")]
    [InlineData(SkateTrick.Kickflip, SkateTrick.PopShoveIt, 3, "Kickflip to Pop Shoveit")]
    [InlineData(SkateTrick.Kickflip, SkateTrick.Backside360, 4, "Kickflip to Backside 360")]
    [InlineData(SkateTrick.ShoveIt360, SkateTrick.Backside360, 5, "Shoveit 360 to Backside 360")]
    public void TricksAreWorthPoints(SkateTrick first, SkateTrick second, int points, string name)
        => Assert.Equal(new SkateMovement.SkateScore(points, name), SkateMovement.Score(first, second));

    [Fact]
    public void AKickflipThatIsLandedScores()
    {
        var (map, player, state, input) = Start(mode: "skate");
        using (map)
        {
            state.Skate.Active = true;
            input.MoveValues = new Vector3(400f, 0f, 0f);
            map.Run(1f);
            Assert.True(Horizontal(player.Velocity) > 150f);
            input.ButtonJump = true;
            map.Run(0.05f);
            input.ButtonJump = false;
            map.Run(0.05f);
            input.ButtonJump = true;
            map.Run(0.05f);
            Assert.Equal(SkateTrick.Kickflip, state.Skate.Turning);
            input.ButtonJump = false;
            map.Run(1f);
            Assert.False(state.Skate.Falling);
            Assert.Equal((1, "Kickflip"), (state.Skate.Score, state.Skate.LastTrick));
        }
    }

    [Fact]
    public void ATrickThatIsNotFinishedEndsInAFall()
    {
        var (map, player, state, input) = Start(mode: "skate");
        using (map)
        {
            state.Skate.Active = true;
            input.MoveValues = new Vector3(400f, 0f, 0f);
            map.Run(1f);
            input.ButtonJump = true;
            map.Run(0.05f);
            input.ButtonJump = false;
            map.Run(0.4f);
            input.ButtonJump = true;
            map.Run(0.05f);
            Assert.NotEqual(SkateTrick.None, state.Skate.Turning);
            input.ButtonJump = false;
            map.Run(0.5f);
            Assert.True(state.Skate.Falling);
            Assert.InRange(player.Health, 74f, 86f);
            Assert.Equal(0, state.Skate.Score);
        }
    }

    // ----- JumpsDoneWell -----

    [Fact]
    public void SwordSwingsFromHeldAttackAfterTheWeaponSlotClears()
    {
        var (map, _, state, input) = Start(mode: "jdw");
        using (map)
        {
            state.JumpRun.SwordPower = 1;
            map.Run(3f * Dt);
            input.ButtonAttack1 = true;
            map.Run(3f * Dt);
            Assert.True(state.JumpRun.SwingEnd > QuakeGame.Now);
            input.ButtonAttack1 = false;
            map.Run(3f * Dt);
            Assert.True(state.JumpRun.AttackReleased);
        }
    }

    [Fact]
    public void JumpRunnersReachFullSpeedAtOnceAndJumpTwice()
    {
        var (map, player, state, input) = Start(mode: "jdw");
        using (map)
        {
            input.MoveValues = new Vector3(400f, 0f, 0f);
            map.Run(2f * Dt);
            Assert.InRange(Horizontal(player.Velocity), 349f, 351f);
            Assert.True(state.JumpRun.Run.Running);

            input.ButtonJump = true;
            map.Run(0.1f);
            Assert.Equal(1, state.JumpRun.JumpsLeft);
            input.ButtonJump = false;
            map.Run(0.3f);
            Assert.False(QuakeGame.OnGround(player));
            input.ButtonJump = true;
            map.Run(0.05f);
            Assert.Equal(0, state.JumpRun.JumpsLeft);
            Assert.True(player.Velocity.Z > 300f);
            input.ButtonJump = false;
            map.Run(0.1f);
            float rising = player.Velocity.Z;
            input.ButtonJump = true;
            map.Run(0.05f);
            Assert.True(player.Velocity.Z < rising);
            input.ButtonJump = false;
            input.MoveValues = Vector3.Zero;
            map.Run(3f);
            Assert.Equal(2, state.JumpRun.JumpsLeft);
        }
    }

    [Fact]
    public void CheckpointsTakeSplitTimesAndBringPlayersBack()
    {
        var (map, player, state, input) = Start(mode: "jdw", prepare: static m =>
        {
            m.MapName = "jdw_probe";
            m.Add("misc_checkpoint", new Vector3(400f, 0f, 1f));
        });
        using (map)
        {
            var prints = new List<string>();
            map.Game.CenterPrinted += (_, print) => prints.Add(print.Text);
            input.MoveValues = new Vector3(400f, 0f, 0f);
            map.Run(1.3f);
            input.MoveValues = Vector3.Zero;
            var checkpoint = map.Single<JumpRunCheckpoint>();
            Assert.Same(checkpoint.Edict, state.JumpRun.Checkpoint);
            float split = Assert.Single(state.JumpRun.Run.Splits);
            Assert.InRange(split, 0.8f, 1.3f);
            Assert.StartsWith("Checkpoint 1: 0:0", Assert.Single(prints));

            // Falling into a pit costs the life, not the progress.
            Assert.Equal(3, state.JumpRun.MaxHealth);
            QuakeGame.Hurt(player, null, null, 5000f, QuakeDeathType.HurtTrigger);
            Assert.False(QuakeGame.IsAlive(player));
            map.Run(4f);
            Assert.True(QuakeGame.IsAlive(player));
            Assert.InRange(Vector2.Distance(new Vector2(400f, 0f), new Vector2(player.Origin.X, player.Origin.Y)), 0f, 40f);
        }
    }

    [Fact]
    public void TheClockComparesWithTheRecordAndRecordsAreKept()
    {
        string path = Path.Combine(Path.GetTempPath(), $"smb-runs-{Guid.NewGuid():N}.txt");
        try
        {
            var records = new QuakeRunRecords();
            records.Open(path);
            Entity first = new(), second = new();
            var timer = new QuakeRunTimer();
            Assert.Null(timer.Pass(first, 1f, null));
            timer.Start(10f);
            Assert.Equal(new QuakeSplit(1, 5f, null), timer.Pass(first, 15f, null));
            Assert.Null(timer.Pass(first, 16f, null));
            QuakeRunRecord run = timer.Finish(30f, "mario")!;
            Assert.Equal(20f, run.Time);
            Assert.False(timer.Running);
            Assert.True(records.Submit("jdw", "e1m1", run));
            Assert.False(records.Submit("jdw", "e1m1", run with { Time = 21f }));

            var reread = new QuakeRunRecords();
            reread.Open(path);
            QuakeRunRecord best = reread.Get("jdw", "E1M1")!;
            Assert.Equal((20f, "mario"), (best.Time, best.Name));
            Assert.Equal([5f], best.Splits);
            Assert.Null(reread.Get("slide", "e1m1"));

            timer.Start(0f);
            Assert.Equal(-1f, timer.Pass(second, 4f, best)!.Value.Difference);
            Assert.Equal("-0:01.00", QuakeRunTimer.FormatDifference(-1f));
            Assert.Equal("1:01.25", QuakeRunTimer.Format(61.25f));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
