using System.Numerics;
using SMBMod.Server.Core;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;

namespace SMBMod.Server.Triggers;

/// <summary><c>func_earthquake</c>: shakes the whole map for a moment when it is used.</summary>
public sealed class EarthquakeButton : QuakeTriggerEntity
{
    public override void Spawn()
    {
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null) => World.Shake(Key("dmg", 0.8f));
}

/// <summary><c>earthquake</c>: shakes the whole map again and again.</summary>
public sealed class Earthquake : QuakeTriggerEntity
{
    private const int IrregularTimes = 1;

    public override void Spawn()
    {
        Delay = Key("delay", 20f);
        Wait = Key("wait", 60f);
        ThinkAfter(1f, Pause);
    }

    private float Length(float seconds) => HasFlag(IrregularTimes) ? seconds * QuakeGame.Random() : seconds;

    private void Pause() => ThinkAfter(Length(Wait), () =>
    {
        float seconds = Length(Delay);
        World.Shake(seconds, Key("weapon", 40f) * 0.5f, "equake/rumble.wav");
        ThinkAfter(seconds, Pause);
    });

    protected override void OnRemoved() => World.StopShaking();
}

/// <summary><c>trigger_earthquake</c>: the ground shakes in one place.</summary>
public sealed class EarthquakeArea : QuakeTriggerEntity
{
    private float _strength;
    private float _nextRumble;
    private bool _active;

    public override void Spawn()
    {
        SetUpVolume();
        _strength = Key("weapon", 40f) * 0.5f;
        _active = !HasTargetName;
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (HasTargetName)
            _active = !_active;
    }

    public override void Touch(Entity other)
    {
        if (!_active)
            return;
        if (_nextRumble < Now)
        {
            _nextRumble = Now + 1f;
            Play("equake/rumble.wav");
        }
        if (QuakeGame.IsPlayer(other) && !Game.Deathmatch && QuakeGame.OnGround(other))
            other.Velocity += new Vector3(0f, 0f, Prandom.Signed() * _strength);
    }
}

/// <summary><c>trigger_earthquake_kill</c>: ends all earthquakes.</summary>
public sealed class EarthquakeEnd : QuakeTriggerEntity
{
    public override void Spawn() => SetUpVolume();

    public override void Touch(Entity other)
    {
        if (!QuakeGame.IsPlayer(other))
            return;
        foreach (Earthquake quake in World.OfType<Earthquake>().ToArray())
            quake.Remove();
        World.StopShaking();
    }
}

/// <summary>
/// <c>trigger_screenshake</c> and <c>target_screenshake</c>: shakes the view of the players without moving them.
/// </summary>
public sealed class ViewShaker : QuakeTriggerEntity
{
    private const int Silent = 1;
    private const float Step = 0.05f;

    private float _start;
    private float _end;
    private float _strength;

    /// <summary>
    /// The later kind, with a time to grow (<c>delay</c>), to hold (<c>length</c>) and to fade (<c>wait</c>), and
    /// an optional <c>distance</c> beyond which nobody notices.
    /// </summary>
    public bool HasCurve { get; init; }

    public override void Spawn()
    {
        Wait = Map.GetFloat("wait");
        if (!HasCurve)
        {
            Wait = Key("wait", 2f);
            _strength = Key("dmg", 3f);
            return;
        }
        _strength = Key("strength", 1f);
        // Here the delay is a part of the curve, not the time before the targets are fired.
        Delay = 0f;
    }

    private float Length => HasCurve ? Map.GetFloat("delay") + Map.GetFloat("length") + Wait : Wait;

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        _start = Now;
        _end = Now + Length;
        if (!HasCurve && !HasFlag(Silent))
            QuakeGame.Sound(Edict, "misc/quake.wav", 1f, SoundLevels.AttenNone, MoverChannel);
        Shake();
    }

    private void Shake()
    {
        if (Now >= _end)
        {
            if (!HasCurve && !HasFlag(Silent))
                QuakeGame.Sound(Edict, "misc/quakeend.wav", 1f, SoundLevels.AttenNone, MoverChannel);
            return;
        }
        float strength = HasCurve ? CurveAt(Now - _start) : _strength * MathF.Min(1f, (Now - _start) / (Wait / 3f));
        float reach = HasCurve ? Map.GetFloat("distance") : 0f;
        foreach (Entity player in Game.ActivePlayers)
        {
            float power = strength;
            if (reach > 0f)
            {
                float near = MathF.Max(0f, 1f - Vector3.Distance(player.Origin, Origin) / reach);
                power *= near * near;
            }
            if (power > 0f)
                player.PunchAngle = HasCurve
                    ? new Vector3(Swing(power + 0.4f), Swing(power + 0.4f), Swing((power + 0.4f) * 2f))
                    : new Vector3(QuakeGame.Random() * power, Swing(power), QuakeGame.Random() * power);
        }
        ThinkAfter(Step, Shake);
    }

    private static float Swing(float size) => Prandom.Signed() * size;

    private float CurveAt(float time)
    {
        float attack = Map.GetFloat("delay"), sustain = Map.GetFloat("length");
        float part = time < attack ? time / attack : time < attack + sustain ? 1f : 1f - (time - attack - sustain) / MathF.Max(Wait, 0.001f);
        return _strength * part * part;
    }
}
