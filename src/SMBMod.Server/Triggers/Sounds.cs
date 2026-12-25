using System.Numerics;
using SMBMod.Server.Core;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary>The <c>ambient_*</c> entities: a sound that never stops.</summary>
public sealed class AmbientSound : QuakeTriggerEntity
{
    public string Sample { get; init; } = "";

    /// <summary>The loudness; 0 leaves it to the map's <c>volume</c> key.</summary>
    public float Volume { get; init; }

    /// <summary>The map may choose how far the sound carries, with the key <c>delay</c>.</summary>
    public bool HasReach { get; init; }

    public override void Spawn()
    {
        string sample = Sample.Length > 0 ? Sample : Map.GetString("noise");
        if (sample.Length == 0)
        {
            World.Warn($"{ClassName} at {Origin} has no noise.");
            Remove();
            return;
        }
        float volume = Volume > 0f ? Volume : Key("volume", 0.5f);
        float attenuation = HasReach ? Key("delay", SoundLevels.AttenStatic) : SoundLevels.AttenStatic;
        QuakeGame.Sound(Edict, sample, volume, MathF.Max(0f, attenuation), SoundChannel.AmbientSingle, loop: true);
    }

    protected override void OnRemoved() => QuakeGame.StopSound(Edict, SoundChannel.AmbientSingle);
}

/// <summary>
/// <c>play_sound_triggered</c>, <c>play_sound</c> and <c>random_thunder</c>: a sound when it is used, or now and
/// then by itself.
/// </summary>
public sealed class PlayedSound : QuakeTriggerEntity
{
    private const int Toggles = 1;

    private bool _playing;

    public string Sample { get; init; } = "";

    /// <summary>Plays without being used, at irregular times.</summary>
    public bool Repeats { get; init; }

    public override void Spawn()
    {
        if (!Repeats)
            return;
        Wait = Key("wait", 20f);
        ThinkAfter(QuakeGame.Random() * Wait, Repeat);
    }

    private SoundChannel Channel => Map.GetInt("impulse") is > 0 and < 8 and var channel ? (SoundChannel)channel : SoundChannel.Auto;

    private void Start()
        => QuakeGame.Sound(Edict, Sample.Length > 0 ? Sample : Map.GetString("noise"), Key("volume", 1f),
            Map.GetFloat("speed") switch { 0f => 1f, -1f => 0f, var attenuation => attenuation }, Channel);

    private void Repeat()
    {
        Start();
        ThinkAfter(MathF.Max(Key("delay", 2f), Wait * QuakeGame.Random()), Repeat);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (HasFlag(Toggles) && _playing)
        {
            _playing = false;
            QuakeGame.StopSound(Edict, Channel);
            return;
        }
        _playing = true;
        Start();
    }
}

/// <summary><c>sound_alarm</c>: an alarm that is switched on and off.</summary>
public sealed class Alarm : QuakeTriggerEntity
{
    private bool _on;

    public override void Spawn()
    {
    }

    private void Ring(int sample)
        => QuakeGame.Sound(Edict, $"enviro/security/onalarm{sample}.wav", 1f, SoundLevels.AttenNone, MoverChannel);

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        _on = !_on;
        StopThinking();
        if (_on)
        {
            Ring(1);
            ThinkAfter(2f, RingAgain);
        }
        else
        {
            Ring(Prandom.RangeInt(3, 5));
        }
    }

    private void RingAgain()
    {
        Ring(2);
        ThinkAfter(4f, RingAgain);
    }
}

/// <summary><c>trigger_sound</c>: plays its noise when it is used.</summary>
public sealed class SoundTrigger : QuakeTriggerEntity
{
    public override void Spawn()
    {
        if (Map.GetString("noise").Length > 0)
            return;
        World.Warn($"{ClassName} at {Origin} has no noise.");
        Remove();
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null) => Play(Map.GetString("noise"));
}

/// <summary><c>target_sound</c>: up to five sounds, one after the other or mixed, once or in a loop.</summary>
public sealed class SoundTarget : QuakeTriggerEntity
{
    private const int Random = 1;
    private const int OnActivator = 2;
    private const int Loops = 4;

    private string[] _samples = [];
    private float _volume;
    private float _attenuation;
    private float _spread;
    private float _firstDelay;
    private int _uses;
    private int _next;
    private int _last = -1;
    private int _played;
    private bool _looping;

    public override void Spawn()
    {
        _samples = [.. new[] { "noise", "noise1", "noise2", "noise3", "noise4" }.Select(key => Map.GetString(key)).Where(static sample => sample.Length > 0)];
        if (_samples.Length == 0)
        {
            World.Warn($"{ClassName} at {Origin} has no noise.");
            Remove();
            return;
        }
        _volume = Key("volume", 1f);
        _attenuation = Map.GetInt("distance") switch
        {
            1 => SoundLevels.AttenIdle,
            2 => SoundLevels.AttenNorm,
            3 => SoundLevels.AttenNone,
            _ => SoundLevels.AttenStatic,
        };
        _spread = Map.GetFloat("rand");
        _uses = Map.GetInt("count");
        _firstDelay = Delay;
        Delay = 0f;
        Wait = Key("wait", 1f);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (_looping)
        {
            _looping = false;
            StopThinking();
            return;
        }
        _looping = HasFlag(Loops);
        _played = 0;
        if (_firstDelay > 0f)
            ThinkAfter(_firstDelay, () => Sound(activator));
        else
            Sound(activator);
    }

    private void Sound(Entity? activator)
    {
        Entity source = HasFlag(OnActivator) && activator is { IsFreed: false } ? activator : QuakeTriggerWorld.FirstNamed(Targets[0]) ?? Edict;
        QuakeGame.Sound(source, _samples[Pick()], _volume, _attenuation, (SoundChannel)Math.Clamp(Map.GetInt("style"), 0, 7));
        _played++;
        if (_looping)
        {
            // In a loop the count is the number of repetitions.
            if (_uses > 0 && _played >= _uses)
                _looping = false;
            else
                ThinkAfter(Wait + QuakeGame.Random() * _spread, () => Sound(activator));
        }
        else if (_uses > 0 && --_uses == 0)
        {
            Remove();
        }
    }

    private int Pick()
    {
        if (!HasFlag(Random) || _samples.Length == 1)
            return _next++ % _samples.Length;
        int pick = Prandom.RangeInt(0, _samples.Length - 1);
        if (_last >= 0 && pick >= _last)
            pick++;
        return _last = pick;
    }
}
