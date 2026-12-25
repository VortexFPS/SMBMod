using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary>
/// <c>info_teleport_destination</c> and the kinds of it that are a volume: where a teleporter lets go of people.
/// </summary>
public class TeleportDestination : QuakeTriggerEntity
{
    /// <summary>The place is the middle of a volume.</summary>
    public bool IsVolume { get; init; }

    /// <summary>The volume belongs to a <c>trigger_instateleport</c>: nothing about the traveler changes.</summary>
    public bool IsSeamless { get; init; }

    /// <summary>How far above the map's point a traveler appears.</summary>
    protected virtual float Raise => 27f;

    public Vector3 Facing { get; protected set; }

    public Vector3 Place => IsVolume ? (Edict.AbsMin + Edict.AbsMax) * 0.5f : Origin;

    public override void Spawn()
    {
        if (!HasTargetName)
            World.Warn($"{ClassName} at {Origin} has no targetname.");
        Facing = Map.GetVector("mangle") is var mangle && mangle != Vector3.Zero ? mangle : Edict.Angles;
        Edict.Angles = Vector3.Zero;
        if (!IsVolume)
        {
            Edict.Model = "";
            SetOrigin(Origin + new Vector3(0f, 0f, Raise));
            return;
        }
        SetUpVolume();
        IgnoreTouch();
        Facing = Facing switch
        {
            { X: 0f, Y: -1f, Z: 0f } => new Vector3(-90f, 0f, 0f),
            { X: 0f, Y: -2f, Z: 0f } => new Vector3(90f, 0f, 0f),
            _ => Facing,
        };
    }
}

/// <summary><c>info_teleport_target</c>: a destination that fetches people when it is used.</summary>
public sealed class TeleportCaller : TeleportDestination
{
    private const int PlayersOnly = 1;
    private const int KeepsPush = 2;
    private const int NeedsWaking = 4;
    private const int FetchesTargets = 8;
    private const int NoFog = 16;
    private const int MonstersOnly = 32;

    private int _count;
    private bool _asleep;

    protected override float Raise => 16f;

    public override void Spawn()
    {
        base.Spawn();
        _count = Map.GetInt("count") is not 0 and var count ? count : -1;
        _asleep = HasFlag(NeedsWaking);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (Locked)
            return;
        if (_asleep)
        {
            _asleep = false;
            return;
        }
        Entity[] travelers = HasFlag(FetchesTargets)
            ? [.. Targets.SelectMany(QuakeTriggerWorld.Named)]
            : activator is null ? [] : [activator];
        bool any = false;
        foreach (Entity traveler in travelers.Where(CanTravel))
        {
            Teleporter.Send(World, traveler, this, fog: !HasFlag(NoFog), push: HasFlag(KeepsPush));
            any = true;
        }
        if (!any || _count < 0)
            return;
        _count = World.CountFor(_count) - 1;
        if (_count <= 0)
            Remove();
    }

    private bool CanTravel(Entity traveler)
        => (!HasFlag(PlayersOnly) || QuakeGame.IsPlayer(traveler))
        && (!HasFlag(MonstersOnly) || QuakeGame.IsMonster(traveler))
        && Teleporter.CanTravel(World, traveler);
}

/// <summary><c>trigger_teleport</c>: sends living things to its target.</summary>
public sealed class Teleporter : QuakeTriggerEntity
{
    private const int PlayersOnly = 1;
    private const int Silent = 2;
    private const int NeedsWaking = 4;
    private const int AlwaysOpen = 8;
    private const int NoFog = 16;
    private const int MonstersOnly = 32;
    private const float ExitSpeed = 300f;
    private const float OpenTime = 0.2f;
    private const float FadeTime = 0.5f;

    private float _openUntil;
    private int _count;
    private bool _asleep;
    private Entity? _fading;

    public override void Spawn()
    {
        if (!HasTargets)
        {
            World.Warn($"{ClassName} at {Origin} has no target.");
            Remove();
            return;
        }
        SetUpVolume();
        _count = Map.GetInt("count") is not 0 and var count ? count : -1;
        _asleep = HasFlag(NeedsWaking) && HasTargetName;
        if (!_asleep)
            Hum();
    }

    private void Hum()
    {
        if (!HasFlag(Silent) && Game.Mode != QuakeGameMode.JumpsDoneWell)
            QuakeGame.Sound(Edict, "ambience/hum1.wav", 0.5f, SoundLevels.AttenStatic, loop: true);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (_asleep)
        {
            _asleep = false;
            Hum();
        }
        else
        {
            _openUntil = Now + OpenTime;
        }
    }

    /// <summary>One with a name opens for a moment when it is used.</summary>
    private bool IsOpen => !_asleep && (!HasTargetName || HasFlag(NeedsWaking | AlwaysOpen) || _openUntil >= Now);

    public override void Touch(Entity other)
    {
        if (Locked || !IsOpen
            || (HasFlag(PlayersOnly) && !QuakeGame.IsPlayer(other))
            || (HasFlag(MonstersOnly) && !QuakeGame.IsMonster(other))
            || !CanTravel(World, other))
            return;
        if (World.FirstUnlocked(Targets) is not { } destination)
        {
            World.Warn($"{ClassName} at {Origin} cannot find its target {Targets[0]}.");
            return;
        }
        if (Game.Mode == QuakeGameMode.JumpsDoneWell)
        {
            Fade(other, destination);
            return;
        }
        if (_count > 0)
            _count = World.CountFor(_count) - 1;
        Send(World, other, destination, fog: !HasFlag(NoFog), push: true);
        if (World.Of(destination) is not TeleportTrain)
            FireTargetsBesides(destination, other);
        if (_count == 0)
            Remove();
    }

    /// <summary>The destination shares the key with what else is to be fired; it must not be used itself.</summary>
    private void FireTargetsBesides(Entity destination, Entity traveler)
    {
        EntityUse? use = destination.Use;
        destination.Use = null;
        FireTargets(traveler);
        if (!destination.IsFreed)
            destination.Use = use;
    }

    /// <summary>In JumpsDoneWell the screen goes dark before the player moves.</summary>
    private void Fade(Entity traveler, Entity destination)
    {
        if (_fading is not null || !QuakeGame.IsPlayer(traveler))
            return;
        _fading = traveler;
        World.ChangeScreen(traveler, new ScreenChange(Vector3.Zero, 1f, FadeTime));
        After(FadeTime, () =>
        {
            _fading = null;
            if (!traveler.IsFreed)
                World.Teleport(traveler, destination.Origin, traveler.ViewAngles, traveler.Velocity, telefrags: false);
            World.ChangeScreen(traveler, default);
        });
    }

    internal static bool CanTravel(QuakeTriggerWorld world, Entity traveler)
        => QuakeGame.IsAlive(traveler) && traveler.MoveType != MoveType.Noclip
        && (traveler.Solid == Solid.SlideBox || QuakeGame.IsPlayer(traveler) || QuakeGame.IsMonster(traveler) || world.IsHidden(traveler));

    /// <summary>Teleports to an entity of the map.</summary>
    /// <param name="push">Players leave the destination with some speed.</param>
    internal static void Send(QuakeTriggerWorld world, Entity traveler, Entity destination, bool fog, bool push)
    {
        QuakeTriggerEntity? target = world.Of(destination);
        if (target is TeleportDestination place)
        {
            Send(world, traveler, place, fog, push);
            return;
        }
        Vector3 facing = destination.MAngle != Vector3.Zero ? destination.MAngle : destination.Angles;
        if (target is TeleportTrain train)
        {
            if (QuakeGame.IsMonster(traveler) && traveler.Enemy is { } enemy)
            {
                facing = QMath.VecToAngles(enemy.Origin - destination.Origin);
            }
            else if (train.IsResting)
            {
                facing = QMath.VecToAngles(destination.Origin - traveler.Origin);
                push = false;
            }
            else
            {
                facing = QMath.VecToAngles(train.TravelVelocity);
            }
            facing.X = 0f;
        }
        Send(world, traveler, destination.Origin, facing, fog, push);
        if (QuakeGame.IsPlayer(traveler) && target is TeleportTrain or Marker)
            target.PassOn(traveler);
    }

    internal static void Send(QuakeTriggerWorld world, Entity traveler, TeleportDestination destination, bool fog, bool push)
    {
        Send(world, traveler, destination.Place, destination.Facing, fog, push);
        if (QuakeGame.IsPlayer(traveler))
            destination.PassOn(traveler);
    }

    private static void Send(QuakeTriggerWorld world, Entity traveler, Vector3 place, Vector3 facing, bool fog, bool push)
    {
        bool isPlayer = QuakeGame.IsPlayer(traveler);
        Vector3 forward = QMath.Forward(facing);
        if (fog)
        {
            world.TeleportFog(traveler.Origin);
            world.TeleportFog(isPlayer ? place + forward * 16f : place);
        }
        world.Teleport(traveler, place, facing, isPlayer && push ? forward * ExitSpeed : Vector3.Zero);
        if (isPlayer && push)
            traveler.TeleportTime = Now + 0.7f;
    }
}

/// <summary>
/// <c>trigger_instateleport</c>: a teleporter that keeps the traveler's place in it, their speed and their view,
/// turned by the angles of the destination.
/// </summary>
public sealed class SeamlessTeleporter : QuakeTriggerEntity
{
    private const int PlayersOnly = 1;
    private const int Silent = 2;
    private const int NoFlash = 4;
    private const int AlwaysOpen = 8;
    private const int OpenedByPlayers = 16;
    private const int MonstersOnly = 32;
    private const int KeepsAngle = 1;
    private const int DestinationNoFlash = 4;
    private const int KeepsVelocity = 8;
    private const int KeepsView = 16;
    private const float OpenTime = 0.2f;

    private float _openUntil;

    public override void Spawn()
    {
        if (!HasTargets)
        {
            World.Warn($"{ClassName} at {Origin} has no target.");
            Remove();
            return;
        }
        SetUpVolume();
        if (!HasFlag(Silent))
            QuakeGame.Sound(Edict, "ambience/hum1.wav", 0.5f, SoundLevels.AttenStatic, loop: true);
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null) => _openUntil = Now + OpenTime;

    public override void Touch(Entity other)
    {
        if (Locked || other.Solid is Solid.Bsp or Solid.Trigger or Solid.Not || other.MoveType is MoveType.Noclip or MoveType.None or MoveType.Push
            || (HasFlag(PlayersOnly) && !QuakeGame.IsPlayer(other))
            || (HasFlag(MonstersOnly) && !QuakeGame.IsMonster(other)))
            return;
        if (_openUntil < Now)
        {
            if (HasFlag(OpenedByPlayers))
            {
                if (QuakeGame.IsPlayer(other))
                    Use(other);
                return;
            }
            if (HasTargetName && !HasFlag(AlwaysOpen))
                return;
        }
        if (World.FirstUnlocked(Targets) is not { } edict)
        {
            World.Warn($"{ClassName} at {Origin} cannot find its target {Targets[0]}.");
            return;
        }
        var destination = World.Of(edict) as TeleportDestination;
        bool instant = destination is { IsSeamless: true };
        if (!instant && !Teleporter.CanTravel(World, other))
            return;
        FireTargets(other);
        Send(other, edict, destination, instant);
    }

    private void Send(Entity traveler, Entity edict, TeleportDestination? destination, bool instant)
    {
        int flags = destination?.SpawnFlags ?? 0;
        // Between two volumes nothing should be seen, so there the flag has the opposite meaning.
        bool flash = !HasFlag(NoFlash) && ((flags & DestinationNoFlash) != 0) == instant;
        Vector3 facing = destination?.Facing ?? edict.MAngle;
        Vector3 place = destination?.Place ?? edict.Origin;
        QMath.AngleVectors(facing, out Vector3 forward, out Vector3 right, out Vector3 up);
        Vector3 Turn(Vector3 vector) => forward * vector.X - right * vector.Y + up * vector.Z;

        bool isPlayer = QuakeGame.IsPlayer(traveler);
        Vector3 view = isPlayer ? traveler.ViewAngles : traveler.Angles;
        Vector3 angles = view;
        if (facing != Vector3.Zero && (flags & KeepsView) == 0)
        {
            Vector3 turned = QMath.VecToAngles(Turn(QMath.Forward(view)));
            angles = isPlayer ? turned with { X = view.X } : view with { Y = turned.Y };
        }
        Vector3 offset = traveler.Origin - (Edict.AbsMin + Edict.AbsMax) * 0.5f;
        Vector3 goal = place + (facing != Vector3.Zero ? Turn(offset) : offset);
        Vector3 velocity = Turn(traveler.Velocity);
        bool pushed = isPlayer && !instant && (flags & KeepsAngle) == 0;
        if (pushed)
        {
            velocity = forward * ((flags & KeepsVelocity) != 0 ? velocity.Length() : 300f);
            angles = facing;
        }

        if (flash)
        {
            World.TeleportFog(traveler.Origin);
            World.TeleportFog(goal + forward * 32f);
        }
        World.Teleport(traveler, goal, angles, velocity, telefrags: isPlayer || QuakeGame.IsMonster(traveler));
        if (isPlayer && !instant)
            traveler.TeleportTime = Now + 0.7f;
    }
}

/// <summary><c>effect_teleport</c>: only the flash of a teleport.</summary>
public sealed class TeleportEffect : QuakeTriggerEntity
{
    public override void Spawn()
    {
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null) => World.TeleportFog(Origin);
}

/// <summary>
/// <c>info_notnull</c>: a point that others aim at. Old maps also abuse it to call functions of the original
/// game; the ones with a counterpart here become that entity.
/// </summary>
public sealed class Marker : QuakeTriggerEntity
{
    /// <summary>The key <c>cnt</c>, by which others pick out markers of the same name.</summary>
    public int Number { get; private set; }

    public override void Spawn()
    {
        Number = Map.GetInt("cnt");
        Edict.MAngle = Map.GetVector("mangle") is var mangle && mangle != Vector3.Zero ? mangle : Edict.Angles;
        string think = Map.GetString("think");
        if (think.Equals("SUB_UseTargets", StringComparison.OrdinalIgnoreCase))
        {
            ThinkAfter(Key("nextthink", 0.1f), () => FireTargets(Edict));
            return;
        }
        foreach (string function in (ReadOnlySpan<string>)[think, Map.GetString("use")])
        {
            if (function.Length > 0 && function != ClassName && QuakeTriggerRegistry.Knows(function))
            {
                World.Create(function, Origin, [.. Map.Fields.Where(static pair => pair.Key is not ("classname" or "origin" or "think" or "use"))
                    .Select(static pair => (pair.Key, pair.Value))]);
                Remove();
                return;
            }
        }
    }
}
