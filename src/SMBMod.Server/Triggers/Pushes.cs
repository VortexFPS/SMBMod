using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary><c>trigger_push</c>: wind that carries players, monsters and grenades.</summary>
public sealed class PushTrigger : QuakeTriggerEntity
{
    private const int Once = 1;
    private const int Adds = 2;
    private const int StartsOff = 4;
    private const int Tunnel = 8;
    private const int RogueStartsOn = 4;
    private const float Power = 10f;
    private const float DodgeballPower = 4f;
    private const float AddInterval = 0.05f;
    private const float WindInterval = 1.5f;

    private readonly Dictionary<Entity, float> _nextWind = [];
    private Vector3 _direction;
    private float _addTime;
    private float _limit;
    private bool _adds;
    private bool _active = true;
    private string _wind = "";

    public override void Spawn()
    {
        SetUpVolume();
        _direction = TakeMoveDirection();
        Speed = Key("speed", 1000f);
        _limit = Map.GetFloat("speed2");
        _wind = Key("noise", "ambience/windfly.wav");
        _adds = HasFlag(Adds);
        if (World.IsRogueMap)
        {
            _active = !_adds || HasFlag(RogueStartsOn);
            _adds = false;
        }
        else
        {
            _active = !HasFlag(StartsOff);
        }
        PredictOnClients();
    }

    public override void MapStarted()
    {
        if (World.IsRogueMap || QuakeTriggerWorld.FirstNamed(Targets[0]) is not { } goal)
            return;
        _direction = QMath.Normalize(goal.Origin - Middle);
        PredictOnClients();
    }

    /// <summary>
    /// Clients foresee a plain push from <see cref="Entity.MoveDir"/>. The other kinds need another name, so that
    /// clients leave them to the server.
    /// </summary>
    private void PredictOnClients()
    {
        Edict.ClassName = _adds || HasFlag(Tunnel) ? "trigger_push_unpredicted" : "trigger_push";
        Edict.MoveDir = _direction * Speed * (Game.WorldType == QuakeWorldType.Dodgeball ? DodgeballPower : Power);
        Edict.Active = _active ? MapMover.ActiveActive : MapMover.ActiveNot;
    }

    private Vector3 Middle => (Edict.AbsMin + Edict.AbsMax) * 0.5f;

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        _active = !_active;
        PredictOnClients();
    }

    public override void Touch(Entity other)
    {
        if (Locked || !_active || other.MoveType is MoveType.Noclip or MoveType.None or MoveType.Push)
            return;
        bool isGrenade = other.MoveType is MoveType.Bounce or MoveType.Toss && other.ClassName.Contains("grenade", StringComparison.OrdinalIgnoreCase);
        if ((!QuakeGame.IsAlive(other) && !isGrenade) || World.Sheltered.Contains(other))
            return;
        if (_adds)
        {
            if (Now != _addTime && Now < _addTime + AddInterval)
                return;
            _addTime = Now;
            float missing = _limit > 0f ? _limit - Vector3.Dot(other.Velocity, _direction) : Speed;
            if (missing > 0f)
                other.Velocity += MathF.Min(missing, Speed) * _direction;
        }
        else
        {
            other.Velocity = Edict.MoveDir;
        }

        if (QuakeGame.IsPlayer(other))
        {
            if (_nextWind.GetValueOrDefault(other) < Now)
            {
                _nextWind[other] = Now + WindInterval;
                QuakeGame.Sound(other, _wind);
            }
            if (HasFlag(Tunnel))
            {
                Vector3 inward = Middle - other.Origin;
                inward -= _direction * Vector3.Dot(inward, _direction);
                other.Velocity += inward * Speed * 0.1f;
            }
        }
        QuakeGame.ClearOnGround(other);
        if (HasFlag(Once))
            Remove();
    }
}

/// <summary><c>trigger_monsterjump</c>: makes walking monsters jump in its direction.</summary>
public sealed class MonsterJump : QuakeTriggerEntity
{
    private const int NoLarge = 1;
    private const int NoSmall = 2;
    private const int OnlyFront = 16;
    private const int OnlyBelow = 32;
    private const int AddsSpeed = 64;
    private const float LargeSize = 24f;

    private Vector3 _direction;
    private float _height;
    private float _front;
    private float _touchTime;
    private int _uses;
    private string _include = "";
    private string _exclude = "";

    public override void Spawn()
    {
        SetUpVolume();
        _direction = TakeMoveDirection();
        Speed = Key("speed", 200f);
        _height = Key("height", 200f);
        _front = Key("distance", 0.5f);
        _uses = Map.GetInt("cnt");
        _include = Map.GetString("include");
        _exclude = Map.GetString("exclude");
    }

    public override void Touch(Entity other)
    {
        if (Locked || !QuakeGame.IsMonster(other) || !QuakeGame.IsAlive(other) || (other.Flags & (EntFlags.Fly | EntFlags.Swim)) != 0
            || (Now != _touchTime && Now < _touchTime + MathF.Max(0f, Wait)) || !Wants(other))
            return;
        _touchTime = Now;
        bool adds = HasFlag(AddsSpeed), grounded = QuakeGame.OnGround(other);
        Vector3 push = new(_direction.X * Speed, _direction.Y * Speed, 0f);
        other.Velocity = adds ? other.Velocity + push : push with { Z = other.Velocity.Z };
        if (!grounded && !adds)
            return;
        QuakeGame.ClearOnGround(other);
        other.Velocity = other.Velocity with { Z = _height };
        if (Wait == Forever || (_uses > 0 && --_uses == 0))
        {
            IgnoreTouch();
            After(0.1f, Remove);
        }
    }

    private bool Wants(Entity monster)
    {
        if (_include.Length == 0 || (monster.ClassName != _include && monster.TargetName != _include))
        {
            bool large = monster.Maxs.X >= LargeSize;
            if (HasFlag(large ? NoLarge : NoSmall))
                return false;
            if (_exclude.Length > 0 && (monster.ClassName == _exclude || monster.TargetName == _exclude))
                return false;
        }
        if (HasFlag(OnlyBelow) && (monster.Enemy is not { } prey || prey.AbsMin.Z > monster.AbsMin.Z - 16f))
            return false;
        if (!HasFlag(OnlyFront))
            return true;
        return monster.Enemy is { } enemy
            && Vector3.Dot(QMath.Normalize((enemy.Origin - monster.Origin) with { Z = 0f }), _direction) >= _front;
    }
}

/// <summary><c>trigger_waterfall</c>: pushes players with some turbulence.</summary>
public sealed class Waterfall : QuakeTriggerEntity
{
    private Vector3 _push;
    private float _turbulence;

    public override void Spawn()
    {
        SetUpVolume();
        _push = TakeMoveDirection() * Key("speed", 50f);
        _turbulence = Key("count", 100f);
    }

    public override void Touch(Entity other)
    {
        if (Locked || !QuakeGame.IsPlayer(other))
            return;
        other.Velocity += _push + new Vector3(QuakeGame.Random() - 0.5f, QuakeGame.Random() - 0.5f, 0f) * _turbulence;
    }
}

/// <summary><c>trigger_setgravity</c>: changes the gravity of the players that walk through.</summary>
public sealed class GravityTrigger : QuakeTriggerEntity
{
    private float _gravity;

    public override void Spawn()
    {
        SetUpVolume();
        // The original game counts in percent, moved by one so that 0 can stand for "normal".
        _gravity = Map.GetFloat("gravity") is not 0f and var percent ? (percent - 1f) / 100f : 1f;
    }

    public override void Touch(Entity other)
    {
        if (Locked || !QuakeGame.IsPlayer(other))
            return;
        // The host takes 0 for the usual gravity.
        other.Gravity = _gravity == 0f ? 0.0001f : _gravity;
    }
}

/// <summary>
/// <c>trigger_shelter_portal</c>: the door between wind and shelter. On one side of it <c>trigger_push</c> moves
/// people, on the other it does not.
/// </summary>
public sealed class ShelterPortal : QuakeTriggerEntity
{
    private const int Flipped = 1;

    private Vector3 _normal;

    public override void Spawn()
    {
        SetUpVolume();
        Vector3 size = Edict.Size;
        _normal = size.Z <= MathF.Min(size.X, size.Y) ? Vector3.UnitZ : size.X < size.Y ? Vector3.UnitX : Vector3.UnitY;
        if (HasFlag(Flipped))
            _normal = -_normal;
    }

    public override void Touch(Entity other)
    {
        if (Vector3.Dot(other.Origin - (Edict.AbsMin + Edict.AbsMax) * 0.5f, _normal) >= 0f)
            World.Sheltered.Add(other);
        else
            World.Sheltered.Remove(other);
    }
}

/// <summary>
/// <c>trigger_ladder</c>: brushes to climb. The host has ladders, whose movement its clients foresee; this only
/// hands the brushes over.
/// </summary>
public sealed class Ladder : QuakeTriggerEntity
{
    private const string HostLadder = "func_ladder";

    public override void Spawn()
    {
        Edict.Model = Map.GetString("model");
        if (SpawnFuncs.TrySpawn(HostLadder, Edict))
            return;
        World.Warn("The host has no ladders.");
        Remove();
    }
}
