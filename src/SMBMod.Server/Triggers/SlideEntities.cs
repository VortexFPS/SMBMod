using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary>What only the slide mode has. In every other mode these entities do not exist.</summary>
public abstract class SlideEntity : QuakeTriggerEntity
{
    private const float LongestDrop = 256f;

    /// <summary>Quake's EF_DIMLIGHT; the host has no name for it.</summary>
    private const int DimLight = 8;

    /// <summary>A model on the floor, instead of brushes that the map's author drew.</summary>
    public bool IsPoint { get; init; }

    public sealed override void Spawn()
    {
        if (Game.Mode == QuakeGameMode.Slide && IsWanted)
            SetUp();
        else
            Remove();
    }

    protected virtual bool IsWanted => true;

    protected abstract void SetUp();

    /// <summary>Puts a model with its box on the floor, tilted like the floor and turned by <paramref name="roll"/>.</summary>
    protected void SetUpModel(string model, Vector3 mins, Vector3 maxs, float roll, float skin = 0f)
    {
        SetModel(model);
        Edict.Skin = skin;
        SetUpBox(mins, maxs);
        TraceResult floor = Api.Trace.Trace(Origin, mins, maxs, Origin - new Vector3(0f, 0f, LongestDrop), MoveFilter.WorldOnly, Edict);
        if (floor.Fraction >= 1f || floor.AllSolid)
            return;
        SetOrigin(floor.EndPos);
        Edict.Angles = QMath.VecToAngles(floor.PlaneNormal) with { Z = roll };
    }

    protected static float RandomRoll => (QuakeGame.Random() * 2f - 1f) * 180f;

    /// <summary>The slide state of a living player, or null for anything else.</summary>
    protected QuakePlayerState? PlayerOf(Entity other)
        => QuakeGame.IsPlayer(other) && QuakeGame.IsAlive(other) ? Game.Players.Of(other) : null;

    protected QuakePlayerState? RiderOf(Entity other) => PlayerOf(other) is { Slide.Active: true } state ? state : null;

    /// <summary>A sign lights up when a rider passes.</summary>
    protected void LightSigns<T>(string name) where T : SlideEntity
    {
        foreach (Entity named in QuakeTriggerWorld.Named(name))
        {
            if (World.Of(named) is T sign)
                sign.LightUp();
        }
    }

    protected void LightUp()
    {
        Edict.Skin = 0f;
        Edict.Effects |= DimLight;
        After(1f, () =>
        {
            Edict.Skin = 1f;
            Edict.Effects &= ~DimLight;
        });
    }
}

/// <summary><c>point_zip</c> and <c>trigger_zip</c>: pushes riders on.</summary>
public sealed class SlideZipper : SlideEntity
{
    private const int DeathmatchOnly = 1;

    private Vector3 _push;
    private float _topSpeed;

    protected override bool IsWanted => !HasFlag(DeathmatchOnly) || Game.Deathmatch;

    protected override void SetUp()
    {
        Vector3 forward = QMath.Forward(Edict.Angles);
        _push = forward with { Z = -forward.Z } * Map.GetFloat("health");
        _topSpeed = Map.GetFloat("max_health");
        if (IsPoint)
            SetUpModel("progs/zipper.mdl", new Vector3(-32f, -32f, -24f), new Vector3(32f, 32f, 64f), Edict.Angles.Y + 180f);
        else
            SetUpVolume();
    }

    public override void Touch(Entity other)
    {
        if (RiderOf(other) is not { } state || state.Slide.NextZip > Now)
            return;
        state.Slide.NextZip = Now + (IsPoint ? 0.5f : 0.1f);
        if (_topSpeed > 0f && other.Velocity.Length() > _topSpeed)
            return;
        other.Velocity += _push;
        Game.Particles(SmbParticleKind.Spark, other.Origin, 10, 232);
        if (IsPoint)
            QuakeGame.Sound(other, "zip.wav");
    }
}

/// <summary><c>point_start</c> and <c>trigger_start</c>: puts the player on a board and starts the clock.</summary>
public sealed class SlideStart : SlideEntity
{
    private const float BlinkTime = 0.5f;

    protected override void SetUp()
    {
        if (IsPoint)
        {
            SetUpModel("progs/spoint.mdl", new Vector3(-16f, -16f, 0f), new Vector3(16f, 16f, 56f), RandomRoll);
            return;
        }
        SetShape(Solid.Trigger, MoveType.None);
        ListenToTouch();
        ThinkAfter(BlinkTime, Blink);
    }

    private void Blink()
    {
        Edict.Effects ^= EffectFlags.NoDraw;
        ThinkAfter(BlinkTime, Blink);
    }

    public override void Touch(Entity other)
    {
        if (PlayerOf(other) is not { Skate.Active: false } state || state.Slide.Checkpoints != 0)
            return;
        state.Slide.Active = true;
        state.Slide.Checkpoints = 1;
        state.Slide.StartTime = Now;
        World.TeleportFog(other.Origin);
        QuakeGame.Sound(other, "go.wav");
        Game.CenterPrint(other, "GO!", SmbCenterPrintStyle.Bold, 1f);
    }
}

/// <summary><c>point_check</c> and <c>trigger_check</c>: every run has to pass all of them.</summary>
public sealed class SlideCheckpoint : SlideEntity
{
    /// <summary>The bit in <see cref="SlideState.Checkpoints"/>; bit 0 is the start line.</summary>
    public int Bit { get; private set; }

    protected override void SetUp()
    {
        if (IsPoint)
            SetUpModel("progs/cpoint.mdl", new Vector3(-32f, -32f, -24f), new Vector3(32f, 32f, 64f), RandomRoll, skin: 1f);
        else
            SetUpVolume();
    }

    /// <summary>Points count first and volumes after them, each in the order of the map.</summary>
    public override void MapStarted()
    {
        SlideCheckpoint[] all = [.. World.OfType<SlideCheckpoint>().OrderBy(static checkpoint => checkpoint.IsPoint ? 0 : 1)];
        int place = Array.IndexOf(all, this) + 1;
        Bit = place < 31 ? 1 << place : 0;
        if (Bit == 0)
            World.Warn($"{ClassName} at {Origin} is one checkpoint too many and does not count.");
    }

    internal static int AllBits(QuakeTriggerWorld world) => world.OfType<SlideCheckpoint>().Aggregate(1, static (bits, checkpoint) => bits | checkpoint.Bit);

    public override void Touch(Entity other)
    {
        if (RiderOf(other) is not { Slide: var slide } || (slide.Checkpoints & 1) == 0 || (slide.Checkpoints & Bit) == Bit)
            return;
        slide.Checkpoints |= Bit;
        if (IsPoint)
            LightUp();
        else
            LightSigns<SlideSign>(Targets[0]);
        QuakeGame.Sound(other, "ding.wav");
        Game.CenterPrint(other, $"Checkpoint! {QuakeRunTimer.Format(Now - slide.StartTime)}", SmbCenterPrintStyle.Objective);
    }
}

/// <summary><c>point_end</c> and <c>trigger_end</c>: the finish. Whoever left out a checkpoint dies here.</summary>
public sealed class SlideEnd : SlideEntity
{
    private const string Mode = "slide";
    private const int FinishPoints = 5;
    private const int RecordPoints = 2;

    protected override void SetUp()
    {
        if (IsPoint)
            SetUpModel("progs/epoint.mdl", new Vector3(-32f, -32f, -24f), new Vector3(32f, 32f, 64f), RandomRoll, skin: 1f);
        else
            SetUpVolume();
    }

    public override void Touch(Entity other)
    {
        if (RiderOf(other) is not { } state || state.Slide.Checkpoints == 0)
            return;
        if (state.Slide.Checkpoints != SlideCheckpoint.AllBits(World))
        {
            Hurt(other, Edict, Edict, QuakeCombatSystem.LethalDamage, QuakeDeathType.Checkpoint);
            return;
        }

        SlideMovement.Dismount(Game, state, tumble: false);
        state.Slide.Checkpoints = 0;
        var run = new QuakeRunRecord(Now - state.Slide.StartTime, other.NetName, []);
        QuakeRunRecord? best = Game.Records.Get(Mode, Game.MapName);
        bool isRecord = Game.Records.Submit(Mode, Game.MapName, run);
        Game.AddFrags(other, FinishPoints + (isRecord ? RecordPoints : 0));
        QuakeGame.Sound(other, "buzz.wav");
        if (IsPoint)
            LightUp();
        else
            LightSigns<SlideSign>(Targets[0]);

        string time = QuakeRunTimer.Format(run.Time);
        Game.CenterPrint(other, isRecord ? $"New record!\n{time}" : $"Finished!\n{time}", SmbCenterPrintStyle.Objective, 4f);
        Game.Announce(isRecord
            ? $"{other.NetName} set a new record of {time}"
            : $"{other.NetName} finished in {time}" + (best is null ? "" : $" (record: {QuakeRunTimer.Format(best.Time)} by {best.Name})"));
    }
}

/// <summary><c>dummy_check</c> and <c>dummy_end</c>: signs that light up for a volume elsewhere.</summary>
public sealed class SlideSign : SlideEntity
{
    public bool IsEnd { get; init; }

    protected override void SetUp()
    {
        SetUpModel(IsEnd ? "progs/epoint.mdl" : "progs/cpoint.mdl", new Vector3(-32f, -32f, -24f), new Vector3(32f, 32f, 64f), RandomRoll, skin: 1f);
        IgnoreTouch();
        Edict.Solid = Solid.Not;
    }
}

/// <summary><c>item_reslide</c> and <c>trigger_reslide</c>: gives a player who fell off during a run the board back.</summary>
public sealed class SlideBoardReturn : SlideEntity
{
    protected override void SetUp()
    {
        if (IsPoint)
            SetUpModel("progs/reslide.mdl", new Vector3(-20f, -20f, 0f), new Vector3(20f, 20f, 56f), RandomRoll);
        else
            SetUpVolume();
    }

    public override void Touch(Entity other)
    {
        if (PlayerOf(other) is not { Skate.Active: false, Slide.Active: false } state || (state.Slide.Checkpoints & 1) == 0)
            return;
        state.Slide.Active = true;
        World.TeleportFog(other.Origin);
    }
}

/// <summary><c>item_bonus</c>: a point for the rider who picks it up.</summary>
public sealed class SlideBonus : SlideEntity
{
    private const float ReturnTime = 20f;

    protected override void SetUp()
    {
        SetModel("progs/bonus2.mdl");
        SetUpBox(new Vector3(-16f, -16f, -24f), new Vector3(16f, 16f, 24f));
        Edict.MoveType = MoveType.Fly;
        Edict.AVelocity = Debris.RandomSpin(300f);
    }

    public override void Touch(Entity other)
    {
        if (RiderOf(other) is null || Edict.Solid == Solid.Not)
            return;
        Edict.Solid = Solid.Not;
        Edict.Effects |= EffectFlags.NoDraw;
        Game.AddFrags(other, 1);
        QuakeGame.Sound(other, "whoosh.wav");
        Game.CenterPrint(other, "Bonus point!");
        FireTargets(other);
        After(ReturnTime, () =>
        {
            Edict.Solid = Solid.Trigger;
            Edict.Effects &= ~EffectFlags.NoDraw;
            SetOrigin(Origin);
        });
    }
}

/// <summary><c>trigger_impact</c>: a wall that hurts and stops whoever hits it fast.</summary>
public sealed class SlideImpact : SlideEntity
{
    private const float HarmfulSpeed = 400f;

    protected override void SetUp() => SetUpVolume();

    public override void Touch(Entity other)
    {
        float speed = other.Velocity.Length();
        if (RiderOf(other) is null || speed < HarmfulSpeed)
            return;
        other.Velocity = Vector3.Zero;
        Hurt(other, Edict, Edict, speed * 0.08f, QuakeDeathType.Trap);
    }
}

/// <summary><c>trigger_peace</c>: players cannot hurt each other in here.</summary>
public sealed class SlidePeace : SlideEntity
{
    protected override void SetUp() => SetUpVolume();

    public override void Touch(Entity other)
    {
        if (PlayerOf(other) is { } state)
            state.TriggerPeaceUntil = Now + 1.1f;
    }
}

/// <summary><c>trigger_trip</c>: throws riders off their boards.</summary>
public sealed class SlideTrip : SlideEntity
{
    protected override void SetUp() => SetUpVolume();

    public override void Touch(Entity other)
    {
        if (RiderOf(other) is { } state)
            SlideMovement.Dismount(Game, state, tumble: true);
    }
}
