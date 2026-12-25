using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary>Where a mover or a switch is.</summary>
public enum TriggerState : byte
{
    Top,
    Bottom,
    Up,
    Down,
}

/// <summary>Which of the four target keys to fire.</summary>
[Flags]
public enum TargetSlots : byte
{
    First = 1,
    Second = 2,
    Third = 4,
    Fourth = 8,
    All = First | Second | Third | Fourth,
}

/// <summary>
/// A brush or point entity of a Quake map. The host's <see cref="Entity"/> carries what the engine needs to
/// move, link and network it; this class carries its behaviour.
/// </summary>
/// <remarks>
/// A subclass sets itself up in <see cref="Spawn"/> and overrides the events it reacts to. Every entity can name
/// others by their <c>targetname</c>: <see cref="FireTargets"/> uses those, after the optional <c>delay</c>.
/// </remarks>
public abstract class QuakeTriggerEntity
{
    /// <summary>Quake counts a <c>wait</c> of this much as "never again".</summary>
    protected const float Forever = -1f;

    private const float ShortestMove = 0.025f;

    protected QuakeTriggerWorld World { get; private set; } = null!;

    protected QuakeGame Game => World.Game;

    /// <summary>The entity's keys as they stand in the map.</summary>
    protected MapEntitySpawnContext Map { get; private set; } = null!;

    /// <summary>The host's side of the entity.</summary>
    public Entity Edict { get; private set; } = null!;

    public string ClassName { get; private set; } = "";

    public bool IsRemoved { get; private set; }

    public int SpawnFlags { get; protected set; }

    public string TargetName
    {
        get => Edict.TargetName;
        set => MapMover.SetTargetName(Edict, value);
    }

    public string Message { get => Edict.Message; set => Edict.Message = value; }

    public float Wait { get => Edict.Wait; set => Edict.Wait = value; }

    public float Speed { get => Edict.Speed; set => Edict.Speed = value; }

    /// <summary>What <c>target</c> to <c>target4</c> name.</summary>
    public string[] Targets { get; } = ["", "", "", ""];

    public string KillTarget { get; set; } = "";

    public float Delay { get; set; }

    /// <summary>Fire one of the matching entities instead of all of them.</summary>
    public bool FireRandomTarget { get; set; }

    /// <summary>A locked entity ignores everybody until <c>target_lock</c> opens it.</summary>
    public bool Locked { get; protected set; }

    public TriggerState State { get; protected set; } = TriggerState.Bottom;

    protected static float Now => QuakeGame.Now;

    protected Vector3 Origin => Edict.Origin;

    protected QuakeWorldType WorldType { get; private set; }

    /// <summary>Sounds of movers share one channel, so that a stop sound ends the sound of the movement.</summary>
    protected static SoundChannel MoverChannel => SoundChannel.Item;

    internal void Attach(QuakeTriggerWorld world, MapEntitySpawnContext map, Entity edict)
    {
        World = world;
        Map = map;
        Edict = edict;
        ClassName = map.ClassName;
        edict.ClassName = map.ClassName;
        SpawnFlags = map.GetInt("spawnflags");
        Targets[0] = map.GetString("target");
        Targets[1] = map.GetString("target2");
        Targets[2] = map.GetString("target3");
        Targets[3] = map.GetString("target4");
        KillTarget = map.GetString("killtarget");
        Delay = map.GetFloat("delay");
        FireRandomTarget = map.GetFloat("target_random") != 0f;
        edict.Message = map.GetString("message").Replace("\\n", "\n", StringComparison.Ordinal);
        edict.Speed = map.GetFloat("speed");
        edict.Wait = map.GetFloat("wait");
        int worldType = map.GetInt("worldtype", -1);
        WorldType = worldType >= 0 ? (QuakeWorldType)worldType : world.Game.WorldType;
        edict.Use = (_, activator) => Use(activator, World.Source);
        MapMover.SetTargetName(edict, map.GetString("targetname"));
    }

    /// <summary>Sets the entity up. Call <see cref="Remove"/> when it has no place in this game.</summary>
    public abstract void Spawn();

    /// <summary>Runs once all entities of the map stand, for whatever looks for other entities.</summary>
    public virtual void MapStarted()
    {
    }

    /// <summary>Somebody or something fired this entity.</summary>
    /// <param name="activator">Who set off the chain, usually a player.</param>
    /// <param name="source">The entity that names this one as its target.</param>
    public virtual void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
    }

    public virtual void Touch(Entity other)
    {
    }

    /// <summary>Something stands in the way of this mover.</summary>
    protected virtual void Blocked(Entity blocker)
    {
    }

    /// <summary>A hit; by default it costs health until <see cref="Killed"/>.</summary>
    public virtual void Damaged(Entity? inflictor, Entity? attacker, float damage, string deathType)
    {
        if (Edict.TakeDamage == DamageMode.No)
            return;
        Edict.Health -= damage;
        if (Edict.Health <= 0f)
            Killed(inflictor, attacker, deathType);
    }

    protected virtual void Killed(Entity? inflictor, Entity? attacker, string deathType)
    {
    }

    public virtual void SetLocked(bool locked) => Locked = locked;

    public void Remove()
    {
        if (IsRemoved)
            return;
        IsRemoved = true;
        OnRemoved();
        World.Forget(this);
    }

    /// <summary>The entity goes away; anything that belongs to it should too.</summary>
    protected virtual void OnRemoved()
    {
    }

    // ----- keys -----

    /// <summary>The key <c>targetname2</c>, which only <c>target_move</c> looks at.</summary>
    internal bool HasSecondName(string name) => name.Length > 0 && Map.GetString("targetname2") == name;

    protected bool HasFlag(int flag) => (SpawnFlags & flag) != 0;

    protected bool HasTargetName => Edict.TargetName.Length > 0;

    protected bool HasTargets => KillTarget.Length > 0 || Array.Exists(Targets, static target => target.Length > 0);

    /// <summary>A key where the map leaves out, or sets to 0, what should be the default.</summary>
    protected float Key(string name, float defaultValue)
    {
        float value = Map.GetFloat(name);
        return value == 0f ? defaultValue : value;
    }

    protected string Key(string name, string defaultValue)
    {
        string value = Map.GetString(name);
        return value.Length == 0 ? defaultValue : value;
    }

    /// <summary>
    /// The direction a mover or trigger works in: the <c>movedir</c> key, or the angles with -1 for up and -2 for
    /// down. The angles are used up by this.
    /// </summary>
    protected Vector3 TakeMoveDirection()
    {
        Vector3 direction = Map.GetVector("movedir");
        if (direction == Vector3.Zero)
        {
            direction = Edict.Angles switch
            {
                { X: 0f, Y: -1f, Z: 0f } => Vector3.UnitZ,
                { X: 0f, Y: -2f, Z: 0f } => -Vector3.UnitZ,
                _ => QMath.Forward(Edict.Angles),
            };
        }
        Edict.Angles = Vector3.Zero;
        return direction;
    }

    /// <summary>The size of the brushes along a direction.</summary>
    protected float SizeAlong(Vector3 direction) => MathF.Abs(Vector3.Dot(direction, Edict.Size));

    // ----- set up -----

    /// <summary>
    /// Takes the shape of the entity's brushes. Entities without brushes take the box of the keys <c>mins</c> and
    /// <c>maxs</c>.
    /// </summary>
    protected void SetShape(Solid solid, MoveType moveType)
    {
        Edict.Solid = solid;
        Edict.MoveType = moveType;
        string model = Map.GetString("model");
        if (model.Length > 0)
        {
            Api.Entities.SetModel(Edict, model);
            return;
        }
        Vector3 mins = Map.GetVector("mins"), maxs = Map.GetVector("maxs");
        if (mins != maxs)
            Api.Entities.SetSize(Edict, mins, maxs);
        else
            Api.Entities.SetOrigin(Edict, Edict.Origin);
    }

    /// <summary>A brush model that moves on its own clock and carries what stands on it.</summary>
    protected void SetUpMover()
    {
        SetShape(Solid.Bsp, MoveType.Push);
        Edict.Blocked = (_, blocker) => Blocked(blocker);
        ListenToTouch();
    }

    /// <summary>An invisible volume that notices who is in it.</summary>
    protected void SetUpVolume()
    {
        SetShape(Solid.Trigger, MoveType.None);
        Edict.Model = "";
        Edict.ModelIndex = 0;
        ListenToTouch();
    }

    /// <summary>A volume around a point entity.</summary>
    protected void SetUpBox(Vector3 mins, Vector3 maxs, Solid solid = Solid.Trigger)
    {
        Edict.Solid = solid;
        Edict.MoveType = MoveType.None;
        Api.Entities.SetSize(Edict, mins, maxs);
        ListenToTouch();
    }

    protected void ListenToTouch() => Edict.Touch = (_, other) =>
    {
        if (!IsRemoved)
            Touch(other);
    };

    protected void IgnoreTouch() => Edict.Touch = null;

    /// <summary>Lets the entity take damage.</summary>
    protected void SetDamageable(float health)
    {
        Edict.Health = health;
        Edict.MaxHealth = health;
        Edict.TakeDamage = DamageMode.Yes;
        MapMover.InstallEventDamage(Edict, (_, inflictor, attacker, deathType, damage, _, _) =>
        {
            if (!IsRemoved)
                Damaged(inflictor, attacker, damage, deathType);
        });
    }

    protected void SetModel(string model)
    {
        if (model.Length > 0)
            Api.Entities.SetModel(Edict, model);
    }

    protected void SetOrigin(Vector3 origin) => Api.Entities.SetOrigin(Edict, origin);

    // ----- time -----

    /// <summary>The entity's next step. It replaces the step that was planned before.</summary>
    protected void ThinkAfter(float seconds, Action step)
    {
        // Movers run on their own clock, which stands still while something blocks them.
        bool mover = Edict.MoveType == MoveType.Push;
        Edict.Think = _ =>
        {
            if (!IsRemoved)
                step();
        };
        Edict.NextThink = (mover ? Edict.LTime : Now) + MathF.Max(seconds, 0.001f);
    }

    protected void StopThinking() => Edict.NextThink = 0f;

    /// <summary>Does something later without disturbing <see cref="ThinkAfter"/>.</summary>
    protected void After(float seconds, Action action) => World.After(seconds, () =>
    {
        if (!IsRemoved)
            action();
    });

    // ----- movement -----

    /// <summary>Moves in a straight line, then calls <paramref name="arrived"/>.</summary>
    protected void MoveTo(Vector3 destination, float speed, Action arrived)
    {
        Vector3 way = destination - Edict.Origin;
        if (way == Vector3.Zero || speed <= 0f)
        {
            Edict.Velocity = Vector3.Zero;
            ThinkAfter(0.1f, arrived);
            return;
        }

        float time = way.Length() / speed;
        if (time < ShortestMove)
        {
            time = ShortestMove;
            Edict.Velocity = Vector3.Zero;
        }
        else
        {
            Edict.Velocity = way / time;
        }
        ThinkAfter(time, () =>
        {
            Edict.Velocity = Vector3.Zero;
            SetOrigin(destination);
            arrived();
        });
    }

    /// <summary>Turns at a constant speed in degrees per second, then calls <paramref name="arrived"/>.</summary>
    protected void TurnTo(Vector3 angles, float speed, Action arrived)
    {
        Vector3 way = angles - Edict.Angles;
        float time = way.Length() / MathF.Max(speed, 0.001f);
        if (time < ShortestMove)
        {
            time = ShortestMove;
            Edict.AVelocity = Vector3.Zero;
        }
        else
        {
            Edict.AVelocity = way / time;
        }
        ThinkAfter(time, () =>
        {
            Edict.AVelocity = Vector3.Zero;
            Edict.Angles = angles;
            arrived();
        });
    }

    protected void StopMoving()
    {
        Edict.Velocity = Vector3.Zero;
        Edict.AVelocity = Vector3.Zero;
        StopThinking();
    }

    // ----- effects on others -----

    /// <summary>
    /// Shows the message, removes what <c>killtarget</c> names and fires the targets, at once or after
    /// <see cref="Delay"/>.
    /// </summary>
    protected void FireTargets(Entity? activator, bool silent = false, TargetSlots slots = TargetSlots.All)
        => World.Fire(this, activator, silent, slots);

    /// <summary>Another entity makes this one fire its targets.</summary>
    internal void PassOn(Entity? activator) => FireTargets(activator);

    /// <summary>
    /// Movers with this flag fire each of their targets at another moment: start, top, way back, bottom.
    /// </summary>
    protected bool HasAlternateTargets => HasFlag((int)QuakeSpawnFlags.AlternateTargets)
        && (Targets[1].Length > 0 || Targets[2].Length > 0 || Targets[3].Length > 0);

    protected bool FireAlternate(TargetSlots slot, Entity? activator)
    {
        if (!HasAlternateTargets)
            return false;
        FireTargets(activator, silent: true, slot);
        return true;
    }

    protected void Play(string sample, float volume = 1f, float attenuation = SoundLevels.AttenNorm)
        => QuakeGame.Sound(Edict, sample, volume, attenuation, MoverChannel);

    protected static void Hurt(Entity target, Entity? inflictor, Entity? attacker, float damage, QuakeDeathType cause)
        => QuakeGame.Hurt(target, inflictor, attacker, damage, cause);

    /// <summary>Damage of a mover to whatever is in its way. Monsters get out of the way for good.</summary>
    protected void Crush(Entity blocker, float damage)
    {
        if (blocker.TakeDamage != DamageMode.No)
            Hurt(blocker, Edict, Edict, QuakeGame.IsMonster(blocker) ? 1000f : damage, QuakeDeathType.Crush);
    }

    /// <summary>A living player that the map's triggers notice.</summary>
    protected bool IsActor(Entity other)
        => QuakeGame.IsPlayer(other) && QuakeGame.IsAlive(other) && other.MoveType != MoveType.Noclip && !World.IsHidden(other);
}
