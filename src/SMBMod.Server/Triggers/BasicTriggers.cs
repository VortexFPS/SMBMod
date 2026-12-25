using System.Globalization;
using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary>
/// <c>trigger_multiple</c> and its relatives: a volume that fires its targets when a player enters it, when it is
/// shot or when it is used.
/// </summary>
public class BasicTrigger : QuakeTriggerEntity
{
    private const int NoTouch = 1;
    private const int UseFirst = 4;
    private const int MonstersOnly = 8;
    private const int EveryPlayer = 16;

    private Action<Entity>? _handler;
    private Vector3 _facing;
    private int _count;
    private float _nextFire;
    private float _lastFire = -1f;
    private bool _sleeping;

    /// <summary>The trigger works only once, whatever the map's <c>wait</c> says.</summary>
    public bool Once { get; init; }

    /// <summary>Point entities take their box from <c>mins</c> and <c>maxs</c>.</summary>
    public bool IsPoint { get; init; }

    public float DefaultWait { get; init; } = 0.2f;

    protected string TriggerSound { get; set; } = "";

    public override void Spawn()
    {
        TriggerSound = Key("noise", SoundOf(Map.GetInt("sounds")));
        Edict.Noise = TriggerSound;
        Wait = Once ? Forever : Key("wait", DefaultWait);
        _count = Map.GetInt("count");
        if (Map.GetVector("movedir") != Vector3.Zero || Edict.Angles != Vector3.Zero)
            _facing = TakeMoveDirection();
        if (!IsPoint)
            SetUpVolume();
        if (HasFlag(UseFirst))
        {
            _sleeping = true;
            Edict.Solid = Solid.Not;
            return;
        }
        WakeUp();
    }

    internal static string SoundOf(int sounds) => sounds switch
    {
        1 => "misc/secret.wav",
        2 => "misc/quake_talk.wav",
        3 => "misc/trigger1.wav",
        _ => "",
    };

    private void WakeUp()
    {
        _sleeping = false;
        if (IsPoint)
            return;
        if (Map.GetFloat("health") is > 0f and var health)
        {
            SetDamageable(health);
            Edict.Solid = Solid.BBox;
        }
        else
        {
            Edict.Solid = Solid.Trigger;
        }
    }

    /// <summary>A platform took this trigger for its own.</summary>
    internal void HandOver(Action<Entity> handler)
    {
        _handler = handler;
        StopThinking();
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (_sleeping)
            WakeUp();
        else
            Trigger(activator);
    }

    protected override void Killed(Entity? inflictor, Entity? attacker, string deathType) => Trigger(attacker);

    public override void Touch(Entity other)
    {
        if (_handler is not null)
        {
            _handler(other);
            return;
        }
        if (_sleeping || HasFlag(NoTouch) || Edict.MaxHealth > 0f)
            return;
        if (HasFlag(MonstersOnly))
        {
            if (!QuakeGame.IsMonster(other) || (other.Enemy ?? other.GoalEntity) is null)
                return;
        }
        else if (!IsActor(other))
        {
            return;
        }
        if (_facing != Vector3.Zero && QuakeGame.IsPlayer(other)
            && Vector3.Dot(QMath.Forward(other.ViewAngles), _facing) < Map.GetFloat("distance"))
            return;
        Trigger(other);
    }

    /// <summary>Fires, unless the trigger is locked or still waits.</summary>
    public bool Trigger(Entity? activator)
    {
        // With the "every player" flag, all players who are in the volume in one frame set it off.
        bool sameFrame = HasFlag(EveryPlayer) && _lastFire == Now;
        if (Locked || IsRemoved || (_nextFire > Now && !sameFrame))
            return false;
        _lastFire = Now;
        if (!Fired(activator))
            return false;

        bool last = Wait <= 0f;
        if (_count != 0)
        {
            _count = World.CountFor(_count) - 1;
            last |= _count == 0;
        }
        if (last)
        {
            RemoveSoon();
            return true;
        }
        _nextFire = Now + Wait;
        if (Edict.MaxHealth > 0f)
        {
            Edict.TakeDamage = DamageMode.No;
            After(Wait, () =>
            {
                Edict.Health = Edict.MaxHealth;
                Edict.TakeDamage = DamageMode.Yes;
            });
        }
        return true;
    }

    /// <summary>What the trigger does; false when nothing came of it.</summary>
    protected virtual bool Fired(Entity? activator)
    {
        FireTargets(activator);
        if (Delay > 0f)
            After(Delay, () => Play(TriggerSound));
        else
            Play(TriggerSound);
        return true;
    }

    /// <summary>The trigger is used up. It stays for a moment, for its delayed targets and sounds.</summary>
    protected void RemoveSoon()
    {
        IgnoreTouch();
        Edict.Solid = Solid.Not;
        Edict.TakeDamage = DamageMode.No;
        Edict.Use = null;
        World.After(Delay + 0.1f, Remove);
    }
}

/// <summary><c>trigger_secret</c> and <c>target_secret</c>.</summary>
public sealed class SecretTrigger : BasicTrigger
{
    public SecretTrigger() => Once = true;

    public override void Spawn()
    {
        if (IsPoint && Game.Deathmatch)
        {
            Remove();
            return;
        }
        base.Spawn();
        Game.SecretsTotal++;
        if (Message.Length == 0)
            Message = "You found a secret area!";
        if (TriggerSound.Length == 0)
            TriggerSound = SoundOf(1);
    }

    protected override bool Fired(Entity? activator)
    {
        if (activator is null || !QuakeGame.IsPlayer(activator))
            return false;
        FireTargets(activator, silent: true);
        Play(TriggerSound);
        Game.SecretsFound++;
        Game.CenterPrint(activator, Message, SmbCenterPrintStyle.Secret);
        return true;
    }
}

/// <summary><c>trigger_counter</c>: fires after it was used <c>count</c> times.</summary>
public sealed class CounterTrigger : QuakeTriggerEntity
{
    private const int NoMessage = 1;
    private const int Loops = 2;
    private const int ResetsAfterWait = 4;

    private int _needed;
    private float _pausedUntil;
    private Entity? _last;

    public int Counted { get; private set; }

    public override void Spawn()
    {
        Wait = Key("wait", HasFlag(Loops | ResetsAfterWait) ? 1f : Forever);
        _needed = (int)Key("count", 2f);
        if (!HasFlag(NoMessage) && Message.Length == 0)
            Message = "Sequence completed!";
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (Locked || Now < _pausedUntil)
            return;
        _last = activator;
        _needed = World.CountFor(_needed);
        if (HasFlag(ResetsAfterWait))
            ThinkAfter(Wait, StartOver);
        Counted++;
        if (Counted > _needed)
            return;
        if (Counted < _needed)
        {
            if (!HasFlag(NoMessage))
                Game.CenterPrint(activator, Progress(_needed - Counted));
            return;
        }

        StopThinking();
        if (activator is not null && QuakeGame.IsPlayer(activator))
            World.Tell(activator, Message);
        if (Wait >= 0f)
            Counted = 0;
        FireTargets(activator, silent: true);
        if (Wait > 0f)
            _pausedUntil = Now + Wait;
    }

    internal static string Progress(int left) => left switch
    {
        >= 20 => "There are lots more to go...",
        >= 6 => "There are more to go...",
        _ => $"Only {left} more to go...",
    };

    private void StartOver()
    {
        Counted = 0;
        if (!HasFlag(NoMessage) && _last is not null)
            World.Tell(_last, "Counter has reset!");
    }
}

/// <summary><c>trigger_counter_timed</c>: the uses have to follow each other within <c>delay</c> seconds.</summary>
public sealed class TimedCounterTrigger : QuakeTriggerEntity
{
    private const int NoMessage = 1;

    private int _left;
    private float _window;

    private int Needed => (int)Key("count", 2f);

    public override void Spawn()
    {
        _window = Key("delay", 2f);
        Delay = 0f;
        _left = Needed;
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (Locked || _left <= 0)
            return;
        _left--;
        if (_left > 0)
        {
            ThinkAfter(_window, () => _left = Needed);
            if (!HasFlag(NoMessage))
                Game.CenterPrint(activator, CounterTrigger.Progress(_left));
            return;
        }
        if (!HasFlag(NoMessage))
            Game.CenterPrint(activator, "Sequence completed!");
        FireTargets(activator);
        Remove();
    }
}

/// <summary><c>trigger_relay</c>: passes on what it receives, with its own delay, message and removals.</summary>
public sealed class RelayTrigger : QuakeTriggerEntity
{
    private const int MessageOnce = 1;
    private const int RandomTarget = 2;

    private int _count;

    public override void Spawn()
    {
        Edict.Noise = Key("noise", BasicTrigger.SoundOf(Map.GetInt("sounds")));
        FireRandomTarget |= HasFlag(RandomTarget);
        _count = Map.GetInt("count");
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (Locked || IsRemoved)
            return;
        FireTargets(activator);
        if (HasFlag(MessageOnce))
            Message = "";
        string noise = Edict.Noise;
        if (Delay > 0f)
            After(Delay, () => Play(noise));
        else
            Play(noise);
        if (_count == 0)
            return;
        _count = World.CountFor(_count) - 1;
        if (_count == 0)
            Remove();
    }
}

/// <summary><c>trigger_hurt</c> and <c>trigger_void</c>.</summary>
public sealed class HurtTrigger : QuakeTriggerEntity
{
    private const int Lethal = 1;
    private const int MonstersOnly = 8;
    private const int StartsOff = 64;
    private const float LethalDamage = 10000f;

    private readonly Dictionary<Entity, float> _nextHurt = [];
    private float _damage;
    private int _uses;
    private bool _off;

    /// <summary>Kills whatever falls into it.</summary>
    public bool IsVoid { get; init; }

    /// <summary>Damage that the map cannot change, when above 0.</summary>
    public float FixedDamage { get; init; }

    public override void Spawn()
    {
        SetUpVolume();
        _damage = IsVoid || HasFlag(Lethal) || Game.Mode == QuakeGameMode.JumpsDoneWell ? LethalDamage : Key("dmg", 5f);
        if (FixedDamage > 0f)
            _damage = FixedDamage;
        Wait = Key("wait", 1f);
        _off = HasFlag(StartsOff);
        _uses = Map.GetInt("cnt");
        if (Message.Length == 0)
            Message = "was in the wrong place";
    }

    /// <summary>A rotating object changes what touching it costs; 0 is nothing.</summary>
    public void SetDamage(float damage) => _damage = damage;

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null) => _off = !_off;

    public override void Touch(Entity other)
    {
        if (_off || Locked || _damage <= 0f || other.TakeDamage == DamageMode.No)
            return;
        if (HasFlag(MonstersOnly) && !QuakeGame.IsMonster(other))
            return;
        if (_nextHurt.TryGetValue(other, out float next) && Now < next)
            return;
        _nextHurt[other] = Now + Wait;
        Hurt(other, Edict, Edict, _damage, QuakeDeathType.HurtTrigger);
        if (_uses > 0 && --_uses == 0)
        {
            IgnoreTouch();
            After(0.1f, Remove);
        }
    }
}

/// <summary><c>trigger_usekey</c>: fires for whoever brings the key, once.</summary>
public sealed class KeyTrigger : QuakeTriggerEntity
{
    private const int GoldKey = 1;

    private QuakeItems _key;
    private float _nextTry;

    public override void Spawn()
    {
        SetUpVolume();
        // The Alkaline maps use the flags of doors here.
        bool doorFlags = HasFlag(QuakeKeys.GoldFlag | QuakeKeys.SilverFlag);
        _key = doorFlags
            ? HasFlag(QuakeKeys.GoldFlag) ? QuakeItems.KeySilver : QuakeItems.KeyGold
            : HasFlag(GoldKey) ? QuakeItems.KeyGold
            : HasFlag(QuakeKeys.PlatinumFlag) ? QuakeItems.KeyPlatinum
            : QuakeItems.KeySilver;
    }

    public override void Touch(Entity other)
    {
        if (IsActor(other))
            Use(other);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (Locked || IsRemoved || activator is null || !QuakeGame.IsPlayer(activator) || _nextTry > Now)
            return;
        _nextTry = Now + 2f;
        if (!QuakeKeys.Holds(Game, activator, _key))
        {
            Game.CenterPrint(activator, Message.Length > 0 ? Message : QuakeKeys.Prompt(_key, WorldType));
            Play(QuakeKeys.MissingSound(WorldType));
            return;
        }
        Game.Combat.SpendKey(Game.Players.Of(activator), _key);
        IgnoreTouch();
        Edict.Use = null;
        Message = "";
        Play(QuakeKeys.UseSound(WorldType));
        FireTargets(activator);
        After(Delay + 0.1f, Remove);
    }
}

/// <summary><c>trigger_setskill</c> and <c>target_setskill</c>: the message is the new skill.</summary>
public sealed class SkillTrigger : QuakeTriggerEntity
{
    public bool IsPoint { get; init; }

    public override void Spawn()
    {
        if (!IsPoint)
            SetUpVolume();
    }

    public override void Touch(Entity other) => Use(other);

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (!Locked && QuakeGame.IsPlayer(activator)
            && float.TryParse(Message, NumberStyles.Float, CultureInfo.InvariantCulture, out float skill))
            QuakeCvars.Skill.Set(Math.Clamp((int)skill, 0, 3));
    }
}

/// <summary><c>trigger_onlyregistered</c>: closed in Quake's shareware version.</summary>
public sealed class RegisteredTrigger : QuakeTriggerEntity
{
    private float _nextMessage;

    public override void Spawn() => SetUpVolume();

    public override void Touch(Entity other)
    {
        if (!QuakeGame.IsPlayer(other) || _nextMessage > Now)
            return;
        if (QuakeCvars.RegisteredGame.Bool)
        {
            Message = "";
            FireTargets(other);
            Remove();
            return;
        }
        _nextMessage = Now + 2f;
        World.Tell(other, Message);
    }
}

/// <summary><c>target_lock</c>: locks and unlocks the entities it names.</summary>
public sealed class TargetLock : QuakeTriggerEntity
{
    private const int StartsLocked = 1;
    private const int LockOnly = 2;
    private const int NoToggle = 6;

    private bool _locking;

    public override void Spawn()
    {
        if (HasFlag(StartsLocked))
            ThinkAfter(0.25f, () => LockTargets(true));
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        bool locking = HasFlag(NoToggle) ? HasFlag(LockOnly) : !_locking;
        LockTargets(locking);
        float random = Map.GetFloat("rand");
        if (Wait != 0f || random != 0f)
            ThinkAfter(Wait + QuakeGame.Random() * random, () => LockTargets(!locking));
    }

    private void LockTargets(bool locking)
    {
        _locking = locking;
        foreach (string target in Targets)
        {
            foreach (Entity edict in QuakeTriggerWorld.Named(target))
                World.Of(edict)?.SetLocked(locking);
        }
    }
}
