using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary><c>target_kill</c>: removes everything it names, or kills the monsters among it.</summary>
public sealed class KillTargetEntity : QuakeTriggerEntity
{
    private const int KillsMonsters = 1;
    private const int OnlyOne = 2;
    private const float Overkill = 20f;

    public override void Spawn()
    {
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (Delay > 0f)
            After(Delay, () => Strike(activator));
        else
            Strike(activator);
    }

    private void Strike(Entity? activator)
    {
        Entity[] victims = [.. Targets.Append(KillTarget).SelectMany(QuakeTriggerWorld.Named).Distinct()];
        if (HasFlag(OnlyOne) && victims.Length > 1)
            victims = [victims[Prandom.RangeInt(0, victims.Length)]];
        foreach (Entity victim in victims)
        {
            if (victim.IsFreed || victim == Edict)
                continue;
            bool living = QuakeGame.IsMonster(victim) && QuakeGame.IsAlive(victim);
            if (living && HasFlag(KillsMonsters))
            {
                Hurt(victim, activator ?? Edict, Edict, victim.Health + Overkill, QuakeDeathType.Generic);
                continue;
            }
            // Nobody can kill it any more, so the level no longer counts it.
            if (living)
                Game.MonstersTotal = Math.Max(Game.MonstersKilled, Game.MonstersTotal - 1);
            World.RemoveEntity(victim);
        }
    }
}

/// <summary><c>target_move</c>: puts an entity, or whoever fired it, in another place.</summary>
public sealed class MoveTarget : QuakeTriggerEntity
{
    private const int KeepsAngles = 1;
    private const int KeepsVelocity = 2;
    private const int ShowsFog = 4;
    private const int MovesActivator = 8;

    private Vector3 _angles;

    public override void Spawn()
    {
        if (!HasTargetName || (Targets[0].Length == 0 && !HasFlag(MovesActivator)))
        {
            World.Warn($"{ClassName} at {Origin} needs a target and a targetname.");
            Remove();
            return;
        }
        _angles = Map.GetVector("mangle") is var mangle && mangle != Vector3.Zero ? mangle : Edict.Angles;
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        Entity? traveler = HasFlag(MovesActivator)
            ? activator
            : QuakeTriggerWorld.FirstNamed(Targets[0])
                ?? World.Entities.FirstOrDefault(entity => entity.HasSecondName(Targets[0]))?.Edict;
        if (traveler is null or { IsFreed: true })
            return;
        if (HasFlag(ShowsFog))
            World.TeleportFog(traveler.Origin);
        Vector3 angles = HasFlag(KeepsAngles) ? QuakeGame.IsPlayer(traveler) ? traveler.ViewAngles : traveler.Angles : _angles;
        World.Teleport(traveler, QuakeGame.IsMonster(traveler) ? Origin + Vector3.UnitZ : Origin, angles,
            HasFlag(KeepsVelocity) ? traveler.Velocity : Vector3.Zero, telefrags: false);
        if (HasFlag(ShowsFog))
            World.TeleportFog(QuakeGame.IsPlayer(traveler) ? traveler.Origin + QMath.Forward(angles) * 32f : traveler.Origin);
    }
}

/// <summary><c>target_multiprint</c>: up to six messages, one per use; after the last it fires its targets.</summary>
public sealed class MessageSequence : QuakeTriggerEntity
{
    private const int Quiet = 1;

    private readonly Queue<string> _messages = new();

    public override void Spawn()
    {
        // The keys follow each other; the first empty one ends the sequence.
        foreach (string text in new[] { "message", "noise", "noise1", "noise2", "noise3", "noise4" }.Select(key => Map.GetString(key)))
        {
            if (text.Length == 0)
                break;
            _messages.Enqueue(text.Replace("\\n", "\n", StringComparison.Ordinal));
        }
        Message = "";
        Edict.Noise = "";
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (!_messages.TryDequeue(out string? message))
        {
            FireTargets(activator);
            return;
        }
        if (activator is null || !QuakeGame.IsPlayer(activator))
            return;
        float range = QuakeCvars.MessageRange.Value;
        foreach (Entity player in Game.ActivePlayers.ToArray())
        {
            if (player == activator || Vector3.DistanceSquared(player.Origin, activator.Origin) <= range * range)
                World.Tell(player, message, HasFlag(Quiet) ? "" : QuakeTriggerWorld.TalkSound);
        }
    }
}

/// <summary>
/// <c>target_state</c>: a number that each use counts up or down, or, with flag 1, a gate that lets a chain
/// through depending on such a number.
/// </summary>
public sealed class StateTarget : QuakeTriggerEntity
{
    private const int IsRelay = 1;
    private const int CountsDown = 2;
    private const int Inverts = 2;

    [Flags]
    private enum Comparison
    {
        Equal = 1,
        Greater = 2,
        Less = 4,
    }

    private Comparison _comparison;

    public int Value { get; private set; }

    public override void Spawn()
    {
        Value = Map.GetInt("state");
        _comparison = Map.GetInt("style") is >= 1 and <= 5 and var style ? (Comparison)style : Comparison.Equal;
        if (HasFlag(IsRelay) && Map.GetString("include").Length == 0)
            World.Warn($"{ClassName} at {Origin} compares with nothing: it has no include.");
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (Locked)
            return;
        if (HasFlag(IsRelay))
        {
            if (World.Of(QuakeTriggerWorld.FirstNamed(Map.GetString("include"))) is { } other && Matches(StateOf(other)))
                FireTargets(activator);
            return;
        }
        int last = Math.Max(1, World.CountFor(Map.GetInt("count")));
        Value += HasFlag(CountsDown) ? -1 : 1;
        if (Value < 0)
            Value = last;
        else if (Value > last)
            Value = 0;
    }

    /// <summary>Movers count as well: 0 is their top, 1 the bottom, 2 and 3 are the ways up and down.</summary>
    private static int StateOf(QuakeTriggerEntity entity) => entity is StateTarget state ? state.Value : (int)entity.State;

    private bool Matches(int other)
    {
        bool result = (_comparison.HasFlag(Comparison.Equal) && other == Value)
            || (_comparison.HasFlag(Comparison.Greater) ? other > Value : _comparison.HasFlag(Comparison.Less) && other < Value);
        return result != HasFlag(Inverts);
    }
}

/// <summary>
/// <c>info_command</c>: a line for the server console when the map starts. A map can come from anywhere, so the
/// server's owner has to allow this.
/// </summary>
public sealed class CommandInfo : QuakeTriggerEntity
{
    public override void Spawn()
    {
    }

    public override void MapStarted()
    {
        string command = Message.ReplaceLineEndings(" ").Trim();
        if (command.Length > 0)
        {
            if (QuakeCvars.MapCommands.Bool)
                World.ServerCommand(command);
            else
                World.Warn($"The map wants to run \"{command}\" on the server console; g_quake_map_commands 1 allows that.");
        }
        Remove();
    }
}

/// <summary>
/// <c>trigger_lightning</c>: lightning from this point to each of its targets, or to one at random; what the
/// targets name is fired as well.
/// </summary>
public sealed class LightningSource : QuakeTriggerEntity
{
    private const int RandomTarget = 1;
    private const int Backwards = 2;
    private const int LeavesTargets = 4;
    private const int FiresOnce = 8;

    private float _damage;

    public override void Spawn()
    {
        _damage = Map.GetFloat("dmg");
        if (Targets[0].Length > 0)
            return;
        World.Warn($"{ClassName} at {Origin} has no target.");
        Remove();
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        Entity[] ends = QuakeTriggerWorld.Named(Targets[0]);
        if (ends.Length == 0)
            return;
        if (HasFlag(RandomTarget))
            ends = [ends[Prandom.RangeInt(0, ends.Length)]];
        QuakeGame.Sound(Edict, Key("noise", "misc/power.wav"), Key("volume", 1f));
        foreach (Entity end in ends)
        {
            (Vector3 from, Vector3 to) = HasFlag(Backwards) ? (end.Origin, Origin) : (Origin, end.Origin);
            to = Api.Trace.Trace(from, Vector3.Zero, Vector3.Zero, to, MoveFilter.WorldOnly, Edict).EndPos;
            World.Lightning(from, to, Edict, _damage, QuakeDeathType.Trap);
            if (HasFlag(LeavesTargets) || World.Of(end) is not { } next)
                continue;
            // Twice, so that whatever the bolt switches on goes off again with it.
            next.PassOn(activator);
            if (!HasFlag(FiresOnce))
                World.After(0.2f, () =>
                {
                    if (!next.IsRemoved)
                        next.PassOn(activator);
                });
        }
    }
}

/// <summary><c>trigger_fade</c>: lets the corpses it names fade away.</summary>
public sealed class CorpseFader : QuakeTriggerEntity
{
    public override void Spawn()
    {
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        foreach (Entity corpse in Targets.SelectMany(QuakeTriggerWorld.Named))
        {
            if (!QuakeGame.IsAlive(corpse) && !QuakeGame.IsPlayer(corpse) && World.Of(corpse) is null)
                Fade(corpse, 1f);
        }
    }

    private void Fade(Entity corpse, float alpha)
    {
        const float step = 0.1f;
        if (corpse.IsFreed)
            return;
        if (alpha <= 0f)
        {
            World.RemoveEntity(corpse);
            return;
        }
        corpse.Alpha = alpha;
        World.After(step, () => Fade(corpse, alpha - step / Key("delay", 1f)));
    }
}

/// <summary><c>trigger_freeze</c>: stops the entities it names in their tracks, and lets them go at the next use.</summary>
public sealed class Freezer : QuakeTriggerEntity
{
    private readonly record struct Halted(Entity Entity, float NextThinkIn, Vector3 Velocity, Vector3 Spin, MoveType MoveType);

    private readonly List<Halted> _halted = [];

    public override void Spawn()
    {
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (_halted.Count > 0)
        {
            Release();
            return;
        }
        foreach (Entity entity in Targets.SelectMany(QuakeTriggerWorld.Named).Distinct())
        {
            if (QuakeGame.IsPlayer(entity))
                continue;
            float clock = entity.MoveType == MoveType.Push ? entity.LTime : Now;
            _halted.Add(new Halted(entity, entity.NextThink > 0f ? MathF.Max(entity.NextThink - clock, 0.01f) : 0f, entity.Velocity, entity.AVelocity, entity.MoveType));
            entity.NextThink = 0f;
            entity.Velocity = Vector3.Zero;
            entity.AVelocity = Vector3.Zero;
            // A mover keeps its kind: it carries players and has its own clock.
            if (entity.MoveType != MoveType.Push)
                entity.MoveType = MoveType.None;
        }
    }

    private void Release()
    {
        foreach (Halted halted in _halted)
        {
            Entity entity = halted.Entity;
            if (entity.IsFreed)
                continue;
            entity.MoveType = halted.MoveType;
            entity.Velocity = halted.Velocity;
            entity.AVelocity = halted.Spin;
            if (halted.NextThinkIn > 0f)
                entity.NextThink = (entity.MoveType == MoveType.Push ? entity.LTime : Now) + halted.NextThinkIn;
        }
        _halted.Clear();
    }

    protected override void OnRemoved() => Release();
}
