using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary>
/// <c>pendulum</c> and the <c>trap_pend…</c> traps: a blade that swings from side to side.
/// </summary>
public sealed class Pendulum : QuakeTriggerEntity
{
    private const int Reversed = 1;
    private const int SwingsOnce = 2;
    private const int StartsOff = 64;
    private const int OldSwingsAlongX = 1;
    private const int OldWaitsForUse = 8;
    private const int LastFrame = 12;
    private const int MiddleFrame = 6;

    /// <summary>The box of the blade in each frame, for a swing along Y.</summary>
    private static readonly (float Left, float Right, float Low, float High)[] Blade =
    [
        (-176f, -120f, 48f, 128f), (-172f, -112f, 12f, 88f), (-160f, -96f, -22f, 50f), (-138f, -70f, -51f, 17f),
        (-110f, -38f, -72f, -8f), (-76f, 0f, -83f, -23f), (-40f, 40f, -88f, -32f), (0f, 76f, -83f, -23f),
        (38f, 100f, -72f, -8f), (70f, 138f, -51f, 17f), (96f, 160f, -22f, 50f), (112f, 172f, 12f, 88f), (120f, 176f, 48f, 128f),
    ];

    /// <summary>How much closer to the middle the blade of the short model is.</summary>
    private static readonly (float Side, float Up)[] ShortBlade =
    [
        (64f, -108f), (56f, -92f), (56f, -76f), (48f, -60f), (36f, -52f), (16f, -44f), (0f, -44f), (-16f, -44f),
        (-32f, -52f), (-48f, -60f), (-56f, -76f), (-56f, -92f), (-64f, -108f),
    ];

    private readonly Dictionary<Entity, float> _nextHurt = [];
    private int _frame;
    private int _direction = 1;
    private int _swings;
    private bool _swinging;
    private float _damage;
    private float _nextSound;

    public bool AlongX { get; init; }

    public bool IsShort { get; init; }

    /// <summary>The <c>pendulum</c> of an older mod, with other flags and a model of its own.</summary>
    public bool IsOld { get; init; }

    private bool SwingsAlongX => IsOld ? (SpawnFlags & 3) == OldSwingsAlongX : AlongX || HasFlag(32);

    private bool Short => IsShort || (!IsOld && HasFlag(16));

    private Vector3 Side => SwingsAlongX ? Vector3.UnitX : Vector3.UnitY;

    public override void Spawn()
    {
        SetUpBox(new Vector3(-8f), new Vector3(8f));
        Edict.Angles = SwingsAlongX ? new Vector3(0f, 270f, 0f) : Vector3.Zero;
        _damage = IsOld ? Key("currentammo", 5f) : MathF.Max(0f, Key("dmg", 5f));
        if (IsOld)
        {
            SetModel("progs/pendulum.mdl");
            ShowFrame(0);
            if (!HasFlag(OldWaitsForUse))
                ThinkAfter(Key("delay", 1f), () => Start(0f));
            return;
        }
        if (HasFlag(StartsOff))
            Edict.Solid = Solid.Not;
        else
            SetModel(Model);
        ShowFrame(HasFlag(Reversed) ? LastFrame : 0);
    }

    private string Model => Short ? "progs/trap_pendshort.mdl" : "progs/trap_pendlong.mdl";

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (IsOld)
        {
            if (!_swinging)
                Start(Key("delay", 1f));
            return;
        }
        if (HasFlag(StartsOff))
        {
            SpawnFlags &= ~StartsOff;
            Edict.Solid = Solid.Trigger;
            SetModel(Model);
        }
        if (_swinging)
            _swinging = false;
        else
            Start(MathF.Max(0f, Wait));
    }

    private void Start(float delay)
    {
        _swinging = true;
        _swings = 0;
        _direction = _frame == 0 ? 1 : _frame == LastFrame ? -1 : _direction;
        ThinkAfter(delay + 0.01f, Swing);
    }

    private void Swing()
    {
        if (_frame is 0 or LastFrame)
        {
            _swings++;
            // A blade that was switched off still swings to its end.
            if (!_swinging || (!IsOld && HasFlag(SwingsOnce) && _swings > 2))
            {
                _swinging = false;
                return;
            }
            _direction = _frame == 0 ? 1 : -1;
        }
        ShowFrame(_frame + _direction);
        if (_frame == (_direction > 0 ? 3 : 9))
            Play(IsOld ? "pendulum/swing.wav" : "traps/pend_swing.wav", 0.5f);
        ThinkAfter(0.05f + Math.Abs(MiddleFrame - _frame) * 0.02f, Swing);
    }

    private void ShowFrame(int frame)
    {
        _frame = frame;
        Edict.Frame = frame;
        (float left, float right, float low, float high) = Blade[frame];
        if (!IsOld && Short)
        {
            left += ShortBlade[frame].Side;
            right += ShortBlade[frame].Side;
            low += ShortBlade[frame].Up;
            high += ShortBlade[frame].Up;
        }
        Vector3 flat = SwingsAlongX ? Vector3.UnitY : Vector3.UnitX;
        Api.Entities.SetSize(Edict, Side * left - flat * 8f + Vector3.UnitZ * low, Side * right + flat * 8f + Vector3.UnitZ * high);
    }

    public override void Touch(Entity other)
    {
        if (Edict.Solid == Solid.Not || other.Health < 1f || other.TakeDamage == DamageMode.No)
            return;
        if (_nextHurt.TryGetValue(other, out float next) && Now < next)
            return;
        _nextHurt[other] = Now + (IsOld ? 0f : MathF.Max(0f, Key("waitmin", 0.5f)));
        if (_nextSound < Now)
        {
            _nextSound = Now + 1f;
            QuakeGame.Sound(Edict, IsOld ? "pendulum/hit.wav" : "traps/pend_hit.wav", channel: SoundChannel.Voice);
        }
        Hurt(other, Edict, Edict, !IsOld && QuakeGame.IsMonster(other) ? other.MaxHealth + 100f : _damage, QuakeDeathType.Trap);
        float push = _swinging ? _direction * 250f : 0f;
        other.Velocity = SwingsAlongX ? new Vector3(push, other.Velocity.Y, 200f) : new Vector3(other.Velocity.X, push, 200f);
        QuakeGame.ClearOnGround(other);
        Game.Particles(SmbParticleKind.Gib, other.Origin);
    }
}

/// <summary><c>trap_lightning</c> and its kinds: a bolt between two points.</summary>
public sealed class LightningTrap : QuakeTriggerEntity
{
    private const int RandomPause = 1;
    private const int LoudStart = 2;
    private const int OneShot = 1;
    private const int FollowsActivator = 2;
    private const float BeamTime = 0.1f;

    private bool _on;
    private Entity? _target;
    private Vector3 _direction;
    private int _strength;
    private int _pulses;
    private float _nextHum;
    private float _nextShot;

    /// <summary>Strikes only when used.</summary>
    public bool IsTriggered { get; init; }

    /// <summary>Starts switched off; uses switch it.</summary>
    public bool IsSwitched { get; init; }

    public override void Spawn()
    {
        Wait = Key("wait", 1f);
        // The Copper mod gave trap_lightning a strength from 1 (tickles) to 3 (kills bosses).
        _strength = !IsTriggered && !IsSwitched ? Math.Clamp(Map.GetInt("strength"), 0, 3) : 0;
        _direction = _strength > 0 ? TakeMoveDirection() : QMath.Forward(Edict.Angles);
        if (_strength > 0 && Map.GetVector("movedir").Length() >= 32f)
            _direction = Map.GetVector("movedir");
        else if (_strength > 0)
            _direction = QMath.Normalize(_direction) * 768f;
    }

    public override void MapStarted()
    {
        _target = World.FirstUnlocked(Targets);
        if (IsTriggered || _strength > 0)
            return;
        _on = !IsSwitched;
        if (_on)
            ThinkAfter(Map.GetFloat("nextthink") + Wait, Strike);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (_strength > 0)
        {
            UseStrong(activator);
            return;
        }
        if (!IsSwitched)
        {
            Discharge();
            return;
        }
        _on = !_on;
        if (_on)
            ThinkAfter(0.01f, Strike);
        else
            StopThinking();
    }

    private float Duration => Key("duration", BeamTime);

    private void Strike()
    {
        if (!_on)
            return;
        Discharge();
        float pause = HasFlag(RandomPause) ? Wait * QuakeGame.Random() : Wait;
        ThinkAfter(MathF.Max(pause, Duration), Strike);
    }

    private void Discharge()
    {
        QuakeGame.Sound(Edict, HasFlag(LoudStart) ? "weapons/lstart.wav" : "weapons/lhit.wav", channel: SoundChannel.Auto);
        Vector3 end = _target is { IsFreed: false }
            ? _target.Origin
            : Api.Trace.Trace(Origin, Vector3.Zero, Vector3.Zero, Origin + _direction * 600f, MoveFilter.NoMonsters, Edict).EndPos;
        Pulse(end, Now + Duration);
    }

    private void Pulse(Vector3 end, float until)
    {
        World.Lightning(Origin, end, Edict, Key("dmg", 30f), QuakeDeathType.Trap, BeamTime);
        if (Now + BeamTime < until)
            After(BeamTime, () => Pulse(end, until));
    }

    private void UseStrong(Entity? activator)
    {
        if (HasFlag(FollowsActivator))
            _target = activator;
        float volume = Map.GetFloat("volume") switch { 0f => 1f, -1f => 0f, var own => own };
        if (HasFlag(OneShot))
        {
            if (Now < _nextShot)
                return;
            _nextShot = Now + 0.1f;
            _pulses = _strength switch { 3 => 10, 2 => 3, _ => 1 };
            After(MathF.Max(0f, Delay), () =>
            {
                Play("weapons/lstart.wav", volume);
                PulseStrong(volume);
            });
            return;
        }
        _on = !_on;
        _nextHum = 0f;
        if (_on)
        {
            Play("weapons/lstart.wav", volume);
            PulseStrong(volume);
        }
        else
        {
            QuakeGame.StopSound(Edict, MoverChannel);
            StopThinking();
        }
    }

    private void PulseStrong(float volume)
    {
        if (_target is null or { IsFreed: true })
        {
            _target = World.FirstUnlocked(Targets);
            if (_target is null && HasTargets)
                return;
        }
        Vector3 end = _target is null ? Origin + _direction : QuakeCombatSystem.CenterOf(_target);
        if ((!HasFlag(OneShot) || _strength == 3) && Now >= _nextHum)
        {
            _nextHum = Now + 1.2f;
            QuakeGame.Sound(Edict, "misc/power.wav", volume, channel: SoundChannel.Voice);
        }
        // The weak bolt ends at the first body, the stronger ones go through.
        TraceResult trace = Api.Trace.Trace(Origin, Vector3.Zero, Vector3.Zero, end,
            _strength == 1 ? MoveFilter.Normal : MoveFilter.NoMonsters, Edict);
        bool lastPulse = _pulses is 3 or 10;
        if (_strength == 1)
            World.Lightning(Origin, trace.EndPos, Edict, 0f, QuakeDeathType.Trap, BeamTime);
        if (_strength == 1 && trace.Ent is { } hit && hit.TakeDamage != DamageMode.No)
            Hurt(hit, Edict, Edict, 10f, QuakeDeathType.Trap);
        if (_strength > 1)
        {
            float damage = _strength == 2 ? HasFlag(OneShot) && !lastPulse ? 0f : 30f : QuakeCombatSystem.LethalDamage;
            World.Lightning(Origin, trace.EndPos, Edict, damage, QuakeDeathType.Trap, BeamTime, pierces: true);
        }
        if (HasFlag(OneShot) && --_pulses <= 0)
            return;
        ThinkAfter(BeamTime, () => PulseStrong(volume));
    }
}

/// <summary><c>trap_spikeshooter</c> and <c>trap_shooter</c>: a hole in the wall that shoots.</summary>
public sealed class ShooterTrap : QuakeTriggerEntity
{
    private const int Super = 1;
    private const int ShootsLaser = 2;
    private const int Lava = 4;
    private const int SuperLavaOrRocket = 8;
    private const int LavaBySkill = 16;
    private const int ShootsFireball = 32;
    private const int Quiet = 256;

    private Vector3 _direction;
    private bool _on;

    /// <summary>Shoots by itself every <c>wait</c> seconds.</summary>
    public bool IsAutomatic { get; init; }

    /// <summary>An automatic one that starts switched off.</summary>
    public bool IsSwitched { get; init; }

    public override void Spawn()
    {
        _direction = QMath.Normalize(TakeMoveDirection());
        if (!IsAutomatic)
            return;
        Wait = Key("wait", 1f);
        _on = !IsSwitched;
        ThinkAfter(Map.GetFloat("nextthink") + Wait, Repeat);
    }

    private void Repeat()
    {
        if (_on)
            Shoot();
        ThinkAfter(Wait, Repeat);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (IsSwitched)
            _on = !_on;
        else if (activator is null || !World.IsHidden(activator))
            Shoot();
    }

    private void Shoot()
    {
        TrapShot kind = Kind();
        string sound = kind switch
        {
            TrapShot.Laser => "enforcer/enfire.wav",
            TrapShot.LavaBall => "misc/spike.wav",
            TrapShot.Rocket => "weapons/sgun1.wav",
            _ => "weapons/spike2.wav",
        };
        if (!HasFlag(Quiet))
            QuakeGame.Sound(Edict, sound, channel: SoundChannel.WeaponAuto);
        World.Projectiles.Fire(kind, Edict, Origin + (kind == TrapShot.Rocket ? _direction * 8f : Vector3.Zero), _direction);
    }

    /// <summary>The second mission pack gave the flags of the first another meaning.</summary>
    private TrapShot Kind()
    {
        if (HasFlag(Super))
            return TrapShot.SuperSpike;
        if (World.IsRogueMap)
        {
            if (HasFlag(SuperLavaOrRocket) || (HasFlag(LavaBySkill) && Game.Skill >= QuakeSkill.Hard))
                return TrapShot.SuperLavaSpike;
            if (HasFlag(Lava))
                return TrapShot.LavaSpike;
            if (HasFlag(ShootsFireball))
                return TrapShot.Fireball;
        }
        if (HasFlag(ShootsLaser))
            return TrapShot.Laser;
        if (HasFlag(Lava))
            return TrapShot.LavaBall;
        return HasFlag(SuperLavaOrRocket) ? TrapShot.Rocket : TrapShot.Spike;
    }
}

/// <summary><c>misc_pinhead</c>: throws hooks on chains at whoever comes near and pulls them apart.</summary>
public sealed class HookTrap : QuakeTriggerEntity
{
    private const float ClawSpeed = 1000f;
    private const float PullSpeed = 500f;

    private float _reach;
    private bool _busy;
    private Entity? _claw;
    private Entity? _victim;
    private Vector3 _grip;

    public bool IsTriggered { get; init; }

    public override void Spawn()
    {
        _reach = Key("ltime", 2f);
        if (!IsTriggered)
            ThinkAfter(QuakeGame.Random(), Look);
    }

    private void Look()
    {
        Use(null);
        ThinkAfter(1f, Look);
    }

    /// <summary>The body this hook pulls at, if any.</summary>
    internal Entity? Victim => _victim;

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (_busy)
            return;
        Entity? prey = World.Closest(Origin, _reach * 100f + 100f, static body => QuakeGame.IsPlayer(body) || QuakeGame.IsMonster(body), Edict);
        if (prey is null)
            return;
        _busy = true;
        Vector3 way = QMath.Normalize(prey.Origin + new Vector3(0f, 0f, 16f) - Origin);
        _claw = World.Projectiles.Launch(Edict, Origin, way * ClawSpeed, "progs/claw.mdl", _reach + 60f, Grip);
        QuakeGame.Sound(Edict, "enviro/pinhead/pinfire.wav", channel: SoundChannel.Voice);
        Entity thrown = _claw;
        After(_reach / 10f, () =>
        {
            if (_claw == thrown && _victim is null)
                Retract();
        });
    }

    private void Grip(Entity claw, Entity other)
    {
        if (other.Solid == Solid.Trigger || other == Edict)
            return;
        claw.Touch = null;
        if (other.TakeDamage == DamageMode.No)
        {
            Game.Particles(SmbParticleKind.Gunshot, claw.Origin);
            QuakeGame.Sound(claw, "enviro/pinhead/pindef.wav", channel: SoundChannel.Item);
            Retract();
            return;
        }
        _victim = other;
        claw.Solid = Solid.Not;
        claw.MoveType = MoveType.Noclip;
        Vector3 grip = claw.Origin + QMath.Normalize(claw.Velocity) * 30f - other.Origin;
        _grip = new Vector3(grip.X * 0.05f, grip.Y * 0.05f, grip.Z * 0.1f + 10f);
        QuakeGame.Sound(claw, "enviro/pinhead/pinhit.wav", channel: SoundChannel.Auto);
        Pull();
    }

    private void Pull()
    {
        if (_claw is null or { IsFreed: true } || _victim is null or { IsFreed: true } || _victim.Health <= 0f)
        {
            LetGo();
            return;
        }
        QuakeGame.Sound(_claw, "enviro/pinhead/pinpull.wav", channel: SoundChannel.Voice);
        Api.Entities.SetOrigin(_claw, _victim.Origin + _grip);
        _claw.Frame = MathF.Min(5f, _claw.Frame + 1f);

        // Several hooks pull at once: the body ends up between them.
        Vector3 sum = _victim.Origin;
        int hooks = 1;
        foreach (HookTrap trap in World.OfType<HookTrap>().Where(trap => trap._victim == _victim))
        {
            sum += trap.Origin;
            hooks++;
        }
        Vector3 goal = sum / hooks + Prandom.Vec() * 10f;
        Vector3 way = goal - _claw.Origin;
        QuakeGame.ClearOnGround(_victim);
        _victim.Velocity = QMath.Normalize(way) * (way.Length() > 20f ? PullSpeed : PullSpeed / 10f);
        _claw.Velocity = _victim.Velocity;

        if (_victim.Health < 5f)
        {
            QuakeGame.Sound(_claw, "enviro/pinhead/pinsuck.wav", channel: SoundChannel.Voice);
            Hurt(_victim, _claw, Edict, 10000f, QuakeDeathType.Trap);
        }
        else if (QuakeGame.Random() < 0.1f)
        {
            if (QuakeGame.Random() < 0.5f)
                QuakeGame.Sound(_claw, "enviro/pinhead/pinrip.wav", 0.5f, channel: SoundChannel.WeaponAuto);
            float damage = Key("dmg", 3f);
            if (damage > 0f)
                Hurt(_victim, _claw, Edict, damage, QuakeDeathType.Trap);
        }
        After(QuakeGame.Random() * 0.5f, Pull);
    }

    private void Retract()
    {
        if (_claw is null or { IsFreed: true })
        {
            LetGo();
            return;
        }
        QuakeGame.Sound(_claw, "enviro/pinhead/pinback.wav", channel: SoundChannel.Body);
        _claw.Solid = Solid.Not;
        _claw.MoveType = MoveType.Noclip;
        Vector3 way = Origin - _claw.Origin;
        _claw.Velocity = QMath.Normalize(way) * PullSpeed;
        After(way.Length() / PullSpeed, LetGo);
    }

    private void LetGo()
    {
        if (_claw is not null)
            World.Projectiles.Remove(_claw);
        _claw = null;
        _victim = null;
        _busy = false;
    }

    protected override void OnRemoved() => LetGo();
}

/// <summary><c>trap_tesla_coil</c> and <c>trap_gods_wrath</c>: lightning at everybody in reach.</summary>
public sealed class TeslaCoil : QuakeTriggerEntity
{
    private const int HitsMonsters = 1;
    private const float ScanTime = 0.25f;
    private const float BeamTime = 0.1f;

    /// <summary>Who is being struck already, by any coil.</summary>
    private readonly HashSet<Entity> _struck = [];

    private bool _on;
    private bool _striking;
    private float _searchUntil;
    private Entity? _activator;

    /// <summary>Strikes once when used, on behalf of whoever used it.</summary>
    public bool IsWrath { get; init; }

    public override void Spawn()
    {
        _on = IsWrath || Map.GetFloat("state") != 0f;
        if (!IsWrath)
            ThinkAfter(QuakeGame.Random(), Scan);
    }

    private float Reach => Key("distance", 600f);

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (!IsWrath)
        {
            _on = !_on;
            return;
        }
        if (_striking || Edict.NextThink > Now)
            return;
        _activator = activator;
        _searchUntil = Now + Key("delay", 5f);
        Scan();
    }

    private List<Entity> Victims()
    {
        int most = Map.GetInt("count") is > 0 and var count ? count : 1;
        return [.. World.Near(Origin, Reach, body => body.Health > 0f && (body.Flags & EntFlags.NoTarget) == 0
                && (QuakeGame.IsPlayer(body) || (HasFlag(HitsMonsters) && QuakeGame.IsMonster(body)))
                && body != _activator && !World.IsStruckByCoil(body), Edict)
            .Take(most)];
    }

    private void Scan()
    {
        if (_on && Victims().Count > 0)
        {
            float wait = IsWrath ? 0f : Key("wait", 2f);
            if (wait > 0f)
                Play("misc/tesla.wav");
            _striking = true;
            ThinkAfter(wait, StrikeAll);
            return;
        }
        if (!IsWrath || Now < _searchUntil)
            ThinkAfter(ScanTime, Scan);
    }

    private void StrikeAll()
    {
        float duration = Map.GetFloat("duration") is > 0f and var own ? own : IsWrath ? 1f : 9999f;
        foreach (Entity victim in Victims())
        {
            QuakeGame.Sound(Edict, "hipweap/mjolhit.wav", channel: SoundChannel.Auto);
            _struck.Add(victim);
            Strike(victim, Now + duration);
        }
        Rest();
    }

    private void Strike(Entity victim, float until)
    {
        TraceResult trace = Api.Trace.Trace(Origin, Vector3.Zero, Vector3.Zero, victim.Origin, MoveFilter.NoMonsters, Edict);
        if (Now > until || victim.IsFreed || victim.Health <= 0f || trace.Fraction < 1f
            || Vector3.Distance(Origin, victim.Origin) > Reach + 10f)
        {
            _struck.Remove(victim);
            return;
        }
        float damage = Key("dmg", 2f + 5f * (int)Game.Skill);
        World.Lightning(Origin, victim.Origin, Edict, damage, IsWrath ? QuakeDeathType.Wrath : QuakeDeathType.Trap, BeamTime,
            attacker: _activator, ignore: _activator);
        After(BeamTime, () => Strike(victim, until));
    }

    /// <summary>Waits until all bolts have ended.</summary>
    private void Rest()
    {
        if (_struck.Count > 0)
        {
            ThinkAfter(ScanTime, Rest);
            return;
        }
        _striking = false;
        if (!IsWrath)
            ThinkAfter(1.3f, Scan);
    }

    internal bool Strikes(Entity body) => _struck.Contains(body);
}

/// <summary><c>trapbar</c>: a spinning bar with blades.</summary>
public sealed class SpinningBlades : QuakeTriggerEntity
{
    private const int Frames = 6;

    private float _nextHurt;

    public override void Spawn()
    {
        SetModel("progs/trapbar.mdl");
        SetUpBox(new Vector3(-100f, -34f, -34f), new Vector3(100f, 34f, 34f), Solid.BBox);
        SetDamageable(5000f);
        ThinkAfter(0.1f, Spin);
        After(0.2f, Drip);
    }

    private void Spin()
    {
        Edict.Frame = (Edict.Frame + 1f) % Frames;
        if (Edict.Frame == 0f)
            QuakeGame.Sound(Edict, QuakeGame.Random() < 0.2f ? "enviro/physics/trspin1.wav" : "enviro/physics/trspin2.wav", channel: SoundChannel.Auto);
        ThinkAfter(0.1f, Spin);
    }

    private void Drip()
    {
        QuakeGame.Sound(Edict, QuakeGame.Random() < 0.5f ? "enviro/physics/spill2.wav" : "enviro/physics/spill1.wav", channel: SoundChannel.Auto);
        World.Debris.Throw("progs/zom_gib.mdl", Origin, new Vector3(0f, 0f, 250f + 50f * QuakeGame.Random()), 1f,
            new Vector3(3000f, 1000f, 2000f), solid: Solid.Not);
        After(0.2f, Drip);
    }

    public override void Touch(Entity other)
    {
        if (Now < _nextHurt)
            return;
        _nextHurt = Now + 0.1f;
        QuakeGame.Sound(Edict, QuakeGame.Random() < 0.5f ? "enviro/physics/pour.wav" : "enviro/physics/trkild.wav", channel: SoundChannel.Auto);
        QuakeGame.Sound(Edict, "enviro/physics/trcut.wav", channel: SoundChannel.Auto);
        Hurt(other, Edict, Edict, 200f + 100f * QuakeGame.Random(), QuakeDeathType.Trap);
    }

    public override void Damaged(Entity? inflictor, Entity? attacker, float damage, string deathType)
    {
        // Only a single enormous hit breaks it.
        Edict.Health = 5000f;
        base.Damaged(inflictor, attacker, damage, deathType);
    }

    protected override void Killed(Entity? inflictor, Entity? attacker, string deathType)
    {
        QuakeGame.Sound(Edict, "enviro/physics/trstop.wav", channel: SoundChannel.Auto);
        for (int i = 0; i < 9; i++)
            World.Debris.Throw("progs/spidgib.mdl", Origin, Debris.BurstVelocity(40f), 10f, Debris.RandomSpin(600f));
        Game.Combat.Explode(Origin, Edict);
        Remove();
    }
}

/// <summary><c>trap_spike_mine</c>: a floating ball of spikes that hunts players and explodes.</summary>
public sealed class SpikeMine : QuakeTriggerEntity
{
    private const float Sight = 2000f;
    private const float Damage = 110f;

    private Entity? _prey;
    private float _nextSearch;
    private bool _exploded;

    public override void Spawn()
    {
        if (Game.Deathmatch)
        {
            Remove();
            return;
        }
        SetModel("progs/spikmine.mdl");
        SetUpBox(new Vector3(-16f), new Vector3(16f), Solid.BBox);
        Edict.MoveType = MoveType.FlyMissile;
        Edict.AVelocity = new Vector3(-50f, 100f, 150f);
        Edict.Flags |= EntFlags.Monster;
        SetDamageable(Game.Skill <= QuakeSkill.Normal ? 200f : 400f);
        Game.MonstersTotal++;
        ThinkAfter(0.3f, Hunt);
    }

    private void Hunt()
    {
        Edict.Frame = (Edict.Frame + 1f) % 9f;
        ThinkAfter(0.2f, Hunt);
        if (Now >= _nextSearch)
        {
            _nextSearch = Now + 1.3f;
            _prey = World.Closest(Origin, Sight, body => IsActor(body) && (body.Flags & EntFlags.NoTarget) == 0, Edict);
            if (_prey is not null)
                Play("hipitems/spikmine.wav");
        }
        if (_prey is null or { IsFreed: true })
        {
            Edict.Velocity = Vector3.Zero;
            return;
        }
        Vector3 way = QMath.Normalize(_prey.Origin + new Vector3(0f, 0f, 10f) - Origin);
        // It creeps up from the front and rushes from behind.
        bool seen = Vector3.Dot(QMath.Forward(Edict.Angles), way) > 0.3f;
        Edict.Velocity = way * ((int)Game.Skill * 50f + (seen ? 50f : 150f));
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (activator is not null && IsActor(activator))
            _prey = activator;
    }

    public override void Touch(Entity other)
    {
        if (other.Solid == Solid.Trigger || World.Of(other) is SpikeMine || other.MoveType is MoveType.Bounce or MoveType.FlyMissile)
            return;
        Explode(other);
    }

    protected override void Killed(Entity? inflictor, Entity? attacker, string deathType) => Explode(attacker);

    private void Explode(Entity? activator)
    {
        if (_exploded)
            return;
        _exploded = true;
        Edict.TakeDamage = DamageMode.No;
        Game.MonstersKilled++;
        Game.Combat.SplashDamage(Edict, Edict, Damage, Edict, QuakeDeathType.Trap);
        Game.Combat.Explode(Origin, Edict);
        FireTargets(activator);
        Remove();
    }
}

/// <summary><c>buzzsaw</c>: a flying saw blade.</summary>
public sealed class BuzzSaw : QuakeTriggerEntity
{
    private const float Step = 0.1f;

    private Entity? _corner;
    private float _nextHum;
    private float _nextCut;
    private bool _running;

    public override void Spawn()
    {
        SetModel("progs/buzzsaw.mdl");
        bool alongX = MathF.Abs(MathF.Sin(Edict.Angles.Y * (MathF.PI / 180f))) < 0.5f;
        Vector3 size = alongX ? new Vector3(18f, 0f, 18f) : new Vector3(0f, 18f, 18f);
        SetUpBox(-size, size);
        Edict.MoveType = MoveType.Fly;
        _nextHum = Now + QuakeGame.Random() * 2f;
        if (!HasTargetName)
            ThinkAfter(0.2f, () => Use(null));
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (_running)
            return;
        _running = true;
        _corner = World.FirstUnlocked(Targets);
        Run();
    }

    private void Run()
    {
        if (_nextHum < Now)
        {
            _nextHum = Now + 1f;
            Play("buzz/buzz1.wav", 0.2f);
        }
        Edict.AVelocity = new Vector3(600f, 0f, 0f);
        Edict.Frame = 1f - Edict.Frame;
        float speed = Key("speed", 10f) * 10f;
        if (_corner is not null && Vector3.Distance(_corner.Origin, Origin) <= MathF.Max(8f, speed * Step))
        {
            QuakeTriggerEntity? corner = World.Of(_corner);
            _corner = corner is null ? null : World.FirstUnlocked(corner.Targets);
        }
        Edict.Velocity = _corner is null ? Vector3.Zero : QMath.Normalize(_corner.Origin - Origin) * speed;
        ThinkAfter(Step, Run);
    }

    public override void Touch(Entity other)
    {
        if (!_running || !(QuakeGame.IsPlayer(other) || QuakeGame.IsMonster(other)))
            return;
        if (_nextCut < Now)
        {
            _nextCut = Now + 2f;
            QuakeGame.Sound(Edict, "buzz/buzz.wav", channel: SoundChannel.WeaponAuto);
        }
        Hurt(other, Edict, Edict, Key("currentammo", 10f), QuakeDeathType.Trap);
        Vector3 way = _corner is null ? Vector3.Zero : QMath.Normalize(_corner.Origin - Origin) * 200f;
        Game.Particles(SmbParticleKind.Gib, Origin);
        other.Velocity = way with { Z = 200f };
        QuakeGame.ClearOnGround(other);
    }
}

/// <summary><c>trap_gravity_well</c>: draws in everybody who sees it, and kills who reaches it.</summary>
public sealed class GravityWell : QuakeTriggerEntity
{
    private const int PullsMonsters = 1;
    private const int UnderWater = 2;
    private const float Step = 0.1f;

    private float _nextHurt;

    public override void Spawn()
    {
        SetUpBox(new Vector3(-16f), new Vector3(16f));
        ThinkAfter(Step, Pull);
    }

    private void Pull()
    {
        int most = Map.GetInt("count") is > 0 and var count ? count : 1;
        IEnumerable<Entity> bodies = World.Near(Origin, Key("distance", 600f), body => body.Health > 0f
            && (body.Flags & EntFlags.NoTarget) == 0
            && (QuakeGame.IsPlayer(body) || (HasFlag(PullsMonsters) && QuakeGame.IsMonster(body))), Edict);
        foreach (Entity body in bodies.Take(most))
        {
            float speed = Key("speed", 210f);
            if (HasFlag(UnderWater) && Game.Players.Find(body)?.HasPowerup(QuakePowerups.Wetsuit, Now) == true)
                speed *= 0.6f;
            body.Velocity += QMath.Normalize(Origin - body.Origin) * speed;
        }
        ThinkAfter(Step, Pull);
    }

    public override void Touch(Entity other)
    {
        if (Now < _nextHurt || other.TakeDamage == DamageMode.No)
            return;
        _nextHurt = Now + 0.2f;
        Hurt(other, Edict, Edict, Key("dmg", 10000f), QuakeDeathType.Trap);
    }
}
