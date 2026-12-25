using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;

namespace SMBMod.Server.Triggers;

/// <summary>What all platforms share: two heights, their sounds, and that they crush what is in their way.</summary>
public abstract class Lift : QuakeTriggerEntity
{
    protected Vector3 TopOrigin { get; set; }

    protected Vector3 BottomOrigin { get; set; }

    private string _moveSound = "";
    private string _stopSound = "";

    protected void SetUpLift()
    {
        (_moveSound, _stopSound) = Map.GetInt("sounds") == 1
            ? ("plats/plat1.wav", "plats/plat2.wav")
            : ("plats/quake_medplat1.wav", "plats/quake_medplat2.wav");
        Edict.Angles = Vector3.Zero;
        SetUpMover();
        Speed = Key("speed", 150f);
    }

    protected void GoUp()
    {
        State = TriggerState.Up;
        Travel(TopOrigin, () =>
        {
            State = TriggerState.Top;
            HitTop();
        });
    }

    protected void GoDown()
    {
        State = TriggerState.Down;
        Travel(BottomOrigin, () =>
        {
            State = TriggerState.Bottom;
            HitBottom();
        });
    }

    protected void Travel(Vector3 destination, Action arrived)
    {
        Play(_moveSound);
        MoveTo(destination, Speed, () =>
        {
            Play(_stopSound);
            arrived();
        });
    }

    protected virtual void HitTop()
    {
    }

    protected virtual void HitBottom()
    {
    }

    protected override void Blocked(Entity blocker)
    {
        Crush(blocker, 1f);
        if (State == TriggerState.Up)
            GoDown();
        else if (State == TriggerState.Down)
            GoUp();
    }

    /// <summary>A volume over the platform's way in which it notices players.</summary>
    protected LiftField? CreateField(float low, float high)
    {
        Vector3 mins = Edict.Mins + new Vector3(25f, 25f, 0f), maxs = Edict.Maxs - new Vector3(25f, 25f, 0f);
        Vector3 middle = (Edict.Mins + Edict.Maxs) * 0.5f;
        if (Edict.Size.X <= 50f)
            (mins.X, maxs.X) = (middle.X, middle.X + 1f);
        if (Edict.Size.Y <= 50f)
            (mins.Y, maxs.Y) = (middle.Y, middle.Y + 1f);
        // Brush models usually have their origin at 0, but not always.
        var shift = new Vector3(Origin.X, Origin.Y, 0f);
        mins.Z = low;
        maxs.Z = high;
        var field = (LiftField?)World.Create(LiftField.Name, Vector3.Zero);
        field?.Cover(this, mins + shift, maxs + shift);
        return field;
    }

    /// <summary>A living player stands on the platform or in its way up.</summary>
    internal virtual void Boarded(Entity player)
    {
    }
}

/// <summary>The volume above a platform.</summary>
public sealed class LiftField : QuakeTriggerEntity
{
    public const string Name = "plat_field";

    private Lift? _lift;

    public override void Spawn()
    {
    }

    internal void Cover(Lift lift, Vector3 mins, Vector3 maxs)
    {
        _lift = lift;
        SetUpBox(mins, maxs);
    }

    public override void Touch(Entity other)
    {
        if (_lift is { IsRemoved: false, Locked: false } lift && IsActor(other))
            lift.Boarded(other);
    }
}

/// <summary>
/// <c>func_plat</c>: waits below, takes players up and comes back down. One with a targetname waits above until it
/// is used.
/// </summary>
public sealed class Platform : Lift
{
    private const int LowTrigger = 1;
    private const float TopWait = 3f;

    private LiftField? _field;
    private BasicTrigger? _trigger;
    private bool _waitsForUse;

    public override void Spawn()
    {
        SetUpLift();
        TopOrigin = Map.GetVector("pos1");
        BottomOrigin = Map.GetVector("pos2");
        if (TopOrigin == Vector3.Zero && BottomOrigin == Vector3.Zero)
        {
            float height = Key("height", Key("distance", Edict.Size.Z - Key("lip", 8f)));
            TopOrigin = Origin;
            BottomOrigin = Origin - new Vector3(0f, 0f, height);
        }
        ThinkAfter(0.1f, SetUpField);
    }

    private void SetUpField()
    {
        if (QuakeTriggerWorld.FirstNamed(Targets[0]) is { } named && World.Of(named) is BasicTrigger trigger)
        {
            // The mapper drew the volume that calls this platform.
            Targets[0] = "";
            _trigger = trigger;
            trigger.HandOver(Boarded);
        }
        else
        {
            float low = MathF.Min(TopOrigin.Z, BottomOrigin.Z) + Edict.Maxs.Z;
            float high = MathF.Max(TopOrigin.Z, BottomOrigin.Z) + Edict.Maxs.Z;
            _field = CreateField(low, (HasFlag(LowTrigger) ? low : high) + 8f);
        }

        if (HasTargetName && !Door.IsOnlyLocked(World, TargetName))
        {
            _waitsForUse = true;
            State = TriggerState.Up;
        }
        else
        {
            SetOrigin(BottomOrigin);
            State = TriggerState.Bottom;
        }
    }

    internal override void Boarded(Entity player)
    {
        if (Locked || !IsActor(player))
            return;
        if (State == TriggerState.Bottom)
        {
            State = TriggerState.Up;
            ThinkAfter(QuakeCvars.PlatformDelay.Value, GoUp);
        }
        else if (State == TriggerState.Top)
        {
            // Stays while somebody is on it.
            ThinkAfter(1f, GoDown);
        }
    }

    protected override void HitTop() => ThinkAfter(TopWait, GoDown);

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (Locked || !_waitsForUse)
            return;
        _waitsForUse = false;
        GoDown();
    }

    protected override void OnRemoved() => _field?.Remove();
}

/// <summary><c>func_new_plat</c> of the Rogue mission pack: four kinds of platforms, chosen by spawnflags.</summary>
public sealed class RoguePlatform : Lift
{
    private const int DownAndWait = 1;
    private const int Toggle = 2;
    private const int Elevator = 4;
    private const int StartAtTop = 8;
    private const int CallPlatform = 16;
    private const int LowTrigger = 1;
    private const float ElevatorPause = 2f;
    private const float CallPause = 2f;

    private float _height;
    private int _floors;
    private int _floor;
    private int _nextFloor;
    private float _pausedUntil;
    private bool _restsAtTop;
    private bool _called;
    private bool _disabled;
    private TriggerState? _goTo;
    private float _goTime;
    private LiftField? _field;

    public override void Spawn()
    {
        SetUpLift();
        _height = Map.GetFloat("height");
        bool startsBelow = _height <= 0f;
        _height = _height == 0f ? Edict.Size.Z - 8f : MathF.Abs(_height);
        TopOrigin = Origin;
        BottomOrigin = Origin - new Vector3(0f, 0f, _height);
        State = TriggerState.Top;

        if (HasFlag(DownAndWait))
        {
            Wait = Key("health", 5f);
        }
        else if (HasFlag(Elevator))
        {
            _floors = (int)Key("cnt", 2f);
            BottomOrigin = HasFlag(StartAtTop) ? Origin - new Vector3(0f, 0f, _height * (_floors - 1)) : Origin;
            _floor = HasFlag(StartAtTop) ? _floors - 1 : 0;
            State = TriggerState.Bottom;
            return;
        }
        else if (HasFlag(CallPlatform))
        {
            Delay = Key("delay", 3f);
            _restsAtTop = !startsBelow;
            _disabled = HasTargetName;
            float low = BottomOrigin.Z + Edict.Maxs.Z;
            _field = CreateField(low, (!startsBelow && HasFlag(LowTrigger) ? low : TopOrigin.Z + Edict.Maxs.Z) + 8f);
        }

        if (startsBelow)
        {
            State = TriggerState.Bottom;
            SetOrigin(BottomOrigin);
        }
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (Locked)
            return;
        if (HasFlag(DownAndWait))
        {
            if (State == TriggerState.Top)
                GoDown();
        }
        else if (HasFlag(Toggle))
        {
            if (State == TriggerState.Top)
                GoDown();
            else if (State == TriggerState.Bottom)
                GoUp();
        }
        else if (HasFlag(Elevator))
        {
            Call(source);
        }
        else
        {
            _disabled = false;
        }
    }

    // ----- elevator -----

    /// <summary>
    /// Comes to the floor of the button that called, or goes one floor in the button's direction when it is there.
    /// </summary>
    private void Call(QuakeTriggerEntity? source)
    {
        if (_pausedUntil > Now || source is not ElevatorButton button)
            return;
        _pausedUntil = Now + ElevatorPause;
        float above = Middle(button.Edict) - Middle(Edict);
        if (above < 0f)
            GoToFloor(_floor - (int)MathF.Ceiling(-above / _height));
        else if (above > _height)
            GoToFloor(_floor + (int)MathF.Floor(above / _height));
        else
            GoToFloor(_floor + button.Direction);
    }

    private static float Middle(Entity entity) => (entity.AbsMin.Z + entity.AbsMax.Z) * 0.5f;

    private void GoToFloor(int floor)
    {
        _nextFloor = Math.Clamp(floor, 0, _floors - 1);
        if (_nextFloor == _floor && State == TriggerState.Bottom)
            return;
        State = TriggerState.Up;
        Travel(BottomOrigin + new Vector3(0f, 0f, _height * _nextFloor), () =>
        {
            _floor = _nextFloor;
            State = TriggerState.Bottom;
            _pausedUntil = Now + ElevatorPause;
        });
    }

    protected override void Blocked(Entity blocker)
    {
        if (HasFlag(Elevator))
            GoToFloor(_floor);
        else
            base.Blocked(blocker);
    }

    // ----- the other kinds -----

    protected override void HitTop()
    {
        if (HasFlag(CallPlatform))
            Arrived(_restsAtTop, GoDown);
    }

    protected override void HitBottom()
    {
        if (HasFlag(DownAndWait))
            ThinkAfter(Wait, GoUp);
        else if (HasFlag(CallPlatform))
            Arrived(!_restsAtTop, GoUp);
    }

    private void Arrived(bool isHome, Action back)
    {
        _pausedUntil = Now + CallPause;
        if (_called)
        {
            // Somebody called it from the other end: go straight back with them.
            _called = false;
            _pausedUntil = 0f;
            ThinkAfter(1.5f, back);
        }
        else if (!isHome)
        {
            ThinkAfter(Delay, back);
        }
    }

    internal override void Boarded(Entity player)
    {
        if (_disabled || _pausedUntil > Now)
            return;
        if (_goTo is { } goal)
        {
            if (_goTime >= Now)
                return;
            _goTo = null;
            if (goal == TriggerState.Up)
                GoUp();
            else
                GoDown();
            return;
        }
        if (State is not (TriggerState.Top or TriggerState.Bottom))
            return;

        float middle = Middle(Edict);
        bool playerAbove = State == TriggerState.Top ? middle <= player.Origin.Z : player.Origin.Z - middle > _height;
        _called = playerAbove != (State == TriggerState.Top);
        _goTime = Now + (_called ? 0.1f : 0.5f);
        _goTo = State == TriggerState.Bottom ? TriggerState.Up : TriggerState.Down;
    }

    protected override void OnRemoved() => _field?.Remove();
}
