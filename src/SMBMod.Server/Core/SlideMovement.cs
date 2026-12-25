using System.Numerics;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Core;

/// <summary>One player's slide board and crouch slide.</summary>
public sealed class SlideState
{
    /// <summary>The player rides the board.</summary>
    public bool Active { get; set; }

    /// <summary>The board touches a surface. The ground flag of the entity stays off, so nothing brakes the ride.</summary>
    public bool OnSurface { get; set; }

    public float NextToggle { get; set; }

    /// <summary>Bit 0 is the start line, every checkpoint has a bit of its own. 0 outside a run.</summary>
    public int Checkpoints { get; set; }

    public float StartTime { get; set; }

    public float NextZip { get; set; }

    /// <summary>A crouch slide is under way.</summary>
    public bool Crouching { get; set; }

    public float NextCrouchBoost { get; set; }

    internal void OnSpawn()
    {
        Active = false;
        OnSurface = false;
        Checkpoints = 0;
        Crouching = false;
        NextZip = NextToggle = NextCrouchBoost = 0f;
    }
}

/// <summary>
/// The slide board: a rider never counts as standing on the ground, so slopes carry them without friction and the
/// strong air acceleration steers. Also the crouch slide, which works in every mode when it is turned on.
/// </summary>
public static class SlideMovement
{
    private const float ToggleDelay = 1f;
    private const float JumpReach = 52f;
    private const float SurfaceReach = 45f;
    private const float HardLanding = -1000f;
    private const float LiquidLift = 16f;
    private const float ImpactSpeed = 300f;
    private const float ImpactDamage = 0.09f;

    /// <summary>One movement step on the board.</summary>
    public static void Step(QuakeGame game, QuakePlayerState state, in QuakeMoveInput input, in QuakeMoveVars vars, float now)
    {
        Entity player = state.Player;
        SlideState slide = state.Slide;
        if (!input.Jump)
            state.JumpConsumed = false;

        QuakeMover.UpdateWater(player);
        if (input.Jump && !state.JumpConsumed && HitsWorld(player, JumpReach, out _))
        {
            state.JumpConsumed = true;
            player.Velocity += new Vector3(0f, 0f, vars.JumpVelocity);
            if (!input.Predicted)
                QuakeGame.Sound(player, "bjump1.wav", channel: SoundChannel.Body);
        }

        float fallSpeed = player.Velocity.Z;
        bool onSurface = HitsWorld(player, SurfaceReach, out _);
        if (onSurface && !slide.OnSurface && fallSpeed < HardLanding && !input.Predicted)
        {
            QuakeGame.Sound(player, "bland1.wav", channel: SoundChannel.Body);
            game.Particles(SmbParticleKind.Snow, player.Origin - new Vector3(0f, 0f, 30f),
                (int)MathF.Min(20f, -fallSpeed * 0.01f), 8);
        }
        slide.OnSurface = onSurface;

        if (input.Attack)
            Turn(game, player, input, onSurface);

        if (QuakeContents.IsLiquid(QuakeContents.At(player.Origin - new Vector3(0f, 0f, 64f))))
            player.Velocity += new Vector3(0f, 0f, LiquidLift);

        (Vector3 direction, float speed) = QuakeMover.GroundWish(input);
        player.Velocity = QuakeMover.AirAccelerate(player.Velocity, direction, MathF.Min(speed, vars.MaxSpeed), vars.MaxAirSpeed,
            vars.AirAccelerate, input.Dt);
        QuakeGame.ClearOnGround(player);
        QuakeMover.WalkMove(player, input.Dt, vars, gravity: true);
        QuakeGame.ClearOnGround(player);
        QuakeMover.UpdateWater(player);
    }

    /// <summary>Carving: the direction of travel swings halfway toward where the rider looks; the speed is kept.</summary>
    private static void Turn(QuakeGame game, Entity player, in QuakeMoveInput input, bool onSurface)
    {
        if (player.Velocity == Vector3.Zero)
            return;

        float speed = player.Velocity.Length();
        Vector3 moving = QMath.VecToAngles(player.Velocity);
        float difference = WrapAngle(input.ViewAngles.Y - moving.Y);
        float yaw = (moving.Y + difference * 0.5f) * (MathF.PI / 180f);
        float horizontal = new Vector2(player.Velocity.X, player.Velocity.Y).Length();
        player.Velocity = QMath.Normalize(new Vector3(MathF.Cos(yaw) * horizontal, MathF.Sin(yaw) * horizontal, player.Velocity.Z)) * speed;

        float angle = MathF.Abs(difference);
        if (!onSurface || angle <= 10f || input.Predicted)
            return;

        game.Particles(SmbParticleKind.Snow, player.Origin - new Vector3(0f, 0f, 30f), (int)(angle - 9f), 40);
        QuakeGame.Sound(player, "board4.wav", MathF.Min(1f, angle * 0.02f), channel: SoundChannel.VoiceAuto);
    }

    /// <summary>The crouch key puts the board on or off, at most once a second.</summary>
    public static void UpdateBoard(QuakeGame game, QuakePlayerState state, bool crouch, float now)
    {
        Entity player = state.Player;
        SlideState slide = state.Slide;
        if (slide.Active && QuakeContents.At(player.Origin) == Contents.Lava)
            Dismount(game, state, tumble: true);

        if (!crouch || now <= slide.NextToggle || !QuakeGame.IsAlive(player) || state.Skate.Active)
            return;

        slide.NextToggle = now + ToggleDelay;
        if (slide.Active)
        {
            Dismount(game, state, tumble: false);
            game.CenterPrint(player, "Slider deactivated!");
        }
        else
        {
            slide.Active = true;
            game.CenterPrint(player, "Slider activated!");
        }
    }

    /// <summary>Takes the board away. A tumbling board flies off with the rider's speed.</summary>
    public static void Dismount(QuakeGame game, QuakePlayerState state, bool tumble)
    {
        if (!state.Slide.Active)
            return;

        state.Slide.Active = false;
        if (Api.Services is null)
            return;

        Entity rider = state.Player;
        Entity board = Api.Entities.Spawn();
        board.ClassName = "board";
        board.Owner = rider;
        board.Solid = Solid.Not;
        board.MoveType = tumble ? MoveType.Bounce : MoveType.Fly;
        board.Angles = rider.Angles;
        Api.Entities.SetModel(board, "progs/board.mdl");
        Api.Entities.SetSize(board, tumble ? new Vector3(-32f, -32f, -10f) : Vector3.Zero, tumble ? new Vector3(32f, 32f, 10f) : Vector3.Zero);
        Api.Entities.SetOrigin(board, rider.Origin);
        if (tumble)
        {
            board.Velocity = rider.Velocity + new Vector3(0f, 0f, 300f);
            board.AVelocity = new Vector3(RandomTurn(), RandomTurn(), RandomTurn());
        }
        else
        {
            board.AVelocity = new Vector3(0f, QuakeGame.Random() > 0.5f ? -360f : 360f, 0f);
        }

        board.Think = Api.Entities.Remove;
        board.NextThink = QuakeGame.Now + (tumble ? 20f : 1f);

        static float RandomTurn() => QuakeGame.Random() * 360f - 180f;
    }

    /// <summary>A rider ran into something that can be hurt: both swap their speeds, and the faster one hurts the other.</summary>
    public static void Collide(QuakePlayerState state, Entity other)
    {
        Entity player = state.Player;
        if (!state.Slide.Active || other.TakeDamage != DamageMode.Aim || QuakeGame.IsPlayer(other))
            return;

        QuakeGame.ClearOnGround(other);
        float relative = (player.Velocity - other.Velocity).Length();
        if (relative >= ImpactSpeed && player.Velocity.LengthSquared() > other.Velocity.LengthSquared())
        {
            QuakeGame.Sound(player, "bland2.wav", channel: SoundChannel.Auto);
            QuakeGame.Hurt(other, player, player, relative * ImpactDamage, QuakeDeathType.Crush);
        }

        (player.Velocity, other.Velocity) = (other.Velocity + Vector3.UnitZ, player.Velocity);
    }

    // ------------------------------------------------------------------------------------------------------------
    //  Crouch slide
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>Whether this step belongs to a crouch slide; starts one with a boost when the player is fast enough.</summary>
    public static bool UpdateCrouchSlide(QuakePlayerState state, in QuakeMoveInput input, float now)
    {
        Entity player = state.Player;
        SlideState slide = state.Slide;
        float speed = new Vector2(player.Velocity.X, player.Velocity.Y).Length();
        if (!QuakeCvars.CrouchSlide.Bool || !input.Crouch || player.WaterLevel >= 2 || speed < QuakeCvars.CrouchSlideMinSpeed.Value * 0.5f)
        {
            slide.Crouching = false;
            return false;
        }

        if (slide.Crouching)
            return true;
        if (!QuakeGame.OnGround(player) || speed < QuakeCvars.CrouchSlideMinSpeed.Value)
            return false;

        slide.Crouching = true;
        if (now >= slide.NextCrouchBoost)
        {
            slide.NextCrouchBoost = now + QuakeCvars.CrouchSlideCooldown.Value;
            float boosted = MathF.Max(speed, MathF.Min(speed + QuakeCvars.CrouchSlideBoost.Value, QuakeCvars.CrouchSlideMaxSpeed.Value));
            player.Velocity = new Vector3(player.Velocity.X * boosted / speed, player.Velocity.Y * boosted / speed, player.Velocity.Z);
        }
        return true;
    }

    /// <summary>One step of a crouch slide: little friction, and slopes push downhill.</summary>
    public static void StepCrouchSlide(QuakePlayerState state, in QuakeMoveInput input, in QuakeMoveVars vars, float now)
    {
        Entity player = state.Player;
        if (!input.Jump)
            state.JumpConsumed = false;
        else if (QuakeMover.Jump(state, input, vars, now))
            state.Slide.Crouching = false;

        if (QuakeGame.OnGround(player))
        {
            player.Velocity = QuakeMover.ApplyFriction(player.Velocity, QuakeCvars.CrouchSlideFriction.Value, vars.StopSpeed, input.Dt);
            if (HitsWorld(player, SurfaceReach, out Vector3 normal))
                player.Velocity += SlopeAcceleration(normal, vars.Gravity) * (QuakeCvars.CrouchSlideSlope.Value * input.Dt);
        }

        QuakeMover.WalkMove(player, input.Dt, vars, gravity: true);
        QuakeMover.UpdateWater(player);
    }

    /// <summary>The horizontal part of gravity's pull along a surface.</summary>
    public static Vector3 SlopeAcceleration(Vector3 normal, float gravity)
        => new(normal.X * normal.Z * gravity, normal.Y * normal.Z * gravity, 0f);

    private static bool HitsWorld(Entity player, float reach, out Vector3 normal)
    {
        TraceResult trace = Api.Trace.Trace(player.Origin, Vector3.Zero, Vector3.Zero, player.Origin - new Vector3(0f, 0f, reach),
            MoveFilter.NoMonsters, player);
        normal = trace.PlaneNormal;
        return trace.Fraction < 1f;
    }

    private static float WrapAngle(float degrees) => degrees - 360f * MathF.Floor((degrees + 180f) / 360f);
}
