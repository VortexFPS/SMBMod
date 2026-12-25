using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary><c>func_wall</c>: brushes that can switch their texture or come and go.</summary>
public class Wall : QuakeTriggerEntity
{
    private const int NotSolid = 1;
    private const int TogglesVisibility = 2;
    private const int StartsHidden = 4;
    private const float MessagePause = 2f;

    private float _nextMessage;
    private float _nextFlip;
    private bool _usedUp;

    public bool IsHidden { get; private set; }

    protected virtual bool IsSolid => !HasFlag(NotSolid);

    protected virtual bool ComesAndGoes => HasFlag(TogglesVisibility | StartsHidden);

    protected virtual bool HiddenAtStart => HasFlag(StartsHidden);

    public override void Spawn()
    {
        Edict.Angles = Vector3.Zero;
        SetUpMover();
        if (!IsSolid)
            Edict.Solid = Solid.Not;
        Show(!HiddenAtStart);
    }

    protected void Show(bool visible)
    {
        IsHidden = !visible;
        if (visible)
            Edict.Effects &= ~EffectFlags.NoDraw;
        else
            Edict.Effects |= EffectFlags.NoDraw;
        Edict.Solid = visible && IsSolid ? Solid.Bsp : Solid.Not;
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (_usedUp)
            return;
        if (Wait > 0f)
        {
            // Goes back by itself; further uses only make it wait longer.
            if (_nextFlip <= Now)
                Flip();
            _nextFlip = Now + Wait;
            ThinkAfter(Wait, Flip);
            return;
        }
        _usedUp = Wait == Forever;
        Flip();
    }

    private void Flip()
    {
        Play(Map.GetString("noise"));
        if (ComesAndGoes)
            Show(IsHidden);
        else
            Edict.Frame = 1f - Edict.Frame;
    }

    public override void Touch(Entity other)
    {
        if (Message.Length == 0 || Now < _nextMessage || !QuakeGame.IsPlayer(other))
            return;
        _nextMessage = Now + MessagePause;
        World.Tell(other, Message, Key("noise2", "misc/quake_talk.wav"));
    }
}

/// <summary><c>func_illusionary</c>: looks solid and is not.</summary>
public sealed class IllusionaryWall : QuakeTriggerEntity
{
    public override void Spawn()
    {
        Edict.Angles = Vector3.Zero;
        SetShape(Solid.Not, MoveType.None);
    }
}

/// <summary>
/// <c>func_episodegate</c> closes an episode that is finished; <c>func_bossgate</c> stands until all runes are found.
/// </summary>
public sealed class RuneGate : Wall
{
    private const int Inverse = 64;

    /// <summary>The gate goes away with the runes instead of appearing with them.</summary>
    public bool OpensWithRunes { get; init; }

    protected override bool IsSolid => true;

    protected override bool ComesAndGoes => false;

    protected override bool HiddenAtStart => false;

    public override void Spawn()
    {
        QuakeRunes needed = (QuakeRunes)SpawnFlags & QuakeRunes.AllClassic;
        bool stands;
        if (OpensWithRunes)
        {
            if (needed == QuakeRunes.None)
                needed = QuakeRunes.AllClassic;
            stands = (World.RunesFound & needed) != needed;
            if (HasFlag(Inverse))
                stands = !stands;
        }
        else
        {
            stands = (World.RunesFound & needed) != QuakeRunes.None;
        }
        if (!stands)
        {
            Remove();
            return;
        }
        base.Spawn();
        if (OpensWithRunes && HasTargets)
            ThinkAfter(0.2f, () => FireTargets(null));
    }
}

/// <summary><c>func_togglewall</c>: an invisible barrier that can be switched, and may hurt.</summary>
public sealed class ToggleWall : QuakeTriggerEntity
{
    private const int StartsOff = 1;
    private const float HurtPause = 0.5f;

    private float _nextHurt;

    public bool IsOn { get; private set; }

    public override void Spawn()
    {
        SetUpMover();
        Edict.Effects |= EffectFlags.NoDraw;
        Switch(!HasFlag(StartsOff));
    }

    private void Switch(bool on)
    {
        IsOn = on;
        Edict.Solid = on ? Solid.Bsp : Solid.Not;
        Play(Map.GetString(on ? "noise1" : "noise"));
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null) => Switch(!IsOn);

    public override void Touch(Entity other)
    {
        float damage = Map.GetFloat("dmg");
        if (damage == 0f || Now < _nextHurt)
            return;
        _nextHurt = Now + HurtPause;
        Hurt(other, Edict, Edict, damage, QuakeDeathType.Crush);
    }
}

/// <summary><c>func_togglevisiblewall</c>: a wall that appears and disappears.</summary>
public sealed class ToggleVisibleWall : Wall
{
    private const int StartsOff = 1;
    private const int NeverSolid = 2;

    protected override bool IsSolid => !HasFlag(NeverSolid);

    protected override bool ComesAndGoes => true;

    protected override bool HiddenAtStart => HasFlag(StartsOff);
}

/// <summary><c>func_breakawaywall</c>: solid until it is used.</summary>
public sealed class BreakawayWall : QuakeTriggerEntity
{
    public override void Spawn()
    {
        Edict.Angles = Vector3.Zero;
        SetUpMover();
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null) => Remove();
}

/// <summary><c>trigger_damagethreshold</c>: fires when a single hit does enough damage.</summary>
public sealed class DamageThreshold : QuakeTriggerEntity
{
    private const int WorksAgain = 1;
    private const int Invisible = 2;

    private bool _firing;

    public override void Spawn()
    {
        Edict.Angles = Vector3.Zero;
        SetUpMover();
        if (HasFlag(Invisible))
            Edict.Effects |= EffectFlags.NoDraw;
        SetDamageable(Key("health", 60f));
    }

    public override void Damaged(Entity? inflictor, Entity? attacker, float damage, string deathType)
    {
        if (_firing || damage < Edict.MaxHealth)
            return;
        _firing = true;
        FireTargets(attacker);
        _firing = false;
        if (!HasFlag(WorksAgain))
            Remove();
    }
}

/// <summary><c>func_hurt</c>: a solid brush that hurts on contact, such as an electric fence.</summary>
public sealed class HurtBrush : QuakeTriggerEntity
{
    private const int StartsOn = 1;

    private float _nextHurt;
    private bool _on;

    public override void Spawn()
    {
        SetUpMover();
        Wait = Key("wait", 0.2f);
        _on = HasFlag(StartsOn);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        _on = !_on;
        _nextHurt = 0f;
    }

    public override void Touch(Entity other)
    {
        if (!_on || Now < _nextHurt || !QuakeGame.IsAlive(other) || other.TakeDamage == DamageMode.No)
            return;
        if (!QuakeGame.IsPlayer(other) && !QuakeGame.IsMonster(other))
            return;
        _nextHurt = Now + Wait;
        Hurt(other, Edict, null, Key("dmg", 10f), QuakeDeathType.Void);
    }
}

/// <summary><c>func_pushable</c>: a block that players shove around.</summary>
public sealed class PushableBlock : QuakeTriggerEntity
{
    private const float ShoveSpeed = 64f;
    private const float StepHeight = 18f;

    private float _lastShove = -1f;

    public override void Spawn()
    {
        Edict.Angles = Vector3.Zero;
        SetUpMover();
    }

    public override void Touch(Entity other)
    {
        if (!IsActor(other) || _lastShove == Now)
            return;
        _lastShove = Now;
        Vector3 toBlock = (Edict.AbsMin + Edict.AbsMax - other.AbsMin - other.AbsMax) * 0.5f;
        // Whoever stands on the block does not push it.
        if (other.Origin.Z + other.Mins.Z >= Edict.AbsMax.Z - 2f)
            return;
        Vector3 push = other is Player player ? WantedDirection(player) : other.Velocity;
        Vector3 direction = MathF.Abs(push.X) > MathF.Abs(push.Y)
            ? new Vector3(MathF.Sign(push.X), 0f, 0f)
            : new Vector3(0f, MathF.Sign(push.Y), 0f);
        if (direction == Vector3.Zero || Vector3.Dot(direction, toBlock) <= 0f)
            return;
        Shove(direction * (ShoveSpeed * MathF.Min(Api.Clock.FrameTime, 0.1f)));
    }

    private static Vector3 WantedDirection(Player player)
    {
        QMath.AngleVectors(new Vector3(0f, player.ViewAngles.Y, 0f), out Vector3 forward, out Vector3 right, out _);
        Vector3 wanted = forward * player.MovementForward + right * player.MovementRight;
        return wanted == Vector3.Zero ? player.Velocity : wanted;
    }

    private void Shove(Vector3 way)
    {
        // A little smaller than the block, so that the floor and the walls beside it do not hold it back.
        Vector3 inset = Vector3.One;
        Vector3 mins = Edict.Mins + inset, maxs = Edict.Maxs - inset;
        TraceResult ahead = Api.Trace.Trace(Origin, mins, maxs, Origin + way, MoveFilter.Normal, Edict);
        if (ahead.StartSolid || ahead.Fraction < 1f)
            return;
        Vector3 place = Origin + way;
        TraceResult floor = Api.Trace.Trace(place, mins, maxs, place - new Vector3(0f, 0f, StepHeight), MoveFilter.WorldOnly, Edict);
        if (floor.Fraction >= 1f)
            return;
        SetOrigin(floor.EndPos.Z - 1f < place.Z - 0.5f ? place with { Z = floor.EndPos.Z - inset.Z } : place);
    }
}

/// <summary><c>func_skill</c>: a button that selects the skill of the next level and lights up for the present one.</summary>
public sealed class SkillBrush : QuakeTriggerEntity
{
    private const int StartsOpen = 1;
    private const int ChaosMode = 2;
    private const int StartsDisabled = 32;
    private const int StartsOff = 64;

    private static readonly string[] SkillNames = ["EASY", "NORMAL", "HARD", "NIGHTMARE"];

    private Vector3 _hidden;
    private int _skill;
    private bool _active;
    private bool _moves;
    private float _nextSound;

    public override void Spawn()
    {
        _skill = Math.Clamp(Map.GetInt("style"), 0, 3);
        Vector3 direction = TakeMoveDirection();
        SetUpMover();
        Speed = Speed <= 0f ? 100f : Speed;
        float lip = Map.GetFloat("lip") is > 0f and var value ? value : 8f;
        Vector3 closed = Origin;
        _hidden = closed + direction * (SizeAlong(direction) - lip);
        if (HasFlag(StartsOpen))
        {
            // Hidden at first; a use brings it out.
            _moves = true;
            SetOrigin(_hidden);
            _hidden = closed;
        }
        if (Wait < 0f)
        {
            IgnoreTouch();
        }
        else if (Map.GetFloat("health") != 0f)
        {
            IgnoreTouch();
            SetDamageable(1f);
        }
        _active = !HasFlag(StartsOpen | StartsDisabled | StartsOff);
        Edict.Frame = 1f;
        ThinkAfter(0.1f, Check);
    }

    private void Check()
    {
        if (_active && !HasFlag(ChaosMode))
            Edict.Frame = QuakeCvars.Skill.Int == _skill ? 0f : 1f;
        ThinkAfter(0.1f, Check);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (!_moves)
        {
            _active = true;
            return;
        }
        _moves = false;
        Play(Key("noise2", "doors/stndr1.wav"));
        MoveTo(_hidden, Speed, () =>
        {
            Play(Key("noise1", "doors/drclos4.wav"));
            _active = true;
            Check();
        });
    }

    public override void Damaged(Entity? inflictor, Entity? attacker, float damage, string deathType)
    {
        if (attacker is not null)
            Touch(attacker);
    }

    public override void Touch(Entity other)
    {
        if (!_active || HasFlag(ChaosMode) || !QuakeGame.IsPlayer(other) || !QuakeGame.IsAlive(other))
            return;
        if (QuakeCvars.Skill.Int != _skill)
        {
            Game.CenterPrint(other, Key("message2", $"Skill level {SkillNames[_skill]} has been selected!"));
            QuakeCvars.Skill.Set(_skill);
            Edict.Frame = 0f;
            FireTargets(other, silent: true, TargetSlots.Second);
        }
        if (_nextSound > Now)
            return;
        _nextSound = Now + 1f;
        Play(Key("noise3", "plats/medplat2.wav"));
    }
}
