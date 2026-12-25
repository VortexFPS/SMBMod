using System.Numerics;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Core;

/// <summary>One player's grappling hook.</summary>
public sealed class GrappleState
{
    /// <summary>The flying or anchored hook, null while it is in the hand.</summary>
    public Entity? Hook { get; internal set; }

    /// <summary>The hook holds on to something and pulls.</summary>
    public bool Attached { get; internal set; }

    /// <summary>The player or thing the hook is stuck in, null for the world.</summary>
    public Entity? Target { get; internal set; }

    public float RopeLength { get; internal set; }

    internal float NextTrack { get; set; }

    internal float Expires { get; set; }

    internal float TargetTeleportTime { get; set; }
}

/// <summary>
/// The offhand grappling hook: it flies, sticks to walls, movers and players, and pulls its owner along a rubber
/// rope (or at the constant speed of the original hook).
/// </summary>
public static class QuakeGrapple
{
    private const string ClassName = "hook";
    private const string Model = "progs/hook.mdl";
    private const float TrackInterval = 0.1f;

    /// <summary>Whether this player can use a hook now.</summary>
    public static bool Allowed(QuakeGame game, QuakePlayerState state, float now)
        => (state.Items.HasFlag(QuakeItems.Grapple) || state.HasWeapon(QuakeWeapon.GrappleHook) || QuakeCvars.Grapple.Bool)
            && QuakeGame.IsAlive(state.Player)
            && !state.Skate.Active && !state.Slide.Active && game.Mode != QuakeGameMode.JumpsDoneWell
            && state.FrozenUntil <= now && state.PausedUntil <= now;

    /// <summary>Fires, keeps up or lets go of the hook, once per server frame.</summary>
    public static void Update(QuakeGame game, QuakePlayerState state, bool held, float now)
    {
        if (!held || !Allowed(game, state, now))
        {
            Release(state);
            return;
        }

        GrappleState grapple = state.Grapple;
        if (grapple.Hook is null)
        {
            Fire(game, state, now);
            return;
        }
        if (grapple.Hook.IsFreed || (!grapple.Attached && now >= grapple.Expires))
        {
            Release(state);
            return;
        }
        if (grapple.Attached && now >= grapple.NextTrack)
        {
            grapple.NextTrack = now + TrackInterval;
            Track(game, state);
        }
    }

    /// <summary>Takes the hook back.</summary>
    public static void Release(QuakePlayerState state)
    {
        GrappleState grapple = state.Grapple;
        Entity? hook = grapple.Hook;
        grapple.Hook = null;
        grapple.Attached = false;
        grapple.Target = null;
        if (hook is { IsFreed: false } && Api.Services is not null)
            Api.Entities.Remove(hook);
    }

    private static void Fire(QuakeGame game, QuakePlayerState state, float now)
    {
        Entity player = state.Player;
        QMath.AngleVectors(player.ViewAngles, out Vector3 forward, out Vector3 right, out _);
        QuakeGame.Sound(player, "weapons/chain1.wav", channel: SoundChannel.WeaponAuto);

        Entity hook = Api.Entities.Spawn();
        hook.ClassName = ClassName;
        hook.Owner = player;
        hook.MoveType = MoveType.FlyMissile;
        hook.Solid = Solid.BBox;
        Api.Entities.SetModel(hook, Model);
        Api.Entities.SetSize(hook, Vector3.Zero, Vector3.Zero);
        Api.Entities.SetOrigin(hook, player.Origin + forward * 16f - right * 16f + new Vector3(0f, 0f, 16f));
        hook.Velocity = forward * QuakeCvars.GrappleSpeed.Value;
        hook.Angles = QMath.VecToAngles(forward);
        hook.Touch = (self, other) => OnTouch(game, state, self, other);

        state.Grapple.Hook = hook;
        state.Grapple.Attached = false;
        state.Grapple.Target = null;
        state.Grapple.Expires = now + QuakeCvars.GrappleTime.Value;
    }

    private static void OnTouch(QuakeGame game, QuakePlayerState state, Entity hook, Entity other)
    {
        Entity player = state.Player;
        if (other == player || state.Grapple.Hook != hook || other.Solid == Solid.Trigger)
            return;
        if (QuakeContents.At(hook.Origin) == Contents.Sky)
        {
            Release(state);
            return;
        }

        if (QuakeGame.IsPlayer(other))
        {
            QuakeGame.Sound(hook, "player/axhit1.wav", channel: SoundChannel.WeaponAuto);
            QuakeGame.Hurt(other, hook, player, QuakeCvars.GrappleDamage.Value, QuakeDeathType.Trap);
        }
        else
        {
            QuakeGame.Sound(hook, "player/axhit2.wav", channel: SoundChannel.WeaponAuto);
            if (other.TakeDamage != DamageMode.No)
                QuakeGame.Hurt(other, hook, player, 1f, QuakeDeathType.Trap);
        }
        if (hook.IsFreed || other.IsFreed && other.ClassName.Length > 0)
        {
            Release(state);
            return;
        }

        QuakeGame.Sound(player, "weapons/tink1.wav", channel: SoundChannel.TriggerAuto);
        Attach(state, other);
    }

    /// <summary>The hook bites; the rope is as long as the distance to it.</summary>
    internal static void Attach(QuakePlayerState state, Entity? target)
    {
        GrappleState grapple = state.Grapple;
        Entity hook = grapple.Hook!;
        hook.Velocity = Vector3.Zero;
        hook.AVelocity = Vector3.Zero;
        hook.Touch = null;
        hook.Solid = Solid.Not;
        hook.MoveType = MoveType.Fly;
        grapple.Target = target is not null && (QuakeGame.IsPlayer(target) || target.MoveType != MoveType.None) ? target : null;
        grapple.TargetTeleportTime = target?.LastTeleportTime ?? 0f;
        grapple.Attached = true;
        grapple.NextTrack = 0f;
        grapple.RopeLength = Vector3.Distance(hook.Origin, RopeStart(state.Player));
        QuakeGame.ClearOnGround(state.Player);
    }

    /// <summary>The hook follows what it is stuck in and hurts a hooked player.</summary>
    private static void Track(QuakeGame game, QuakePlayerState state)
    {
        GrappleState grapple = state.Grapple;
        Entity hook = grapple.Hook!;
        if (grapple.Target is { } target)
        {
            bool player = QuakeGame.IsPlayer(target);
            if (target.IsFreed || (player && (!QuakeGame.IsAlive(target) || target.LastTeleportTime > grapple.TargetTeleportTime)))
            {
                Release(state);
                return;
            }
            if (player || target.Solid == Solid.SlideBox)
            {
                Api.Entities.SetOrigin(hook, QuakeCombatSystem.CenterOf(target));
                hook.Velocity = Vector3.Zero;
            }
            else
            {
                hook.Velocity = target.Velocity;
            }
            if (player)
            {
                QuakeGame.Sound(target, "pendulum/hit.wav", channel: SoundChannel.WeaponAuto);
                QuakeGame.Hurt(target, hook, state.Player, 1f, QuakeDeathType.Trap);
                game.Particles(SmbParticleKind.Blood, hook.Origin, 10);
                if (grapple.Hook is null)
                    return;
            }
        }
        if (Vector3.Distance(hook.Origin, state.Player.Origin) > 50f)
            game.Beam(SmbParticleKind.Grapple, RopeStart(state.Player), hook.Origin, duration: TrackInterval);
    }

    /// <summary>The pull of the rope on the owner's velocity, once per movement step.</summary>
    public static void Pull(QuakePlayerState state, bool jumping, float dt)
    {
        GrappleState grapple = state.Grapple;
        if (!grapple.Attached || grapple.Hook is not { IsFreed: false } hook)
            return;

        Entity player = state.Player;
        if (QuakeCvars.GrappleClassic.Bool)
        {
            QMath.AngleVectors(player.ViewAngles, out Vector3 forward, out _, out Vector3 up);
            Vector3 to = hook.Origin - (player.Origin + (jumping ? Vector3.Zero : up * 16f) + forward * 16f);
            float speed = QuakeCvars.GrappleClassicSpeed.Value;
            float distance = to.Length();
            // Close to the hook the speed goes down, so the player hangs still instead of shaking.
            player.Velocity = QMath.Normalize(to) * (distance <= 100f ? MathF.Min(speed, distance * 10f) : speed);
            QuakeGame.ClearOnGround(player);
            return;
        }

        Vector3 pull = Rope(player.Velocity, RopeStart(player), hook.Origin, dt, grapple);
        Vector3 direction = QMath.Normalize(hook.Origin - RopeStart(player));
        Vector3 gained = Vector3.Dot(pull - player.Velocity, direction) * direction;
        if (QuakeCvars.GrappleTarzan.Int >= 2 && grapple.Target is { IsFreed: false, MoveType: MoveType.Walk } other)
        {
            // Two players on one rope meet in the middle.
            pull -= gained * 0.5f;
            other.Velocity -= gained * 0.5f;
            QuakeGame.ClearOnGround(other);
        }
        player.Velocity = pull;
        QuakeGame.ClearOnGround(player);
    }

    /// <summary>The velocity after <paramref name="dt"/> seconds on a rubber rope that also winds itself up.</summary>
    internal static Vector3 Rope(Vector3 velocity, Vector3 from, Vector3 hook, float dt, GrappleState grapple)
    {
        Vector3 offset = hook - from;
        float distance = offset.Length();
        Vector3 direction = QMath.Normalize(offset);
        float overstretch = QuakeCvars.GrappleStretch.Value;

        float length = MathF.Max(grapple.RopeLength - QuakeCvars.GrapplePullSpeed.Value * dt, QuakeCvars.GrappleMinLength.Value);
        if (length < distance - overstretch)
        {
            // The rope does not stretch any further: it gives way, and stops a flight away from the hook.
            length = distance - overstretch;
            if (Vector3.Dot(velocity, direction) < 0f)
                velocity += direction * dt * QuakeCvars.GrappleOverstretch.Value;
        }
        grapple.RopeLength = length;

        float tension = overstretch > 0f ? Math.Clamp((distance - length) / overstretch, 0f, 1f) : 1f;
        velocity *= MathF.Max(0f, 1f - dt * QuakeCvars.GrappleAirFriction.Value);
        return velocity + direction * dt * tension * QuakeCvars.GrappleForceRubber.Value;
    }

    private static Vector3 RopeStart(Entity player)
    {
        QMath.AngleVectors(player.ViewAngles, out Vector3 forward, out Vector3 right, out _);
        return player.Origin + player.ViewOfs + forward * 16f - right * 14f;
    }
}
