using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Triggers;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;

namespace SMBMod.Server.Gametypes;

/// <summary>
/// The end of Dissolution of Eternity (server/rogue/timemach.qc, ending.qc): Quake's time machine falls apart under
/// fire, its core blows up and it crashes into the lava.
/// </summary>
public sealed class TimeMachine(SmbQuakeMod mod)
{
    internal const float FullHealth = 1600f, FirstDamage = 1500f, SecondDamage = 1250f, OftenHurt = 1100f, Beaten = 1000f;
    private const float PodDelay = 3f, LavaLevel = -20f, LongestFall = 20f;
    private const string CoopEnding = "You have destroyed Quake's\nTemporal Teleporter. His assault\non Time has been defeated.";
    private const string LongEnding = "Finally, Quake's Temporal Teleporter\nyields to your assault. A high\npitched scream emits from the\ndevastated device as stressed steel\n"
        + "blasts outward to rock the cavern.\nThe machine is devoured by molten lava.\n\nThe ground shudders as reality shifts\nback to its predestined path.\n\n"
        + "You run to enter the charged time pod,\nscrambling in as the chamber closes.\nYour consciousness fades as you realize\nyou have halted Quake's plans for...\n\nThe Dissolution of Eternity.";

    private readonly List<Entity> _cores = [];
    private float _calmUntil, _nextFall, _podAt = float.PositiveInfinity, _goneAt;
    private bool _splashed;

    public Entity? Machine { get; private set; }

    /// <summary>The machine is destroyed and falls.</summary>
    public bool Crashed { get; private set; }

    internal bool SpawnMachine(MapEntitySpawnContext map)
    {
        Entity e = map.Entity ??= Qc.Spawn(map.ClassName, map.Origin);
        Api.Entities.SetModel(e, "progs/timemach.mdl");
        e.Solid = Solid.SlideBox;
        e.MoveType = MoveType.Fly;
        e.Health = e.MaxHealth = FullHealth;
        e.TakeDamage = DamageMode.Aim;
        e.AVelocity = new Vector3(0f, 60f, 0f);
        Api.Entities.SetSize(e, new Vector3(-64f, -64f, -144f), new Vector3(64f, 64f, 0f));
        MapMover.InstallEventDamage(e, (_, _, _, _, damage, _, _) => Hurt(damage));
        Machine = e;
        Crashed = _splashed = false;
        return true;
    }

    internal bool SpawnCore(MapEntitySpawnContext map)
    {
        Entity e = map.Entity ??= Qc.Spawn(map.ClassName, map.Origin);
        Api.Entities.SetModel(e, "progs/timecore.mdl");
        e.Solid = Solid.Not;
        e.MoveType = MoveType.Fly;
        e.AVelocity = new Vector3(60f);
        _cores.Add(e);
        return true;
    }

    private void Hurt(float damage)
    {
        if (Machine is not { IsFreed: false } e || Crashed) return;
        e.Health -= damage;
        if (e.Health > OftenHurt && _calmUntil > Qc.Time) return;
        if (Qc.Random() < 0.4f)
        {
            _calmUntil = Qc.Time + 2f;
            Axes v = Axes.From(e.Angles);
            Vector3 at = e.Origin + Qc.Random() switch
            {
                < 0.33f => v.F * 80f - v.U * 64f, < 0.66f => v.R * 80f - v.U * 24f, _ => v.F * 64f - v.U * 48f - v.R * 48f,
            };
            Entity boom = Qc.Spawn("time_boom", at, e);
            boom.Target = e.Target;
            Qc.ThinkIn(boom, 0.2f + Qc.Random() * 0.3f, Boom);
        }
        if (e.Health < Beaten) Finish(e);
    }

    /// <summary>A part blows up: the map shakes for .7 s, and the machine shows more and more damage.</summary>
    private void Boom(Entity boom)
    {
        MapMover.UseTargets(boom, null, null);
        if (Machine is { IsFreed: false } e)
        {
            if (e.Health < SecondDamage && e.Frame > 0f) e.Frame = e.Skin = 2f;
            else if (e.Health < FirstDamage && e.Frame == 0f)
            {
                LosePart(e);
                e.Frame = e.Skin = 1f;
            }
        }
        Qc.FireSound(boom, "weapons/r_exp3.wav");
        Qc.Explosion(boom.Origin);
        Qc.ThinkIn(boom, 0.7f, static self =>
        {
            MapMover.UseTargets(self, null, null);
            Qc.Remove(self);
        });
    }

    private static void LosePart(Entity machine)
    {
        Axes v = Axes.From(machine.Angles);
        Entity part = Qc.Spawn("time_chunk", machine.Origin + v.F * 84f - v.U * 136f);
        Api.Entities.SetModel(part, "progs/timegib.mdl");
        part.Solid = Solid.Not;
        part.MoveType = MoveType.Toss;
        part.Velocity = v.U * -50f;
        part.AVelocity = new Vector3(300f);
        part.Angles = machine.Angles;
        Qc.Explosion(part.Origin);
        Qc.RemoveAfter(part, 5f);
    }

    /// <summary><c>xpackEnding</c>, <c>time_crash</c>.</summary>
    private void Finish(Entity e)
    {
        Crashed = true;
        foreach (QuakeTriggerEntity beam in mod.World.OfType<QuakeTriggerEntity>().Where(static t => t.Edict.ClassName == "ltrail_start").ToArray()) beam.Remove();
        foreach (Entity core in _cores)
        {
            if (core.IsFreed) continue;
            Qc.Explosion(core.Origin);
            Qc.RemoveAfter(core, 0.1f);
        }
        _cores.Clear();
        e.TakeDamage = DamageMode.No;
        e.Solid = Solid.Not;
        e.Velocity = new Vector3(0f, 0f, -50f);
        e.AVelocity = new Vector3(15f, 0f, 5f);
        Api.Entities.SetSize(e, Vector3.Zero, Vector3.Zero);
        _nextFall = Qc.Time + 0.1f;
        _goneAt = Qc.Time + LongestFall;
        e.Target = "timeramp";
        MapMover.UseTargets(e, null, null);
        mod.Game.CenterPrintAll(SmbRules.Coop ? CoopEnding : LongEnding, SmbCenterPrintStyle.Story, 20f);
        if (!SmbRules.Coop) _podAt = Qc.Time + PodDelay;
    }

    public void Update()
    {
        if (!Crashed || Machine is not { IsFreed: false } e) return;
        if (Qc.Time >= _podAt)
        {
            _podAt = float.PositiveInfinity;
            foreach (Entity pod in QuakeTriggerWorld.Named("timepod")) pod.Use?.Invoke(pod, e);
        }
        if (Qc.Time < _nextFall) return;
        if (Qc.Time >= _goneAt)
        {
            Clear();
            return;
        }
        _nextFall = Qc.Time + 0.1f;
        e.Velocity -= new Vector3(0f, 0f, 5f);
        if (_splashed) return;
        if (e.Origin.Z < LavaLevel)
        {
            mod.Game.Particles(SmbParticleKind.LavaSplash, e.Origin - new Vector3(0f, 0f, 80f));
            _splashed = true;
        }
        else if (Qc.Random() < 0.3f) Qc.Explosion(e.Origin);
    }

    public void Clear()
    {
        if (Machine is { IsFreed: false } e) Qc.Remove(e);
        Machine = null;
        _cores.Clear();
        _podAt = float.PositiveInfinity;
    }
}
