using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;

namespace SMBMod.Server.Triggers;

/// <summary>
/// What every button does: it goes in when somebody touches or shoots it, fires its targets when it is all the way
/// in, and comes out again after <c>wait</c>.
/// </summary>
public abstract class PressableButton : QuakeTriggerEntity
{
    private static readonly string[] Sounds =
    [
        "buttons/airbut1.wav", "buttons/switch21.wav", "buttons/switch02.wav", "buttons/switch04.wav", "misc/trigger1.wav",
    ];

    protected Vector3 OutOrigin { get; private set; }

    protected Vector3 InOrigin { get; private set; }

    protected Entity? Presser { get; set; }

    protected string PressSound { get; private set; } = "";

    protected bool IsShootable => Edict.MaxHealth > 0f;

    public override void Spawn()
    {
        bool exactMove = Map.GetVector("movedir") != Vector3.Zero;
        Vector3 direction = TakeMoveDirection();
        SetUpMover();
        int sound = Map.GetInt("sounds");
        PressSound = Key("noise", sound >= 0 && sound < Sounds.Length ? Sounds[sound] : "");
        Speed = Key("speed", 40f);
        Wait = Key("wait", 1f);
        float distance = Key("distance", SizeAlong(direction) - Key("lip", 4f));
        OutOrigin = Origin;
        InOrigin = Origin + (exactMove ? direction : direction * distance);
        if (Map.GetFloat("health") is > 0f and var health)
            SetDamageable(health);
        SetUp();
    }

    protected virtual void SetUp()
    {
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null) => Press(activator);

    public override void Touch(Entity other)
    {
        if (!IsShootable && IsActor(other))
            Press(other);
    }

    protected override void Killed(Entity? inflictor, Entity? attacker, string deathType)
    {
        Edict.Health = Edict.MaxHealth;
        Press(attacker);
    }

    protected virtual void Press(Entity? activator)
    {
        if (Locked || State is TriggerState.Up or TriggerState.Top)
            return;
        Presser = activator;
        if (IsShootable)
            Edict.TakeDamage = DamageMode.No;
        Play(PressSound);
        State = TriggerState.Up;
        GoingIn();
        MoveTo(InOrigin, Speed, () =>
        {
            State = TriggerState.Top;
            Edict.Frame = 1f;
            if (Wait >= 0f)
                ThinkAfter(Wait, Return);
            if (!Locked)
                Pressed();
        });
    }

    protected virtual void GoingIn()
    {
    }

    /// <summary>The button is all the way in.</summary>
    protected abstract void Pressed();

    protected virtual void Return()
    {
        if (Locked)
            return;
        State = TriggerState.Down;
        Edict.Frame = 0f;
        if (IsShootable)
        {
            Edict.TakeDamage = DamageMode.Yes;
            Edict.Health = Edict.MaxHealth;
        }
        MoveTo(OutOrigin, Speed, CameOut);
        GoingOut();
    }

    protected virtual void GoingOut()
    {
    }

    protected virtual void CameOut()
    {
        State = TriggerState.Bottom;
        Edict.Frame = 0f;
    }
}

/// <summary><c>func_button</c>; it can ask for a key.</summary>
public sealed class Button : PressableButton
{
    private const int KeyEveryTime = 32;
    private const int SetUpOnUse = 128;

    private QuakeItems _keys;
    private float _nextKeyMessage;
    private bool _ready;

    protected override void SetUp()
    {
        _keys = QuakeKeys.FromDoorFlags(SpawnFlags, HasAlternateTargets);
        _ready = !HasFlag(SetUpOnUse);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (!_ready)
            _ready = true;
        else if (State != TriggerState.Down)
            Press(activator);
    }

    public override void Touch(Entity other)
    {
        if (!_ready || Locked || IsShootable || !IsActor(other) || State is TriggerState.Up or TriggerState.Top)
            return;
        if (_keys != QuakeItems.None)
        {
            if (Now < _nextKeyMessage)
                return;
            _nextKeyMessage = Now + 2f;
            if (!QuakeKeys.Holds(Game, other, _keys))
            {
                Play(QuakeKeys.MissingSound(WorldType));
                Game.CenterPrint(other, QuakeKeys.Prompt(_keys, WorldType));
                return;
            }
            Game.Combat.SpendKey(Game.Players.Of(other), _keys);
        }
        Press(other);
    }

    protected override void GoingIn()
    {
        if (_keys != QuakeItems.None)
        {
            Play(QuakeKeys.UseSound(WorldType));
            if (!HasFlag(KeyEveryTime))
                _keys = QuakeItems.None;
        }
        FireAlternate(TargetSlots.First, Presser);
    }

    protected override void Pressed()
    {
        if (!FireAlternate(TargetSlots.Second, Presser))
            FireTargets(Presser);
    }

    protected override void GoingOut() => FireAlternate(TargetSlots.Third, Presser);

    protected override void CameOut()
    {
        base.CameOut();
        if (!Locked)
            FireAlternate(TargetSlots.Fourth, Presser);
    }

    /// <summary>A locked button stays pressed.</summary>
    public override void SetLocked(bool locked)
    {
        if (Locked == locked)
            return;
        if (locked)
        {
            Locked = true;
            if (IsShootable)
                Edict.TakeDamage = DamageMode.No;
            State = TriggerState.Up;
            MoveTo(InOrigin, Speed, () =>
            {
                State = TriggerState.Top;
                Edict.Frame = 1f;
            });
            return;
        }

        if (IsShootable)
        {
            Edict.TakeDamage = DamageMode.Yes;
            Edict.Health = Edict.MaxHealth;
        }
        Edict.Frame = 0f;
        State = TriggerState.Down;
        MoveTo(OutOrigin, Speed, () =>
        {
            base.CameOut();
            Locked = false;
        });
    }
}

/// <summary>
/// <c>func_button_skill</c>: one button for every skill. The button of the current skill stays pressed.
/// </summary>
public sealed class SkillButton : PressableButton
{
    private const int Easy = 1;
    private const int Hard = 4;
    private const int Nightmare = 8;
    private const int NoMessage = 16;

    private int _skill;
    private int _shown = -1;

    protected override void SetUp()
    {
        (_skill, string message) = SpawnFlags switch
        {
            var flags when (flags & Easy) != 0 => (0, "EASY skill selected"),
            var flags when (flags & Hard) != 0 => (2, "HARD skill selected"),
            var flags when (flags & Nightmare) != 0 => (3, "NIGHTMARE skill selected"),
            _ => (1, "NORMAL skill selected"),
        };
        if (HasFlag(NoMessage))
            Message = "";
        else if (Message.Length == 0)
            Message = message;
        Watch();
    }

    /// <summary>Follows the skill setting, whoever changes it.</summary>
    private void Watch()
    {
        After(0.2f, Watch);
        int skill = QuakeCvars.Skill.Int;
        if (skill == _shown)
            return;
        _shown = skill;
        if (skill == _skill)
        {
            if (State is TriggerState.Up or TriggerState.Top)
                return;
            State = TriggerState.Up;
            Edict.Frame = 1f;
            if (IsShootable)
                Edict.TakeDamage = DamageMode.No;
            Play(PressSound);
            FireAlternate(TargetSlots.First, null);
            MoveTo(InOrigin, Speed, Pressed);
        }
        else if (State is TriggerState.Up or TriggerState.Top)
        {
            State = TriggerState.Down;
            FireAlternate(TargetSlots.Third, null);
            MoveTo(OutOrigin, Key("speed2", Speed), CameOut);
        }
    }

    protected override void Press(Entity? activator)
    {
        if (State != TriggerState.Bottom)
            return;
        Presser = activator;
        QuakeCvars.Skill.Set(_skill);
    }

    protected override void Pressed()
    {
        State = TriggerState.Top;
        if (Presser is not null)
            World.Tell(Presser, Message);
        Presser = null;
        if (!FireAlternate(TargetSlots.Second, null))
            FireTargets(null, silent: true);
    }

    protected override void CameOut()
    {
        base.CameOut();
        if (IsShootable)
        {
            Edict.TakeDamage = DamageMode.Yes;
            Edict.Health = Edict.MaxHealth;
        }
        FireAlternate(TargetSlots.Fourth, null);
    }
}

/// <summary><c>func_elvtr_button</c>: sends an elevator one floor up or down.</summary>
public sealed class ElevatorButton : PressableButton
{
    private const int DownFlag = 1;

    /// <summary>The way the elevator should go: 1 up, -1 down.</summary>
    public int Direction => HasFlag(DownFlag) ? -1 : 1;

    protected override void Pressed() => FireTargets(Presser);
}
