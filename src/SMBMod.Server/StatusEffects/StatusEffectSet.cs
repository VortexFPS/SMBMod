using SMBMod.Shared.Catalogs;

namespace SMBMod.Server.StatusEffects;

/// <summary>One effect on one entity.</summary>
public sealed class ActiveEffect(QuakeStatusEffectId id)
{
    public QuakeStatusEffectId Id { get; } = id;
    /// <summary>When it ends, in server time.</summary>
    public float EndTime { get; internal set; }
    /// <summary>Has no end; <see cref="EndTime"/> is ignored.</summary>
    public bool Persistent { get; internal set; }
    /// <summary>Weakness: the percentage of damage taken off, 0 for the default of 30.</summary>
    public float Strength { get; internal set; }

    // What the effect remembers between ticks.
    internal float NextTick, NextSound, Stage;
    internal bool Warned;

    public float Remaining(float now) => Persistent ? float.PositiveInfinity : MathF.Max(0f, EndTime - now);
}

/// <summary>The effects one entity has (QuakeC <c>.statuseffects</c>).</summary>
public sealed class StatusEffectSet
{
    private readonly ActiveEffect?[] _effects = new ActiveEffect?[QuakeStatusEffects.Count + 1];

    public int Count { get; private set; }
    /// <summary>Goes up on every change, so a sender can tell whether a player needs an update.</summary>
    public int Version { get; internal set; }

    public ActiveEffect? this[QuakeStatusEffectId id] => (uint)id < (uint)_effects.Length ? _effects[(int)id] : null;

    /// <summary>The active effects in id order. Safe to change the set while going through them.</summary>
    public IEnumerable<ActiveEffect> Active
    {
        get
        {
            for (int i = 1; i < _effects.Length; i++)
                if (_effects[i] is { } effect) yield return effect;
        }
    }

    internal ActiveEffect Add(QuakeStatusEffectId id)
    {
        Version++;
        if (_effects[(int)id] is { } old) return old;
        Count++;
        return _effects[(int)id] = new ActiveEffect(id);
    }

    internal bool Drop(QuakeStatusEffectId id)
    {
        if (_effects[(int)id] is null) return false;
        _effects[(int)id] = null;
        Count--;
        Version++;
        return true;
    }
}
