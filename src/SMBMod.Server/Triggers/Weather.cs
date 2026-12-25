using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;

namespace SMBMod.Server.Triggers;

/// <summary>
/// <c>snow_fall</c>, <c>smallsnow_fall</c>, <c>leaf_fall</c>, <c>lostbubbles</c> and <c>rain_fall</c>: a point from
/// which something drifts down. Clients draw it; the server only says when and where.
/// </summary>
public sealed class DriftSource : QuakeTriggerEntity
{
    public SmbParticleKind Kind { get; init; } = SmbParticleKind.Snow;

    /// <summary>How far from the point it may start.</summary>
    public float Spread { get; init; } = 20f;

    /// <summary>The shortest time between two.</summary>
    public float Pause { get; init; } = 0.5f;

    /// <summary>What may be added to that time.</summary>
    public float MorePause { get; init; } = 1f;

    public int Count { get; init; } = 1;

    public override void Spawn() => ThinkAfter(Pause + QuakeGame.Random() * MorePause, Drift);

    private void Drift()
    {
        Vector3 place = Origin + new Vector3(Prandom.Signed() * Spread, Prandom.Signed() * Spread, 0f);
        if (World.ClosestPlayer(place) is not null)
            Game.Particles(Kind, place, Count);
        ThinkAfter(Pause + QuakeGame.Random() * MorePause, Drift);
    }
}

/// <summary><c>func_rain</c> and <c>func_snow</c>: rain or snow in a whole volume.</summary>
public sealed class WeatherVolume : QuakeTriggerEntity
{
    private const float Interval = 1f;

    private int _count;
    private byte _color;

    public bool IsSnow { get; init; }

    public Vector3 Fall { get; private set; }

    public override void Spawn()
    {
        SetUpVolume();
        IgnoreTouch();
        Edict.Solid = Solid.Not;
        Fall = Map.GetVector("velocity") is var velocity && velocity != Vector3.Zero ? velocity : new Vector3(0f, 0f, IsSnow ? -300f : -700f);
        Edict.Velocity = Vector3.Zero;
        _color = (byte)Key("cnt", 12f);
        _count = Math.Clamp((int)Key("count", 2000f), 1, 65535);
        ThinkAfter(QuakeGame.Random() * Interval, Pour);
    }

    private void Pour()
    {
        Game.Beam(IsSnow ? SmbParticleKind.Snow : SmbParticleKind.Rain, Edict.AbsMin, Edict.AbsMax, _count, _color, Interval);
        ThinkAfter(Interval, Pour);
    }
}

/// <summary><c>func_particlefield</c>: a barrier of particles that shows, and hurts, for a moment when it is used.</summary>
public sealed class ParticleBarrier : QuakeTriggerEntity
{
    private const int OnlyAtCount = 1;
    private const float Duration = 0.25f;
    private const float HurtInterval = 0.5f;

    private Vector3 _start;
    private Vector3 _end;
    private int _count;
    private byte _color;
    private float _damage;
    private float _until;
    private float _nextHurt;

    public override void Spawn()
    {
        SetUpVolume();
        _color = Map.GetVector("color").X is > 0f and var color ? (byte)color : (byte)192;
        _count = (int)Key("count", 2f);
        _damage = Map.GetFloat("dmg");
        Vector3 size = Edict.Size - new Vector3(16f);
        _start = Edict.AbsMin + new Vector3(8f);
        _end = Edict.AbsMax + new Vector3(7.9f);
        // The particles fill the middle of the shortest side.
        if (size.X > size.Z && size.Y > size.Z)
            _start.Z = _end.Z = (_start.Z + _end.Z) * 0.5f;
        else if (size.X <= size.Z && size.Y > size.X)
            _start.X = _end.X = (_start.X + _end.X) * 0.5f;
        else
            _start.Y = _end.Y = (_start.Y + _end.Y) * 0.5f;
        Vector3 area = Vector3.Abs(size) / 1024f;
        _count = Math.Clamp((int)(MathF.Max(1f, 0.1f * _count * area.X * area.Y) * 25f), 1, 65535);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (HasFlag(OnlyAtCount) && ((source as StepCounter)?.Step ?? 0) != Map.GetInt("cnt"))
            return;
        _until = Now + Duration;
        Play(Map.GetString("noise"));
        Game.Beam(SmbParticleKind.ParticleField, _start, _end, _count, _color, Duration);
    }

    public override void Touch(Entity other)
    {
        if (_damage == 0f || Now > _until || Now < _nextHurt)
            return;
        _nextHurt = Now + HurtInterval;
        Hurt(other, Edict, Edict, _damage, QuakeDeathType.Trap);
    }
}

/// <summary>
/// <c>misc_particlefield_box</c>: particles in a box around a point or around another entity, all over it or as a
/// plane that sweeps through it.
/// </summary>
public sealed class ParticleBox : QuakeTriggerEntity
{
    private const int StartsOn = 1;
    private const int Bursts = 8;

    private Vector3 _half;
    private Vector3 _sweep;
    private float _sweepStart;
    private int _count;
    private bool _active;

    public override void Spawn()
    {
        _count = (int)Key("speed", 10f);
        Wait = Key("wait", 0.1f);
        Vector3 size = Map.GetVector("size");
        if (size == Vector3.Zero)
            size = Map.GetVector("mangle");
        _half = Vector3.Abs(size == Vector3.Zero ? new Vector3(64f) : size) * 0.5f;
        _sweep = Map.GetVector("velocity");
        Edict.Velocity = Vector3.Zero;
        if (HasFlag(StartsOn))
            ThinkAfter(Wait, () => Use(null));
    }

    private Vector3 Center => QuakeTriggerWorld.FirstNamed(Targets[0]) is { } followed ? (followed.AbsMin + followed.AbsMax) * 0.5f : Origin;

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        _sweepStart = Now;
        if (HasFlag(Bursts) && _sweep == Vector3.Zero)
        {
            Emit(_count);
            return;
        }
        _active = HasFlag(Bursts) || !_active;
        if (_active)
            Step();
        else
            StopThinking();
    }

    private void Step()
    {
        if (_sweep == Vector3.Zero)
            Emit(Math.Max(1, (int)(0.5f + _count / 10f)));
        else if (!Sweep())
            return;
        // Clients fill the time between two messages themselves.
        ThinkAfter(MathF.Max(Wait, 0.1f), Step);
    }

    private bool Sweep()
    {
        Vector3 direction = Vector3.Normalize(_sweep);
        float length = Vector3.Dot(Vector3.Abs(direction), _half) * 2f;
        float part = (Now - _sweepStart) * _sweep.Length() / length;
        if (part > 1f)
        {
            if (HasFlag(Bursts))
                return _active = false;
            part = 0f;
            _sweepStart = Now;
        }
        if (!Sleeps())
        {
            Vector3 middle = Center + direction * (length * (part - 0.5f));
            Vector3 flat = _half * (Vector3.One - Vector3.Abs(direction));
            Game.Beam(SmbParticleKind.ParticleField, middle - flat, middle + flat, _count, (byte)Map.GetInt("health"), Wait);
        }
        return true;
    }

    private void Emit(int count)
    {
        if (!Sleeps())
            Game.Beam(SmbParticleKind.ParticleField, Center - _half, Center + _half, count, (byte)Map.GetInt("health"), Wait);
    }

    /// <summary>Nobody is close enough to see it.</summary>
    private bool Sleeps() => Map.GetFloat("distance") is > 0f and var distance
        && (World.ClosestPlayer(Center) is not { } player || Vector3.Distance(player.Origin, Center) >= distance);
}

/// <summary>
/// The particle fountains of the mission packs: <c>particle_embers</c>, <c>particle_tele</c> and
/// <c>misc_pixel</c>. A stream of particles from a volume around a point.
/// </summary>
public sealed class ParticleFountain : QuakeTriggerEntity
{
    private const int StartsOff = 1;

    private bool _active;

    public Vector3 Size { get; init; }

    public byte Color { get; init; }

    public int Count { get; init; } = 2;

    public SmbParticleKind Kind { get; init; } = SmbParticleKind.ParticleField;

    /// <summary>Flag 1 waits for a use.</summary>
    public bool CanWait { get; init; }

    /// <summary>How often clients are told; they keep the stream going in between.</summary>
    private const float Interval = 0.5f;

    public override void Spawn()
    {
        _active = !CanWait || !HasFlag(StartsOff);
        if (_active)
            ThinkAfter(QuakeGame.Random() * Interval, Pour);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (!CanWait)
            return;
        _active = !_active;
        if (_active)
            Pour();
        else
            StopThinking();
    }

    private void Pour()
    {
        Vector3 half = (Map.GetVector("size") is var size && size != Vector3.Zero ? size : Size) * 0.5f;
        Game.Beam(Kind, Origin - half, Origin + half, Map.GetInt("frags") is > 0 and var count ? count : Count,
            Map.GetInt("colormap") is > 0 and var color ? (byte)color : Color, Interval);
        if (Kind == SmbParticleKind.Spark && QuakeGame.Random() < 0.05f)
            QuakeGame.Sound(Edict, "ambience/pixels.wav", 0.5f, SoundLevels.AttenStatic);
        ThinkAfter(Interval, Pour);
    }
}
