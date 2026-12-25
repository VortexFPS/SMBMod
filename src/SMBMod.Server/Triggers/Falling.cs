using System.Numerics;
using SMBMod.Server.Core;
using VortexArena.Common.Framework;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary>
/// <c>func_toss</c>: brushes that are thrown when they are used. A group with one name can fly off as a wave that
/// starts at the one marked as its origin.
/// </summary>
public sealed class TossedBrush : QuakeTriggerEntity
{
    private const int WaveOrigin = 1;
    private const int VanishesWhenStill = 2;
    private const int NoBounce = 4;
    private const int VanishesOnlyAfterFall = 8;
    private const float FarFall = 64f;

    private Vector3 _direction;
    private Vector3 _start;
    private bool _used;

    public override void Spawn()
    {
        SetUpMover();
        _direction = Map.GetVector("movedir") is var given && given != Vector3.Zero ? given : new Vector3(0f, 0f, 200f);
        _direction += Prandom.Vec() * Map.GetVector("dest");
        if (HasFlag(WaveOrigin))
            Speed = Key("speed", 200f);
    }

    public override void MapStarted()
    {
        if (HasFlag(WaveOrigin) || Delay > 0f || !HasTargetName)
            return;
        float[] delays = [.. World.OfType<TossedBrush>()
            .Where(other => other != this && other.HasFlag(WaveOrigin) && other.TargetName == TargetName)
            .Select(other => Vector3.Distance(Middle, other.Middle) / other.Speed)];
        if (delays.Length > 0)
            Delay = delays.Min();
    }

    private Vector3 Middle => (Edict.AbsMin + Edict.AbsMax) * 0.5f;

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (_used)
            return;
        _used = true;
        if (Delay > 0f)
            ThinkAfter(Delay, Toss);
        else
            Toss();
    }

    private void Toss()
    {
        Vector3 mins = Edict.Mins + new Vector3(4f, 4f, 0f), maxs = Edict.Maxs - Map.GetVector("dest2");
        Edict.Solid = Solid.BBox;
        Edict.MoveType = HasFlag(NoBounce) ? MoveType.Toss : MoveType.Bounce;
        Api.Entities.SetSize(Edict, mins, Vector3.Max(mins, maxs));
        _start = Origin;
        Edict.Velocity = _direction;
        QuakeGame.ClearOnGround(Edict);
        Play(Map.GetString("noise"));
        ThinkAfter(0.25f, CheckRest);
    }

    private void CheckRest()
    {
        if (Edict.Velocity.LengthSquared() >= 0.0001f)
        {
            ThinkAfter(0.5f, CheckRest);
            return;
        }
        if (HasFlag(VanishesWhenStill) && (!HasFlag(VanishesOnlyAfterFall) || Vector3.Distance(_start, Origin) > FarFall))
        {
            Remove();
            return;
        }
        Edict.Velocity = Vector3.Zero;
        Edict.Solid = Solid.Bsp;
        Edict.MoveType = MoveType.Push;
        SetOrigin(Origin);
    }
}

/// <summary><c>func_shatter</c>: one of many pieces that are blown away from a common point.</summary>
public sealed class ShatteredPiece : QuakeTriggerEntity
{
    private Vector3 _push;
    private bool _used;

    public override void Spawn()
    {
        SetUpMover();
        Vector3 center = Map.GetVector("pos2");
        if (center == Vector3.Zero)
        {
            World.Warn($"{ClassName} at {Edict.AbsMin} has no pos2.");
            center = Origin - new Vector3(0f, 0f, 100f);
        }
        Vector3 way = (Edict.AbsMin + Edict.AbsMax) * 0.5f - center;
        float speed = Key("speed", 200f) * 10000f / MathF.Max(1f, way.LengthSquared());
        _push = QMath.Normalize(way) * speed + Prandom.Vec() * Key("wait", 10f);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (_used)
            return;
        _used = true;
        Edict.Solid = Solid.Not;
        Edict.MoveType = MoveType.Toss;
        Edict.Velocity = _push;
    }
}

/// <summary><c>func_debris</c>: pieces that keep falling from the same place.</summary>
public sealed class FallingDebris : QuakeTriggerEntity
{
    private const float FadeStep = 0.02f;

    private Vector3 _start;
    private bool _used;

    public override void Spawn()
    {
        SetUpMover();
        _start = Origin;
        Edict.Alpha = 1f;
        Delay = Key("delay", 1.5f);
        Wait = Key("wait", 0.1f);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (_used)
            return;
        _used = true;
        After(QuakeGame.Random(), () =>
        {
            Edict.Solid = Solid.Not;
            Fall();
        });
    }

    private void Fall()
    {
        Edict.Alpha = 1f;
        SetOrigin(_start);
        QuakeGame.ClearOnGround(Edict);
        Edict.Velocity = new Vector3(Prandom.Signed() * 8f, Prandom.Signed() * 8f, 0f);
        Edict.MoveType = MoveType.Toss;
        ThinkAfter(Delay, Fade);
    }

    private void Fade()
    {
        Edict.Alpha -= FadeStep / Wait;
        if (Edict.Alpha <= 0f)
            Fall();
        else
            ThinkAfter(FadeStep, Fade);
    }
}
