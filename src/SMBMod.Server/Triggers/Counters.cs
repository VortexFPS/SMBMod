using SMBMod.Server.Core;
using VortexArena.Common.Framework;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary><c>func_counter</c>: counts up by itself and fires its targets at every step.</summary>
public sealed class StepCounter : QuakeTriggerEntity
{
    private const int CanStop = 1;
    private const int Loops = 2;
    private const int OneStepPerUse = 4;
    private const int StartsOver = 8;
    private const int Random = 16;
    private const int FinishesFirst = 32;
    private const int StartsOn = 64;

    private int _count;
    private int _steps;
    private bool _running;
    private bool _stopping;
    private Entity? _activator;

    /// <summary>The step that <c>func_oncount</c> compares with.</summary>
    public int Step { get; private set; }

    public override void Spawn()
    {
        Wait = Key("wait", 1f);
        _count = Map.GetInt("count") is > 0 and var count ? count : 10;
        if (HasFlag(StartsOn))
            ThinkAfter(0.1f, () => Begin(null));
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (!_running)
            Begin(activator);
        else if (HasFlag(CanStop))
            Stop();
    }

    private void Begin(Entity? activator)
    {
        _stopping = false;
        _running = true;
        if (HasFlag(StartsOver))
        {
            _steps = 0;
            Step = 0;
        }
        _activator = activator;
        // The delay is the time before the first step, not between a step and its targets.
        float delay = Delay;
        Delay = 0f;
        if (delay > 0f)
            ThinkAfter(delay, Count);
        else
            Count();
        Delay = delay;
    }

    private void Stop()
    {
        if (_steps != 0 && HasFlag(FinishesFirst))
        {
            _stopping = true;
            return;
        }
        _running = false;
        _stopping = false;
        StopThinking();
    }

    private void Count()
    {
        _steps++;
        Step = HasFlag(Random) ? Prandom.RangeInt(0, _count) + 1 : _steps;
        float delay = Delay;
        Delay = 0f;
        FireTargets(_activator);
        Delay = delay;
        if (IsRemoved)
            return;
        if (_running)
            ThinkAfter(Wait, Count);
        if (HasFlag(OneStepPerUse))
            Stop();
        if (_steps < _count)
            return;
        _steps = 0;
        if (!_stopping && HasFlag(Loops))
            return;
        if (HasFlag(CanStop))
            Stop();
        else
            Remove();
    }
}

/// <summary>
/// <c>func_oncount</c>: passes on what a <see cref="StepCounter"/> fires, but only at one step. The mod's
/// <c>trigger_command</c> does the same: running console commands from a map is switched off there.
/// </summary>
public sealed class StepFilter : QuakeTriggerEntity
{
    private int _count;

    public override void Spawn() => _count = Map.GetInt("count") is > 0 and var count ? count : 1;

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if ((source as StepCounter)?.Step == _count)
            FireTargets(activator);
    }
}

/// <summary><c>trigger_repeat</c>: once used, fires a number of times or until it is used again.</summary>
public sealed class RepeatTrigger : QuakeTriggerEntity
{
    private const int KeepsCount = 1;

    private int _count;
    private int _left;
    private float _spread;
    private float _firstDelay;
    private bool _running;
    private Entity? _activator;

    public override void Spawn()
    {
        Wait = Key("wait", 2f);
        _spread = Map.GetFloat("rand");
        _count = Map.GetInt("count");
        _left = _count;
        _firstDelay = Delay;
        Delay = 0f;
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (_running)
        {
            _running = false;
            StopThinking();
            return;
        }
        _running = true;
        _activator = activator;
        if (!HasFlag(KeepsCount) || _left <= 0)
            _left = _count;
        if (_firstDelay > 0f)
            ThinkAfter(_firstDelay, Repeat);
        else
            Repeat();
    }

    private void Repeat()
    {
        FireTargets(_activator);
        if (!_running || IsRemoved)
            return;
        if (_count > 0 && --_left <= 0)
        {
            _running = false;
            return;
        }
        ThinkAfter(Wait + QuakeGame.Random() * _spread, Repeat);
    }
}

/// <summary><c>trigger_repeater</c>: fires again and again; using it switches it on and off.</summary>
public sealed class SwitchedRepeater : QuakeTriggerEntity
{
    private const int StartsOn = 1;

    private float _spread;
    private bool _running;

    public override void Spawn()
    {
        Wait = Key("wait", 1f);
        _spread = Map.GetFloat("pausetime");
        if (HasFlag(StartsOn))
            Switch(null);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null) => Switch(activator);

    private void Switch(Entity? activator)
    {
        _running = !_running;
        if (_running)
            Plan(activator);
        else
            StopThinking();
    }

    private void Plan(Entity? activator) => ThinkAfter(Wait + QuakeGame.Random() * _spread, () =>
    {
        FireTargets(activator);
        if (_running && !IsRemoved)
            Plan(activator);
    });
}

/// <summary><c>trigger_timer</c>: fires at once when it is used, then regularly.</summary>
public sealed class TimerTrigger : QuakeTriggerEntity
{
    private const int StartsOn = 1;

    private int _count;
    private int _fired;
    private float _spread;

    public override void Spawn()
    {
        Wait = Key("wait", 1f);
        _spread = Map.GetFloat("rand");
        _count = Map.GetInt("count") is not 0 and var count ? count : -1;
        if (HasFlag(StartsOn))
            ThinkAfter(Wait, () => Tick(null));
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        _fired = 0;
        Tick(activator);
    }

    private void Tick(Entity? activator)
    {
        StopThinking();
        FireTargets(activator);
        _fired++;
        if (!IsRemoved && (_count == -1 || _fired < World.CountFor(_count)))
            ThinkAfter(Wait + QuakeGame.Random() * _spread, () => Tick(activator));
    }
}

/// <summary>
/// <c>trigger_multitouch</c>: fires when the first player walks in, and again when the last one is gone.
/// </summary>
public sealed class CrowdTrigger : QuakeTriggerEntity
{
    private const int IgnoresFirst = 16;
    private const int IgnoresEmpty = 32;
    private const float EmptyAfter = 0.2f;

    private bool _occupied;
    private Entity? _last;

    public override void Spawn() => SetUpVolume();

    public override void Touch(Entity other)
    {
        if (Locked || !IsActor(other))
            return;
        _last = other;
        ThinkAfter(EmptyAfter, Emptied);
        if (_occupied)
            return;
        _occupied = true;
        if (!HasFlag(IgnoresFirst))
            FireTargets(other);
    }

    private void Emptied()
    {
        _occupied = false;
        if (!HasFlag(IgnoresEmpty))
            FireTargets(_last);
    }
}

/// <summary><c>trigger_changetarget</c>: what aims at <c>target</c> aims at <c>killtarget</c> from then on.</summary>
public sealed class TargetChanger : QuakeTriggerEntity
{
    public override void Spawn()
    {
        if (Targets[0].Length > 0 && KillTarget.Length > 0)
            return;
        World.Warn($"{ClassName} at {Origin} needs both a target and a killtarget.");
        Remove();
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        foreach (QuakeTriggerEntity entity in World.Entities)
        {
            if (entity != this && entity.Targets[0] == Targets[0])
                entity.Targets[0] = KillTarget;
        }
        foreach (Entity edict in QuakeTriggerWorld.Everything)
        {
            if (!edict.IsFreed && World.Of(edict) is null && edict.Target == Targets[0])
                edict.Target = KillTarget;
        }
    }
}

/// <summary><c>trigger_cleanup_corpses</c>: takes dead monsters away in cooperative play, once.</summary>
public sealed class CorpseCleaner : QuakeTriggerEntity
{
    public override void Spawn()
    {
        if (!Game.Coop)
            Remove();
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        foreach (Entity body in QuakeTriggerWorld.Everything.Where(static body => QuakeGame.IsMonster(body) && !QuakeGame.IsAlive(body)).ToArray())
            World.RemoveEntity(body);
        Remove();
    }
}

/// <summary><c>trigger_decoy_use</c>: only a player's decoy sets it off, and only once.</summary>
public sealed class DecoyTrigger : QuakeTriggerEntity
{
    public override void Spawn()
    {
        if (Game.Deathmatch)
            Remove();
        else
            SetUpVolume();
    }

    public override void Touch(Entity other)
    {
        if (Locked || !World.IsDecoy(other))
            return;
        IgnoreTouch();
        FireTargets(other.Owner ?? other);
    }
}

/// <summary><c>trigger_remove</c>: whatever comes in goes away for good. Players never do.</summary>
public sealed class RemovingTrigger : QuakeTriggerEntity
{
    private const int MonstersToo = 1;

    public override void Spawn() => SetUpVolume();

    public override void Touch(Entity other)
    {
        if (Locked || QuakeGame.IsPlayer(other) || other.Solid == Solid.Bsp || (QuakeGame.IsMonster(other) && !HasFlag(MonstersToo)))
            return;
        World.RemoveEntity(other);
    }
}
