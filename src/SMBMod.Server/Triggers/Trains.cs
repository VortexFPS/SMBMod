using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Math;

namespace SMBMod.Server.Triggers;

/// <summary><c>path_corner</c>: a stop on the way of a train, a monster or a saw.</summary>
public sealed class PathCorner : QuakeTriggerEntity
{
    private const int CurvePoint = 16;

    /// <summary>The train bends around this corner on its way to the next one.</summary>
    public bool IsCurvePoint => HasFlag(CurvePoint);

    /// <summary>How many straight pieces a curve has; 0 for as many as its length needs.</summary>
    public int Pieces => Map.GetInt("count");

    /// <summary>The way over which a train picks up or loses speed.</summary>
    public float SmoothDistance => Map.GetFloat("smoothdist");

    /// <summary>What a train plays when it stops here.</summary>
    public string StopSound => Map.GetString("noise");

    /// <summary>What a train plays when it passes without a stop.</summary>
    public string PassSound => Map.GetString("noise2");

    public override void Spawn()
    {
        if (Wait == 0f)
            Wait = Map.GetFloat("pausetime");
        // The host's own monsters follow the same corners.
        Edict.Target = Targets[0];
    }
}

/// <summary>Something that follows a chain of <see cref="PathCorner"/>s.</summary>
public abstract class PathFollower : QuakeTriggerEntity
{
    private readonly Queue<(Vector3 Point, float Speed)> _legs = new();
    private Action _arrived = static () => { };

    /// <summary>What the corners' positions stand for, relative to the origin.</summary>
    protected Vector3 Offset { get; set; }

    protected bool IsUnderWay => _legs.Count > 0;

    /// <summary>The next corner of an entity, the first that is not locked.</summary>
    protected Entity? NextOf(QuakeTriggerEntity? entity) => entity is null ? null : World.FirstUnlocked(entity.Targets);

    protected void GoTo(Vector3 destination, float speed, Action arrived)
    {
        _legs.Clear();
        _legs.Enqueue((destination, speed));
        _arrived = arrived;
        Continue();
    }

    /// <summary>Follows a quadratic curve and changes speed on the way.</summary>
    protected void GoAlong(Vector3 control, Vector3 destination, int steps, float startSpeed, float endSpeed, Action arrived)
    {
        _legs.Clear();
        Vector3 start = Origin;
        for (int step = 1; step <= steps; step++)
        {
            float t = (float)step / steps;
            Vector3 point = Vector3.Lerp(Vector3.Lerp(start, control, t), Vector3.Lerp(control, destination, t), t);
            _legs.Enqueue((point, startSpeed + (endSpeed - startSpeed) * (step - 0.5f) / steps));
        }
        _arrived = arrived;
        Continue();
    }

    /// <summary>Takes up the way where <see cref="QuakeTriggerEntity.StopMoving"/> left it.</summary>
    protected void Continue()
    {
        if (_legs.TryPeek(out (Vector3 Point, float Speed) leg))
        {
            MoveTo(leg.Point, MathF.Max(1f, leg.Speed), () =>
            {
                _legs.Dequeue();
                if (_legs.Count > 0)
                    Continue();
                else
                    _arrived();
            });
        }
    }

    protected void Follow(IEnumerable<(Vector3 Point, float Speed)> legs, Action arrived)
    {
        _legs.Clear();
        foreach ((Vector3 Point, float Speed) leg in legs)
            _legs.Enqueue(leg);
        _arrived = arrived;
        Continue();
    }

    protected static float CurveLength(Vector3 start, Vector3 control, Vector3 end)
    {
        float chord = Vector3.Distance(start, end);
        return chord + (Vector3.Distance(start, control) + Vector3.Distance(control, end)) / 3f;
    }
}

/// <summary><c>func_train</c>: carries players from corner to corner.</summary>
public class Train : PathFollower
{
    protected const int TakesSpeedOfCorners = 1;
    protected const int StopsWhenUsed = 2;
    protected const int ChangesSpeedSmoothly = 4;

    private const float ShortestStop = 0.1f;

    private Entity? _corner;
    private float _pause;
    private float _nextHurt;
    private string _stopSound = "";
    private string _moveSound = "";
    private bool _shootable;

    /// <summary>The corners mark the origin of the train instead of its lowest corner.</summary>
    public bool IsPoint { get; init; }

    public bool IsMoving { get; private set; }

    /// <summary>Starts at once even when something could start it.</summary>
    protected virtual bool StartsByItself => !HasTargetName || Map.GetFloat("starton") != 0f;

    public override void Spawn()
    {
        if (!Array.Exists(Targets, static name => name.Length > 0))
        {
            World.Warn($"{ClassName} at {Origin} has no path_corner to go to.");
            Remove();
            return;
        }
        Edict.Angles = Vector3.Zero;
        SetUpBody();
        Offset = IsPoint ? Vector3.Zero : Edict.Mins;
        Speed = Speed == 0f ? 100f : Speed;
        // Without a pause of its own a train rests a moment, so that riders do not slide off.
        _pause = Map.GetFloat("pausetime") switch { 0f => ShortestStop, -1f => 0f, var pause => pause };
        (_stopSound, _moveSound) = Sounds();
        if (Map.GetFloat("health") > 0f)
        {
            _shootable = true;
            SetDamageable(Map.GetFloat("health"));
        }
    }

    protected virtual void SetUpBody()
    {
        SetUpMover();
        if (Map.GetFloat("solid") == -1f)
            Edict.Solid = Solid.Not;
    }

    protected (string Stop, string Move) Sounds() => Map.GetInt("sounds") switch
    {
        1 => ("plats/train2.wav", "plats/train1.wav"),
        2 => ("plats/plat2.wav", "plats/plat1.wav"),
        _ => (Map.GetString("noise"), Map.GetString("noise1")),
    };

    public override void MapStarted()
    {
        _corner = World.FirstUnlocked(Targets);
        if (_corner is null)
        {
            World.Warn($"{ClassName} at {Origin} cannot find its path_corner {Targets[0]}.");
            return;
        }
        SetOrigin(_corner.Origin - Offset);
        if (HasFlag(TakesSpeedOfCorners) && _corner.Speed > 0f)
            Speed = _corner.Speed;
        if (StartsByItself)
            ThinkAfter(0.1f, Arrive);
    }

    public override void SetLocked(bool locked)
    {
        base.SetLocked(locked);
        if (_shootable)
            Edict.TakeDamage = locked ? DamageMode.No : DamageMode.Yes;
    }

    private void SetMoving(bool moving)
    {
        IsMoving = moving;
        if (_shootable && !Locked)
            Edict.TakeDamage = moving && !HasFlag(StopsWhenUsed) ? DamageMode.No : DamageMode.Yes;
    }

    protected override void Killed(Entity? inflictor, Entity? attacker, string deathType)
    {
        Edict.Health = Edict.MaxHealth;
        if (!Locked)
            Use(attacker);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (HasFlag(StopsWhenUsed) && IsUnderWay)
        {
            if (IsMoving)
            {
                SetMoving(false);
                StopMoving();
                Play(_stopSound);
            }
            else
            {
                SetMoving(true);
                Play(_moveSound);
                Continue();
            }
            return;
        }
        if (!IsMoving)
            Leave();
    }

    private void Arrive()
    {
        QuakeTriggerEntity? corner = World.Of(_corner);
        float wait = corner is { Wait: not 0f } ? corner.Wait : _pause;
        if (HasFlag((int)QuakeSpawnFlags.AlternateTargets))
            FireTargets(_corner, silent: true, TargetSlots.Second);
        if (wait != 0f)
        {
            SetMoving(false);
            if (wait > ShortestStop || wait < 0f)
                Play(_stopSound);
            if (wait > 0f)
                ThinkAfter(wait, Leave);
            else
                StopThinking();
        }
        else
        {
            Leave();
        }
        (corner as PathCorner)?.PassOn(World.ClosestPlayer(Origin));
    }

    private void Leave()
    {
        Entity? last = _corner;
        Entity? next = NextOf(World.Of(last));
        PathCorner? bend = World.Of(next) as PathCorner;
        if (bend is { IsCurvePoint: true })
            next = NextOf(bend);
        else
            bend = null;
        if (next is null)
        {
            EndOfLine();
            return;
        }

        _corner = next;
        if (HasFlag((int)QuakeSpawnFlags.AlternateTargets))
            FireTargets(next, silent: true, TargetSlots.Third);
        SetMoving(true);
        Vector3 destination = next.Origin - Offset;
        if (last is { Speed: -1f })
        {
            SetOrigin(destination);
            OnJump();
            // Not at once, or a circle of such corners would never end.
            ThinkAfter(0.01f, Arrive);
            return;
        }
        bool smooth = HasFlag(TakesSpeedOfCorners) && HasFlag(ChangesSpeedSmoothly) && next.Speed > 0f;
        if (HasFlag(TakesSpeedOfCorners) && last is { Speed: > 0f })
            Speed = last.Speed;
        Play(_moveSound);
        float endSpeed = smooth ? next.Speed : Speed;
        if (bend is not null)
        {
            Vector3 control = bend.Edict.Origin - Offset;
            int steps = bend.Pieces > 0
                ? bend.Pieces
                : (int)MathF.Ceiling(5f * CurveLength(Origin, control, destination) / ((Speed + endSpeed) * 0.5f));
            GoAlong(control, destination, Math.Clamp(steps, 1, 200), Speed, endSpeed, Arrive);
        }
        else if (smooth)
        {
            int steps = Math.Clamp((int)(Vector3.Distance(Origin, destination) / 64f), 2, 200);
            GoAlong((Origin + destination) * 0.5f, destination, steps, Speed, endSpeed, Arrive);
        }
        else
        {
            GoTo(destination, Speed, Arrive);
        }
    }

    /// <summary>The train jumped to a corner instead of travelling there.</summary>
    protected virtual void OnJump()
    {
    }

    protected virtual void EndOfLine()
    {
        if (HasFlag((int)QuakeSpawnFlags.AlternateTargets))
            FireTargets(_corner, silent: true, TargetSlots.Fourth);
        Remove();
    }

    protected override void Blocked(Entity blocker)
    {
        if (Now < _nextHurt)
            return;
        _nextHurt = Now + Key("dmgtime", 0.5f);
        Hurt(blocker, Edict, Edict, Key("dmg", 2f), QuakeDeathType.Crush);
    }
}

/// <summary>
/// <c>func_flytrain</c>: a train that sways around its way like something that flies. An invisible train goes
/// ahead of it and does what the map asks for.
/// </summary>
public class FlyTrain : QuakeTriggerEntity
{
    internal const string GuideName = "func_flytrain_guide";

    private const float Step = 0.05f;

    private Guide? _guide;
    private Vector3 _center;
    private Vector3 _rhythm;
    private float _phase;
    private float _nextHurt;

    /// <summary>The corners mark the origin instead of the middle.</summary>
    public bool IsPoint { get; init; }

    protected virtual float DefaultPause => 0f;

    /// <summary>The corner the guide starts at.</summary>
    protected virtual string FirstCorner => Targets[0];

    /// <summary>Where the train really is, without the swaying.</summary>
    protected Vector3 GuidedVelocity => _guide?.Edict.Velocity ?? Vector3.Zero;

    public override void Spawn()
    {
        Edict.Angles = Vector3.Zero;
        SetUpMover();
        if (Map.GetFloat("solid") == -1f)
            Edict.Solid = Solid.Not;
        _center = IsPoint ? Vector3.Zero : (Edict.Mins + Edict.Maxs) * 0.5f;
        Prepare();
    }

    /// <summary>Sends the guide ahead under this entity's name.</summary>
    protected void Prepare()
    {
        var keys = Map.Fields.Where(static pair => pair.Key is not ("model" or "health" or "origin" or "classname"))
            .Select(static pair => (pair.Key, pair.Value)).ToList();
        keys.RemoveAll(static key => key.Key is "spawnflags" or "target");
        keys.Add(("target", FirstCorner));
        keys.Add(("spawnflags", (SpawnFlags | 1 | 4).ToString(System.Globalization.CultureInfo.InvariantCulture)));
        if (DefaultPause != 0f && Map.GetFloat("pausetime") == 0f)
            keys.Add(("pausetime", DefaultPause.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        TargetName = "";
        _guide = World.Create(GuideName, Origin + _center, [.. keys]) as Guide;
        if (_guide is null)
        {
            Remove();
            return;
        }
        _guide.Train = this;
        float speed = Map.GetFloat("speed2") is > 0f and var pace ? pace : 10f;
        _rhythm = new Vector3(3f + QuakeGame.Random(), 1f + QuakeGame.Random(), 4f + QuakeGame.Random()) * speed * (MathF.PI / 180f);
        _phase = QuakeGame.Random() * 20f;
        if (Map.GetFloat("health") > 0f)
            SetDamageable(Map.GetFloat("health"));
        ThinkAfter(0.25f, CatchUp);
    }

    private void CatchUp()
    {
        SetOrigin(_guide!.Edict.Origin - _center);
        Sway();
    }

    private void Sway()
    {
        if (_guide is null || _guide.IsRemoved)
            return;
        float time = (Edict.MoveType == MoveType.Push ? Edict.LTime : Now) + _phase;
        float yaw = (MathF.Sin(_rhythm.X * time) + MathF.Cos(_rhythm.Y * time)) * 90f + time;
        float swing = MathF.Cos(_rhythm.Z * time);
        QMath.AngleVectors(new Vector3(0f, yaw, swing * 180f), out Vector3 forward, out Vector3 right, out _);
        Vector3 aside = forward * (Key("width", 8f) * swing);
        aside.Z = right.Z * Key("height", 8f);
        Vector3 wanted = _guide.Edict.Velocity + _guide.Edict.Origin + aside - _center - Origin;
        Edict.Velocity = (Edict.Velocity * 4f + wanted) * 0.2f;
        ThinkAfter(Step, Sway);
    }

    internal void OnGuideJumped() => SetOrigin(_guide!.Edict.Origin - _center);

    /// <summary>Something started or stopped the guide.</summary>
    internal virtual void OnGuideUsed()
    {
    }

    protected override void Killed(Entity? inflictor, Entity? attacker, string deathType)
    {
        Edict.Health = Edict.MaxHealth;
        _guide?.Use(attacker);
    }

    protected override void Blocked(Entity blocker)
    {
        if (Now < _nextHurt)
            return;
        _nextHurt = Now + Key("dmgtime", 0.5f);
        Crush(blocker, Key("dmg", 2f));
    }

    protected override void OnRemoved() => _guide?.Remove();

    /// <summary>The invisible train.</summary>
    internal sealed class Guide : Train
    {
        public Guide() => IsPoint = true;

        public FlyTrain? Train { get; set; }

        protected override void SetUpBody()
        {
            Edict.Solid = Solid.Not;
            Edict.MoveType = MoveType.Push;
        }

        public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
        {
            Train?.OnGuideUsed();
            base.Use(activator, source);
        }

        protected override void OnJump() => Train?.OnGuideJumped();

        protected override void OnRemoved() => Train?.Remove();
    }
}

/// <summary><c>misc_teleporttrain</c>: a flying ball that a teleporter sends players to.</summary>
public sealed class TeleportTrain : FlyTrain
{
    private const int StartsHidden = 1;
    private const string BallModel = "progs/teleport.mdl";

    private string _startName = "";

    /// <summary>Whether the ball rests at a corner, so that nobody is flung out of it.</summary>
    public bool IsResting => GuidedVelocity == Vector3.Zero;

    public Vector3 TravelVelocity => GuidedVelocity;

    protected override float DefaultPause => -1f;

    protected override string FirstCorner => _startName;

    public TeleportTrain() => IsPoint = true;

    public override void Spawn()
    {
        // It starts where it stands: that is the first corner.
        _startName = $"teleporttrain {Origin.X} {Origin.Y} {Origin.Z}";
        World.Create("path_corner", Origin, ("targetname", _startName), ("target", Targets[0]));
        Edict.Solid = Solid.Not;
        Edict.MoveType = MoveType.Noclip;
        string ownName = TargetName;
        Prepare();
        // Teleporters still have to find the ball by its name.
        TargetName = ownName;
        if (!HasFlag(StartsHidden))
            Appear();
    }

    private void Appear()
    {
        SetModel(BallModel);
        VortexArena.Common.Services.Api.Entities.SetSize(Edict, Vector3.Zero, Vector3.Zero);
        Edict.AVelocity = new Vector3(Prandom.Signed(), Prandom.Signed(), Prandom.Signed()) * 50f;
    }

    internal override void OnGuideUsed()
    {
        if (Edict.Model.Length == 0)
            Appear();
    }
}

/// <summary>
/// <c>func_train2</c> of the first mission pack and <c>misc_modeltrain</c>: trains that announce each corner
/// before they leave it, and models that walk along corners.
/// </summary>
public sealed class ModelTrain : PathFollower
{
    private const int MovesOnWhenUsed = 2;
    private const int StopsWhenUsed = 4;
    private const int NotSolid = 8;
    private const int KeepsAngles = 16;
    private const int TurnsOnlySideways = 32;
    private const int SingleAnimation = 1;
    private const int BackAndForth = 2;

    private enum NextStop : byte
    {
        Normal,
        Forced,
        Skipped,
    }

    private Entity? _corner;
    private NextStop _nextStop;
    private float _speed;
    private float _wait;
    private float _nextHurt;
    private bool _moving;
    private bool _started;
    private string _next = "";
    private int _frameStep = 1;
    private float _turnUntil;

    /// <summary>A model instead of brushes.</summary>
    public bool IsModel { get; init; }

    public override void Spawn()
    {
        if (Targets[0].Length == 0)
        {
            World.Warn($"{ClassName} at {Origin} has no path_corner to go to.");
            Remove();
            return;
        }
        if (IsModel)
        {
            Edict.MoveType = MoveType.Noclip;
            SetModel(Map.GetString("mdl"));
            Vector3 mins = Map.GetVector("cmins"), maxs = Map.GetVector("cmaxs");
            SetUpBox(mins == Vector3.Zero ? new Vector3(-8f) : mins, maxs == Vector3.Zero ? new Vector3(8f) : maxs,
                HasFlag(NotSolid) ? Solid.Not : Solid.BBox);
            Edict.MoveType = MoveType.Noclip;
            Edict.Frame = FirstFrame(moving: false);
        }
        else
        {
            Edict.Angles = Vector3.Zero;
            SetUpMover();
            Offset = Edict.Mins;
        }
        _speed = Speed == 0f ? 100f : Speed;
        _next = Targets[0];
    }

    public override void MapStarted()
    {
        _corner = QuakeTriggerWorld.FirstNamed(_next);
        if (_corner is null)
        {
            World.Warn($"{ClassName} at {Origin} cannot find its path_corner {_next}.");
            return;
        }
        _next = World.Of(_corner)?.Targets[0] ?? "";
        SetOrigin(_corner.Origin - Offset);
        if (_corner.Speed > 0f)
            _speed = _corner.Speed;
        if (IsModel)
            Animate();
        if (!HasTargetName)
            ThinkAfter(0.1f, Leave);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        bool movesOn = HasFlag(MovesOnWhenUsed) || _wait < 0f;
        if (_moving)
        {
            if (movesOn)
                _nextStop = NextStop.Skipped;
            else if (HasFlag(StopsWhenUsed))
                _nextStop = NextStop.Forced;
        }
        else if (movesOn || !_started || _nextStop == NextStop.Forced)
        {
            Leave();
        }
    }

    private void Leave()
    {
        if (_corner is null)
            return;
        _started = true;
        float startSpeed = _nextStop != NextStop.Forced && _wait == 0f && _moving ? _speed : 0f;
        Entity target = QuakeTriggerWorld.FirstNamed(_next) ?? _corner;
        QuakeTriggerEntity? corner = World.Of(target);
        _next = corner?.Targets[0] ?? "";
        _wait = corner?.Wait switch { null or 0f => Map.GetFloat("pausetime"), -2f => 0f, var wait => wait.Value };
        _corner = target;
        _moving = true;
        Play(MoveSound);
        if (!(_wait == 0f && _nextStop == NextStop.Skipped))
            _nextStop = NextStop.Normal;

        Vector3 destination = target.Origin - Offset;
        if (IsModel && !HasFlag(KeepsAngles) && destination != Origin)
            TurnTowards(destination);
        float smooth = corner is PathCorner { SmoothDistance: > 0f and var own } ? own : Map.GetFloat("smoothdist");
        if (smooth > 0f)
            GoSmoothly(destination, smooth, startSpeed, _wait != 0f ? 0f : target.Speed > 0f ? target.Speed : _speed);
        else
            GoTo(destination, _speed, Arrive);
    }

    /// <summary>Picks up speed over the first part of the way and slows down over the last.</summary>
    private void GoSmoothly(Vector3 destination, float distance, float startSpeed, float endSpeed)
    {
        const int Steps = 24;
        Vector3 start = Origin;
        float length = Vector3.Distance(start, destination);
        float top = _speed;
        if (length * 0.5f < distance)
        {
            top *= length * 0.5f / distance;
            distance = length * 0.5f;
        }
        float slowest = MathF.Max(top / 50f, 1f);
        Follow(Enumerable.Range(1, Steps).Select(step =>
        {
            float middle = (step - 0.5f) / Steps * length;
            float speed = middle < distance
                ? startSpeed + (top - startSpeed) * middle / distance
                : length - middle < distance ? endSpeed + (top - endSpeed) * (length - middle) / distance : top;
            return (Vector3.Lerp(start, destination, (float)step / Steps), MathF.Max(speed, slowest));
        }), Arrive);
    }

    private void TurnTowards(Vector3 destination)
    {
        Vector3 angles = QMath.VecToAngles(destination - Origin);
        if (HasFlag(TurnsOnlySideways))
            angles = new Vector3(Edict.Angles.X, angles.Y, Edict.Angles.Z);
        float multiplier = Key("multiplier", 1f);
        if (multiplier <= 0f)
        {
            Edict.Angles = angles;
            return;
        }
        Vector3 way = angles - Edict.Angles;
        way -= new Vector3(MathF.Round(way.X / 360f), MathF.Round(way.Y / 360f), MathF.Round(way.Z / 360f)) * 360f;
        float time = way.Length() / (_speed * multiplier);
        if (time <= 0f)
            return;
        Edict.AVelocity = way / time;
        float until = _turnUntil = Now + time;
        After(time, () =>
        {
            if (_turnUntil != until)
                return;
            Edict.AVelocity = Vector3.Zero;
            Edict.Angles = angles;
        });
    }

    private void Arrive()
    {
        QuakeTriggerEntity? corner = World.Of(_corner);
        (corner as PathCorner)?.PassOn(Edict);
        if (_corner is { Speed: > 0f })
            _speed = _corner.Speed;
        if (_nextStop != NextStop.Forced && _wait == 0f)
        {
            Play(corner is PathCorner { PassSound: { Length: > 0 } passing } ? passing : Map.GetString("noise2"));
            Leave();
            return;
        }
        Play(corner is PathCorner { StopSound: { Length: > 0 } arriving } ? arriving : StopSoundOfTrain);
        _moving = false;
        if (_wait > 0f && _nextStop == NextStop.Normal)
            ThinkAfter(_wait, Leave);
    }

    private string MoveSound => Key("noise1", Map.GetInt("sounds") switch { 1 => "plats/train1.wav", 2 => "doors/hydro1.wav", _ => "" });

    private string StopSoundOfTrain => Key("noise", Map.GetInt("sounds") switch { 1 => "plats/train2.wav", 2 => "doors/hydro2.wav", _ => "" });

    // ----- frames of a model -----

    private bool HasOneAnimation => Map.GetInt("style") == SingleAnimation || (Map.GetInt("first_frame2") == 0 && Map.GetInt("last_frame2") == 0);

    private bool UsesMovingFrames => _moving && !HasOneAnimation;

    private int FirstFrame(bool moving) => FrameKey(moving ? "first_frame2" : "first_frame", moving ? "last_frame2" : "last_frame");

    private int LastFrame(bool moving) => FrameKey(moving ? "last_frame2" : "last_frame", moving ? "first_frame2" : "first_frame");

    private int FrameKey(string name, string other)
    {
        int frame = Map.GetInt(name);
        if (frame == 0)
            frame = Map.GetInt(other);
        return Math.Max(0, frame);
    }

    private void Animate()
    {
        bool moving = UsesMovingFrames;
        int first = FirstFrame(moving), last = LastFrame(moving);
        int low = Math.Min(first, last), high = Math.Max(first, last);
        int frame = (int)Edict.Frame;
        if (frame < low || frame > high)
        {
            Edict.Frame = first;
            _frameStep = 1;
        }
        else if (low != high)
        {
            int type = moving && Map.GetInt("animtype2") > 0 ? Map.GetInt("animtype2") : Map.GetInt("animtype");
            int step = (first > last ? -1 : 1) * _frameStep;
            int next = frame + step;
            if (type == BackAndForth && (next < low || next > high))
            {
                _frameStep = -_frameStep;
                next = frame - step;
            }
            Edict.Frame = next < low ? high : next > high ? low : next;
        }
        float frameTime = Key("frtime", 0.1f);
        // frtime belongs to the walk, frtime2 to the pause.
        After(MathF.Max(0.02f, moving || HasOneAnimation ? frameTime : Key("frtime2", frameTime)), Animate);
    }

    protected override void Blocked(Entity blocker)
    {
        if (Now < _nextHurt)
            return;
        _nextHurt = Now + 0.5f;
        Hurt(blocker, Edict, Edict, Key("dmg", 2f), QuakeDeathType.Crush);
    }
}
