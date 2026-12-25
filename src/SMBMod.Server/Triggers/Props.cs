using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary>
/// <c>misc_model</c>: a model as decoration, still or animated. Three mapping tools gave this classname different
/// keys; which ones the map uses decides what the flags mean.
/// </summary>
public sealed class ModelProp : QuakeTriggerEntity
{
    private const float DefaultFrameTime = 0.1f;
    private static readonly Vector3 CopperSize = new(16f);

    /// <summary>A stretch of frames that repeats, and where in it the animation begins.</summary>
    private readonly record struct FrameRange(float First, float Start, float Last)
    {
        public FrameRange(Vector3 key) : this(key.X, key.Y, key.Z)
        {
        }
    }

    private string _model = "";
    private float _frameTime = DefaultFrameTime;
    private bool _shown = true;

    // The "copper" keys: two animations to switch between.
    private FrameRange _idle;
    private FrameRange _used;
    private bool _wasUsed;

    private bool IsMalicePack => Game.MapName.StartsWith("mg", StringComparison.OrdinalIgnoreCase)
        || (Game.MapName.Equals("quake", StringComparison.OrdinalIgnoreCase) && Map.GetString("model") == "models/mumbo.mdl");

    public override void Spawn()
    {
        Edict.Solid = Solid.Not;
        Edict.MoveType = MoveType.None;
        _model = Map.GetString("model");
        if (IsMalicePack)
            SetUpFrameRange();
        else if (_model.Length > 0)
            SetUpAnimations();
        else
            SetUpSolid();
    }

    private Action<Entity?> _use = static _ => { };

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null) => _use(activator);

    // ----- keys "frame" and "cnt" -----

    private void SetUpFrameRange()
    {
        const int loops = 1, once = 2, startsOff = 4;
        if (_model.Length == 0)
        {
            Fail("no model");
            return;
        }
        SetModel(_model);
        SetOrigin(Origin);
        if (SpawnFlags == 0 || !HasTargetName)
            return;
        float first = Edict.Frame = Map.GetFloat("frame"), last = Map.GetFloat("cnt");
        if (last < first)
        {
            Fail("a last frame before its first");
            return;
        }

        if (HasFlag(once))
        {
            _use = _ =>
            {
                Edict.Frame = first;
                ThinkAfter(DefaultFrameTime, Advance);
            };
            void Advance()
            {
                if (++Edict.Frame < last)
                    ThinkAfter(DefaultFrameTime, Advance);
            }
        }
        else if (HasFlag(loops | startsOff))
        {
            bool running = !HasFlag(startsOff);
            if (running)
                Loop();
            _use = _ =>
            {
                running = !running;
                if (running)
                    Loop();
                else
                    StopThinking();
            };
            void Loop()
            {
                Edict.Frame++;
                if (Edict.Frame >= last)
                    Edict.Frame = first;
                ThinkAfter(DefaultFrameTime, Loop);
            }
        }
    }

    // ----- keys "pos1" and "pos2" -----

    private void SetUpAnimations()
    {
        const int togglesSight = 1, startsHidden = 2, playsOnce = 4;
        if (Map.GetVector("mangle") is var mangle && mangle != Vector3.Zero)
            Edict.Angles = mangle;
        else
            Edict.Angles = Edict.Angles switch
            {
                { X: 0f, Y: -1f, Z: 0f } => new Vector3(-90f, 0f, 0f),
                { X: 0f, Y: -2f, Z: 0f } => new Vector3(90f, 0f, 0f),
                var angles => angles,
            };
        if (Map.GetFloat("ideal_yaw") != 0f)
            Edict.Angles = Edict.Angles with { Y = QuakeGame.Random() * 360f };
        Edict.Frame = Map.GetFloat("frame");
        SetModel(_model);
        Api.Entities.SetSize(Edict, -CopperSize, CopperSize);
        _idle = new FrameRange(Map.GetVector("pos1"));
        _used = new FrameRange(Map.GetVector("pos2"));
        _frameTime = Key("speed", DefaultFrameTime);
        bool animated = _idle != default;
        if (animated)
        {
            Edict.Frame = _idle.Start;
            ThinkAfter(DefaultFrameTime, Animate);
        }
        if (!HasTargetName)
            return;

        if (HasFlag(startsHidden))
            Show(false);
        _use = _ =>
        {
            if (HasFlag(togglesSight))
            {
                Show(!_shown);
                if (_shown && animated)
                    ThinkAfter(_frameTime, Animate);
                else
                    StopThinking();
                return;
            }
            _wasUsed = !_wasUsed;
            Edict.Frame = (_wasUsed ? _used : _idle).Start;
            ThinkAfter(_frameTime, Animate);
        };

        void Animate()
        {
            FrameRange range = _wasUsed ? _used : _idle;
            if (++Edict.Frame > range.Last)
            {
                Edict.Frame = range.First;
                if (_wasUsed && HasFlag(playsOnce))
                {
                    _wasUsed = false;
                    Edict.Frame = _idle.Start;
                }
            }
            ThinkAfter(_frameTime, Animate);
        }
    }

    // ----- keys "mdl", "mdlsz" and "centeroffset" -----

    private void SetUpSolid()
    {
        const int falls = 1, solid = 2, startsOff = 4;
        _model = Map.GetString("mdl");
        if (_model.Length == 0)
        {
            Fail("no model");
            return;
        }
        Vector3 half = (Map.GetVector("mdlsz") is var size && size != Vector3.Zero ? size : new Vector3(32f)) * 0.5f;
        Vector3 center = Map.GetVector("centeroffset");
        Edict.MoveType = HasFlag(falls) ? MoveType.Toss : MoveType.None;
        Edict.Solid = HasFlag(solid) ? Solid.BBox : Solid.Not;
        SetModel(_model);
        Api.Entities.SetSize(Edict, center - half, center + half);
        float first = Map.GetFloat("first_frame"), last = Map.GetFloat("last_frame");
        Edict.Frame = Key("frame", first);
        if (last != 0f)
        {
            float speed = Key("speed", DefaultFrameTime);
            ThinkAfter(MathF.Abs(speed), Animate);
            void Animate()
            {
                if (_shown)
                {
                    Edict.Frame += MathF.Sign(speed);
                    if (Edict.Frame > last)
                        Edict.Frame = first;
                    else if (Edict.Frame < first)
                        Edict.Frame = last;
                }
                ThinkAfter(MathF.Abs(speed), Animate);
            }
        }
        if (HasFlag(startsOff))
            Toggle(null);
        _use = Toggle;

        void Toggle(Entity? activator)
        {
            Show(!_shown);
            if (HasFlag(solid))
                Edict.Solid = _shown ? Solid.BBox : Solid.Not;
            SetOrigin(Origin);
        }
    }

    private void Show(bool shown)
    {
        _shown = shown;
        if (shown)
            Edict.Effects &= ~EffectFlags.NoDraw;
        else
            Edict.Effects |= EffectFlags.NoDraw;
    }

    private void Fail(string problem)
    {
        World.Warn($"A {ClassName} at {Origin} has {problem}.");
        Remove();
    }
}

/// <summary><c>misc_corpse</c>: a dead monster or a head, chosen by <c>style</c>.</summary>
public sealed class CorpseProp : QuakeTriggerEntity
{
    private static readonly (string Model, float Frame)[] Corpses =
    [
        ("demon", 53f), ("dog", 16f), ("dog", 25f), ("enforcer", 54f), ("enforcer", 65f), ("fish", 35f), ("hknight", 53f),
        ("hknight", 62f), ("knight", 84f), ("knight", 95f), ("ogre", 125f), ("ogre", 135f), ("shalrath", 22f), ("shambler", 93f),
        ("soldier", 17f), ("soldier", 28f), ("wizard", 53f), ("player", 49f), ("player", 60f), ("player", 69f), ("player", 84f),
        ("player", 102f), ("player", 102f), ("h_demon", 0f), ("h_dog", 0f), ("h_guard", 0f), ("h_hellkn", 0f), ("h_knight", 0f),
        ("h_mega", 0f), ("h_ogre", 0f), ("h_player", 0f), ("h_shal", 0f), ("h_shams", 0f), ("h_wizard", 0f), ("h_zombie", 0f),
        ("gib1", 0f), ("gib2", 0f), ("gib3", 0f),
    ];

    public override void Spawn()
    {
        int style = Map.GetInt("style");
        if (style < 0 || style >= Corpses.Length)
        {
            World.Warn($"{ClassName} at {Origin} has an unknown style {style}.");
            Remove();
            return;
        }
        Edict.Solid = Solid.Not;
        Edict.MoveType = MoveType.None;
        SetModel($"progs/{Corpses[style].Model}.mdl");
        Edict.Frame = Corpses[style].Frame;
        SetOrigin(Origin);
    }
}

/// <summary><c>misc_gib</c> and <c>misc_gib2</c>: a piece of somebody lying on the floor.</summary>
public sealed class GibProp : QuakeTriggerEntity
{
    /// <summary>The map may name the model, and the pieces come in four kinds.</summary>
    public bool HasModelKey { get; init; }

    public override void Spawn()
    {
        string model = HasModelKey ? Map.GetString("mdl") : "";
        if (model.Length == 0)
        {
            float chance = QuakeGame.Random();
            model = HasModelKey
                ? chance switch { < 0.25f => "progs/gib1.mdl", < 0.5f => "progs/gib2.mdl", < 0.75f => "progs/bone2.mdl", _ => "progs/bone.mdl" }
                : chance switch { < 0.3f => "progs/bone2.mdl", < 0.6f => "progs/gib2.mdl", _ => "progs/bone.mdl" };
        }
        Edict.Solid = Solid.Not;
        Edict.MoveType = MoveType.Toss;
        SetModel(model);
        Api.Entities.SetSize(Edict, Vector3.Zero, Vector3.Zero);
        SetOrigin(Origin);
        if (!HasModelKey)
            Edict.Angles = Debris.RandomSpin(360f);
    }
}

/// <summary><c>wallsprite</c>: a picture flat on a wall, floor or ceiling.</summary>
public sealed class WallPicture : QuakeTriggerEntity
{
    private const float Lift = 0.2f;

    public override void Spawn()
    {
        Edict.Angles = Edict.Angles switch
        {
            { Y: -1f } => new Vector3(-90f, 0f, 0f),
            { Y: -2f } => new Vector3(90f, 0f, 0f),
            var angles => angles,
        };
        Edict.Solid = Solid.Not;
        Edict.MoveType = MoveType.None;
        SetModel(Key("model", "progs/s_blood1.spr"));
        // Off the wall by a hair, or the two would flicker.
        SetOrigin(Origin - QMath.Forward(Edict.Angles) * Lift);
    }
}

/// <summary><c>misc_drip</c>: water that drips from a ceiling.</summary>
public sealed class DripSource : QuakeTriggerEntity
{
    private const int StartsOff = 1;
    private const int Silent = 2;
    private const int NoSplash = 4;
    private const float FallTime = 5f;

    private string _model = "";
    private float _shortest;
    private float _longest;
    private bool _active;

    public override void Spawn()
    {
        _model = Key("mdl", "progs/drip.spr");
        float a = Key("waitmin", 2f), b = Key("waitmax", 3f);
        (_shortest, _longest) = (MathF.Min(a, b), MathF.Max(a, b));
        _active = !HasFlag(StartsOff);
        PlanNext();
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null) => _active = !_active;

    private void PlanNext() => ThinkAfter(_shortest + QuakeGame.Random() * (_longest - _shortest), () =>
    {
        if (_active)
            World.Debris.Throw(_model, Origin, Vector3.Zero, FallTime, touch: Land, moveType: MoveType.Toss);
        PlanNext();
    });

    private void Land(Entity drop, Entity other)
    {
        if (other.Solid == Solid.Trigger)
            return;
        if (!HasFlag(Silent))
            Api.Sound.PlayAt(drop.Origin, SoundChannel.Auto, $"misc/singledrip{Prandom.RangeInt(1, 5)}.wav", 0.1f, SoundLevels.AttenStatic);
        Vector3 place = drop.Origin;
        World.Debris.Remove(drop);
        if (HasFlag(NoSplash))
            return;
        for (int i = 0; i < 3; i++)
        {
            float around = float.DegreesToRadians(120f * i + Prandom.Signed() * 30f);
            float up = float.DegreesToRadians(50f + QuakeGame.Random() * 15f);
            var direction = new Vector3(MathF.Cos(around) * MathF.Cos(up), MathF.Sin(around) * MathF.Cos(up), MathF.Sin(up));
            World.Debris.Throw(_model, place + Vector3.UnitZ, direction * (130f + QuakeGame.Random() * 40f), 0.5f,
                touch: (piece, hit) =>
                {
                    if (hit.Solid != Solid.Trigger)
                        World.Debris.Remove(piece);
                });
        }
    }
}

/// <summary><c>misc_bloodspitter</c>: blood that keeps falling from a point.</summary>
public sealed class BloodSource : QuakeTriggerEntity
{
    private const float FallSpeed = 900f;

    public override void Spawn()
    {
        if (!HasTargetName)
            ThinkAfter(1f, Drop);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null) => Drop();

    private void Drop()
    {
        World.Debris.Throw("progs/bldfall.mdl", Origin, new Vector3(0f, 0f, -FallSpeed), 5f,
            touch: (drop, _) => World.Debris.Remove(drop), moveType: MoveType.Fly);
        ThinkAfter(QuakeGame.Random(), Drop);
    }
}

/// <summary><c>misc_fireball</c>: lava balls that leap out of the lava.</summary>
public sealed class FireballSource : QuakeTriggerEntity
{
    private const float Damage = 20f;
    private const float Lifetime = 5f;

    private Vector3 _velocity;

    public override void Spawn()
    {
        Speed = Key("speed", 1000f);
        _velocity = Map.GetVector("movedir");
        if (!HasTargetName)
            ThinkAfter(1f + QuakeGame.Random() * 5f, Leap);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null) => Leap();

    private void Leap()
    {
        Vector3 velocity = _velocity != Vector3.Zero
            ? _velocity + new Vector3(Prandom.Signed(), Prandom.Signed(), Prandom.Signed()) * 20f
            : new Vector3(Prandom.Signed() * 50f, Prandom.Signed() * 50f, Speed + QuakeGame.Random() * 200f);
        Entity ball = World.Projectiles.Launch(Edict, Origin, velocity, "progs/lavaball.mdl", Lifetime, Hit);
        ball.ClassName = "fireball";
        ball.MoveType = MoveType.Toss;
        ball.Solid = Solid.Trigger;
        Api.Entities.SetOrigin(ball, Origin);
        Play(Map.GetString("noise"));
        ThinkAfter(3f + QuakeGame.Random() * 5f, Leap);
    }

    private void Hit(Entity ball, Entity other)
    {
        if (other == Edict || other.Solid == Solid.Trigger)
            return;
        Hurt(other, ball, ball, Damage, QuakeDeathType.Fireball);
        if (Map.GetString("noise2") is { Length: > 0 } sample)
            Api.Sound.PlayAt(ball.Origin, SoundChannel.Auto, sample, 0.8f, SoundLevels.AttenNorm);
        World.Projectiles.Remove(ball);
    }
}

/// <summary><c>rotate_object_continuously</c>: a model or brush that turns and can be switched off and on.</summary>
public sealed class SpinningObject : QuakeTriggerEntity
{
    private const int StartsOff = 1;
    private const int IsSolid = 4;
    private const float Step = 0.05f;

    private Vector3 _spin;
    private bool _on;
    private float _part;

    public override void Spawn()
    {
        _spin = Map.GetVector("avelocity") is var spin && spin != Vector3.Zero ? spin : new Vector3(0f, 30f, 0f);
        Edict.Angles = Vector3.Zero;
        if (Map.GetVector("pos2") is var place && place != Vector3.Zero)
            Edict.Origin = place;
        SetShape(HasFlag(IsSolid) ? Solid.Bsp : Solid.Not, MoveType.Push);
        _on = !HasFlag(StartsOff);
        _part = _on ? 1f : 0f;
        Turn();
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        _on = !_on;
        Turn();
    }

    /// <summary>Gets faster or slower until it turns at full speed or stands.</summary>
    private void Turn()
    {
        float aim = _on ? 1f : 0f;
        _part = Delay > 0f ? Math.Clamp(_part + (_on ? Step : -Step) / Delay, 0f, 1f) : aim;
        Edict.AVelocity = _spin * _part;
        // A mover only moves while it waits for its next think.
        ThinkAfter(_part == aim ? 1e6f : Step, Turn);
    }
}
