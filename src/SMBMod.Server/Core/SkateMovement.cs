using System.Numerics;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Core;

/// <summary>Skateboard tricks.</summary>
public enum SkateTrick : byte
{
    None,
    Kickflip,
    Grind,
    IndyGrab,
    PopShoveIt,
    ShoveIt360,
    Backside360,
}

/// <summary>Ways to ride a rail; the name of the grind trick goes by it.</summary>
public enum SkateGrind : byte
{
    None,
    Normal,
    Boardslide,
    BacksideBoardslide,
}

/// <summary>One player's skateboard.</summary>
public sealed class SkateState
{
    public bool Active { get; set; }

    /// <summary>The player fell off and gets up again when <see cref="FallenUntil"/> passes.</summary>
    public bool Falling { get; set; }

    public float FallenUntil { get; set; }

    /// <summary>The first trick of the combination in progress.</summary>
    public SkateTrick Trick { get; set; }

    public SkateTrick SecondTrick { get; set; }

    public SkateGrind Grind { get; set; }

    /// <summary>The trick the board is turning in right now; landing before it is done is a fall.</summary>
    public SkateTrick Turning { get; set; }

    public float TurnDone { get; set; }

    public float RollSpeed { get; set; }

    public float FastPushUntil { get; set; }

    public float NextFastPush { get; set; }

    public float GrindStart { get; set; }

    public float LastOnRail { get; set; } = float.NegativeInfinity;

    public float NextGrindSound { get; set; }

    /// <summary>Horizontal velocity at the jump; it stays the same until the landing.</summary>
    public Vector3 JumpVelocity { get; set; }

    public bool JumpHeld { get; set; }

    public float FallSpeed { get; set; }

    public float SpawnTime { get; set; }

    /// <summary>Trick points since the player joined.</summary>
    public int Score { get; set; }

    public string LastTrick { get; set; } = "";

    internal void OnSpawn()
    {
        Active = Falling = JumpHeld = false;
        FallenUntil = RollSpeed = FastPushUntil = NextFastPush = GrindStart = NextGrindSound = FallSpeed = 0f;
        LastOnRail = float.NegativeInfinity;
        Trick = SecondTrick = Turning = SkateTrick.None;
        Grind = SkateGrind.None;
        JumpVelocity = Vector3.Zero;
    }
}

/// <summary>Skateboarding: rolling, jumping, tricks in the air, grinding rails, and falling off.</summary>
public static class SkateMovement
{
    private const float LandingFallSpeed = -50f;
    private const float HardestLanding = -750f;
    private const float FallPause = 4f;
    private const float GrindMinSpeed = 150f;
    private const float StepHeight = 18f;

    /// <summary>One movement step on the board.</summary>
    public static void Step(QuakeGame game, QuakePlayerState state, in QuakeMoveInput input, in QuakeMoveVars vars, float now)
    {
        Entity player = state.Player;
        SkateState skate = state.Skate;
        QuakeMover.UpdateWater(player);

        if (skate.Falling && now >= skate.FallenUntil)
            skate.Falling = false;
        if (skate.Turning != SkateTrick.None && now >= skate.TurnDone)
            FinishTurn(skate);

        bool onGround = QuakeGame.OnGround(player);
        if (!skate.Falling)
            HandleKeys(state, input, vars, onGround, now);
        else
            player.Velocity = new Vector3(0f, 0f, player.Velocity.Z);

        onGround = QuakeGame.OnGround(player);
        if (onGround)
        {
            if (!skate.Falling)
                Roll(game, state, input, vars, now);
        }
        else if (skate.JumpVelocity != Vector3.Zero && skate.Trick != SkateTrick.Grind)
        {
            player.Velocity = new Vector3(skate.JumpVelocity.X, skate.JumpVelocity.Y, player.Velocity.Z);
        }

        if (!onGround)
            skate.FallSpeed = player.Velocity.Z;

        QuakeMover.WalkMove(player, input.Dt, vars with { StepHeight = StepHeight }, gravity: true);
        QuakeMover.UpdateWater(player);

        if (!onGround && QuakeGame.OnGround(player) && skate.FallSpeed < LandingFallSpeed)
            Land(game, state, input, now);

        if (!input.Predicted && QuakeGame.IsAlive(player) && RidesIntoLiquid(player, input))
        {
            skate.Trick = skate.SecondTrick = SkateTrick.None;
            game.Combat.HurtByMap(player, player.Health + 10f, QuakeDeathType.Drown);
        }
    }

    private static void HandleKeys(QuakePlayerState state, in QuakeMoveInput input, in QuakeMoveVars vars, bool onGround, float now)
    {
        Entity player = state.Player;
        SkateState skate = state.Skate;
        bool moving = player.Velocity.X != 0f || player.Velocity.Y != 0f;
        if (input.Crouch && onGround && moving && now > skate.NextFastPush && skate.Trick != SkateTrick.Grind)
        {
            skate.FastPushUntil = now + QuakeCvars.KickflipPushTime.Value;
            skate.NextFastPush = now + QuakeCvars.KickflipPushTime.Value + 0.5f;
            if (!input.Predicted)
                QuakeGame.Sound(player, "player/skaterol.wav", channel: SoundChannel.Body);
        }

        if (!input.Jump)
        {
            skate.JumpHeld = false;
            return;
        }
        if (skate.JumpHeld)
            return;

        skate.JumpHeld = true;
        if (onGround)
        {
            QuakeGame.ClearOnGround(player);
            player.Velocity += new Vector3(0f, 0f, vars.JumpVelocity);
            skate.JumpVelocity = new Vector3(player.Velocity.X, player.Velocity.Y, 0f);
            if (!input.Predicted)
                QuakeGame.Sound(player, "player/skatejmp.wav", channel: SoundChannel.PlayerAuto);
        }
        else if (skate.Turning == SkateTrick.None)
        {
            skate.Turning = TrickFor(input);
            skate.TurnDone = now + TurnTime(skate.Turning);
            if (!input.Predicted)
                QuakeGame.Sound(player, "player/skatejmp.wav", channel: SoundChannel.VoiceAuto);
        }
    }

    /// <summary>The keys held while pressing jump in the air choose the trick.</summary>
    public static SkateTrick TrickFor(in QuakeMoveInput input) => input switch
    {
        { Attack2: true, Attack: true } => SkateTrick.Backside360,
        { Attack2: true } => SkateTrick.IndyGrab,
        { Attack: true } => SkateTrick.PopShoveIt,
        { Crouch: true } => SkateTrick.ShoveIt360,
        _ => SkateTrick.Kickflip,
    };

    public static float TurnTime(SkateTrick trick) => trick is SkateTrick.ShoveIt360 or SkateTrick.Backside360 ? 0.63f : 0.4f;

    private static void FinishTurn(SkateState skate)
    {
        if (skate.Trick == SkateTrick.None)
            skate.Trick = skate.Turning;
        else
            skate.SecondTrick = skate.Turning;
        skate.Turning = SkateTrick.None;
    }

    private static void Roll(QuakeGame game, QuakePlayerState state, in QuakeMoveInput input, in QuakeMoveVars vars, float now)
    {
        Entity player = state.Player;
        SkateState skate = state.Skate;
        skate.JumpVelocity = Vector3.Zero;
        Vector3 forward = QMath.Forward(new Vector3(0f, input.ViewAngles.Y, 0f));

        // Pushing off with the foot.
        if (input.Forward > 0f)
        {
            float push = MathF.Min(input.Forward, QuakeCvars.KickflipSpeed.Value);
            player.Velocity = QuakeMover.Accelerate(player.Velocity, forward, push, vars.Accelerate, input.Dt);
        }

        float speed = new Vector2(player.Velocity.X, player.Velocity.Y).Length();
        skate.RollSpeed = MathF.Max(0f, MathF.Max(speed, skate.RollSpeed) - QuakeCvars.KickflipDrag.Value * 10f * input.Dt);
        if (input.Forward < 0f)
            skate.RollSpeed = MathF.Max(0f, skate.RollSpeed - vars.Accelerate * QuakeCvars.KickflipSpeed.Value * input.Dt);

        Vector3 roll = forward * skate.RollSpeed;
        if (now < skate.FastPushUntil)
            roll = forward * QuakeCvars.KickflipPush.Value;

        if (skate.Trick == SkateTrick.Grind)
        {
            if (!OnRail(player, input.ViewAngles))
            {
                Tell(game, player, input, "You skipped a grind !");
                Fall(game, state, input, now, hard: true);
                return;
            }
            if (now > skate.GrindStart + 0.5f && speed < GrindMinSpeed)
            {
                Tell(game, player, input, "You don't have enough speed !");
                Fall(game, state, input, now, hard: false);
                return;
            }

            float grind = QuakeCvars.KickflipGrind.Value;
            roll = forward * grind;
            player.Velocity = player.Velocity with { Z = -grind };
            skate.LastOnRail = now;
            if (now >= skate.NextGrindSound && !input.Predicted)
            {
                skate.NextGrindSound = now + 1.2f;
                QuakeGame.Sound(player, "player/skategnd.wav", channel: SoundChannel.Body);
            }
        }

        if (roll != Vector3.Zero && StairsAhead(player, input.ViewAngles))
        {
            roll = Vector3.Zero;
            skate.RollSpeed = 0f;
        }
        player.Velocity = new Vector3(roll.X, roll.Y, player.Velocity.Z);
    }

    private static void Land(QuakeGame game, QuakePlayerState state, in QuakeMoveInput input, float now)
    {
        Entity player = state.Player;
        SkateState skate = state.Skate;
        if (skate.Falling || (skate.Trick == SkateTrick.Grind && now < skate.LastOnRail + 0.2f))
            return;

        bool rail = OnRail(player, input.ViewAngles);
        bool hard = skate.FallSpeed < HardestLanding;
        bool backwards = now > skate.SpawnTime + 1f && MovesBackwards(player.Velocity, input.ViewAngles);
        bool missedRail = now < skate.LastOnRail + 0.4f && !rail;
        if (player.WaterLevel == 0 && (hard || backwards || missedRail || skate.Turning != SkateTrick.None))
        {
            if (backwards && !hard)
                Tell(game, player, input, "You have to look in the direction you are moving !");
            Fall(game, state, input, now, hard);
            return;
        }

        if (!input.Predicted)
            QuakeGame.Sound(player, player.WaterLevel > 0 ? "player/h2ojump.wav" : "player/skatelnd.wav", channel: SoundChannel.VoiceAuto);

        SkateScore score = Score(skate.Trick, skate.SecondTrick, skate.Grind);
        skate.Trick = skate.SecondTrick = SkateTrick.None;
        skate.Grind = SkateGrind.None;
        skate.RollSpeed = 0f;

        if (rail && (player.Velocity.X != 0f || player.Velocity.Y != 0f))
        {
            skate.Grind = input switch
            {
                { Attack2: true } => SkateGrind.Normal,
                { Attack: true } => SkateGrind.BacksideBoardslide,
                { Crouch: true } => SkateGrind.Boardslide,
                _ => SkateGrind.None,
            };
            if (skate.Grind != SkateGrind.None)
            {
                skate.Trick = SkateTrick.Grind;
                skate.GrindStart = now;
            }
        }

        if (score.Points == 0 || input.Predicted)
            return;

        skate.Score += score.Points;
        skate.LastTrick = score.Name;
        if (QuakeCvars.KickflipFrags.Bool)
            game.AddFrags(player, score.Points);
        string into = skate.Trick == SkateTrick.Grind ? $" to {GrindName(skate.Grind)}" : "";
        game.CenterPrint(player, $"You {(QuakeGame.Random() < 0.5f ? "busted" : "did")} a {score.Name}{into} !");
        if (score.Points > 1)
            QuakeGame.Sound(player, QuakeGame.Random() < 0.5f ? "player/yeah1.wav" : "player/yeah2.wav", channel: SoundChannel.VoiceAuto);
    }

    /// <summary>The rider falls off, gets hurt and stays down for a few seconds.</summary>
    private static void Fall(QuakeGame game, QuakePlayerState state, in QuakeMoveInput input, float now, bool hard)
    {
        Entity player = state.Player;
        SkateState skate = state.Skate;
        skate.Trick = skate.SecondTrick = skate.Turning = SkateTrick.None;
        skate.Grind = SkateGrind.None;
        skate.RollSpeed = skate.FastPushUntil = 0f;
        skate.JumpVelocity = Vector3.Zero;
        skate.Falling = true;
        skate.FallenUntil = now + FallPause;
        player.Velocity = new Vector3(0f, 0f, player.Velocity.Z);
        if (input.Predicted)
            return;

        QuakeGame.Sound(player, "player/land2.wav", channel: SoundChannel.VoiceAuto);
        game.Combat.HurtByMap(player, 15f + QuakeGame.Random() * 5f + (hard ? 5f : 0f), QuakeDeathType.Fall);
    }

    private static void Tell(QuakeGame game, Entity player, in QuakeMoveInput input, string text)
    {
        if (!input.Predicted)
            game.CenterPrint(player, text);
    }

    // ------------------------------------------------------------------------------------------------------------
    //  Scoring
    // ------------------------------------------------------------------------------------------------------------

    public readonly record struct SkateScore(int Points, string Name);

    /// <summary>
    /// Points of one or two tricks landed in one go. The two full turns are worth 2, everything else 1. In a
    /// combination a pair of equal small tricks gives 2, two different ones 3, one full turn makes it 4 and two make
    /// it 5; only a kickflip out of a grind is a cheap one.
    /// </summary>
    public static SkateScore Score(SkateTrick first, SkateTrick second, SkateGrind grind = SkateGrind.None)
    {
        if (first == SkateTrick.None || (first == SkateTrick.Grind && grind == SkateGrind.None))
            return new SkateScore(0, "");
        if (second == SkateTrick.None)
            return new SkateScore(IsFullTurn(first) ? 2 : 1, Name(first, grind));

        int points = (IsFullTurn(first), IsFullTurn(second)) switch
        {
            (true, true) => 5,
            (true, false) or (false, true) => 4,
            _ when first == second => 2,
            _ when first == SkateTrick.Grind && second == SkateTrick.Kickflip => 2,
            _ => 3,
        };
        string name = first == second ? $"Double {Name(first, grind)}" : $"{Name(first, grind)} to {Name(second, grind)}";
        return new SkateScore(points, name);
    }

    private static bool IsFullTurn(SkateTrick trick) => trick is SkateTrick.ShoveIt360 or SkateTrick.Backside360;

    private static string Name(SkateTrick trick, SkateGrind grind) => trick switch
    {
        SkateTrick.Kickflip => "Kickflip",
        SkateTrick.Grind => GrindName(grind),
        SkateTrick.IndyGrab => "Indy Grap",
        SkateTrick.PopShoveIt => "Pop Shoveit",
        SkateTrick.ShoveIt360 => "Shoveit 360",
        SkateTrick.Backside360 => "Backside 360",
        _ => "",
    };

    private static string GrindName(SkateGrind grind) => grind switch
    {
        SkateGrind.Boardslide => "Boardslide",
        SkateGrind.BacksideBoardslide => "Backside Boardslide",
        _ => "Grind",
    };

    // ------------------------------------------------------------------------------------------------------------
    //  Surroundings
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>The ground is missing under one side of the board.</summary>
    public static bool OnRail(Entity player, Vector3 viewAngles)
    {
        QMath.AngleVectors(new Vector3(0f, viewAngles.Y, 0f), out _, out Vector3 right, out _);
        var down = new Vector3(0f, 0f, -36f);
        return IsClear(player, down + right * 16f) || IsClear(player, down - right * 16f);
    }

    private static bool StairsAhead(Entity player, Vector3 viewAngles)
    {
        // Ten degrees up, so ramps do not count as stairs.
        QMath.AngleVectors(new Vector3(-10f, viewAngles.Y, 0f), out Vector3 forward, out Vector3 right, out _);
        Vector3 ahead = forward * 26f - new Vector3(0f, 0f, 16f);
        return !IsClear(player, ahead + right * 16f) || !IsClear(player, ahead - right * 16f);
    }

    private static bool IsClear(Entity player, Vector3 offset)
    {
        TraceResult trace = Api.Trace.Trace(player.Origin, Vector3.Zero, Vector3.Zero, player.Origin + offset, MoveFilter.NoMonsters, player);
        return trace.Fraction >= 1f && QuakeContents.At(trace.EndPos) == Contents.Empty;
    }

    private static bool MovesBackwards(Vector3 velocity, Vector3 viewAngles)
    {
        var horizontal = new Vector3(velocity.X, velocity.Y, 0f);
        return horizontal != Vector3.Zero
            && Vector3.Dot(QMath.Normalize(horizontal), QMath.Forward(new Vector3(0f, viewAngles.Y, 0f))) <= -0.3f;
    }

    private static bool RidesIntoLiquid(Entity player, in QuakeMoveInput input)
        => QuakeContents.IsLiquid(QuakeContents.At(player.Origin + QMath.Forward(new Vector3(0f, input.ViewAngles.Y, 0f)) * 16f));
}
