using System.Numerics;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Core;

/// <summary>One player's JumpsDoneWell state.</summary>
public sealed class JumpRunState
{
    /// <summary>Jumps a player can make before touching the ground again; feathers add one each.</summary>
    public int MaxJumps { get; set; }

    public int JumpsLeft { get; set; }

    /// <summary>0 no sword, 1 a sword, 2 or more a sword that charges up for a spin attack.</summary>
    public int SwordPower { get; set; }

    public int MaxHealth { get; set; }

    public float LastGroundTime { get; set; } = float.NegativeInfinity;

    public float JumpPressTime { get; set; } = float.NegativeInfinity;

    public bool JumpHeld { get; set; }

    /// <summary>Knocked away: the keys do not steer until this time.</summary>
    public float NoControlUntil { get; set; }

    public float InvulnerableUntil { get; set; }

    /// <summary>Where the player comes back after dying.</summary>
    public Entity? Checkpoint { get; set; }

    /// <summary>When a dead player comes back, until the host knows about it.</summary>
    public float RespawnAt { get; set; }

    public QuakeRunTimer Run { get; } = new();

    // ----- sword -----
    public bool SwordCharged { get; set; }

    public float SwingEnd { get; set; } = float.NegativeInfinity;

    internal bool AttackReleased = true;
    internal int HitsDone = int.MaxValue;
    internal bool Spinning;

    /// <summary>A player who joins the mode starts with the usual jumps, hearts and sword.</summary>
    public void Begin()
    {
        MaxJumps = Math.Max(1, QuakeCvars.JdwJumps.Int);
        MaxHealth = Math.Max(1, QuakeCvars.JdwHealth.Int);
        SwordPower = 2;
        Checkpoint = null;
        Run.Stop();
    }

    internal void OnSpawn(float now)
    {
        JumpsLeft = MaxJumps;
        LastGroundTime = JumpPressTime = float.NegativeInfinity;
        JumpHeld = true;
        RespawnAt = 0f;
        NoControlUntil = 0f;
        InvulnerableUntil = now + (Checkpoint is null ? 2f : 1f);
        SwordCharged = Spinning = false;
        SwingEnd = float.NegativeInfinity;
        HitsDone = int.MaxValue;
        AttackReleased = true;
    }
}

/// <summary>
/// JumpsDoneWell, a platform game: full speed at once in every direction, double jumps, and two aids that make the
/// jumps feel right: a jump shortly after running off a ledge still counts, and one pressed shortly before landing
/// happens on landing.
/// </summary>
public static class JumpRunMovement
{
    private const float AttackingSpeedFactor = 0.4f;
    private const float SwingTime = 0.35f;
    private const float SpinTime = 0.65f;
    private const float SwingRange = 90f;
    private const float SpinRange = 110f;

    /// <summary>How long before the end of a spin each of its three hits lands.</summary>
    private static readonly float[] SpinHits = [0.4f, 0.325f, 0.25f];

    public static void Step(QuakePlayerState state, in QuakeMoveInput input, in QuakeMoveVars vars, float now)
    {
        Entity player = state.Player;
        JumpRunState run = state.JumpRun;
        bool onGround = QuakeGame.OnGround(player);

        if (now >= run.NoControlUntil)
        {
            (Vector3 direction, float wish) = QuakeMover.GroundWish(input);
            float speed = wish > 0f ? QuakeCvars.JdwSpeed.Value : 0f;
            if (onGround && now < run.SwingEnd)
                speed *= AttackingSpeedFactor;
            player.Velocity = new Vector3(direction.X * speed, direction.Y * speed, player.Velocity.Z);
        }

        if (!input.Jump)
        {
            run.JumpHeld = false;
            run.JumpPressTime = float.NegativeInfinity;
        }
        else if (!run.JumpHeld && now >= run.NoControlUntil)
        {
            run.JumpHeld = true;
            run.JumpPressTime = now;
            bool fromGround = now - run.LastGroundTime < QuakeCvars.JdwCoyoteTime.Value && player.Velocity.Z <= 0f;
            if (fromGround || (run.JumpsLeft > 0 && run.JumpsLeft < run.MaxJumps))
                Jump(player, run, input);
        }

        if (!QuakeGame.OnGround(player))
        {
            // Walking off a ledge uses up the jump from the ground.
            if (player.Velocity.Z <= 0f && now - run.LastGroundTime > QuakeCvars.JdwCoyoteTime.Value)
                run.JumpsLeft = Math.Min(run.JumpsLeft, run.MaxJumps - 1);
        }
        else if (player.Velocity.Z <= 0f)
        {
            run.LastGroundTime = now;
            run.JumpsLeft = run.MaxJumps;
            if (now - run.JumpPressTime < QuakeCvars.JdwPreLandTime.Value)
                Jump(player, run, input);
        }

        QuakeMover.WalkMove(player, input.Dt, vars, gravity: true);
        QuakeMover.UpdateWater(player);

        if (!run.Run.Running && !input.Predicted && (input.Forward != 0f || input.Right != 0f || input.Jump))
            run.Run.Start(now);
    }

    private static void Jump(Entity player, JumpRunState run, in QuakeMoveInput input)
    {
        if (run.JumpsLeft <= 0)
            return;
        run.JumpsLeft--;
        run.JumpPressTime = float.NegativeInfinity;
        run.LastGroundTime = float.NegativeInfinity;
        player.Velocity = player.Velocity with { Z = QuakeCvars.JdwJump.Value };
        QuakeGame.ClearOnGround(player);
        if (!input.Predicted)
            QuakeGame.Sound(player, "jump.wav", 0.75f, channel: SoundChannel.PlayerAuto);
    }

    /// <summary>The sword: quick swings, and a spin with three hits once it has rested for a second and a half.</summary>
    public static void UpdateSword(QuakeGame game, QuakePlayerState state, bool attack, float now)
    {
        Entity player = state.Player;
        JumpRunState run = state.JumpRun;
        if (run.SwordPower > 1 && !run.SwordCharged && now > run.SwingEnd + 1.5f)
        {
            run.SwordCharged = true;
            game.Particles(SmbParticleKind.Spark, player.Origin + new Vector3(0f, 0f, 64f), 10);
            QuakeGame.Sound(player, "ding.wav", 0.7f, channel: SoundChannel.Auto);
        }

        if (!attack || run.SwordPower <= 0)
        {
            run.AttackReleased = true;
        }
        else
        {
            if (run.AttackReleased && now + 0.2f > run.SwingEnd)
            {
                run.Spinning = run.SwordCharged;
                run.SwingEnd = now + (run.Spinning ? SpinTime : SwingTime);
                run.HitsDone = 0;
                if (!run.Spinning)
                    QuakeGame.Sound(player, "sword1.wav", 0.8f, channel: SoundChannel.Auto);
            }
            run.AttackReleased = false;
        }

        if (!run.Spinning)
        {
            if (run.HitsDone == 0 && now > run.SwingEnd - 0.2f)
            {
                run.HitsDone = 1;
                Strike(game, player, SwingRange, aimed: true);
            }
            return;
        }

        while (run.HitsDone < SpinHits.Length && now > run.SwingEnd - SpinHits[run.HitsDone])
        {
            QuakeGame.Sound(player, "sword1.wav", 1f - run.HitsDone * 0.125f, channel: SoundChannel.Auto);
            Strike(game, player, SpinRange, aimed: false);
            run.HitsDone++;
        }
        if (run.HitsDone >= SpinHits.Length)
            run.Spinning = run.SwordCharged = false;
    }

    private static void Strike(QuakeGame game, Entity player, float range, bool aimed)
    {
        Vector3 forward = QMath.Forward(player is Player human ? human.ViewAngles : player.Angles);
        Vector3 center = aimed ? player.Origin + player.ViewOfs : player.Origin;
        foreach (Entity target in Api.Entities.FindInRadius(center, range).ToArray())
        {
            if (target == player || target.IsFreed || target.TakeDamage == DamageMode.No)
                continue;
            Vector3 direction = QMath.Normalize(target.Origin - player.Origin);
            if (aimed && Vector3.Dot(forward, direction) < 0.5f)
                continue;

            game.Particles(SmbParticleKind.Spark, target.Origin + new Vector3(0f, 0f, 32f), 8);
            QuakeGame.Hurt(target, player, player, QuakeGame.IsPlayer(target) ? 1f : 10f, QuakeDeathType.Generic);
            if (aimed)
                QuakeGame.Sound(target, "sword2.wav", 0.7f, channel: SoundChannel.Auto);
        }
    }

    /// <summary>One player lands on another: the upper one bounces off and gets hurt.</summary>
    public static void Collide(QuakePlayerState state, Entity other)
    {
        Entity player = state.Player;
        if (!QuakeGame.IsPlayer(other) || player.Origin.Z <= other.Origin.Z + other.ViewOfs.Z)
            return;

        state.JumpRun.NoControlUntil = QuakeGame.Now + 0.25f;
        player.Velocity = Prandom.Vec() * 100f + new Vector3(0f, 0f, 250f);
        QuakeGame.ClearOnGround(player);
        QuakeGame.Hurt(player, other, other, 1f, QuakeDeathType.Generic);
    }

    /// <summary>The player reached a checkpoint: they come back here, and the clock takes a split time.</summary>
    public static void ReachCheckpoint(QuakeGame game, QuakePlayerState state, Entity checkpoint, float now)
    {
        JumpRunState run = state.JumpRun;
        if (run.Checkpoint == checkpoint)
            return;

        run.Checkpoint = checkpoint;
        QuakeGame.Sound(state.Player, "ding.wav", channel: SoundChannel.Item);
        if (run.Run.Pass(checkpoint, now, game.Records.Get("jdw", game.MapName)) is not { } split)
        {
            game.CenterPrint(state.Player, "Checkpoint!");
            return;
        }

        string difference = split.Difference is { } behind ? $" ({QuakeRunTimer.FormatDifference(behind)})" : "";
        game.CenterPrint(state.Player, $"Checkpoint {split.Index}: {QuakeRunTimer.Format(split.Time)}{difference}", SmbCenterPrintStyle.Objective);
    }

    /// <summary>The player reached the end of the map.</summary>
    public static void Finish(QuakeGame game, QuakePlayerState state, float now)
    {
        QuakeRunRecord? best = game.Records.Get("jdw", game.MapName);
        if (state.JumpRun.Run.Finish(now, state.Player.NetName) is not { } run)
            return;
        bool isRecord = game.Records.Submit("jdw", game.MapName, run);
        string text = $"Finished in {QuakeRunTimer.Format(run.Time)}";
        text += isRecord
            ? best is null ? "\nNew record!" : $"\nNew record! The old one was {QuakeRunTimer.Format(best.Time)} by {best.Name}"
            : best is null ? "" : $"\nRecord: {QuakeRunTimer.Format(best.Time)} by {best.Name}";
        game.CenterPrint(state.Player, text, SmbCenterPrintStyle.Objective, 5f);
    }
}
