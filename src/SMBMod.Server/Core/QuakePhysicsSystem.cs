using System.Globalization;
using System.Numerics;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;

namespace SMBMod.Server.Core;

/// <summary>
/// Connects the mod's movement to the host's: it tunes the host's own movement to Quake's numbers, so players
/// predict it, and takes over completely for the slide board, the skateboard, JumpsDoneWell and crouch slides.
/// </summary>
public sealed class QuakePhysicsSystem(QuakeGame game)
{
    private const float HermesSpeed = 1.5f;
    private const float SlownessSpeed = 0.25f;
    private const float AntiGravFactor = 0.25f;
    private const float StompBounce = 300f;
    private const float StompHighBounce = 1.5f;
    private const float StompDamage = 200f;

    /// <summary>Stands for "off" in the movement settings of the host that read 0 as "use the default".</summary>
    private const float AlmostZero = 0.000001f;

    private readonly Dictionary<string, string> _hostSettings = new(StringComparer.Ordinal);
    private string _appliedFor = "";

    // ------------------------------------------------------------------------------------------------------------
    //  The host's movement settings
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// Writes Quake's movement into the host's settings while <c>g_quake_physics</c> is 1, and puts the old ones
    /// back when it is not. Cheap when nothing changed.
    /// </summary>
    public void UpdateHostSettings()
    {
        if (QuakeCvars.Physics.Int != 1)
        {
            RestoreHostSettings();
            return;
        }

        QuakeMoveVars vars = QuakeMoveVars.FromCvars();
        string wanted = string.Create(CultureInfo.InvariantCulture,
            $"{vars.Gravity} {vars.MaxSpeed} {vars.MaxAirSpeed} {vars.StopSpeed} {vars.Accelerate} {vars.AirAccelerate} {vars.AirControl} {vars.Friction} {vars.JumpVelocity} {vars.StepHeight} {vars.BunnyHop}");
        if (wanted == _appliedFor)
            return;
        _appliedFor = wanted;
        foreach ((string name, float value) in HostSettings(vars))
        {
            _hostSettings.TryAdd(name, Api.Cvars.GetString(name) ?? "");
            Api.Cvars.Set(name, value.ToString(CultureInfo.InvariantCulture));
        }
    }

    public void RestoreHostSettings()
    {
        foreach ((string name, string value) in _hostSettings)
            Api.Cvars.Set(name, value);
        _hostSettings.Clear();
        _appliedFor = "";
    }

    /// <summary>Quake's movement in the terms of the host's settings.</summary>
    internal static IEnumerable<(string Name, float Value)> HostSettings(QuakeMoveVars vars)
    {
        // The host multiplies air acceleration by the capped speed, Quake by the uncapped one.
        float airAccelerate = vars.AirAccelerate * vars.MaxSpeed / MathF.Max(1f, vars.MaxAirSpeed);
        yield return ("sv_gravity", vars.Gravity);
        yield return ("sv_maxspeed", vars.MaxSpeed);
        yield return ("sv_maxairspeed", vars.MaxAirSpeed);
        yield return ("sv_stopspeed", vars.StopSpeed);
        yield return ("sv_accelerate", vars.Accelerate);
        yield return ("sv_airaccelerate", airAccelerate);
        yield return ("sv_friction", vars.Friction);
        yield return ("sv_friction_on_land", 0f);
        yield return ("sv_jumpvelocity", vars.JumpVelocity);
        yield return ("sv_track_canjump", vars.BunnyHop ? 0f : 1f);
        yield return ("sv_stepheight", vars.StepHeight);
        yield return ("sv_gameplayfix_q2airaccelerate", 1f);
        yield return ("sv_airaccel_qw", 1f);
        yield return ("sv_airstrafeaccel_qw", 0f);
        yield return ("sv_airaccel_qw_stretchfactor", AlmostZero);
        yield return ("sv_airaccel_sideways_friction", 0f);
        // The host has no off switch for these; with the same numbers as the plain ones they change nothing.
        yield return ("sv_maxairstrafespeed", vars.MaxAirSpeed);
        yield return ("sv_airstrafeaccelerate", airAccelerate);
        yield return ("sv_airstopaccelerate", airAccelerate);
        yield return ("sv_airstopaccelerate_full", 0f);
        yield return ("sv_aircontrol", vars.AirControl > 0f ? vars.AirControl : AlmostZero);
        yield return ("sv_warsowbunny_turnaccel", 0f);
    }

    // ------------------------------------------------------------------------------------------------------------
    //  The step
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>First hook of a step: speed and gravity factors, and the pull of the grappling hook.</summary>
    public bool OnPhysicsModify(ref GameHooks.PlayerPhysicsModifyArgs args)
    {
        if (args.Predicted || game.Players.Find(args.Player) is not { } state)
            return false;

        float now = QuakeGame.Now;
        if (!state.JumpPressed)
            state.JumpConsumed = false;
        state.JumpPressed = false;
        state.MovedByMod = false;

        if (state.FrozenUntil > now || state.PausedUntil > now)
        {
            args.Player.Velocity = Vector3.Zero;
            args.MaxSpeedMultiplier = 0f;
            args.CustomStepHandled = true;
            return false;
        }

        args.MaxSpeedMultiplier *= SpeedFactor(state, now);
        if (state.HasPowerup(QuakePowerups.AntiGrav, now))
            args.GravityMultiplier *= AntiGravFactor;
        if (QuakeGame.OnGround(args.Player))
            state.UsedDoubleJump = false;
        QuakeGrapple.Pull(state, state.JumpConsumed, args.Dt);
        return false;
    }

    /// <summary>The jump key is held in this step.</summary>
    public bool OnPlayerJump(ref MutatorHooks.PlayerJumpArgs args)
    {
        if (args.Predicted || game.Players.Find(args.Player) is not { } state)
            return false;

        state.JumpPressed = true;
        if (state.Passives.HasFlag(QuakePassives.BunnyBoots))
        {
            // The boots jump again on every landing while the key is held.
            args.Player.Flags |= EntFlags.JumpReleased;
            state.JumpConsumed = false;
        }
        if (MovesPlayer(state))
            return true;

        args.JumpHeight *= state.JumpFactor;
        bool onGround = QuakeGame.OnGround(args.Player);
        if (!onGround && !state.JumpConsumed && !state.UsedDoubleJump && args.Player.WaterLevel < 2
            && state.HasPowerup(QuakePowerups.DoubleJumpBoots, QuakeGame.Now))
        {
            state.UsedDoubleJump = true;
            args.Multijump = true;
        }
        state.JumpConsumed = true;
        return false;
    }

    /// <summary>Replaces the host's movement where the mod has its own.</summary>
    public bool OnMove(ref MutatorHooks.PMPhysicsArgs args)
    {
        if (game.Players.Find(args.Player) is not { } state || !QuakeGame.IsAlive(args.Player) || args.Player.MoveType != MoveType.Walk)
            return false;

        Entity player = args.Player;
        float now = QuakeGame.Now;
        var input = new QuakeMoveInput
        {
            Forward = player.MovementForward,
            Right = player.MovementRight,
            ViewAngles = player.ViewAngles,
            Jump = state.JumpPressed,
            Crouch = player.ButtonCrouch,
            Attack = player.WeaponState(new WeaponSlot(0)).ButtonAttack,
            Attack2 = player.ButtonAttack2,
            Dt = args.TicRate,
        };
        if (!Step(state, input, args.MaxspeedMod, now))
            return false;
        state.MovedByMod = true;
        return true;
    }

    /// <summary>One step of whatever the mod moves this player with; false when the host should do it.</summary>
    public bool Step(QuakePlayerState state, in QuakeMoveInput input, float speedFactor, float now)
    {
        if (game.Mode == QuakeGameMode.JumpsDoneWell)
        {
            JumpRunMovement.Step(state, input, QuakeMoveVars.FromCvars(), now);
            return true;
        }
        if (state.Skate.Active)
        {
            SkateMovement.Step(game, state, input, QuakeMoveVars.FromCvars(), now);
            return true;
        }
        if (state.Slide.Active)
        {
            SlideMovement.Step(game, state, input, QuakeMoveVars.SlideFromCvars(), now);
            return true;
        }

        QuakeMoveVars vars = QuakeMoveVars.FromCvars();
        vars.MaxSpeed *= speedFactor;
        if (SlideMovement.UpdateCrouchSlide(state, input, now))
        {
            SlideMovement.StepCrouchSlide(state, input, vars, now);
            return true;
        }
        if (QuakeCvars.Physics.Int != 2)
            return false;

        vars.JumpVelocity *= state.JumpFactor;
        vars.Gravity *= state.HasPowerup(QuakePowerups.AntiGrav, now) ? AntiGravFactor : 1f;
        QuakeMover.Step(state, input, vars, now);
        return true;
    }

    private bool MovesPlayer(QuakePlayerState state)
        => state.Player.MoveType == MoveType.Walk
            && (game.Mode == QuakeGameMode.JumpsDoneWell || state.Skate.Active || state.Slide.Active || state.Slide.Crouching
                || QuakeCvars.Physics.Int == 2);

    private static float SpeedFactor(QuakePlayerState state, float now)
    {
        float factor = state.SpeedFactor;
        if (state.Passives.HasFlag(QuakePassives.HermesBoots))
            factor *= HermesSpeed;
        if (state.HasStatus("slowness", now))
            factor *= SlownessSpeed;
        return factor;
    }

    // ------------------------------------------------------------------------------------------------------------
    //  Players running into each other
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>What happens when a player's body meets something, once per frame after everybody moved.</summary>
    public void Collide(QuakePlayerState state)
    {
        Entity player = state.Player;
        if (!QuakeGame.IsAlive(player))
            return;
        bool jumpBoots = state.HasPowerup(QuakePowerups.JumpBoots, QuakeGame.Now);
        if (!state.Slide.Active && game.Mode != QuakeGameMode.JumpsDoneWell && !jumpBoots)
            return;

        foreach (Entity other in Api.Entities.FindInRadius(player.Origin, 160f).ToArray())
        {
            if (other == player || other.IsFreed || other.Solid is Solid.Not or Solid.Trigger || !Meets(player, other))
                continue;
            if (state.Slide.Active)
                SlideMovement.Collide(state, other);
            else if (game.Mode == QuakeGameMode.JumpsDoneWell)
                JumpRunMovement.Collide(state, other);
            else
                Stomp(player, other, state.JumpPressed);
        }
    }

    private static bool Meets(Entity a, Entity b)
    {
        Vector3 margin = new(2f, 2f, 5f);
        Vector3 aMin = a.Origin + a.Mins - margin, aMax = a.Origin + a.Maxs + margin;
        Vector3 bMin = b.Origin + b.Mins, bMax = b.Origin + b.Maxs;
        return aMin.X <= bMax.X && aMax.X >= bMin.X && aMin.Y <= bMax.Y && aMax.Y >= bMin.Y && aMin.Z <= bMax.Z && aMax.Z >= bMin.Z;
    }

    /// <summary>Jump boots: landing on somebody's head hurts them and throws the player back up.</summary>
    internal static void Stomp(Entity player, Entity other, bool jumping)
    {
        bool onHead = player.Origin.Z + player.Mins.Z >= other.Origin.Z + other.Maxs.Z - 5f;
        if (!onHead || player.Velocity.Z > 0f || other.TakeDamage != DamageMode.Aim || !QuakeGame.IsAlive(other))
            return;
        QuakeGame.Hurt(other, player, player, StompDamage, QuakeDeathType.Crush);
        QuakeGame.Sound(player, "items/goomba.wav", channel: SoundChannel.Item);
        player.Velocity = player.Velocity with { Z = StompBounce * (jumping ? StompHighBounce : 1f) };
        QuakeGame.ClearOnGround(player);
    }
}
