using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary>
/// <c>func_door</c>. Doors that touch each other open together. A door opens for whoever comes close, unless it
/// has a targetname, needs a key or has to be shot.
/// </summary>
public sealed class Door : QuakeTriggerEntity
{
    private const int StartOpen = 1;
    private const int Crushing = 2;
    private const int DontLink = 4;
    private const int Toggle = 32;
    private const int Crusher = 64;
    private const int SetUpOnUse = 128;
    private const float NearbyTime = 1f;
    private const float TouchPause = 2f;

    private static readonly (string Stop, string Move)[] SoundSets =
    [
        ("", ""),
        ("doors/drclos4.wav", "doors/doormv1.wav"),
        ("doors/hydro2.wav", "doors/hydro1.wav"),
        ("doors/stndr2.wav", "doors/stndr1.wav"),
        ("doors/ddoor2.wav", "doors/ddoor1.wav"),
        ("", ""),
        ("doors/q2door2.wav", "doors/q2door1.wav"),
        ("plats/plat2.wav", "plats/plat1.wav"),
        ("plats/medplat2.wav", "plats/medplat1.wav"),
    ];

    /// <summary>All doors that move together, the leading one first. Shared by every door of the group.</summary>
    private List<Door> _group = [];
    private DoorField? _field;
    private Vector3 _closed;
    private Vector3 _open;
    private Vector3 _direction;
    private float _closingSpeed;
    private float _damage;
    private float _nextTouch;
    private float _nextNearby;
    private string _stopSound = "";
    private string _moveSound = "";
    private bool _ready;

    public QuakeItems Keys { get; internal set; }

    public Vector3 ClosedOrigin => _closed;

    public Vector3 OpenOrigin => _open;

    private Door Leader => _group.Count > 0 ? _group[0] : this;

    public override void Spawn()
    {
        if (Game.Mode == QuakeGameMode.JumpsDoneWell)
        {
            // Here doors are walls that the end of the map takes away.
            SetShape(Solid.Bsp, MoveType.None);
            return;
        }

        bool exactMove = Map.GetVector("movedir") != Vector3.Zero;
        _direction = TakeMoveDirection();
        SetUpMover();
        (_stopSound, _moveSound) = SoundSets[Map.GetInt("sounds") is var set && set >= 0 && set < SoundSets.Length ? set : 0];
        Keys = QuakeKeys.FromDoorFlags(SpawnFlags, HasAlternateTargets);
        Speed = Key("speed", 100f);
        _closingSpeed = Key("speed2", Speed);
        _damage = Key("dmg", 2f);
        Wait = Keys != QuakeItems.None ? Forever : Key("wait", 3f);

        float distance = Key("distance", SizeAlong(_direction) - Key("lip", 8f));
        _closed = Map.GetVector("pos1");
        _open = Map.GetVector("pos2");
        if (_closed == Vector3.Zero || _open == Vector3.Zero || exactMove)
        {
            _closed = Origin;
            _open = _closed + (exactMove ? _direction : _direction * distance);
        }
        else
        {
            SetOrigin(_closed);
        }

        if (!HasFlag(SetUpOnUse))
            _ready = true;
        if (Map.GetFloat("health") is > 0f and var health)
            SetDamageable(health);
        ThinkAfter(0.1f, Link);
    }

    /// <summary>Finds the doors that touch this one, and the ones that touch those.</summary>
    private void Link()
    {
        if (_group.Count > 0)
            return;
        _group = [this];
        if (!HasFlag(DontLink))
        {
            for (int i = 0; i < _group.Count; i++)
            {
                Door current = _group[i];
                foreach (Door other in World.OfType<Door>().ToArray())
                {
                    if (other._group.Count == 0 && CanLink(other) && Overlap(current.Edict, other.Edict))
                    {
                        other._group = _group;
                        _group.Add(other);
                        Absorb(other);
                    }
                }
            }
        }
        foreach (Door door in _group)
            door.StopThinking();
        FinishGroup();
    }

    private bool CanLink(Door other)
        => !other.HasFlag(DontLink)
            && (!other.HasTargetName || !HasTargetName || other.TargetName == TargetName)
            && (other.Keys == QuakeItems.None || Keys == QuakeItems.None || (other.Keys & Keys) != 0);

    private static bool Overlap(Entity a, Entity b)
        => a.AbsMin.X <= b.AbsMax.X && a.AbsMax.X >= b.AbsMin.X
            && a.AbsMin.Y <= b.AbsMax.Y && a.AbsMax.Y >= b.AbsMin.Y
            && a.AbsMin.Z <= b.AbsMax.Z && a.AbsMax.Z >= b.AbsMin.Z;

    /// <summary>The leading door answers for the whole group, so it takes over what the others are asked to do.</summary>
    private void Absorb(Door other)
    {
        if (other.HasTargetName && (!HasTargetName || other.TargetName == TargetName))
        {
            TargetName = other.TargetName;
            other.TargetName = "";
        }
        Keys |= other.Keys;
        if (other.Edict.MaxHealth > 0f && Edict.MaxHealth <= 0f)
            SetDamageable(other.Edict.MaxHealth);
        if (Message.Length == 0)
            Message = other.Message;
        for (int i = 0; i < other.Targets.Length; i++)
        {
            int free = Array.IndexOf(Targets, "");
            if (other.Targets[i].Length > 0 && free >= 0 && Array.IndexOf(Targets, other.Targets[i]) < 0)
                Targets[free] = other.Targets[i];
            other.Targets[i] = "";
        }
        if (KillTarget.Length == 0)
            KillTarget = other.KillTarget;
        other.KillTarget = "";
    }

    private void FinishGroup()
    {
        Vector3 mins = Edict.AbsMin, maxs = Edict.AbsMax;
        foreach (Door door in _group)
        {
            mins = Vector3.Min(mins, door.Edict.AbsMin);
            maxs = Vector3.Max(maxs, door.Edict.AbsMax);
            if (door.HasFlag(StartOpen))
            {
                door.SetOrigin(door._open);
                (door._closed, door._open) = (door._open, door._closed);
            }
            if (Keys != QuakeItems.None)
                door.Wait = Forever;
        }

        if (Keys != QuakeItems.None || Edict.MaxHealth > 0f)
            return;
        if (HasTargetName && (HasFlag(Toggle) || !IsOnlyLocked(World, TargetName)))
            return;
        var reach = new Vector3(60f, 60f, 8f);
        _field = (DoorField?)World.Create(DoorField.Name, Vector3.Zero);
        _field?.Cover(this, mins - reach, maxs + reach);
    }

    /// <summary>
    /// True when nothing but <c>target_lock</c> names the entity. It then works on its own, and its name is only
    /// there for the lock.
    /// </summary>
    internal static bool IsOnlyLocked(QuakeTriggerWorld world, string targetName)
    {
        QuakeTriggerEntity[] users = [.. world.Targeting(targetName)];
        return users.Length > 0 && Array.TrueForAll(users, static user => user is TargetLock);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (!_ready)
        {
            _ready = true;
            return;
        }
        if (Locked)
            return;
        Leader.Open();
    }

    private void Open()
    {
        if (Keys != QuakeItems.None)
            Play(QuakeKeys.UseSound(WorldType));
        if (HasFlag(Toggle) && State != TriggerState.Bottom)
        {
            if (State != TriggerState.Down)
            {
                foreach (Door door in _group.ToArray())
                    door.GoDown();
            }
            return;
        }
        foreach (Door door in _group.ToArray())
        {
            if (!HasFlag(Toggle))
                door.Message = "";
            door.GoUp();
        }
    }

    private void GoUp()
    {
        if (State == TriggerState.Up || IsRemoved)
            return;
        if (State == TriggerState.Top)
        {
            if (!HasFlag(Toggle) && Wait >= 0f)
                ThinkAfter(Wait, GoDown);
            return;
        }
        Play(_moveSound);
        State = TriggerState.Up;
        if (Edict.MaxHealth > 0f)
            Edict.TakeDamage = DamageMode.No;
        MoveTo(_open, Speed, HitTop);
        Edict.Frame = Edict.Skin == 0f ? 1f : 0f;
        if (!FireAlternate(TargetSlots.First, null))
            FireTargets(null, silent: true);
    }

    private void HitTop()
    {
        Play(_stopSound);
        State = TriggerState.Top;
        FireAlternate(TargetSlots.Second, null);
        if (!HasFlag(Toggle) && Wait >= 0f)
            ThinkAfter(Wait, GoDown);
    }

    private void GoDown()
    {
        Play(_moveSound);
        if (Edict.MaxHealth > 0f)
        {
            Edict.TakeDamage = DamageMode.Yes;
            Edict.Health = Edict.MaxHealth;
        }
        State = TriggerState.Down;
        MoveTo(_closed, _closingSpeed, HitBottom);
        FireAlternate(TargetSlots.Third, null);
    }

    /// <summary>Keeps the door where it is, whatever it was waiting for.</summary>
    internal void Hold() => StopThinking();

    /// <summary>Lets the door go back.</summary>
    internal void Release() => GoDown();

    private void HitBottom()
    {
        Play(_stopSound);
        Edict.Frame = Edict.Skin;
        State = TriggerState.Bottom;
        FireAlternate(TargetSlots.Fourth, null);
    }

    protected override void Blocked(Entity blocker)
    {
        Crush(blocker, _damage);
        if (HasFlag(Crusher | Crushing) || Wait < 0f || IsRemoved)
            return;
        if (State == TriggerState.Down)
            GoUp();
        else
            GoDown();
    }

    /// <summary>Opens the door along its key <c>dest2</c> instead of its own way.</summary>
    internal void OpenAlong(float speed, string stopSound, string moveSound)
    {
        _closed = Origin;
        _open = Origin + Map.GetVector("dest2");
        _stopSound = stopSound;
        _moveSound = moveSound;
        Speed = speed;
        State = TriggerState.Bottom;
        GoUp();
    }

    /// <summary>Somebody stands in front of the door.</summary>
    internal void Approached(Entity other)
    {
        if (Locked || Now < _nextNearby)
            return;
        bool awakeMonster = QuakeGame.IsMonster(other) && QuakeGame.IsAlive(other) && (other.Enemy ?? other.GoalEntity) is not null;
        if (!awakeMonster && !IsActor(other))
            return;
        _nextNearby = Now + NearbyTime;
        Use(other);
    }

    public override void Touch(Entity other)
    {
        Door leader = Leader;
        if (!IsActor(other) || leader._nextTouch > Now || !leader._ready)
            return;
        leader._nextTouch = Now + TouchPause;
        if (leader.Keys == QuakeItems.None)
        {
            if (leader.State == TriggerState.Bottom)
                World.Tell(other, leader.Message);
            return;
        }
        if (leader.State != TriggerState.Bottom)
            return;

        if (leader.Locked || !QuakeKeys.Holds(Game, other, leader.Keys))
        {
            Game.CenterPrint(other, leader.Message.Length > 0 ? leader.Message : QuakeKeys.Prompt(leader.Keys, WorldType));
            Play(QuakeKeys.MissingSound(WorldType));
            return;
        }
        Game.Combat.SpendKey(Game.Players.Of(other), leader.Keys);
        leader.Use(other);
        // The lock stays open.
        foreach (Door door in _group)
            door.IgnoreTouch();
    }

    protected override void Killed(Entity? inflictor, Entity? attacker, string deathType)
    {
        Door leader = Leader;
        Edict.Health = Edict.MaxHealth;
        leader.Edict.Health = leader.Edict.MaxHealth;
        leader.Use(attacker);
    }

    public override void SetLocked(bool locked)
    {
        foreach (Door door in _group.Count > 0 ? _group.ToArray() : [this])
        {
            if (door.Locked == locked)
                continue;
            door.Locked = locked;
            if (locked && door.State is not (TriggerState.Bottom or TriggerState.Down) && !door.HasFlag(Toggle) && door.Wait >= 0f)
                door.GoDown();
            if (door.Edict.MaxHealth > 0f)
            {
                door.Edict.TakeDamage = locked ? DamageMode.No : DamageMode.Yes;
                door.Edict.Health = door.Edict.MaxHealth;
            }
        }
    }

    protected override void OnRemoved() => _field?.Remove();
}

/// <summary>The space in front of a door in which it notices people.</summary>
public sealed class DoorField : QuakeTriggerEntity
{
    public const string Name = "door_field";

    private Door? _door;

    public override void Spawn()
    {
    }

    internal void Cover(Door door, Vector3 mins, Vector3 maxs)
    {
        _door = door;
        SetUpBox(mins, maxs);
    }

    public override void Touch(Entity other)
    {
        if (_door is { IsRemoved: false } door)
            door.Approached(other);
    }
}

/// <summary>
/// <c>func_door_secret</c>: slides back or down, then aside. Without a targetname it opens when it is shot.
/// </summary>
public sealed class SecretDoor : QuakeTriggerEntity
{
    private const int OpenOnce = 1;
    private const int FirstLeft = 2;
    private const int FirstDown = 4;
    private const int NoShoot = 8;
    private const int YesShoot = 16;
    private const float SecretSpeed = 50f;

    private Vector3 _home;
    private Vector3 _side;
    private Vector3 _end;
    private float _damage;
    private float _nextCrush;
    private float _nextMessage;
    private string _startSound = "";
    private string _moveSound = "";
    private string _stopSound = "";

    private bool OpensWhenShot => !HasTargetName || HasFlag(YesShoot);

    public override void Spawn()
    {
        (_startSound, _moveSound, _stopSound) = Map.GetInt("sounds") switch
        {
            1 => ("doors/latch2.wav", "doors/winch2.wav", "doors/drclos4.wav"),
            2 => ("doors/airdoor2.wav", "doors/airdoor1.wav", "doors/airdoor2.wav"),
            _ => ("doors/basesec2.wav", "doors/basesec1.wav", "doors/basesec2.wav"),
        };
        _damage = Key("dmg", 2f);
        Wait = Key("wait", 5f);
        Speed = SecretSpeed;
        Vector3 facing = Edict.Angles;
        Edict.Angles = Vector3.Zero;
        SetUpMover();
        _home = Origin;

        QMath.AngleVectors(facing, out Vector3 forward, out Vector3 right, out Vector3 up);
        bool down = HasFlag(FirstDown);
        float width = Key("t_width", SizeAlong(down ? up : right));
        float length = Key("t_length", SizeAlong(forward));
        _side = _home + (down ? -up : right * (HasFlag(FirstLeft) ? -1f : 1f)) * width;
        _end = _side + forward * length;
        BeShootable();
    }

    private void BeShootable()
    {
        if (OpensWhenShot)
            SetDamageable(10000f);
    }

    public override void Damaged(Entity? inflictor, Entity? attacker, float damage, string deathType)
    {
        if (Edict.TakeDamage != DamageMode.No)
            Use(attacker);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (Locked || Origin != _home || State != TriggerState.Bottom)
            return;
        Message = "";
        FireTargets(activator);
        if (!HasFlag(NoShoot))
            Edict.TakeDamage = DamageMode.No;
        State = TriggerState.Up;
        Play(_startSound);
        Slide(_side, () => Rest(1f, () => Slide(_end, Opened)));
    }

    private void Slide(Vector3 destination, Action arrived)
    {
        Play(_moveSound);
        MoveTo(destination, Speed, arrived);
    }

    private void Rest(float seconds, Action next)
    {
        Play(_stopSound);
        ThinkAfter(seconds, next);
    }

    private void Opened()
    {
        State = TriggerState.Top;
        if (HasFlag(OpenOnce) || Wait < 0f)
        {
            Play(_stopSound);
            return;
        }
        Rest(Wait, () =>
        {
            State = TriggerState.Down;
            Slide(_side, () => Rest(1f, () => Slide(_home, Closed)));
        });
    }

    private void Closed()
    {
        State = TriggerState.Bottom;
        Play(_stopSound);
        BeShootable();
    }

    protected override void Blocked(Entity blocker)
    {
        if (Now < _nextCrush)
            return;
        _nextCrush = Now + 0.5f;
        Hurt(blocker, Edict, Edict, _damage, QuakeDeathType.Crush);
    }

    public override void Touch(Entity other)
    {
        if (!QuakeGame.IsPlayer(other) || _nextMessage > Now)
            return;
        _nextMessage = Now + 2f;
        World.Tell(other, Message);
    }
}
