using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary>What a breakable is made of: its sounds, its pieces and how they fly.</summary>
internal sealed record BreakableMaterial(string Sound, string ImpactSound, int ImpactOffset, Vector3 BaseVelocity, Vector3 AddedVelocity)
{
    private const int Custom = 10;
    private const int FirstRock = 10;

    private static readonly BreakableMaterial Rock = new("break/rock_impact.wav", "break/rock_i", 1, new(0f, 0f, 50f), new(100f));
    private static readonly BreakableMaterial Wood = new("break/wood_impact.wav", "break/wood_i", 1, new(50f), new(100f, 100f, 50f));
    private static readonly BreakableMaterial Glass = new("break/glass_impact.wav", "break/glass_i", 1, new(50f), new(100f, 100f, 150f));
    private static readonly BreakableMaterial Metal = new("break/metal_impact.wav", "break/metal_i", 1, new(50f, 50f, 100f), new(100f, 100f, 150f));
    private static readonly BreakableMaterial Flesh = new("break/flesh_impact.wav", "gibs/gibhit", 1, new(0f, 0f, 50f), new(100f));
    private static readonly BreakableMaterial Ceramic = new("break/ceramic_impact.wav", "break/ceramic_i", 1, new(50f), new(100f, 100f, 150f));
    private static readonly BreakableMaterial Silent = new("", "", 1, new(50f), new(100f, 100f, 150f));

    /// <summary>Palette colours of the dust, by the number in <c>brkobjects</c>.</summary>
    private static readonly Dictionary<int, byte> DustColors = new()
    {
        [10] = 80, [11] = 48, [12] = 20, [13] = 168, [14] = 32, [15] = 1, [16] = 1, [17] = 0, [18] = 96,
        [20] = 16, [21] = 112, [22] = 80, [23] = 24,
        [30] = 32, [31] = 64, [32] = 96, [33] = 128,
        [40] = 16, [41] = 80, [42] = 48, [43] = 48, [44] = 32,
        [50] = 16, [51] = 80, [52] = 48, [53] = 0, [54] = 16, [55] = 16, [56] = 32, [57] = 16,
        [60] = 64, [61] = 48, [62] = 168, [90] = 96,
    };

    public static BreakableMaterial Of(int style) => style switch
    {
        2 => Wood,
        3 => Glass,
        4 => Metal,
        6 => Flesh,
        9 => Ceramic,
        Custom => Silent,
        _ => Rock,
    };

    public string Impact(int variant) => ImpactSound.Length == 0 ? "" : $"{ImpactSound}{variant + ImpactOffset}.wav";

    public static byte DustOf(int pieces) => DustColors.GetValueOrDefault(pieces, (byte)80);

    /// <summary>The four pieces that go with a number in <c>brkobjects</c>.</summary>
    public static string[] PiecesOf(int pieces)
    {
        switch (pieces)
        {
            case 60:
                return ["progs/gib_4.mdl", "progs/gib_5.mdl", "progs/gib_4.mdl", "progs/gib_3.mdl"];
            case 61:
                return ["progs/gib_p4.mdl", "progs/gib_p5.mdl", "progs/gib_p4.mdl", "progs/gib_p3.mdl"];
            case 62:
                return ["progs/gib_s4.mdl", "progs/gib_s5.mdl", "progs/gib_s4.mdl", "progs/gib_s3.mdl"];
            case 90:
                return PiecesOf(32);
        }
        (string name, int last) = (pieces / 10) switch
        {
            1 => ("rock", 18),
            2 => ("wood", 23),
            3 => ("glass", 33),
            4 => ("metal", 44),
            5 => ("brick", 57),
            _ => ("", 0),
        };
        if (pieces < FirstRock || pieces > last)
            return ["maps/ad_brk/rock01.bsp"];
        int first = pieces % 10 * 4 + 1;
        return [.. Enumerable.Range(first, 4).Select(number => $"maps/ad_brk/{name}{number:00}.bsp")];
    }
}

/// <summary>
/// Something that breaks into pieces when it is shot or used: <c>func_breakable</c> (brushes),
/// <c>func_breakable_spawner</c> (an invisible source of rubble), and the vases and pots (models).
/// </summary>
public class Breakable : QuakeTriggerEntity
{
    private const int StartsOff = 1;
    private const int CannotBeShot = 2;
    private const int Explodes = 4;
    private const int Quiet = 8;
    private const int PiecesHurt = 16;
    private const int MonstersAreSafe = 32;
    private const int QuietPieces = 64;
    private const int UsesDirection = 4096;
    private const int DefaultPieces = 4;

    private BreakableMaterial _material = null!;
    private string[] _pieces = [];
    private string[] _impactSounds = [];
    private string _sound = "";
    private byte _dust;
    private int _amount;
    private float _damage;
    private Vector3 _baseVelocity;
    private Vector3 _addedVelocity;
    private float _spin;
    private float _lifetime;
    private float _gravity;
    private float _direction;
    private bool _active;
    private bool _shootable;

    /// <summary>Throws rubble again and again, and is never there itself.</summary>
    public bool IsSource { get; init; }

    protected virtual int Style => Map.GetInt("style") is >= 1 and <= 6 and var style ? style : 1;

    protected virtual int PieceSet => Map.GetInt("brkobjects") is > 0 and var pieces ? pieces : Style * 10;

    protected virtual string[] DefaultPieceModels => BreakableMaterial.PiecesOf(PieceSet);

    public override void Spawn()
    {
        _direction = Edict.Angles.Y;
        ReadKeys();
        Edict.Angles = Vector3.Zero;
        bool landsOnIt = Map.GetFloat("brktrigjump") != 0f;
        _shootable = !IsSource && !landsOnIt && Map.GetFloat("brktrigmissile") == 0f
            && Map.GetFloat("health") >= 0f && !HasFlag(CannotBeShot);

        if (IsSource)
        {
            if (!HasTargetName)
            {
                Remove();
                return;
            }
            _active = true;
            return;
        }
        if (!HasTargetName && HasFlag(CannotBeShot) && !landsOnIt && Map.GetFloat("brktrigmissile") == 0f)
        {
            Remove();
            return;
        }
        if (!HasFlag(StartsOff))
            Appear();
        else
            Edict.Solid = Solid.Not;
    }

    private void ReadKeys()
    {
        int sound = Map.GetInt("brksound") is > 0 and var ownSound ? ownSound : Style;
        int impact = Map.GetInt("brkimpsound") is > 0 and var ownImpact ? ownImpact : Style;
        _material = BreakableMaterial.Of(sound);
        _sound = _material.Sound.Length > 0 ? _material.Sound : Map.GetString("noise");
        BreakableMaterial impactMaterial = BreakableMaterial.Of(impact);
        _impactSounds = [.. Enumerable.Range(0, 4)
            .Select(variant => Key(variant == 0 ? "noise1" : $"noise{variant + 1}", impactMaterial.Impact(variant)))
            .Where(static name => name.Length > 0)];
        string[] own = [.. Enumerable.Range(1, 4).Select(number => Map.GetString($"brkobj{number}")).Where(static name => name.Length > 0)];
        _pieces = own.Length > 0 ? own : DefaultPieceModels;
        _dust = Map.GetVector("pos1") is { X: > 0f } dust ? (byte)dust.X : BreakableMaterial.DustOf(PieceSet);

        int count = Map.GetInt("count") is > 0 and var pieces ? pieces : DefaultPieces;
        int random = Map.GetInt("cnt") is var more && more == 0 ? DefaultPieces : Math.Max(0, more);
        _amount = count + (int)MathF.Round(QuakeGame.Random() * random);
        _damage = MathF.Max(0f, Map.GetFloat("dmg"));
        if (_damage == 0f)
            _damage = HasFlag(PiecesHurt) ? 2f : HasFlag(Explodes) ? 40f : 0f;
        _baseVelocity = Map.GetVector("brkvelbase") is var baseVelocity && baseVelocity != Vector3.Zero ? baseVelocity : _material.BaseVelocity;
        _addedVelocity = Map.GetVector("brkveladd") is var added && added != Vector3.Zero ? added : _material.AddedVelocity;
        _spin = Map.GetFloat("brkavel") is > 0f and var spin ? spin : 200f;
        _lifetime = Map.GetFloat("brkfade") is > 0f and var fade ? fade : 4f;
        _gravity = Map.GetFloat("brkgravity");
        Delay = 0f;
    }

    /// <summary>Takes the shape in the world.</summary>
    protected virtual void SetUpBody()
    {
        SetUpMover();
        if (_direction != 0f)
            SpawnFlags |= UsesDirection;
    }

    private void Appear()
    {
        _active = true;
        SetUpBody();
        if (!_shootable)
            return;
        float health = MathF.Max(1f, Map.GetFloat("health"));
        if (Map.GetFloat("brkdelaydamage") is > 0f and var delay)
            After(delay, () => SetDamageable(health));
        else
            SetDamageable(health);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (!_active)
            Appear();
        else if (Map.GetFloat("brkdelaydamage") <= 0f || Edict.TakeDamage != DamageMode.No || !_shootable)
            Break(activator);
    }

    public override void Touch(Entity other)
    {
        if (_active && Map.GetFloat("brktrigjump") != 0f && QuakeGame.IsMonster(other) && !QuakeGame.OnGround(other))
            Break(other);
    }

    public override void Damaged(Entity? inflictor, Entity? attacker, float damage, string deathType)
    {
        if (QuakeGame.IsPlayer(attacker) && Map.GetFloat("brktrignoplayer") != 0f)
            return;
        base.Damaged(inflictor, attacker, damage, deathType);
    }

    protected override void Killed(Entity? inflictor, Entity? attacker, string deathType) => Break(attacker);

    private void Break(Entity? activator)
    {
        if (IsRemoved)
            return;
        Vector3 center = IsSource ? Origin : QuakeCombatSystem.CenterOf(Edict);
        if (!HasFlag(Quiet))
            Api.Sound.PlayAt(center, SoundChannel.Auto, _sound, 1f, VortexArena.Common.Gameplay.SoundLevels.AttenNorm);
        if (!IsSource)
        {
            // Out of the way of its own pieces.
            Edict.Solid = Solid.Not;
            Edict.TakeDamage = DamageMode.No;
        }
        Scatter(center, activator);
        FireTargets(activator);
        if (IsSource)
            return;

        if (HasFlag(Explodes))
            Game.Combat.Explode(center, Edict);
        if (_damage > 0f && !HasFlag(PiecesHurt))
            Game.Combat.SplashDamage(Edict, Edict, _damage, Edict, QuakeDeathType.Trap);
        Remove();
    }

    private void Scatter(Vector3 center, Entity? activator)
    {
        Vector3 half = IsSource ? Vector3.Max(Map.GetVector("brkvol"), new Vector3(8f)) : Edict.Size * 0.5f;
        Vector3 forward = Vector3.UnitZ;
        if (HasFlag(UsesDirection))
            forward = _direction >= 0f ? QMath.Forward(new Vector3(0f, _direction, 0f)) : Vector3.Zero;
        else if (activator is not null)
            forward = QMath.Normalize(center - QuakeCombatSystem.CenterOf(activator));
        QMath.AngleVectors(QMath.VecToAngles(forward), out _, out Vector3 right, out Vector3 up);

        for (int i = 0; i < _amount; i++)
        {
            Vector3 place = Debris.PointIn(center - half, center + half);
            if (Api.Trace.PointContents(place) == (int)Contents.Solid)
                continue;
            Vector3 velocity;
            if (forward == Vector3.Zero)
            {
                // -1 throws the pieces up, -2 lets them fall.
                velocity = new Vector3(Prandom.Signed() * _addedVelocity.X * 0.5f, Prandom.Signed() * _addedVelocity.Y * 0.5f,
                    _direction == -2f ? -50f * Prandom.Float() : _baseVelocity.Z + Prandom.Float() * _addedVelocity.Z);
            }
            else
            {
                velocity = forward * (_baseVelocity.X + Prandom.Float() * _addedVelocity.X)
                    + right * (Prandom.Signed() * _addedVelocity.Y)
                    + up * (_baseVelocity.Z + Prandom.Float() * _addedVelocity.Z);
            }
            int bounces = Prandom.Float() < 0.2f ? 2 : 1;
            string model = _pieces[Prandom.RangeInt(0, _pieces.Length)];
            Entity? piece = World.Debris.Throw(model, place, velocity, _lifetime * (1f + Prandom.Float()),
                new Vector3(Prandom.Signed(), Prandom.Signed(), Prandom.Signed()) * _spin,
                (self, other) => PieceHit(self, other, ref bounces));
            if (piece is not null && _gravity > 0f)
                piece.Gravity = _gravity;
        }
        Game.Particles(DustKind, center, _amount * 4, _dust);
    }

    private SmbParticleKind DustKind => Style switch
    {
        2 => SmbParticleKind.Wood,
        3 or 9 => SmbParticleKind.Glass,
        4 => SmbParticleKind.Spark,
        6 => SmbParticleKind.Blood,
        _ => SmbParticleKind.Smoke,
    };

    private void PieceHit(Entity piece, Entity other, ref int bounces)
    {
        if (other.Solid == Solid.Trigger)
            return;
        if (bounces < 1)
        {
            piece.Touch = null;
            piece.Solid = Solid.Not;
            piece.AVelocity = Vector3.Zero;
            return;
        }
        bounces--;
        if (HasFlag(PiecesHurt) && other.TakeDamage != DamageMode.No && !(HasFlag(MonstersAreSafe) && QuakeGame.IsMonster(other)))
            Hurt(other, piece, piece, _damage, QuakeDeathType.Trap);
        if (!HasFlag(QuietPieces) && _impactSounds.Length > 0)
            QuakeGame.Sound(piece, _impactSounds[Prandom.RangeInt(0, _impactSounds.Length)], 1f, 2f);
    }
}

/// <summary>
/// The vases and pots of the Arcane Dimensions mod. <c>brkmdltype</c> picks a shape; -1 any pot of that kind.
/// </summary>
public sealed class BreakableVessel : Breakable
{
    private const int BrokenRing = 15;

    private int _shape;
    private Vector3 _angles;

    /// <summary>11 to 15 are the first set of pots, 21 to 25 the second, 0 a vase.</summary>
    public int Shape { get; init; }

    protected override int Style => 9;

    protected override int PieceSet => 90;

    protected override string[] DefaultPieceModels
    {
        get
        {
            string kind = _shape == 0 ? "vase1" : _shape <= BrokenRing ? "pot1" : "pot2";
            return [.. Enumerable.Range(1, 4).Select(number => $"progs/brk_{kind}part{number}.mdl")];
        }
    }

    public override void Spawn()
    {
        _shape = Shape;
        // "Any pot" does not pick the broken ring that lies on the floor.
        if (Shape is > 0 and not BrokenRing and not 25 && Map.GetInt("brkmdltype") < 0)
            _shape = Shape / 10 * 10 + 1 + Prandom.RangeInt(0, 4);
        _angles = new Vector3(0f, Edict.Angles.Y > 0f ? Edict.Angles.Y : Prandom.Float() * 359f, 0f);
        base.Spawn();
    }

    protected override void SetUpBody()
    {
        string model = _shape == 0
            ? "progs/brk_vase1.mdl"
            : $"progs/brk_pot{_shape / 10}{"abcda"[_shape % 10 - 1]}{(_shape % 10 == 5 ? "flr" : "")}.mdl";
        SetModel(Key("mdl", model));
        (Vector3 mins, Vector3 maxs) = Bounds();
        if (Map.GetVector("bbmins") is var ownMins && ownMins != Vector3.Zero)
            mins = ownMins;
        if (Map.GetVector("bbmaxs") is var ownMaxs && ownMaxs != Vector3.Zero)
            maxs = ownMaxs;
        SetUpBox(mins, maxs, Solid.BBox);
        Edict.Angles = _angles;
        Edict.Skin = Map.GetInt("exactskin");
        if (_shape == 0)
            Edict.Frame = Map.GetInt("brkmdltype");
    }

    private (Vector3 Mins, Vector3 Maxs) Bounds() => _shape switch
    {
        0 => Map.GetInt("brkmdltype") is 2 or 3
            ? (new(-16f), new(16f, 16f, 24f))
            : (new(-8f, -8f, -16f), new(8f, 8f, 16f)),
        12 or 22 => (new(-10f, -10f, -16f), new(10f, 10f, 16f)),
        14 or 24 => (new(-12f, -12f, -16f), new(12f, 12f, 32f)),
        15 => (new(-20f, -20f, -16f), new(20f, 20f, 12f)),
        25 => (new(-20f, -20f, -16f), new(20f, 20f, 8f)),
        _ => (new(-16f), new(16f, 16f, 32f)),
    };
}

/// <summary><c>func_breakable_wall</c>: the broken wall that takes the place of a whole one.</summary>
public sealed class BrokenWall : QuakeTriggerEntity
{
    private const int StartsOn = 1;
    private const int IsSolid = 2;
    private const int FadesOut = 4;

    private bool _shown;
    private bool _usedUp;

    public override void Spawn()
    {
        Edict.Angles = Vector3.Zero;
        SetUpMover();
        Show(HasFlag(StartsOn));
    }

    private void Show(bool shown)
    {
        _shown = shown;
        Edict.Solid = shown && HasFlag(IsSolid) ? Solid.Bsp : Solid.Not;
        Edict.Effects = shown ? Edict.Effects & ~EffectFlags.NoDraw : Edict.Effects | EffectFlags.NoDraw;
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (_usedUp)
            return;
        _usedUp = Wait < 0f || HasFlag(FadesOut);
        Show(!_shown);
        if (_shown && HasFlag(FadesOut))
            After(Key("waitmin", 4f) * (1f + QuakeGame.Random()), Remove);
    }
}

/// <summary><c>trigger_monsterbreak</c>: wakes a monster (<c>target2</c>) and breaks what it stands behind.</summary>
public sealed class MonsterBreakTrigger : QuakeTriggerEntity
{
    private const int NoPause = 1;

    private bool _usedUp;

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (_usedUp || Locked)
            return;
        _usedUp = true;
        FireTargets(activator, silent: true, TargetSlots.Second);
        if (HasFlag(NoPause))
            FireTargets(activator, silent: true, TargetSlots.First);
        else
            ThinkAfter(Wait <= 0f ? 0.2f : Wait, () => FireTargets(activator, silent: true, TargetSlots.First));
    }

    public override void Spawn()
    {
    }
}

/// <summary><c>wall_explode</c>: a wall that blows up when it is touched, shot or used.</summary>
public sealed class ExplodingWall : QuakeTriggerEntity
{
    private const int Glass = 2;

    private bool _touched;

    public override void Spawn()
    {
        Edict.Angles = Vector3.Zero;
        SetUpMover();
        if (!HasTargetName && Map.GetFloat("health") is > 0f and var health)
            SetDamageable(health);
    }

    public override void Touch(Entity other)
    {
        if (_touched || HasTargetName || Edict.MaxHealth > 0f || !QuakeGame.IsPlayer(other))
            return;
        _touched = true;
        ThinkAfter(0.1f, () => Burst(other));
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (HasTargetName)
            Burst(activator);
    }

    protected override void Killed(Entity? inflictor, Entity? attacker, string deathType) => Burst(attacker);

    private void Burst(Entity? activator)
    {
        if (IsRemoved)
            return;
        int type = Math.Clamp(Map.GetInt("walltype"), 0, 9);
        Vector3 center = QuakeCombatSystem.CenterOf(Edict);
        string sound = type switch
        {
            1 => "enviro/physics/wallexpl.wav",
            Glass => "enviro/physics/glass.wav",
            _ => "weapons/r_exp3.wav",
        };
        Api.Sound.PlayAt(center, SoundChannel.Auto, sound, 1f, VortexArena.Common.Gameplay.SoundLevels.AttenNorm);
        Edict.Solid = Solid.Not;
        int amount = Map.GetInt("style") switch { 1 => 7, 2 => 10, _ => 5 };
        for (int i = 0; i < amount; i++)
        {
            Entity? piece = World.Debris.Throw(type == Glass ? "progs/glass.mdl" : "progs/rubble.mdl",
                Debris.PointIn(Edict.AbsMin, Edict.AbsMax), Debris.BurstVelocity(0f), 10f + 10f * QuakeGame.Random(),
                new Vector3(300f, 100f, 200f), type == Glass ? GlassHit : RubbleHit);
            if (piece is null)
                break;
            piece.Skin = type == Glass ? Prandom.RangeInt(0, 3) : type;
            piece.Frame = type == Glass ? 0f : Prandom.RangeInt(0, 4);
        }
        FireTargets(activator);
        Remove();
    }

    private void GlassHit(Entity piece, Entity other) => PieceHit(piece, glass: true);

    private void RubbleHit(Entity piece, Entity other) => PieceHit(piece, glass: false);

    private void PieceHit(Entity piece, bool glass)
    {
        float random = QuakeGame.Random();
        if (random >= 0.9f)
        {
            World.Debris.Remove(piece);
            return;
        }
        int variant = random < 0.4f ? 1 : random < 0.7f ? 2 : 3;
        QuakeGame.Sound(piece, glass ? "enviro/physics/glassbit.wav" : $"enviro/physics/piece{variant}.wav");
        if (piece.Velocity == Vector3.Zero)
            piece.AVelocity = Vector3.Zero;
    }
}

/// <summary><c>func_rubble</c>: throws pieces of rock when used.</summary>
public sealed class RubbleThrower : QuakeTriggerEntity
{
    private const float Damage = 10f;

    /// <summary>1 to 3 for the size of the pieces, 0 for any.</summary>
    public int Size { get; init; }

    public override void Spawn()
    {
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        int amount = Math.Max(1, Map.GetInt("count"));
        for (int i = 0; i < amount; i++)
        {
            // The mission pack's models are numbered out of order: 1 small, 3 middle, 2 large.
            string model = (Size == 0 ? Prandom.RangeInt(1, 4) : Size) switch
            {
                1 => "progs/rubble1.mdl",
                2 => "progs/rubble3.mdl",
                _ => "progs/rubble2.mdl",
            };
            var velocity = new Vector3(70f * Prandom.Signed(), 70f * Prandom.Signed(), 140f + 70f * Prandom.Float());
            float nextHit = 0f;
            World.Debris.Throw(model, Origin, velocity, 13f + 10f * Prandom.Float(), Debris.RandomSpin(600f), (piece, other) =>
            {
                if (Now < nextHit || other.TakeDamage == DamageMode.No)
                    return;
                nextHit = Now + 0.1f;
                Hurt(other, piece, piece, Damage, QuakeDeathType.Trap);
                QuakeGame.Sound(piece, "zombie/z_hit.wav");
            });
        }
    }
}
