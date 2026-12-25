using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Diagnostics;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;

namespace SMBMod.Server.Monsters;

/// <summary>
/// An engine entity as the monster scripts see it: the QuakeC field names, with everything the engine or the rest of the
/// mod knows about stored there, and the monsters' own fields (<c>QuakeMonsterEntity.Fields.cs</c>) here.
///
/// The rules of QuakeC entities hold: there is one <see cref="Ent"/> per engine entity, a field that points at nothing or
/// at a removed entity reads as <see cref="World"/>, and an entity used as a condition is false when it is the world.
/// </summary>
internal sealed partial class Ent
{
    private static readonly ConditionalWeakTable<Entity, Ent> Table = new();

    private const int HostFlags = 0x1FFF;

    private int _flags;
    private float _movetype;
    private bool _moves;
    private Action<Ent>? _think;
    private Action<Ent, Ent>? _touch, _blocked;
    private Action<Ent, Ent, Ent>? _use;

    private Ent(Entity host) => Host = host;

    /// <summary>The engine entity.</summary>
    public Entity Host { get; }

    /// <summary>Entity 0: the map itself, and what "no entity" means in QuakeC.</summary>
    public static Ent World { get; private set; } = NewWorld("");

    /// <summary>The script view of an engine entity; the world for none or a removed one.</summary>
    public static Ent Of(Entity? host)
    {
        if (host is null || host.IsFreed) return World;
        return host == World.Host ? World : Table.GetValue(host, static e => new Ent(e));
    }

    /// <summary>A new map: a clean world entity.</summary>
    public static void ResetWorld(string mapName) => World = NewWorld(mapName);

    private static Ent NewWorld(string mapName) => new(new Entity { ClassName = "worldspawn", Model = $"maps/{mapName}.bsp" });

    /// <summary>The engine entity, or null for the world, as the engine's own calls want it.</summary>
    public Entity? HostOrNull => ReferenceEquals(this, World) || Host.IsFreed ? null : Host;

    private SmbState S => Host.Smb();

    private static Ent Live(Ent? e) => e is null || e.Host.IsFreed ? World : e;

    public static implicit operator bool(Ent? e) => e is not null && !ReferenceEquals(e, World) && !e.Host.IsFreed;
    public static bool operator ==(Ent? a, Ent? b) => ReferenceEquals(a, b);
    public static bool operator !=(Ent? a, Ent? b) => !ReferenceEquals(a, b);
    public override bool Equals(object? obj) => ReferenceEquals(this, obj);
    public override int GetHashCode() => RuntimeHelpers.GetHashCode(this);
    public override string ToString() => Host.ToString();

    /// <summary>One of the entity's limbs, chosen by which one it is (QuakeC field pointers).</summary>
    public Ent this[EntitySlot slot]
    {
        get => slot.Get(this);
        set => slot.Set(this, value);
    }

    // ---- place and shape ----------------------------------------------------------------------------------------------

    public Vector3 Origin { get => Host.Origin; set => Host.Origin = value; }
    public Vector3 Oldorigin { get => Host.OldOrigin; set => Host.OldOrigin = value; }
    public Vector3 Velocity { get => Host.Velocity; set => Host.Velocity = value; }
    public Vector3 Angles { get => Host.Angles; set => Host.Angles = value; }
    public Vector3 Avelocity { get => Host.AVelocity; set => Host.AVelocity = value; }
    public Vector3 Mins { get => Host.Mins; set => Host.Mins = value; }
    public Vector3 Maxs { get => Host.Maxs; set => Host.Maxs = value; }
    public Vector3 Size { get => Host.Size; set => Host.Size = value; }
    public Vector3 Absmin { get => Host.AbsMin; set => Host.AbsMin = value; }
    public Vector3 Absmax { get => Host.AbsMax; set => Host.AbsMax = value; }
    public Vector3 ViewOfs { get => Host.ViewOfs; set => Host.ViewOfs = value; }
    public Vector3 Punchangle { get => Host.PunchAngle; set => Host.PunchAngle = value; }
    public Vector3 VAngle { get => Qc.IsPlayer(Host) ? Qc.ViewAngles(Host) : Host.ViewAngles; set => Host.ViewAngles = value; }

    // In QuakeC a field that was never set is zero, which the engine shows as "normal"; the host stores the normal value
    // itself. A script that writes the normal value must read the same back (it multiplies with it), so what was written
    // is remembered for as long as nobody else changes it.
    private float _scale, _alpha;
    private Vector3 _colormod;

    /// <summary>The tint; zero means none, as in QuakeC.</summary>
    public Vector3 Colormod
    {
        get => S.ColorMod == Vector3.One ? _colormod == Vector3.One ? Vector3.One : Vector3.Zero : S.ColorMod;
        set => S.ColorMod = (_colormod = value) == Vector3.Zero ? Vector3.One : value;
    }

    /// <summary>The size factor; zero means normal size.</summary>
    public float Scale
    {
        get => S.Scale == 1f ? _scale == 1f ? 1f : 0f : S.Scale;
        set => S.Scale = (_scale = value) == 0f ? 1f : value;
    }

    /// <summary>The opacity; zero means solid.</summary>
    public float Alpha
    {
        get => Host.Alpha == 1f ? _alpha == 1f ? 1f : 0f : Host.Alpha;
        set => Host.Alpha = (_alpha = value) == 0f ? 1f : value;
    }

    // ---- numbers the engine uses --------------------------------------------------------------------------------------

    public float Health
    {
        get => Host.Health;
        set
        {
            if (ReferenceEquals(this, World)) return;
            if (Qc.IsPlayer(Host)) Host.SetResourceExplicit(ResourceType.Health, value);
            else Host.Health = value;
        }
    }

    public float MaxHealth { get => Host.MaxHealth; set => Host.MaxHealth = value; }
    public float Armorvalue { get => Host.GetResource(ResourceType.Armor); set => Host.SetResourceExplicit(ResourceType.Armor, value); }
    public float Frame { get => Host.Frame; set => Host.Frame = value; }
    public float Skin { get => Host.Skin; set => Host.Skin = value; }
    public float Modelindex { get => Host.ModelIndex; set => Host.ModelIndex = (int)value; }
    public float Nextthink { get => Host.NextThink; set => Host.NextThink = value; }
    public float Ltime { get => Host.LTime; set => Host.LTime = value; }
    public float Deadflag { get => (int)Host.DeadState; set => Host.DeadState = (DeadFlag)(int)value; }
    public float Takedamage { get => (int)Host.TakeDamage; set => SetTakedamage((DamageMode)(int)value); }
    public float Solid { get => (int)Host.Solid; set => Host.Solid = (Solid)(int)value; }
    public float Waterlevel { get => Host.WaterLevel; set => Host.WaterLevel = (int)value; }
    public float Watertype { get => Host.WaterType; set => Host.WaterType = (int)value; }
    public float Gravity { get => Host.Gravity; set => Host.Gravity = value; }
    public float Bouncefactor { get => Host.BounceFactor; set => Host.BounceFactor = value; }
    public float Bouncestop { get => Host.BounceStop; set => Host.BounceStop = value; }
    public float Frags { get => Host.Frags; set => Host.Frags = value; }
    public int Effects { get => Host.Effects; set => Host.Effects = value; }
    public int Spawnflags { get => Host.SpawnFlags; set => Host.SpawnFlags = value; }
    public int Dphitcontentsmask { get => Host.DpHitContentsMask; set => Host.DpHitContentsMask = value; }

    public int Flags
    {
        get => (int)Host.Flags & HostFlags | _flags;
        set
        {
            if ((((int)Host.Flags ^ value) & MonsterRuntime.FlMonster) != 0) MonsterRuntime.MonstersChanged();
            Host.Flags = (EntFlags)(value & HostFlags);
            _flags = value & ~HostFlags;
            if (_moves) SyncMovement();
        }
    }

    /// <summary>
    /// How it moves. A monster that flies or swims only goes where its script puts it: the engine would let it fall, so it
    /// is told the monster does not move by itself.
    /// </summary>
    public float Movetype
    {
        get => _moves && Host.MoveType == HostMovement() ? _movetype : (int)Host.MoveType;
        set
        {
            _movetype = value;
            _moves = true;
            SyncMovement();
        }
    }

    public float MoveMovetype { get => Movetype; set => Movetype = value; }

    private MoveType HostMovement()
        => (MoveType)(int)_movetype == MoveType.Step && (Host.Flags & (EntFlags.Fly | EntFlags.Swim)) != 0 ? MoveType.None : (MoveType)(int)_movetype;

    private void SyncMovement() => Host.MoveType = HostMovement();

    private void SetTakedamage(DamageMode mode)
    {
        Host.TakeDamage = mode;
        if (mode != DamageMode.No && !ReferenceEquals(this, World)) MonsterRuntime.ListenForDamage(Host);
    }

    // ---- ammunition and resistance ------------------------------------------------------------------------------------

    public float AmmoShells { get => Qc.Ammo(Host, QuakeAmmo.Shells); set => Qc.SetAmmo(Host, QuakeAmmo.Shells, value); }
    public float AmmoNails { get => Qc.Ammo(Host, QuakeAmmo.Nails); set => Qc.SetAmmo(Host, QuakeAmmo.Nails, value); }
    public float AmmoRockets { get => Qc.Ammo(Host, QuakeAmmo.Rockets); set => Qc.SetAmmo(Host, QuakeAmmo.Rockets, value); }
    public float AmmoCells { get => Qc.Ammo(Host, QuakeAmmo.Cells); set => Qc.SetAmmo(Host, QuakeAmmo.Cells, value); }
    public float AmmoLavaNails { get => Qc.Ammo(Host, QuakeAmmo.LavaNails); set => Qc.SetAmmo(Host, QuakeAmmo.LavaNails, value); }
    public float AmmoPlasma { get => Qc.Ammo(Host, QuakeAmmo.Plasma); set => Qc.SetAmmo(Host, QuakeAmmo.Plasma, value); }
    public float AmmoMultiRockets { get => Qc.Ammo(Host, QuakeAmmo.MultiRockets); set => Qc.SetAmmo(Host, QuakeAmmo.MultiRockets, value); }
    public float AmmoDrills { get => Qc.Ammo(Host, QuakeAmmo.Drills); set => Qc.SetAmmo(Host, QuakeAmmo.Drills, value); }

    public float ResistShells { get => S.ResistShells; set => S.ResistShells = value; }
    public float ResistNails { get => S.ResistNails; set => S.ResistNails = value; }
    public float ResistRockets { get => S.ResistRockets; set => S.ResistRockets = value; }
    public float ResistCells { get => S.ResistCells; set => S.ResistCells = value; }

    public bool Reflectplasma
    {
        get => (S.Traits & TargetTraits.ReflectsPlasma) != 0;
        set => S.Traits = value ? S.Traits | TargetTraits.ReflectsPlasma : S.Traits & ~TargetTraits.ReflectsPlasma;
    }

    // ---- shared with the weapons --------------------------------------------------------------------------------------

    public float Dmg { get => S.Dmg; set => S.Dmg = value; }
    public float SpawnTime { get => S.SpawnTime; set => S.SpawnTime = value; }
    public string Projectiledeathtype { get => S.DeathType; set => S.DeathType = value; }
    public bool Candrag { get => S.CanDrag; set => S.CanDrag = value; }
    /// <summary>The weapon in the hand; what a hand holds is what its owner has selected.</summary>
    public QuakeWeaponId MWeapon { get => Holder.S.Selected; set => Holder.S.Selected = value; }
    private Ent Holder => _holder ?? this;
    private Ent? _holder;
    private Ent? _hand;

    /// <summary>The hand that holds the weapon: a thing of its own that is not on the map.</summary>
    public Ent WeaponHand
        => _hand ??= new Ent(new Entity { ClassName = "weaponentity", Owner = HostOrNull }) { _holder = this, WeaponentityFld = Slot.Weapon };

    private float _attackFinished;

    /// <summary>No new shot before this time.</summary>
    public float WeaponAttackFinished
    {
        get => Qc.IsPlayer(Host) ? QuakeWeaponRegistry.Context(Host, 0).AttackFinished : _attackFinished;
        set
        {
            if (Qc.IsPlayer(Host)) QuakeWeaponRegistry.Context(Host, 0).AttackFinished = value;
            else _attackFinished = value;
        }
    }

    public float StatMana { get => S.Mana; set => S.Mana = value; }

    /// <summary>Whether a player who plays with the Star floats like a balloon.</summary>
    public float StatKirbyState
    {
        get => S.Kirby.Flying ? MonsterRuntime.KirbyFlying : MonsterRuntime.KirbyNormal;
        set => S.Kirby.Flying = value == MonsterRuntime.KirbyFlying;
    }

    /// <summary>The monster whose power the player uses.</summary>
    public QuakeMonsterId StatKirbyType => QuakeMonsterRegistry.Find(S.Kirby.Ability)?.Id ?? QuakeMonsterId.None;

    public float StatKirbyJumps, StatKirbyZaptime;
    /// <summary>The champion Nyx walks unseen.</summary>
    public bool StatNyxInvis;
    public Ent Charmer { get => Of(S.Charmer); set => S.Charmer = value.HostOrNull; }

    /// <summary>Things of one group do not hit each other: an entity or a group name.</summary>
    public object? Clipgroup
    {
        get => S.ClipGroup is Entity e ? Of(e) : S.ClipGroup;
        set => S.ClipGroup = value is Ent e ? e.HostOrNull : value;
    }

    /// <summary>The champion a player has turned into, by its QuakeC name.</summary>
    public string? MChampion;

    /// <summary>What a client should draw instead of the plain model.</summary>
    public string Visual = "";

    public float DmgTime, SwallowTime;
    public float Classlock;
    public bool Confusing, TargetRandom;

    public bool Charmed;

    /// <summary>What kind of monster this is; <see cref="QuakeMonsterScript.None"/> for everything else.</summary>
    public QuakeMonsterScript Monsterdef = QuakeMonsterScript.None;

    // ---- links --------------------------------------------------------------------------------------------------------

    public Ent Owner { get => Of(Host.Owner); set => Host.Owner = value.HostOrNull; }
    public Ent Enemy { get => Of(Host.Enemy); set => Host.Enemy = value.HostOrNull; }
    public Ent Goalentity { get => Of(Host.GoalEntity); set => Host.GoalEntity = value.HostOrNull; }
    public Ent Groundentity { get => Of(Host.GroundEntity); set => Host.GroundEntity = value.HostOrNull; }
    public Ent TagEntity { get => Live(_tagEntity); set => _tagEntity = value; }
    private Ent? _tagEntity;
    public string TagName = "";
    public Ent Chain { get => Of(Host.Chain); set => Host.Chain = value.HostOrNull; }
    public Ent Aiment { get => Of(Host.Aiment); set => Host.Aiment = value.HostOrNull; }
    public Ent DmgInflictor { get => Of(Host.DmgInflictor); set => Host.DmgInflictor = value.HostOrNull; }

    // ---- names --------------------------------------------------------------------------------------------------------

    public string Classname { get => Host.ClassName; set => Host.ClassName = value; }
    public string Model { get => Host.Model; set => Host.Model = value; }
    public string Netname { get => Host.NetName; set => Host.NetName = value; }
    public string Message { get => Host.Message; set => Host.Message = value; }
    public string Target { get => Host.Target; set => Host.Target = value; }
    public string Target2 { get => Host.Target2; set => Host.Target2 = value; }
    public string Target3 { get => Host.Target3; set => Host.Target3 = value; }
    public string Target4 { get => Host.Target4; set => Host.Target4 = value; }
    public string Killtarget { get => Host.KillTarget; set => Host.KillTarget = value; }

    public string Targetname
    {
        get => Host.TargetName;
        set => MapMover.SetTargetName(Host, value);
    }

    // ---- callbacks ----------------------------------------------------------------------------------------------------

    public Action<Ent>? Think
    {
        get => Host.Think == RunThink ? _think : null;
        set
        {
            _think = value;
            Host.Think = value is null ? null : RunThink;
        }
    }

    public Action<Ent, Ent>? Touch
    {
        get => Host.Touch == RunTouch ? _touch : null;
        set
        {
            _touch = value;
            Host.Touch = value is null ? null : RunTouch;
        }
    }

    public Action<Ent, Ent>? Blocked
    {
        get => Host.Blocked == RunBlocked ? _blocked : null;
        set
        {
            _blocked = value;
            Host.Blocked = value is null ? null : RunBlocked;
        }
    }

    /// <summary>Self, who set it off, and the entity that fired it.</summary>
    public Action<Ent, Ent, Ent>? Use
    {
        get
        {
            if (Host.Use is not { } use) return null;
            return use == RunUse ? _use : (self, actor, _) => use(self.Host, (actor ? actor : self).Host);
        }
        set
        {
            _use = value;
            Host.Use = value is null ? null : RunUse;
        }
    }

    private static readonly EntityThink RunThink = static e =>
    {
        Ent self = Of(e);
        Guard(self, self._think, static (self, think) => think?.Invoke(self));
    };

    private static readonly EntityTouch RunTouch = static (e, other) =>
    {
        if (e.IsFreed) return;
        Ent self = Of(e);
        Ent toucher = Of(other);
        if (self.S.IsProjectile && MonsterRuntime.SameClipgroup(self, toucher))
        {
            MonsterRuntime.PassThrough(self, toucher);
            return;
        }
        Guard(self, toucher, static (self, other) => self._touch?.Invoke(self, other));
    };

    private static readonly EntityTouch RunBlocked = static (e, other) =>
    {
        Ent self = Of(e);
        Guard(self, Of(other), static (self, other) => self._blocked?.Invoke(self, other));
    };

    private static readonly EntityUse RunUse = static (e, activator) =>
    {
        Ent self = Of(e);
        Guard(self, Of(activator), static (self, actor) => self._use?.Invoke(self, actor, actor));
    };

    /// <summary>The engine calls these itself: a mistake in one script must not stop the server, so its entity goes instead.</summary>
    private static void Guard<T>(Ent self, T argument, Action<Ent, T> call)
    {
        try
        {
            call(self, argument);
        }
        catch (Exception e)
        {
            Log.Warn($"[smb-quake] {self.Classname} is removed after a mistake in its script: {e}");
            MonsterRuntime.Delete(self);
        }
    }

    // ---- map keys -----------------------------------------------------------------------------------------------------

    private static float ToFloat(string value)
        => float.TryParse(value.AsSpan().Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float number) ? number : 0f;

    private static Vector3 ToVector(string value)
    {
        string[] parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return new Vector3(parts.Length > 0 ? ToFloat(parts[0]) : 0f, parts.Length > 1 ? ToFloat(parts[1]) : 0f, parts.Length > 2 ? ToFloat(parts[2]) : 0f);
    }
}

/// <summary>Which of an entity's own entity fields is meant, such as the left or the right hand (a QuakeC field pointer).</summary>
internal sealed record EntitySlot(Func<Ent, Ent> Get, Action<Ent, Ent> Set);
