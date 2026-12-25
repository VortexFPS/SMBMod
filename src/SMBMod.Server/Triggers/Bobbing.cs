using System.Numerics;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using SMBMod.Server.Core;

namespace SMBMod.Server.Triggers;

/// <summary><c>func_bob</c>: swings along <c>dest</c>, and in a circle when <c>dest2</c> is set as well.</summary>
public sealed class Bob : QuakeTriggerEntity
{
    private const int NotSolid = 1;
    private const int StartsOn = 2;
    private const float Step = 0.05f;
    private const float CrushPause = 0.5f;

    private Vector3 _home;
    private Vector3 _sine;
    private Vector3 _cosine;
    private float _angle;
    private float _damage;
    private float _nextCrush;
    private bool _on;

    public override void Spawn()
    {
        SetUpMover();
        if (HasFlag(NotSolid))
            Edict.Solid = Solid.Not;
        _home = Origin;
        _sine = Map.GetVector("dest");
        if (_sine == Vector3.Zero)
            _sine = new Vector3(0f, 0f, 64f);
        _cosine = Map.GetVector("dest2");
        Wait = Key("wait", 10f);
        _damage = Key("dmg", 1f);
        _angle = 360f * Delay;
        Delay = 0f;
        if (HasFlag(StartsOn))
            Use(null);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        _on = !_on;
        if (_on)
            Swing();
        else
            StopMoving();
    }

    private void Swing()
    {
        _angle = (_angle + 360f / Wait * Step) % 360f;
        (float sin, float cos) = MathF.SinCos(_angle * MathF.PI / 180f);
        Edict.Velocity = (_home + _sine * sin + _cosine * cos - Origin) / Step;
        ThinkAfter(Step, Swing);
    }

    protected override void Blocked(Entity blocker)
    {
        if (Now < _nextCrush)
            return;
        _nextCrush = Now + CrushPause;
        Crush(blocker, _damage);
    }
}

/// <summary><c>func_bobbing</c>: moves back and forth between two points, slowest at the ends.</summary>
public sealed class Bobbing : QuakeTriggerEntity
{
    private const int StartsOff = 1;
    private const int Crusher = 2;
    private const int StopsLow = 4;
    private const int StopsMiddle = 8;
    private const int StopsHigh = 16;
    private const int NeedsFirstUse = 128;
    private const float Step = 0.05f;

    private Vector3 _from;
    private Vector3 _to;
    private float _phase;
    private float _damage;
    private string _startSound = "";
    private string _endSound = "";
    private bool _ready;
    private bool _on;
    private bool _stopping;

    public override void Spawn()
    {
        (_endSound, _startSound) = Map.GetInt("sounds") switch
        {
            1 => ("plats/train2.wav", "plats/train1.wav"),
            2 => ("plats/plat2.wav", "plats/plat1.wav"),
            _ => (Map.GetString("noise"), Map.GetString("noise1")),
        };
        Vector3 half = TakeMoveDirection() * (Key("distance", 64f) * 0.5f);
        Wait = Wait <= 0f ? 4f : Wait;
        _damage = MathF.Max(0f, Key("dmg", 2f));
        _from = Map.GetVector("pos1");
        _to = Map.GetVector("pos2");
        if (_from == Vector3.Zero && _to == Vector3.Zero)
            (_from, _to) = (Origin + half, Origin - half);
        _phase = Delay % 1f;
        Delay = 0f;
        SetUpMover();
        if (Map.GetInt("solid") < 0)
            Edict.Solid = Solid.Not;
        if (!HasFlag(NeedsFirstUse))
            GetReady();
    }

    private void GetReady()
    {
        _ready = true;
        SetOrigin(PlaceAt(_phase));
        if (!HasFlag(StartsOff))
            ThinkAfter(0.3f, () => Use(null));
    }

    private Vector3 PlaceAt(float phase) => Vector3.Lerp(_from, _to, (1f - MathF.Cos(MathF.Tau * phase)) * 0.5f);

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (!_ready)
        {
            GetReady();
            return;
        }
        if (_stopping)
        {
            _stopping = false;
            return;
        }
        if (!_on)
        {
            _on = true;
            Play(_startSound);
            Swing();
        }
        else if (HasFlag(StopsLow | StopsMiddle | StopsHigh))
        {
            _stopping = true;
        }
        else
        {
            _on = false;
            Play(_endSound);
            StopMoving();
        }
    }

    private void Swing()
    {
        if (!_on)
        {
            StopMoving();
            return;
        }
        float next = _phase + Step / Wait;
        bool atLow = _phase < 0.5f && next >= 0.5f;
        bool atHigh = next >= 1f;
        if (_stopping)
        {
            float? stop = atLow && HasFlag(StopsLow) ? 0.5f
                : atHigh && HasFlag(StopsHigh) ? 1f
                : HasFlag(StopsMiddle) && _phase < 0.25f && next >= 0.25f ? 0.25f
                : HasFlag(StopsMiddle) && _phase < 0.75f && next >= 0.75f ? 0.75f
                : null;
            if (stop is { } at)
            {
                next = at;
                _stopping = false;
                _on = false;
                Play(_endSound);
            }
        }
        else if (atLow || atHigh)
        {
            Play(_startSound);
        }
        _phase = next % 1f;
        Edict.Velocity = (PlaceAt(_phase) - Origin) / Step;
        ThinkAfter(Step, Swing);
    }

    protected override void Blocked(Entity blocker)
    {
        Crush(blocker, _damage);
        if (HasFlag(Crusher))
            return;
        // Same place, other direction.
        _phase = (1f - _phase) % 1f;
        Swing();
    }
}

/// <summary><c>func_bobbingwater</c>: a pool whose surface rises and falls.</summary>
public sealed class BobbingWater : QuakeTriggerEntity
{
    private const float Step = 0.05f;

    private float _home;
    private float _height;
    private float _began;

    public override void Spawn()
    {
        Edict.Angles = Vector3.Zero;
        SetShape(Solid.Not, MoveType.None);
        Speed = Key("speed", 4f);
        _home = Origin.Z;
        _height = Edict.Size.Z * 0.5f;
        _began = Now;
        ThinkAfter(Step, Swing);
    }

    private void Swing()
    {
        float turn = MathF.Tau * (Now - _began) / Speed;
        SetOrigin(Origin with { Z = _home - MathF.Sin(turn) * _height });
        ThinkAfter(Step, Swing);
    }
}
