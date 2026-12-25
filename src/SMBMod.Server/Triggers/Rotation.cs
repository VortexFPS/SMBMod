using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;

namespace SMBMod.Server.Triggers;

/// <summary>
/// A pivot that turns the entities it names around itself: <c>rotate_object</c> turns along, the invisible
/// <c>func_movewall</c> follows as a solid box that pushes and blocks, and anything else only changes place.
/// </summary>
public abstract class Pivot : QuakeTriggerEntity
{
    private const float CrushPause = 0.5f;

    /// <summary>How fast a wall catches up with where it should be, per second.</summary>
    private const float CatchUp = 25f;

    private readonly List<Follower> _followers = [];
    private Vector3 _home;
    private float _nextCrush;

    private sealed class Follower(Entity edict, bool isWall, bool turns, Vector3 offset)
    {
        public Entity Edict { get; } = edict;
        public bool IsWall { get; } = isWall;
        public bool Turns { get; } = turns;

        /// <summary>From the pivot, before any turn.</summary>
        public Vector3 Offset { get; } = offset;

        /// <summary>From the pivot, as it stands now.</summary>
        public Vector3 Turned { get; set; } = offset;
    }

    public float Damage { get; protected set; }

    /// <summary>Finds what follows this pivot. Everything keeps its present distance from it.</summary>
    protected void Link()
    {
        _home = Origin;
        _followers.Clear();
        foreach (Entity edict in QuakeTriggerWorld.Named(Targets[0]))
        {
            QuakeTriggerEntity? entity = World.Of(edict);
            if (entity is MoveWall wall)
            {
                wall.Pivot = this;
                _followers.Add(new Follower(edict, isWall: true, turns: false, (edict.AbsMin + edict.AbsMax) * 0.5f - _home));
            }
            else
            {
                _followers.Add(new Follower(edict, isWall: false, turns: entity is RotatingObject, edict.Origin - _home));
            }
        }
    }

    /// <summary>Puts everything where the pivot's present angles and origin say.</summary>
    protected void TurnFollowers()
    {
        QMath.AngleVectors(Edict.Angles, out Vector3 forward, out Vector3 right, out Vector3 up);
        foreach (Follower follower in _followers)
        {
            if (follower.Edict.IsFreed)
                continue;
            Vector3 offset = follower.Offset;
            follower.Turned = forward * offset.X - right * offset.Y + up * offset.Z;
            if (follower.IsWall)
            {
                // Walls have to push what they meet, so they move by their velocity.
                follower.Edict.Velocity = (WallPlace(follower) - follower.Edict.Origin) * CatchUp;
                continue;
            }
            if (follower.Turns)
                follower.Edict.Angles = Edict.Angles;
            Place(follower.Edict, follower.Turned + Origin);
        }
    }

    /// <summary>The pivot stopped.</summary>
    protected void SettleFollowers()
    {
        foreach (Follower follower in _followers)
        {
            follower.Edict.Velocity = Vector3.Zero;
            if (follower.Turns)
                follower.Edict.Angles = Edict.Angles;
        }
    }

    /// <summary>The pivot jumped to another place.</summary>
    protected void PlaceFollowers()
    {
        foreach (Follower follower in _followers)
        {
            if (!follower.Edict.IsFreed)
                Place(follower.Edict, follower.IsWall ? WallPlace(follower) : follower.Turned + Origin);
        }
    }

    private Vector3 WallPlace(Follower follower) => Origin - _home + (follower.Turned - follower.Offset);

    private static void Place(Entity edict, Vector3 origin) => VortexArena.Common.Services.Api.Entities.SetOrigin(edict, origin);

    protected void SetFollowerDamage(float damage)
    {
        foreach (Follower follower in _followers)
        {
            if (World.Of(follower.Edict) is HurtTrigger hurt)
                hurt.SetDamage(damage);
            else if (World.Of(follower.Edict) is MoveWall wall)
                wall.Damage = damage;
        }
    }

    /// <summary>One of the walls ran into somebody.</summary>
    internal void WallHit(MoveWall wall, Entity victim, bool stuck)
    {
        if (Now < _nextCrush)
            return;
        if (stuck)
        {
            _nextCrush = Now + CrushPause;
            WallBlocked();
        }
        float damage = wall.Damage != 0f ? wall.Damage : Damage;
        if (damage <= 0f)
            return;
        _nextCrush = Now + CrushPause;
        Hurt(victim, wall.Edict, Edict, damage, QuakeDeathType.Crush);
    }

    protected virtual void WallBlocked()
    {
    }

    protected static Vector3 Normalize(Vector3 angles) => new(Wrap(angles.X), Wrap(angles.Y), Wrap(angles.Z));

    private static float Wrap(float angle)
    {
        angle %= 360f;
        return angle < 0f ? angle + 360f : angle;
    }

    protected void SetUpPivot()
    {
        SetShape(Solid.Not, MoveType.None);
    }
}

/// <summary><c>func_rotate_entity</c>: a pivot that spins, with an optional time to get up to speed.</summary>
public sealed class SpinningPivot : Pivot
{
    private const int CanStop = 1;
    private const int StartsOn = 2;
    private const float Step = 0.02f;

    private Vector3 _spin;
    private float _spinUpTime;
    private float _rate;
    private float _lastStep;
    private bool _wantsToSpin;

    /// <summary>0 when still, 1 at full speed.</summary>
    public float Rate => _rate;

    public override void Spawn()
    {
        SetUpPivot();
        _spin = Map.GetVector("rotate");
        _spinUpTime = Speed;
    }

    public override void MapStarted()
    {
        Link();
        if (!HasFlag(StartsOn))
            return;
        _wantsToSpin = true;
        _rate = 1f;
        Begin();
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        Edict.Frame = 1f - Edict.Frame;
        if (_wantsToSpin && !HasFlag(CanStop))
            return;
        bool still = _rate == 0f;
        _wantsToSpin = !_wantsToSpin;
        if (_spinUpTime <= 0f)
            _rate = _wantsToSpin ? 1f : 0f;
        if (_wantsToSpin && still)
            Begin();
        else if (_rate == 0f)
            End();
    }

    private void Begin()
    {
        _lastStep = Now;
        ThinkAfter(Step, Turn);
    }

    private void End()
    {
        SettleFollowers();
        StopThinking();
    }

    private void Turn()
    {
        float elapsed = Now - _lastStep;
        _lastStep = Now;
        if (_spinUpTime > 0f)
            _rate = Math.Clamp(_rate + (_wantsToSpin ? elapsed : -elapsed) / _spinUpTime, 0f, 1f);
        if (_rate == 0f && !_wantsToSpin)
        {
            End();
            return;
        }
        Edict.Angles = Normalize(Edict.Angles + _spin * (elapsed * _rate));
        TurnFollowers();
        ThinkAfter(Step, Turn);
    }
}

/// <summary><c>func_clock</c>: a hand of a clock, turning once in <c>count</c> seconds.</summary>
public sealed class ClockHand : Pivot
{
    private Vector3 _axis;
    private float _period;
    private float _offset;
    private float _angle;

    public override void Spawn()
    {
        Vector3 direction = TakeMoveDirection();
        _axis = new Vector3(-direction.Y, -direction.Z, -direction.X);
        _period = Key("count", 60f);
        _offset = Map.GetFloat("cnt") * (_period / 12f);
    }

    public override void MapStarted()
    {
        Link();
        Tick();
    }

    private void Tick()
    {
        float turns = (Now + _offset) / _period;
        float angle = 360f * (turns - MathF.Floor(turns));
        string onTheHour = Map.GetString("event");
        if (onTheHour.Length > 0 && _angle > angle)
        {
            (string hand, Targets[0]) = (Targets[0], onTheHour);
            FireTargets(null);
            Targets[0] = hand;
        }
        _angle = angle;
        Edict.Angles = _axis * angle;
        SettleFollowers();
        ThinkAfter(1f, Tick);
    }
}

/// <summary><c>path_rotate</c>: a corner on the way of a <see cref="PivotTrain"/>.</summary>
public sealed class PivotCorner : QuakeTriggerEntity
{
    public const int Spins = 1;
    public const int HasAngles = 2;
    public const int Stops = 4;
    public const int StopsSpin = 8;
    public const int SetsDamage = 16;
    public const int SpeedIsTime = 32;
    public const int SetsFollowerDamage = 64;

    public Vector3 Angles { get; private set; }

    public Vector3 Spin { get; private set; }

    public float Damage { get; private set; }

    public string Event { get; private set; } = "";

    public string StopSound { get; private set; } = "";

    public string MoveSound { get; private set; } = "";

    public bool Has(int flag) => HasFlag(flag);

    public override void Spawn()
    {
        Angles = Edict.Angles;
        Spin = Map.GetVector("rotate");
        Damage = Map.GetFloat("dmg");
        Event = Map.GetString("event");
        StopSound = Map.GetString("noise");
        MoveSound = Map.GetString("noise1");
    }
}

/// <summary><c>func_rotate_train</c>: a pivot that travels along <c>path_rotate</c> corners while it turns.</summary>
public sealed class PivotTrain : Pivot
{
    private const float Step = 0.02f;

    private string _path = "";
    private string _stopSound = "";
    private string _moveSound = "";
    private PivotCorner? _corner;
    private Action? _arrived;
    private Vector3 _spin;
    private Vector3 _finalAngles;
    private Vector3 _start;
    private Vector3 _way;
    private float _began;
    private float _travelTime = 1f;
    private float _endTime;
    private float _lastStep;
    private bool _moving;

    public bool IsMoving => _moving;

    public override void Spawn()
    {
        if (Targets[0].Length == 0)
        {
            World.Warn($"func_rotate_train at {Origin} has no target.");
            Remove();
            return;
        }
        SetUpPivot();
        Speed = Key("speed", 100f);
        _path = Map.GetString("path");
        bool hasSounds = Map.GetInt("sounds") == 1;
        _stopSound = Key("noise", hasSounds ? "plats/train2.wav" : "");
        _moveSound = Key("noise1", hasSounds ? "plats/train1.wav" : "");
        Damage = Map.GetFloat("dmg");
        _start = Origin;
        _began = _lastStep = Now;
    }

    public override void MapStarted()
    {
        Link();
        if (Corner(_path) is not { } corner)
        {
            World.Warn($"func_rotate_train at {Origin}: '{_path}' is not a path_rotate.");
            return;
        }
        _corner = corner;
        _path = corner.Targets[0];
        if (corner.Has(PivotCorner.HasAngles))
        {
            Edict.Angles = corner.Angles;
            _finalAngles = Normalize(corner.Angles);
        }
        SetOrigin(corner.Edict.Origin);
        PlaceFollowers();
        SettleFollowers();
        StayFor(HasTargetName ? 0f : 0.1f);
        _arrived = Leave;
        _lastStep = Now;
        ThinkAfter(Step, Travel);
    }

    private PivotCorner? Corner(string name)
        => QuakeTriggerWorld.Named(name).Select(World.Of).OfType<PivotCorner>().FirstOrDefault();

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (!_moving)
            _arrived?.Invoke();
    }

    private void StayFor(float seconds)
    {
        _start = Origin;
        _way = Vector3.Zero;
        _travelTime = 1f;
        _began = Now;
        _endTime = seconds > 0f ? Now + seconds : 0f;
        _moving = false;
    }

    private void Travel()
    {
        float elapsed = Now - _lastStep;
        _lastStep = Now;
        if (_endTime > 0f && Now >= _endTime)
        {
            _endTime = 0f;
            if (_moving)
                SetOrigin(_start + _way);
            _moving = false;
            _arrived?.Invoke();
        }
        else
        {
            SetOrigin(_start + _way * Math.Clamp((Now - _began) / _travelTime, 0f, 1f));
        }
        Edict.Angles = Normalize(Edict.Angles + _spin * elapsed);
        TurnFollowers();
        ThinkAfter(Step, Travel);
    }

    /// <summary>At a corner where the train waits, or stops until it is used again.</summary>
    private void Halt()
    {
        PivotCorner corner = _corner!;
        Play(corner.StopSound.Length > 0 ? corner.StopSound : _stopSound);
        if (corner.Has(PivotCorner.HasAngles))
        {
            _spin = Vector3.Zero;
            Edict.Angles = _finalAngles;
        }
        if (corner.Has(PivotCorner.StopsSpin))
            _spin = Vector3.Zero;
        bool stops = corner.Has(PivotCorner.Stops);
        if (stops)
            Damage = 0f;
        StayFor(stops ? 0f : corner.Wait);
        _arrived = Leave;
    }

    private void Leave()
    {
        PivotCorner from = _corner!;
        if (Corner(_path) is not { } to)
        {
            World.Warn($"func_rotate_train: '{_path}' is not a path_rotate.");
            _arrived = null;
            return;
        }

        if (from.MoveSound.Length > 0)
            _moveSound = from.MoveSound;
        Play(_moveSound);
        _corner = to;
        _path = to.Targets[0];
        _arrived = to.Has(PivotCorner.Stops) || to.Wait > 0f ? Halt : Leave;

        if (from.Event.Length > 0)
        {
            (string followers, Targets[0], Message) = (Targets[0], from.Event, from.Message);
            FireTargets(null);
            (Targets[0], Message) = (followers, "");
        }
        if (from.Has(PivotCorner.HasAngles))
        {
            _spin = Vector3.Zero;
            Edict.Angles = _finalAngles;
        }
        if (from.Has(PivotCorner.Spins))
            _spin = from.Spin;
        if (from.Has(PivotCorner.SetsDamage))
            Damage = from.Damage;
        if (from.Has(PivotCorner.SetsFollowerDamage))
            SetFollowerDamage(from.Damage);

        Vector3 way = to.Edict.Origin - Origin;
        if (from.Speed == -1f)
        {
            // Jumps there.
            SetOrigin(to.Edict.Origin);
            PlaceFollowers();
            if (to.Has(PivotCorner.HasAngles))
                Edict.Angles = to.Angles;
            StayFor(0.01f);
            return;
        }

        float time;
        if (from.Has(PivotCorner.SpeedIsTime))
        {
            time = from.Speed;
        }
        else
        {
            if (from.Speed > 0f)
                Speed = from.Speed;
            time = way.Length() / Speed;
        }
        if (way == Vector3.Zero || time < 0.1f)
        {
            if (way != Vector3.Zero && to.Has(PivotCorner.HasAngles))
                Edict.Angles = to.Angles;
            StayFor(0.1f);
            return;
        }
        if (to.Has(PivotCorner.HasAngles))
        {
            _finalAngles = Normalize(to.Angles);
            _spin = (to.Angles - Edict.Angles) / time;
        }
        _start = Origin;
        _way = way;
        _travelTime = time;
        _began = Now;
        _endTime = Now + time;
        _moving = true;
    }
}

/// <summary><c>func_rotate_door</c>: a pivot that turns by its angles and back. Doors of a group turn together.</summary>
public sealed class PivotDoor : Pivot
{
    private const int StaysOpen = 1;
    private const float Step = 0.01f;

    private Vector3 _openAngles;
    private string _group = "";
    private string _moveSound = "";
    private string _stopSound = "";
    private float _openness;
    private float _lastStep;

    public override void Spawn()
    {
        if (Targets[0].Length == 0)
        {
            World.Warn($"func_rotate_door at {Origin} has no target.");
            Remove();
            return;
        }
        _openAngles = Edict.Angles;
        Edict.Angles = Vector3.Zero;
        // Seconds for the whole turn.
        Speed = Key("speed", 2f);
        Damage = MathF.Max(0f, Key("dmg", 2f));
        _group = Map.GetString("group");
        (_moveSound, _stopSound) = Map.GetInt("sounds") switch
        {
            2 => ("doors/airdoor1.wav", "doors/airdoor2.wav"),
            3 => ("doors/basesec1.wav", "doors/basesec2.wav"),
            _ => ("doors/winch2.wav", "doors/drclos4.wav"),
        };
        SetUpPivot();
        State = TriggerState.Bottom;
    }

    public override void MapStarted() => Link();

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (State is TriggerState.Top or TriggerState.Bottom)
            Go(State == TriggerState.Bottom);
    }

    private void Go(bool open)
    {
        Edict.Frame = 1f - Edict.Frame;
        State = open ? TriggerState.Up : TriggerState.Down;
        Play(_moveSound);
        _lastStep = Now;
        ThinkAfter(Step, Turn);
    }

    private void Turn()
    {
        float elapsed = Now - _lastStep;
        _lastStep = Now;
        _openness = Math.Clamp(_openness + (State == TriggerState.Up ? elapsed : -elapsed) / Speed, 0f, 1f);
        Edict.Angles = _openAngles * _openness;
        TurnFollowers();
        ThinkAfter(Step, _openness is 0f or 1f ? Arrived : Turn);
    }

    private void Arrived()
    {
        Edict.Frame = 1f - Edict.Frame;
        if (State == TriggerState.Down && HasFlag(StaysOpen))
        {
            ReverseGroup();
            return;
        }
        State = State == TriggerState.Up ? TriggerState.Top : TriggerState.Bottom;
        Play(_stopSound);
        SettleFollowers();
    }

    protected override void WallBlocked() => ReverseGroup();

    private void ReverseGroup()
    {
        if (_group.Length == 0)
        {
            Reverse();
            return;
        }
        foreach (PivotDoor door in World.OfType<PivotDoor>().Where(door => door._group == _group).ToArray())
            door.Reverse();
    }

    private void Reverse()
    {
        if (State is TriggerState.Up or TriggerState.Down)
            Go(State == TriggerState.Down);
    }
}

/// <summary><c>func_movewall</c>: the solid part of something that turns, usually invisible.</summary>
public sealed class MoveWall : QuakeTriggerEntity
{
    private const int Visible = 1;
    private const int HurtsOnTouch = 2;
    private const int NotSolid = 4;

    internal Pivot? Pivot { get; set; }

    public float Damage { get; internal set; }

    public override void Spawn()
    {
        Edict.Angles = Vector3.Zero;
        SetUpMover();
        Damage = Map.GetFloat("dmg");
        if (HasFlag(NotSolid))
            Edict.Solid = Solid.Not;
        if (!HasFlag(HurtsOnTouch))
            IgnoreTouch();
        if (!HasFlag(Visible))
            Edict.Effects |= EffectFlags.NoDraw;
    }

    public override void Touch(Entity other) => Pivot?.WallHit(this, other, stuck: false);

    protected override void Blocked(Entity blocker) => Pivot?.WallHit(this, blocker, stuck: true);
}

/// <summary><c>rotate_object</c>: the visible part of something that turns.</summary>
public sealed class RotatingObject : QuakeTriggerEntity
{
    public override void Spawn() => SetShape(Solid.Not, MoveType.None);
}

/// <summary><c>info_rotate</c>: only the map compiler needs it.</summary>
public sealed class CompilerHint : QuakeTriggerEntity
{
    public override void Spawn() => Remove();
}
