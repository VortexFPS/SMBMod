using System.Numerics;
using SMBMod.Server.Weapons;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Vehicles;

/// <summary>Every <c>func_vehicle</c> on the map, who sits in it, and what the vehicles run over.</summary>
public sealed class QuakeVehicleSystem
{
    internal const int NoDraw = 16;
    private const float EnterRange = 100f, CrushInterval = 0.2f, CrushSpeed = 100f;

    private readonly List<QuakeVehicle> _vehicles = [];
    private readonly Dictionary<Entity, QuakeVehicle> _riders = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<Entity, QuakeVehicle> _byHit = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<Entity, (float Damage, QuakeVehicle By)> _crushed = new(ReferenceEqualityComparer.Instance);
    private float _crushAt;

    public IReadOnlyList<QuakeVehicle> All => _vehicles;
    /// <summary>How many players can ride along with the driver. The original has none.</summary>
    public int PassengerSeats { get; set; } = 1;

    public QuakeVehicle? VehicleOf(Entity player) => _riders.GetValueOrDefault(player);

    internal QuakeVehicle Spawn(VehicleSpec spec, Vector3 origin, Vector3 angles, VehicleFlags flags = VehicleFlags.None, Entity? edict = null)
    {
        Entity e = edict ?? Qc.Spawn("func_vehicle", origin);
        e.Solid = Solid.Not;
        e.MoveType = MoveType.None;
        QuakeVehicle vehicle = new(this, spec, flags, e, origin, angles);
        _vehicles.Add(vehicle);
        foreach (Entity hit in vehicle.HitEdicts) _byHit[hit] = vehicle;
        return vehicle;
    }

    /// <summary>One of the vehicles the original can make without a map's help: triton, hotrod, atv, bulldozer, forklift or apc.</summary>
    public QuakeVehicle? SpawnBuiltin(string name, Vector3 origin, Vector3 angles, VehicleFlags flags = VehicleFlags.None, Entity? edict = null)
        => BuiltinVehicles.Find(name) is { } spec ? Spawn(spec, origin, angles, flags, edict) : null;

    public void Remove(QuakeVehicle vehicle)
    {
        vehicle.Remove();
        _vehicles.Remove(vehicle);
        foreach (Entity hit in vehicle.HitEdicts) _byHit.Remove(hit);
    }

    public void Clear()
    {
        foreach (QuakeVehicle vehicle in _vehicles.ToArray()) Remove(vehicle);
        _riders.Clear();
        _crushed.Clear();
    }

    /// <summary>The use key: gets out, or into the nearest vehicle within reach.</summary>
    public bool Use(Entity player)
    {
        if (VehicleOf(player) is { } current)
        {
            current.Leave(player);
            return true;
        }
        if (!Qc.IsAlive(player)) return false;
        Vector3 eye = player.Origin + player.ViewOfs;
        foreach (QuakeVehicle vehicle in _vehicles.Where(v => v.InReach(eye, EnterRange)).OrderBy(v => Vector3.Distance(eye, v.Origin)))
            if (vehicle.Enter(player)) return true;
        return false;
    }

    public void Leave(Entity player) => VehicleOf(player)?.Leave(player);

    internal void Seated(Entity player, QuakeVehicle vehicle) => _riders[player] = vehicle;
    internal void Unseated(Entity player) => _riders.Remove(player);

    public void Update(float dt)
    {
        foreach (QuakeVehicle vehicle in _vehicles.ToArray())
        {
            if (vehicle.Edict.IsFreed) Remove(vehicle); // a killtarget
            else vehicle.Update(dt);
        }
        if (Qc.Time < _crushAt) return;
        _crushAt = Qc.Time + CrushInterval;
        if (_crushed.Count == 0) return;
        KeyValuePair<Entity, (float Damage, QuakeVehicle By)>[] victims = [.. _crushed];
        _crushed.Clear();
        foreach ((Entity victim, (float damage, QuakeVehicle by)) in victims)
        {
            // The original lets nobody have the kill; here the driver has.
            Entity? driver = by.Driver;
            if (!victim.IsFreed) Qc.Damage(victim, driver ?? by.Edict, driver ?? by.Edict, damage, DeathTypes.VhCrush);
        }
    }

    /// <summary><c>PushAndDamageTarget</c>: knocks a player or monster away; the damage adds up and is dealt in steps.</summary>
    internal void RunInto(QuakeVehicle by, Vector3 velocity, Entity target)
    {
        float speed = velocity.Length();
        if (speed <= CrushSpeed || !(Qc.IsPlayer(target) || Qc.IsMonster(target)) || VehicleOf(target) == by) return;
        Qc.LeaveGround(target);
        target.Velocity += velocity * 0.035f + Vector3.UnitZ * (speed * 0.02f);
        _crushed[target] = (_crushed.GetValueOrDefault(target).Damage + speed * 0.01f, by);
    }

    /// <summary><c>Phys_Force</c> between two vehicles.</summary>
    internal void Shove(QuakeVehicle by, Particle particle, Entity target, Vector3 at, Vector3 normal)
    {
        if (_byHit.GetValueOrDefault(target) is not { } other || other == by || other.Spec.Mass <= 0f) return;
        other.Body.Force(by.Spec.Mass * particle.Spec.Mass / other.Spec.Mass, particle.Velocity, at, normal);
    }

    /// <summary>A driver does not move by himself, so the engine does not make him touch triggers.</summary>
    internal void TouchTriggers(Entity player)
    {
        List<Entity> near = [];
        Api.Entities.FindInBox(player.Origin + player.Mins, player.Origin + player.Maxs, near);
        foreach (Entity e in near)
            if (e is { IsFreed: false, Solid: Solid.Trigger, Touch: { } touch }) touch(e, player);
    }
}
