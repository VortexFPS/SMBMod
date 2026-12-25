using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary>The torches, lamps and banners of Quake maps: a model that stands still, with the sound it makes.</summary>
public sealed class LightFixture : QuakeTriggerEntity
{
    internal const string Fire = "ambience/fire1.wav";

    public string Model { get; init; } = "";

    public float Frame { get; init; }

    /// <summary>The first two flags choose the frame.</summary>
    public bool FrameFromFlags { get; init; }

    public string Sample { get; init; } = "";

    /// <summary>With one of these flags the fixture makes no sound.</summary>
    public int SilentFlags { get; init; }

    /// <summary>The key <c>angle2</c> says where the model looks, because <c>angle</c> belongs to the light.</summary>
    public bool TurnsToSecondAngle { get; init; }

    /// <summary>With this flag the model blinks.</summary>
    public int BlinkFlag { get; init; }

    public override void Spawn()
    {
        Edict.Solid = Solid.Not;
        Edict.MoveType = MoveType.None;
        SetModel(Model);
        Edict.Frame = FrameFromFlags ? SpawnFlags & 3 : Frame;
        if (TurnsToSecondAngle)
            Edict.Angles = new Vector3(0f, Map.GetFloat("angle2"), 0f);
        if (HasFlag(BlinkFlag))
            Edict.Skin = 1;
        SetOrigin(Origin);
        if (Sample.Length > 0 && !HasFlag(SilentFlags))
            QuakeGame.Sound(Edict, Sample, 0.5f, SoundLevels.AttenStatic, SoundChannel.AmbientSingle, loop: true);
    }

    protected override void OnRemoved()
    {
        if (Sample.Length > 0)
            QuakeGame.StopSound(Edict, SoundChannel.AmbientSingle);
    }
}

/// <summary><c>air_bubbles</c>: a stream of bubbles. Not in deathmatch.</summary>
public sealed class BubbleSource : QuakeTriggerEntity
{
    private const float Interval = 0.5f;

    public override void Spawn()
    {
        if (Game.Deathmatch)
        {
            Remove();
            return;
        }
        ThinkAfter(1f, Bubble);
    }

    private void Bubble()
    {
        Game.Particles(SmbParticleKind.Bubble, Origin);
        ThinkAfter(Interval, Bubble);
    }
}

/// <summary><c>misc_sparks</c>: bursts of sparks at irregular times. Its target flickers along.</summary>
public sealed class SparkSource : QuakeTriggerEntity
{
    private const int StartsOff = 1;
    private const int Blue = 2;
    private const int Pale = 4;
    private const float FlickerTime = 0.15f;

    private bool _off;
    private Vector3 _way;

    public override void Spawn()
    {
        _off = HasFlag(StartsOff);
        _way = Map.GetVector("movedir") is var way && way != Vector3.Zero ? way : new Vector3(0f, 0f, -30f);
        Wait = Key("wait", 2f);
        ThinkAfter(QuakeGame.Random() * 0.1f, Burst);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null) => _off = !_off;

    private void Burst()
    {
        if (_off)
        {
            ThinkAfter(0.1f, Burst);
            return;
        }
        int count = (int)(Key("cnt", 15f) * (0.75f + QuakeGame.Random() * 0.5f));
        Game.Beam(SmbParticleKind.Spark, Origin, Origin + _way, count, HasFlag(Pale) ? (byte)2 : HasFlag(Blue) ? (byte)1 : (byte)0);
        if (Map.GetInt("sounds") == 1)
            QuakeGame.Sound(Edict, "misc/spark.wav", 1f, SoundLevels.AttenStatic, SoundChannel.Auto);
        FireTargets(null, silent: true);
        ThinkAfter(FlickerTime, () =>
        {
            FireTargets(null, silent: true);
            ThinkAfter(MathF.Max(0.05f, (QuakeGame.Random() + 0.5f) * Wait - FlickerTime), Burst);
        });
    }
}

/// <summary><c>misc_smoke</c> and <c>misc_flame</c>: a jet of steam or fire that hurts whoever stands in it.</summary>
public sealed class Jet : QuakeTriggerEntity
{
    private const int StartsOff = 1;
    private const int NoFlameSound = 4;
    private const float FlameSpeed = 250f;

    /// <summary>The puffs slow down and are gone after about this many seconds.</summary>
    private const float Reach = 0.6f;

    /// <summary>How often clients are told; they keep the jet going in between.</summary>
    private const float ShowInterval = 0.5f;

    private bool _on;
    private Vector3 _way;
    private float _damage;
    private float _nextShow;
    private float _nextSound;

    public bool Burns { get; init; }

    public override void Spawn()
    {
        _on = !HasFlag(StartsOff);
        Wait = Key("wait", 0.1f);
        if (Burns)
        {
            _way = TakeMoveDirection() * FlameSpeed * Key("speed", 1f) * Reach;
            _damage = Map.GetFloat("dmg") switch { 0f => 2f, -1f => 0f, var damage => damage };
        }
        else
        {
            _way = (Map.GetVector("movedir") is var way && way != Vector3.Zero ? way : new Vector3(0f, 0f, 250f)) * Reach;
            _damage = Map.GetFloat("dmg");
        }
        ThinkAfter(0.5f, () =>
        {
            if (_on && !Burns)
                Hiss("misc/airhiss.wav");
            Blow();
        });
    }

    private void Hiss(string sample)
    {
        if (Map.GetInt("sounds") != 0)
            QuakeGame.Sound(Edict, sample, 1f, SoundLevels.AttenStatic, SoundChannel.Item);
    }

    private void Roar(string sample)
    {
        if (!HasFlag(NoFlameSound))
            QuakeGame.Sound(Edict, sample, 1f, SoundLevels.AttenIdle, SoundChannel.Item);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        _on = !_on;
        if (!Burns)
        {
            Hiss(_on ? "misc/airhiss.wav" : "misc/airhiss2.wav");
            return;
        }
        Roar(_on ? "dread/flameon.wav" : "misc/burning2.wav");
        _nextSound = Now + 0.5f;
    }

    private void Blow()
    {
        ThinkAfter(Wait, Blow);
        if (!_on)
            return;
        TraceResult trace = Api.Trace.Trace(Origin, Vector3.Zero, Vector3.Zero, Origin + _way, MoveFilter.Normal, Edict);
        if (Now >= _nextShow)
        {
            _nextShow = Now + ShowInterval;
            Game.Beam(Burns ? SmbParticleKind.Flame : SmbParticleKind.Smoke, Origin, trace.EndPos, 5, duration: ShowInterval);
        }
        if (Burns && Now >= _nextSound)
        {
            _nextSound = Now + 2.1f;
            Roar("misc/burning.wav");
        }
        if (_damage > 0f && trace.Fraction < 1f && trace.Ent is { } body && body.TakeDamage != DamageMode.No)
            Hurt(body, Edict, Edict, _damage, Burns ? QuakeDeathType.Burning : QuakeDeathType.Steam);
    }
}

/// <summary><c>misc_splash</c>: the spray at the foot of a waterfall.</summary>
public sealed class WaterSplash : QuakeTriggerEntity
{
    private const float Interval = 0.5f;

    public override void Spawn() => ThinkAfter(QuakeGame.Random() * Interval, Spray);

    private void Spray()
    {
        Vector3 way = Map.GetVector("movedir") is var key && key != Vector3.Zero ? key : new Vector3(0f, 0f, 4f);
        Game.Beam(SmbParticleKind.ParticleField, Origin, Origin + way, (int)Key("volume", 10f),
            (byte)Math.Clamp(Map.GetInt("color") * 16, 0, 255), Interval);
        ThinkAfter(Interval, Spray);
    }
}

/// <summary><c>rubble_generator</c>: throws rocks at its target until it is used again.</summary>
public sealed class RockThrower : QuakeTriggerEntity
{
    private const int LavaRock = 1;
    private const int StartsOn = 2;
    private const float ThrowSpeed = 300f;
    private const float RockDamage = 10f;

    private bool _on;
    private float _interval;

    public override void Spawn()
    {
        if (Targets[0].Length == 0)
        {
            World.Warn($"{ClassName} at {Origin} has no target.");
            Remove();
            return;
        }
        _interval = Key("delay", 5f);
        if (HasFlag(StartsOn))
            Use(null);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        _on = !_on;
        if (_on)
            ThinkAfter(_interval, Throw);
        else
            StopThinking();
    }

    private void Throw()
    {
        ThinkAfter(_interval, Throw);
        if (QuakeTriggerWorld.FirstNamed(Targets[0]) is not { } target || target.Origin == Origin)
            return;
        Vector3 way = Vector3.Normalize(target.Origin - Origin)
            + new Vector3(QuakeGame.Random() - 0.5f, QuakeGame.Random() - 0.5f, QuakeGame.Random() - 0.5f) * 0.2f;
        Entity? rock = World.Debris.Throw("progs/rubble.mdl", Origin, way * ThrowSpeed, 30f, touch: (piece, other) =>
        {
            if (piece.Velocity != Vector3.Zero && (QuakeGame.IsPlayer(other) || QuakeGame.IsMonster(other)))
                Hurt(other, piece, piece, RockDamage, QuakeDeathType.Trap);
        });
        if (rock is not null)
        {
            rock.Skin = HasFlag(LavaRock) ? 1 : 0;
            Api.Entities.SetSize(rock, new Vector3(-16f), new Vector3(16f));
        }
    }
}

/// <summary><c>func_laser</c>: a beam that hurts, or a wall of light, which uses switch on and off.</summary>
public sealed class LaserWall : QuakeTriggerEntity
{
    private const int StartsOff = 1;
    private const int Blocks = 2;
    private const int Silent = 4;
    private const int SparesMonsters = 8;
    private const float FlickerInterval = 0.1f;

    private float _alpha;
    private float _damage;
    private float _nextHurt;
    private string _model = "";
    private int _modelIndex;

    public bool IsOn { get; private set; }

    public override void Spawn()
    {
        _alpha = Key("alpha", 0.5f);
        _damage = Map.GetFloat("dmg") switch { 0f => 1f, -1f => 0f, var damage => damage };
        SetShape(HasFlag(Blocks) ? Solid.Bsp : Solid.Trigger, MoveType.None);
        _model = Edict.Model;
        _modelIndex = Edict.ModelIndex;
        ListenToTouch();
        Switch(!HasFlag(StartsOff));
        ThinkAfter(FlickerInterval, Flicker);
    }

    private void Switch(bool on)
    {
        IsOn = on;
        if (HasFlag(Blocks))
            Edict.Solid = on ? Solid.Bsp : Solid.Not;
        Edict.Model = on ? _model : "";
        Edict.ModelIndex = on ? _modelIndex : 0;
        SetOrigin(Origin);
    }

    private void Flicker()
    {
        if (IsOn)
            Edict.Alpha = _alpha * (0.8f + QuakeGame.Random() * 0.4f);
        ThinkAfter(FlickerInterval, Flicker);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        Switch(!IsOn);
        if (activator is null)
            return;
        if (!HasFlag(Silent))
            QuakeGame.Sound(activator, IsOn ? "misc/laser_on.wav" : "misc/laseroff.wav", channel: SoundChannel.Item);
        Game.CenterPrint(activator, IsOn ? Message : Map.GetString("message2"));
    }

    public override void Touch(Entity other)
    {
        if (!IsOn || _damage <= 0f || Now < _nextHurt || other.TakeDamage == DamageMode.No
            || (HasFlag(SparesMonsters) && QuakeGame.IsMonster(other)))
            return;
        _nextHurt = Now + 0.1f;
        Hurt(other, Edict, Edict, _damage, QuakeDeathType.Laser);
    }
}

public enum LightningLinkRole
{
    Start,
    Relay,
    End,
}

/// <summary>
/// <c>ltrail_start</c>, <c>ltrail_relay</c> and <c>ltrail_end</c>: lightning that runs from point to point, each
/// one lighting the next.
/// </summary>
public sealed class LightningLink : QuakeTriggerEntity
{
    private const int Toggles = 1;
    private const int Active = 2;
    private const float Interval = 0.05f;

    private bool _active;
    private float _until;
    private Entity? _activator;

    public LightningLinkRole Role { get; init; }

    public override void Spawn()
    {
        _active = HasFlag(Active);
        if (Role != LightningLinkRole.Start || !_active)
            return;
        _until = float.PositiveInfinity;
        ThinkAfter(0.1f, Strike);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (HasFlag(Toggles))
        {
            // The end of the trail starts it over, but only while it is switched on.
            if (source is LightningLink { Role: LightningLinkRole.End })
            {
                if (!_active)
                    return;
            }
            else
            {
                _active = !_active;
                if (!_active)
                    return;
            }
        }
        _activator = activator;
        if (Role == LightningLinkRole.End)
        {
            ThinkAfter(Key("frags", 0.3f), LightNext);
            return;
        }
        _until = Now + Key("weapon", 0.3f);
        Strike();
    }

    private void Strike()
    {
        if ((QuakeTriggerWorld.FirstNamed(Targets[0]) ?? _activator) is { IsFreed: false } target)
        {
            QuakeGame.Sound(Edict, "weapons/lhit.wav", channel: SoundChannel.VoiceAuto);
            World.Lightning(Origin, target.Origin, Edict, Key("currentammo", 25f), QuakeDeathType.Trap, Interval * 2f);
        }
        if (_until < Now)
            ThinkAfter(Key("frags", 0.3f), LightNext);
        else
            ThinkAfter(Interval, Strike);
    }

    private void LightNext() => FireTargets(_activator);
}

/// <summary><c>item_circuitboard</c>: a thing to find, which fires its targets.</summary>
public sealed class CircuitBoard : QuakeTriggerEntity
{
    private const int Quiet = 1;

    public override void Spawn()
    {
        SetModel(Key("mdl", "progs/fromitz.mdl"));
        SetUpBox(new Vector3(-16f, -16f, -24f), new Vector3(16f, 16f, 32f));
        SetOrigin(Origin);
    }

    public override void Touch(Entity other)
    {
        if (!QuakeGame.IsPlayer(other) || !QuakeGame.IsAlive(other))
            return;
        if (!HasFlag(Quiet))
            Game.CenterPrint(other, $"You got {Key("netname", "the 17-centimeter Fromitz board!")}");
        QuakeGame.Sound(other, Key("noise", "misc/basekey.wav"), channel: SoundChannel.Item);
        FireTargets(other);
        Remove();
    }
}

/// <summary><c>info_player_coop</c>: where players of a cooperative game come in, once the place is open.</summary>
public sealed class CoopSpawnPoint : QuakeTriggerEntity
{
    private const int NeedsUse = 1;

    private readonly HashSet<QuakeWeapon> _weapons = [];
    private bool _closed;

    /// <summary>Players may start here now.</summary>
    public bool IsOpen => _active && !_closed && !Locked;

    private bool _active;

    public override void Spawn()
    {
        if (!Game.Coop)
        {
            Remove();
            return;
        }
        Edict.Solid = Solid.Not;
        _active = HasFlag(NeedsUse) || !HasTargetName;
        _closed = HasFlag(NeedsUse);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null) => _closed = false;

    /// <summary>The team got this far with these weapons; whoever comes back here has them too.</summary>
    internal void Activate(bool active, IEnumerable<QuakeWeapon> weapons)
    {
        _active = active;
        _weapons.Clear();
        if (active)
            _weapons.UnionWith(weapons);
    }

    /// <summary>Gives a player who starts here the weapons of the team, and some ammunition for them.</summary>
    public void Equip(QuakePlayerState state)
    {
        foreach (QuakeWeapon weapon in _weapons)
            state.GiveWeapon(weapon);
        if (Has(QuakeWeapon.Nailgun) || Has(QuakeWeapon.SuperNailgun))
            AtLeast(QuakeAmmo.Nails, 30);
        if (Has(QuakeWeapon.GrenadeLauncher) || Has(QuakeWeapon.RocketLauncher))
            AtLeast(QuakeAmmo.Rockets, 4);
        if (Has(QuakeWeapon.LightningGun))
            AtLeast(QuakeAmmo.Cells, 12);

        bool Has(QuakeWeapon weapon) => state.HasWeapon(weapon);
        void AtLeast(QuakeAmmo ammo, int amount) => state.SetAmmo(ammo, Math.Max(amount, state.GetAmmo(ammo)));
    }
}

/// <summary><c>trigger_activate_coop_spawns</c>: from now on players come in at the points it names.</summary>
public sealed class CoopSpawnSwitch : QuakeTriggerEntity
{
    public override void Spawn()
    {
        if (!Game.Coop)
            Remove();
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        QuakeWeapon[] weapons = [.. Enum.GetValues<QuakeWeapon>()
            .Where(weapon => Game.Players.All.Any(state => state.HasWeapon(weapon)))];
        foreach (CoopSpawnPoint point in World.OfType<CoopSpawnPoint>())
            point.Activate(Targets[0].Length > 0 && point.TargetName == Targets[0], weapons);
    }
}
