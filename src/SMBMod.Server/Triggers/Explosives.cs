using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary><c>func_exploder</c>: one explosion when it is used.</summary>
public sealed class Exploder : QuakeTriggerEntity
{
    private const float SmallExplosion = 120f;

    private float _damage;
    private float _volume;
    private float _attenuation;
    private bool _used;

    public override void Spawn()
    {
        _damage = MathF.Max(0f, Key("dmg", SmallExplosion));
        _attenuation = Key("speed", 1f);
        _volume = Key("volume", 1f);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (_used)
            return;
        _used = true;
        float delay = Delay;
        Delay = 0f;
        if (delay > 0f)
            After(delay, () => Explode(activator));
        else
            Explode(activator);
    }

    private void Explode(Entity? activator)
    {
        FireTargets(activator);
        Game.Combat.SplashDamage(Edict, activator, _damage, null, QuakeDeathType.Trap);
        Game.Combat.Explode(Origin, Edict, sample: "");
        Api.Sound.PlayAt(Origin, SoundChannel.TriggerAuto, _damage < SmallExplosion ? "misc/shortexp.wav" : "misc/longexpl.wav", _volume, _attenuation);
        Remove();
    }
}

/// <summary><c>func_multi_exploder</c>: a volume full of explosions for a while.</summary>
public sealed class ExplosionField : QuakeTriggerEntity
{
    private float _damage;
    private float _volume;
    private float _attenuation;
    private float _until;
    private bool _used;

    public override void Spawn()
    {
        SetUpVolume();
        IgnoreTouch();
        Edict.Solid = Solid.Not;
        _damage = MathF.Max(0f, Key("dmg", 120f));
        _attenuation = Key("speed", 1f);
        _volume = Key("volume", 0.5f);
        Wait = Key("wait", 0.25f);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (_used)
            return;
        _used = true;
        float delay = Delay;
        Delay = 0f;
        ThinkAfter(delay, () =>
        {
            _until = Now + Key("duration", 1f);
            FireTargets(activator);
            Explode(activator);
        });
    }

    private void Explode(Entity? activator)
    {
        if (Now > _until)
        {
            Remove();
            return;
        }
        Vector3 place = Debris.PointIn(Edict.AbsMin, Edict.AbsMax);
        // Splash damage needs an entity at the centre of the explosion.
        Entity center = Api.Entities.Spawn();
        Api.Entities.SetOrigin(center, place);
        Game.Combat.SplashDamage(center, activator, _damage, null, QuakeDeathType.Trap);
        Game.Combat.Explode(place, center, sample: "");
        Api.Entities.Remove(center);
        Api.Sound.PlayAt(place, SoundChannel.TriggerAuto, "misc/shortexp.wav", _volume, _attenuation);
        ThinkAfter(Wait, () => Explode(activator));
    }
}

/// <summary>
/// The exploding boxes: <c>misc_explobox</c> and its kin stand on the ground, <c>func_explobox</c> and
/// <c>func_explode</c> are brushes of the map.
/// </summary>
public sealed class ExplosiveBox : QuakeTriggerEntity
{
    private const float FuseWhenShot = 0.15f;
    private const float FuseWhenUsed = 0.1f;
    private const float LongestDrop = 250f;

    private float _damage;
    private bool _lit;

    /// <summary>The models to choose from; none for the map's own brushes.</summary>
    public string[] Models { get; init; } = [];

    public override void Spawn()
    {
        Edict.Angles = Vector3.Zero;
        _damage = MathF.Max(0f, Key("dmg", 160f));
        if (Models.Length == 0)
        {
            SetShape(Solid.Bsp, MoveType.Push);
        }
        else
        {
            Edict.Solid = Solid.Bsp;
            Edict.MoveType = MoveType.None;
            SetModel(Models[Prandom.RangeInt(0, Models.Length)]);
            // Without the model file there still is a barrel to shoot at.
            if (Edict.Size == Vector3.Zero)
            {
                Edict.Solid = Solid.BBox;
                Api.Entities.SetSize(Edict, Vector3.Zero, new Vector3(32f, 32f, 64f));
            }
            if (!Drop())
                return;
        }
        SetDamageable(Key("health", 20f));
    }

    private bool Drop()
    {
        Vector3 start = Origin + new Vector3(0f, 0f, 2f);
        TraceResult trace = Api.Trace.Trace(start, Edict.Mins, Edict.Maxs, start - new Vector3(0f, 0f, LongestDrop + 6f), MoveFilter.WorldOnly, Edict);
        if (trace.StartSolid || trace.AllSolid)
            return true;
        if (trace.Fraction >= 1f)
        {
            World.Warn($"{ClassName} at {Origin} fell out of the level.");
            Remove();
            return false;
        }
        SetOrigin(trace.EndPos);
        return true;
    }

    protected override void Killed(Entity? inflictor, Entity? attacker, string deathType) => Light(attacker, FuseWhenShot);

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null) => Light(activator, FuseWhenUsed);

    private void Light(Entity? culprit, float fuse)
    {
        if (_lit)
            return;
        _lit = true;
        Edict.TakeDamage = DamageMode.No;
        After(fuse, () => Explode(culprit));
    }

    private void Explode(Entity? culprit)
    {
        Vector3 center = (Edict.AbsMin + Edict.AbsMax) * 0.5f;
        Game.Combat.SplashDamage(Edict, culprit, _damage, Edict, QuakeDeathType.Trap);
        Game.Combat.Explode(center + new Vector3(0f, 0f, 32f), Edict);
        Game.Particles(SmbParticleKind.Spark, center, 255, 75);
        FireTargets(culprit);
        Remove();
    }
}

/// <summary>
/// <c>trigger_explosion</c>: explodes when it is used; with a brush model it is a solid thing that can be shot.
/// </summary>
public sealed class ExplosionTrigger : QuakeTriggerEntity
{
    private const int Harmless = 1;

    private bool _used;

    public override void Spawn()
    {
        if (Map.GetString("model").Length == 0)
            return;
        SetShape(Solid.Bsp, MoveType.Push);
        SetDamageable(Key("health", 20f));
    }

    protected override void Killed(Entity? inflictor, Entity? attacker, string deathType)
    {
        Edict.TakeDamage = DamageMode.No;
        FireTargets(attacker);
        Remove();
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (_used)
            return;
        _used = true;
        float delay = Delay;
        Delay = 0f;
        if (delay > 0f)
            After(delay, () => Explode(activator));
        else
            Explode(activator);
    }

    private void Explode(Entity? activator)
    {
        FireTargets(activator);
        if (!HasFlag(Harmless))
            Game.Combat.SplashDamage(Edict, activator, 120f, null, QuakeDeathType.Trap);
        Game.Combat.Explode((Edict.AbsMin + Edict.AbsMax) * 0.5f, Edict);
        Remove();
    }
}

/// <summary><c>target_explosion</c>: a number of explosions around a point, every time it is used.</summary>
public sealed class ExplosionTarget : QuakeTriggerEntity
{
    private const int BlobSound = 1;
    private const int OtherLook = 2;

    private int _count;
    private int _done;
    private float _spread;
    private float _firstDelay;
    private Vector3 _area;

    public override void Spawn()
    {
        _count = Map.GetInt("count") switch { 0 => 1, -1 => 0, var count => count };
        Wait = Key("wait", 1f);
        _spread = Map.GetFloat("rand");
        _area = Map.GetVector("size");
        _firstDelay = Delay;
        Delay = 0f;
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        _done = 0;
        if (_firstDelay > 0f)
            ThinkAfter(_firstDelay, () => Explode(activator));
        else
            Explode(activator);
    }

    private void Explode(Entity? activator)
    {
        StopThinking();
        Vector3 center = Origin;
        SetOrigin(center + Debris.PointIn(-_area * 0.5f, _area * 0.5f));
        if (Map.GetFloat("dmg") is > 0f and var damage)
            Game.Combat.SplashDamage(Edict, activator, damage, null, QuakeDeathType.HurtTrigger);
        Game.Combat.Explode(Origin, Edict, HasFlag(OtherLook) ? SmbParticleKind.TarExplosion : SmbParticleKind.Explosion,
            HasFlag(BlobSound) ? "blob/death1.wav" : "weapons/r_exp3.wav");
        SetOrigin(center);
        FireTargets(activator);
        _done++;
        if (!IsRemoved && _done < World.CountFor(_count))
            ThinkAfter(Wait + QuakeGame.Random() * _spread, () => Explode(activator));
    }
}
