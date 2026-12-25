using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary>What a JumpsDoneWell item improves for good.</summary>
public enum JumpRunPrize : byte
{
    Heart,
    Feather,
    Sword,
}

/// <summary><c>item_heart</c>, <c>item_feather</c> and <c>item_sword</c>: each player can take each of them once.</summary>
public sealed class JumpRunItem : QuakeTriggerEntity
{
    private readonly HashSet<Entity> _taken = [];

    public JumpRunPrize Kind { get; init; }

    public override void Spawn()
    {
        if (Game.Mode != QuakeGameMode.JumpsDoneWell)
        {
            Remove();
            return;
        }
        SetModel(Kind switch
        {
            JumpRunPrize.Heart => "models/heart.iqm",
            JumpRunPrize.Feather => "models/feather.iqm",
            _ => "models/sword.iqm",
        });
        Edict.ModelScale = 3f;
        Edict.AVelocity = new Vector3(0f, 90f, 0f);
        SetUpBox(new Vector3(-20f, -20f, 0f), new Vector3(20f, 20f, 48f));
    }

    public override void Touch(Entity other)
    {
        if (!QuakeGame.IsPlayer(other) || !QuakeGame.IsAlive(other) || !_taken.Add(other))
            return;
        JumpRunState run = Game.Players.Of(other).JumpRun;
        switch (Kind)
        {
            case JumpRunPrize.Heart:
                run.MaxHealth++;
                other.MaxHealth = run.MaxHealth;
                other.Health = run.MaxHealth;
                Game.CenterPrint(other, "You found a heart!\nYou can take one more hit", SmbCenterPrintStyle.Objective);
                break;
            case JumpRunPrize.Feather:
                run.MaxJumps++;
                Game.CenterPrint(other, "You found a feather!\nYou can jump once more in the air", SmbCenterPrintStyle.Objective);
                break;
            case JumpRunPrize.Sword:
                run.SwordPower++;
                Game.CenterPrint(other, "You found a sword!", SmbCenterPrintStyle.Objective);
                break;
        }
        QuakeGame.Sound(other, "sword_pickup.wav");
        Game.Particles(SmbParticleKind.Spark, Origin + new Vector3(0f, 0f, 24f), 20);
    }
}

/// <summary><c>misc_checkpoint</c>: players come back here when they die.</summary>
public sealed class JumpRunCheckpoint : QuakeTriggerEntity
{
    public override void Spawn()
    {
        SetModel("models/checkpoint.iqm");
        SetUpBox(new Vector3(-32f, -32f, 0f), new Vector3(32f, 32f, 48f));
    }

    public override void Touch(Entity other)
    {
        if (QuakeGame.IsPlayer(other) && QuakeGame.IsAlive(other))
            JumpRunMovement.ReachCheckpoint(Game, Game.Players.Of(other), Edict, Now);
    }
}

/// <summary>
/// <c>misc_bamboo</c> and <c>misc_vine</c>: plants that block the way until a sword cuts them; vines only give way
/// to a spinning sword. They grow back.
/// </summary>
public sealed class JumpRunPlant : QuakeTriggerEntity
{
    private const float GrowTime = 20f;

    public bool IsVine { get; init; }

    public override void Spawn()
    {
        if (Game.Mode != QuakeGameMode.JumpsDoneWell)
        {
            Remove();
            return;
        }
        if (IsVine)
            Edict.Angles = new Vector3(0f, QuakeGame.Random() * 360f, 0f);
        Grow();
    }

    private void Grow()
    {
        Edict.Effects &= ~EffectFlags.NoDraw;
        Edict.Frame = 0f;
        if (IsVine)
        {
            SetModel("models/vine.iqm");
            SetUpBox(new Vector3(-32f, -32f, 0f), new Vector3(32f, 32f, 128f), Solid.BBox);
        }
        else
        {
            SetModel("models/bamboo2.iqm");
            SetUpBox(new Vector3(-32f, -32f, -100f), new Vector3(32f, 32f, 225f), Solid.BBox);
        }
        SetDamageable(30f);
    }

    public override void Damaged(Entity? inflictor, Entity? attacker, float damage, string deathType)
    {
        if (!IsVine)
        {
            Edict.Frame = 0f;
            ThinkAfter(0.01f, () => Edict.Frame = 1f);
            base.Damaged(inflictor, attacker, damage, deathType);
        }
        else if (QuakeGame.IsPlayer(attacker) && Game.Players.Of(attacker!).JumpRun.Spinning)
        {
            Killed(inflictor, attacker, deathType);
        }
    }

    protected override void Killed(Entity? inflictor, Entity? attacker, string deathType)
    {
        Edict.TakeDamage = DamageMode.No;
        Edict.Solid = Solid.Not;
        if (IsVine)
        {
            SetModel("models/vine_broken.iqm");
            QuakeGame.Sound(Edict, "sword2.wav", 0.7f);
            ThinkAfter(GrowTime, Grow);
            return;
        }
        Edict.Frame = 2f;
        ThinkAfter(0.4f, () =>
        {
            Edict.Effects |= EffectFlags.NoDraw;
            QuakeGame.Sound(Edict, "sword2.wav", 0.7f);
            Game.Particles(SmbParticleKind.Smoke, Origin + new Vector3(0f, 0f, 32f), 10);
            ThinkAfter(GrowTime, Grow);
        });
    }
}

/// <summary>
/// <c>monster_shroom</c>: a mushroom that wanders about, runs after players it sees and headbutts them. A jump on
/// its head hurts it, unless it is the spiky kind (<c>variant</c> 1).
/// </summary>
public sealed class Shroom : QuakeTriggerEntity
{
    private const float ThinkTime = 0.1f;
    private const float TurnSpeed = 10f;
    private const float SightRange = 500f;
    private const float ReturnTime = 20f;
    private const float StepHeight = 18f;
    private const float HurtTime = 0.8f;

    private enum Mood : byte
    {
        Standing,
        Moving,
        Chasing,
        Attacking,
    }

    private Vector3 _home;
    private bool _isSpiky;
    private Mood _mood;
    private float _idealYaw;
    private Entity? _enemy;
    private float _lastSeen;
    private float _attackStart;
    private bool _hasStruck;
    private float _hurtAt = float.NegativeInfinity;

    public override void Spawn()
    {
        if (Game.Mode != QuakeGameMode.JumpsDoneWell)
        {
            Remove();
            return;
        }
        _home = Origin;
        _isSpiky = Map.GetInt("variant") == 1;
        Edict.ViewOfs = new Vector3(0f, 0f, 20f);
        Appear();
    }

    private void Appear()
    {
        _mood = Mood.Standing;
        _enemy = null;
        _hurtAt = float.NegativeInfinity;
        Edict.Effects &= ~EffectFlags.NoDraw;
        SetModel(_isSpiky ? "models/mushroom2.iqm" : "models/mushroom.iqm");
        SetUpBox(new Vector3(-20f, -20f, 0f), new Vector3(20f, 20f, 48f), Solid.BBox);
        Edict.MoveType = MoveType.Step;
        SetDamageable(_isSpiky ? 50f : 30f);
        ThinkAfter(QuakeGame.Random() * 0.5f, Act);
    }

    private void Act()
    {
        ThinkAfter(ThinkTime, Act);
        if (Now - _hurtAt < HurtTime)
        {
            Edict.Frame = 3f;
            return;
        }
        switch (_mood)
        {
            case Mood.Standing:
                Edict.Frame = 0f;
                Turn();
                Wander(Mood.Moving);
                break;
            case Mood.Moving:
                Edict.Frame = 1f;
                Turn();
                Turn();
                Walk(_idealYaw, 5f);
                Wander(Mood.Standing);
                break;
            case Mood.Chasing:
                Edict.Frame = 1f;
                Chase();
                break;
            case Mood.Attacking:
                Edict.Frame = 2f;
                Attack();
                break;
        }
    }

    private void Wander(Mood next)
    {
        if (QuakeGame.Random() > 0.9f)
        {
            _mood = next;
            _idealYaw = QuakeGame.Random() * 360f;
        }
        if (LookForPlayer() is { } player)
        {
            _mood = Mood.Chasing;
            _enemy = player;
            _lastSeen = Now;
        }
    }

    private Entity? LookForPlayer()
    {
        Vector3 forward = QMath.Forward(Edict.Angles);
        foreach (Entity player in Game.ActivePlayers)
        {
            Vector3 way = player.Origin - Origin;
            if (!QuakeGame.IsAlive(player) || way.LengthSquared() >= SightRange * SightRange
                || Vector3.Dot(forward, QMath.Normalize(way)) < 0.5f || World.IsHidden(player))
                continue;
            if (Api.Trace.Trace(Origin + Edict.ViewOfs, Vector3.Zero, Vector3.Zero, player.Origin, MoveFilter.NoMonsters, Edict).Fraction >= 1f)
                return player;
        }
        return null;
    }

    private bool HasEnemy => _enemy is { IsFreed: false } && QuakeGame.IsAlive(_enemy);

    private void LoseEnemy()
    {
        _enemy = null;
        _mood = Mood.Standing;
    }

    private void Chase()
    {
        if (LookForPlayer() is not null)
            _lastSeen = Now;
        if (!HasEnemy || Now - _lastSeen > 3f)
        {
            LoseEnemy();
            return;
        }
        Vector3 way = _enemy!.Origin - Origin;
        _idealYaw = QMath.VecToAngles(way).Y;
        Turn();
        // Around small obstacles it goes at an angle.
        _ = Walk(_idealYaw, 10f) || Walk(_idealYaw + 45f, 10f) || Walk(_idealYaw - 45f, 10f);
        if ((_enemy.Origin - Origin).Length() < 60f)
        {
            _mood = Mood.Attacking;
            _attackStart = Now;
            _hasStruck = false;
        }
    }

    private void Attack()
    {
        if (!HasEnemy)
        {
            LoseEnemy();
            return;
        }
        Vector3 way = _enemy!.Origin - Origin;
        _idealYaw = QMath.VecToAngles(way).Y;
        Turn();
        if (!_hasStruck && Now - _attackStart > 0.6f)
        {
            _hasStruck = true;
            if (way.Length() < 65f)
            {
                Hurt(_enemy, Edict, Edict, 1f, QuakeDeathType.Generic);
                Game.Players.Of(_enemy).JumpRun.NoControlUntil = Now + 0.35f;
                _enemy.Velocity = QMath.Normalize(way) * 200f + new Vector3(0f, 0f, 200f);
                QuakeGame.ClearOnGround(_enemy);
            }
        }
        if (Now - _attackStart > 1f)
            _mood = Mood.Chasing;
    }

    private void Turn()
    {
        float difference = MathF.IEEERemainder(_idealYaw - Edict.Angles.Y, 360f);
        Edict.Angles = Edict.Angles with { Y = Edict.Angles.Y + Math.Clamp(difference, -TurnSpeed, TurnSpeed) };
    }

    /// <summary>One step over the ground, up and down stairs but not over an edge.</summary>
    private bool Walk(float yaw, float distance)
    {
        if (!QuakeGame.OnGround(Edict))
            return false;
        Vector3 up = new(0f, 0f, StepHeight);
        Vector3 to = Origin + QMath.Forward(new Vector3(0f, yaw, 0f)) * distance;
        TraceResult trace = Api.Trace.Trace(to + up, Edict.Mins, Edict.Maxs, to - up, MoveFilter.Normal, Edict);
        if (trace.StartSolid || trace.AllSolid || trace.Fraction >= 1f)
            return false;
        SetOrigin(trace.EndPos);
        return true;
    }

    public override void Touch(Entity other)
    {
        if (!QuakeGame.IsPlayer(other) || !QuakeGame.IsAlive(other) || Edict.Solid == Solid.Not)
            return;
        bool fromAbove = other.Origin.Z > Origin.Z + Edict.Maxs.Z * 0.66f;
        if (!_isSpiky && !fromAbove)
            return;
        Game.Players.Of(other).JumpRun.NoControlUntil = Now + 0.25f;
        other.Velocity = Prandom.Vec() * 100f + new Vector3(0f, 0f, 250f);
        QuakeGame.ClearOnGround(other);
        Api.Entities.SetOrigin(other, other.Origin + new Vector3(0f, 0f, 2f));
        if (_isSpiky)
            Hurt(other, Edict, Edict, 1f, QuakeDeathType.Generic);
        else
            Hurt(Edict, other, other, 5f, QuakeDeathType.Generic);
    }

    public override void Damaged(Entity? inflictor, Entity? attacker, float damage, string deathType)
    {
        Edict.Frame = 0f;
        _hurtAt = Now;
        base.Damaged(inflictor, attacker, damage, deathType);
    }

    protected override void Killed(Entity? inflictor, Entity? attacker, string deathType)
    {
        Edict.TakeDamage = DamageMode.No;
        Edict.Solid = Solid.Not;
        Edict.MoveType = MoveType.None;
        Edict.Velocity = Vector3.Zero;
        Edict.Frame = 0f;
        ThinkAfter(0.05f, () =>
        {
            Edict.Frame = 3f;
            ThinkAfter(0.4f, Vanish);
        });
    }

    private void Vanish()
    {
        QuakeGame.Sound(Edict, "sword2.wav", 0.7f);
        Game.Particles(SmbParticleKind.Smoke, Origin + new Vector3(0f, 0f, 32f), 10);
        Edict.Effects |= EffectFlags.NoDraw;
        SetOrigin(_home);
        ThinkAfter(ReturnTime, Appear);
    }
}
