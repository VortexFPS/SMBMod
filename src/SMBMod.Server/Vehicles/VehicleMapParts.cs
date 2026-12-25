using System.Numerics;
using SMBMod.Server.Triggers;
using SMBMod.Server.Weapons;
using VortexArena.Common.Framework;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;

namespace SMBMod.Server.Vehicles;

/// <summary><c>func_vehicle_spawner</c>: makes a vehicle when used.</summary>
internal sealed class VehicleSpawner(VehicleMapParts parts, MapEntitySpawnContext map, Entity edict)
{
    private const int Replace = 1, StartSpawned = 2, NoRoof = 4, PermanentGun = 8, SeatActivator = 16, TouchTriggers = 32;

    private readonly int _flags = map.GetInt("spawnflags");
    private readonly string _template = map.GetString("target"), _builtin = map.GetString("netname"), _targetName = map.GetString("vehicle_targetname");
    private readonly Vector3 _angles = map.Angles;

    public bool AtStart => (_flags & StartSpawned) != 0;
    public QuakeVehicle? Vehicle { get; private set; }

    public void Use(Entity? activator)
    {
        VehicleSpec? spec;
        VehicleFlags flags = VehicleFlags.None;
        if (_template.Length > 0)
        {
            if (parts.Template(_template) is not { } template) return;
            (spec, flags) = (template.Spec, template.Flags & ~VehicleFlags.Template);
        }
        else
        {
            spec = BuiltinVehicles.Find(_builtin);
            if ((_flags & NoRoof) != 0) flags |= VehicleFlags.NoRoof;
            if ((_flags & PermanentGun) != 0) flags |= VehicleFlags.Gun;
        }
        if (spec is null) return;
        if ((_flags & Replace) != 0 && Vehicle is { IsRemoved: false, Spawner: { } spawner } old && spawner == this) parts.System.Remove(old);
        if ((_flags & TouchTriggers) != 0) flags |= VehicleFlags.DriverTouchesTriggers;
        Vehicle = parts.System.Spawn(spec, edict.Origin, _angles, flags);
        Vehicle.Spawner = this;
        Vehicle.Edict.TargetName = _targetName;
        if ((_flags & SeatActivator) != 0) VehicleMapParts.Seat(Vehicle, activator);
    }
}

/// <summary>
/// The loose map entities that make a vehicle: a <c>func_vehicle</c> names the particles, wheels, visible parts and solid
/// parts that belong to it, wherever they stand around it. They are put together once the whole map is there.
/// </summary>
internal sealed class VehicleMapParts(QuakeVehicleSystem system)
{
    private readonly List<(MapEntitySpawnContext Map, bool Vehicle)> _bodies = [];
    private readonly List<MapEntitySpawnContext> _parts = [];
    private readonly Dictionary<string, (VehicleSpec Spec, VehicleFlags Flags)> _templates = new(StringComparer.Ordinal);
    private readonly List<VehicleSpawner> _spawners = [];
    private readonly List<(MapEntitySpawnContext Map, string Name)> _builtins = [];
    private bool _built;

    public QuakeVehicleSystem System { get; } = system;

    /// <summary>Told about parts that do not add up to a vehicle.</summary>
    public Action<string>? Warn { get; set; }

    public (VehicleSpec Spec, VehicleFlags Flags)? Template(string name) => _templates.TryGetValue(name, out var found) ? found : null;

    /// <summary><c>func_vehicle</c> and <c>phys_object</c>.</summary>
    public bool AddBody(MapEntitySpawnContext map, bool vehicle)
    {
        _bodies.Add((map, vehicle));
        map.Entity = null;
        return true;
    }

    public bool AddPart(MapEntitySpawnContext map)
    {
        _parts.Add(map);
        map.Entity = null;
        return true;
    }

    public bool AddBuiltin(MapEntitySpawnContext map, string name)
    {
        _builtins.Add((map, name));
        map.Entity = null;
        return true;
    }

    public bool AddSpawner(MapEntitySpawnContext map)
    {
        Entity e = map.Entity ??= Qc.Spawn(map.ClassName, map.Origin);
        VehicleSpawner spawner = new(this, map, e);
        e.TargetName = map.GetString("targetname");
        e.Use = (_, activator) => spawner.Use(activator);
        _spawners.Add(spawner);
        return true;
    }

    /// <summary>Once, when every entity of the map is known.</summary>
    public void Build()
    {
        if (_built) return;
        _built = true;
        foreach ((MapEntitySpawnContext map, bool vehicle) in _bodies)
        {
            VehicleFlags flags = (VehicleFlags)map.GetInt("spawnflags");
            VehicleSpec spec = Assemble(map, flags);
            string name = map.GetString("targetname");
            if (spec.Particles.Length < 3)
            {
                Warn?.Invoke($"{map.ClassName} at {map.Origin} has {spec.Particles.Length} particles and needs at least three");
                continue;
            }
            if (flags.HasFlag(VehicleFlags.Template))
            {
                _templates.TryAdd(name, (spec, flags));
                continue;
            }
            MapEntitySpawnContext? start = map.GetString("target") is { Length: > 0 } target ? _parts.Find(p => p.GetString("targetname") == target) : null;
            Entity? place = start is null && map.GetString("target") is { Length: > 0 } other ? QuakeTriggerWorld.FirstNamed(other) : null;
            QuakeVehicle made = System.Spawn(spec, start?.Origin ?? place?.Origin ?? map.Origin, start?.Angles ?? place?.Angles ?? map.Angles, flags);
            made.Edict.TargetName = name;
            made.CanEnter = vehicle;
            if (flags.HasFlag(VehicleFlags.SeatPlayer)) Seat(made, null);
        }
        foreach ((MapEntitySpawnContext map, string name) in _builtins)
        {
            VehicleFlags flags = (VehicleFlags)map.GetInt("spawnflags");
            if (System.SpawnBuiltin(name, map.Origin, map.Angles, flags) is not { } made)
            {
                Warn?.Invoke($"{map.ClassName} at {map.Origin} asks for the unknown vehicle '{name}'");
                continue;
            }
            made.Edict.TargetName = map.GetString("targetname");
            if (flags.HasFlag(VehicleFlags.SeatPlayer)) Seat(made, null);
        }
        foreach (VehicleSpawner spawner in _spawners)
            if (spawner.AtStart) spawner.Use(null);
    }

    /// <summary>Puts a player in as soon as there is one.</summary>
    public static void Seat(QuakeVehicle vehicle, Entity? player) => vehicle.SeatNext(Qc.IsPlayer(player) ? player : null);

    private VehicleSpec Assemble(MapEntitySpawnContext body, VehicleFlags flags)
    {
        bool tracked = flags.HasFlag(VehicleFlags.Tracked);
        Basis axes = Basis.From(body.Angles);
        List<ParticleSpec> particles = [];
        List<StaticSpec> statics = [];
        foreach (MapEntitySpawnContext part in Named(body, "phys_particle_target"))
        {
            Vector3 offset = axes.Local(part.Origin - body.Origin), pose = part.Angles - body.Angles;
            string name = part.GetString("netname"), model = Model(part);
            bool wheel = part.ClassName is "phys_wheel" or "func_vehicle_wheel";
            float size = part.GetFloat("relative_size");
            if (wheel)
            {
                float outward = part.GetFloat("wheel_offset");
                statics.Add(new StaticSpec(name, offset with { Y = offset.Y + (offset.Y < 0f ? -outward : outward) }) { Model = model, Pose = pose });
                if (size == 0f) size = WheelSize(model);
            }
            float mass = part.GetFloat("part_mass");
            particles.Add(new ParticleSpec(name, offset)
            {
                Size = size,
                Mass = mass == 0f ? 1f : MathF.Max(0f, mass),
                SpringLength = part.GetFloat("physobj_spring_length") is not 0f and var length ? length : wheel ? 12f : 0f,
                SpringForce = Or(part, "physobj_spring_force", wheel ? new Vector3(0f, 7.5f, 0.07f) : Vector3.Zero),
                StepUp = part.GetFloat("physobj_stepup"),
                FrictionGround = Or(part, "physobj_friction_ground", wheel ? new Vector3(200f, 1000f, 4.4f) : new Vector3(400f, 400f, 0f)),
                FrictionWater = Or(part, "physobj_friction_water", new Vector3(2f)),
                Bounce = Or(part, "physobj_bounce", 1.025f),
                Buoyancy = Or(part, "physobj_buoyancy", -0.75f),
                Powered = (part.GetInt("physobj_flags") & 1024) != 0,
            });
        }
        foreach (MapEntitySpawnContext part in Named(body, "phys_static_target"))
            statics.Add(new StaticSpec(part.GetString("netname"), axes.Local(part.Origin - body.Origin)) { Model = Model(part), Pose = part.Angles - body.Angles });
        List<HitSpec> hits = [];
        foreach (MapEntitySpawnContext part in Named(body, "phys_hitmodel_target"))
        {
            if (part.GetString("model") is { Length: > 0 } model)
                hits.Add(new HitSpec(axes.Local(part.Origin - body.Origin), 0f) { Model = model, Pose = part.Angles - body.Angles });
            else Warn?.Invoke($"{part.ClassName} at {part.Origin} has no model");
        }
        return new VehicleSpec
        {
            Name = body.GetString("netname"),
            Mass = Or(body, "physobj_mass", 1000f),
            Lip = Or(body, "lip", 16f),
            MaxForward = Or(body, "max_forward_speed", tracked ? 350f : 950f),
            MaxReverse = Or(body, "max_reverse_speed", tracked ? 350f : 800f),
            MaxRoll = Or(body, "max_roll_speed", 350f),
            AccelerateForward = Or(body, "accelerate_forward", tracked ? 2500f : 3000f),
            AccelerateReverse = Or(body, "accelerate_reverse", 2500f),
            AccelerateRoll = Or(body, "accelerate_roll", 2000f),
            MaxTurn = Or(body, "max_turn", tracked ? 0.75f : 35f),
            TurnSpeed = Or(body, "turn_speed", tracked ? 0.4f : 125f),
            FrictionRolling = Or(body, "physobj_friction_logic_mult", new Vector3(2f, 1f, 1f)),
            FrictionBraking = Or(body, "physobj_friction_braking_mult", new Vector3(tracked ? 10f : 22.25f, 1f, 1f)),
            AutoLevelForce = body.GetVector("autolevel_force"),
            AutoLevelMaxAngle = body.GetVector("autolevel_maxangle"),
            Particles = [.. particles],
            Statics = [.. statics],
            Hits = [.. hits],
        };
    }

    private IEnumerable<MapEntitySpawnContext> Named(MapEntitySpawnContext body, string key)
        => body.GetString(key) is { Length: > 0 } name ? _parts.Where(p => p.GetString("targetname") == name) : [];

    /// <summary><c>BorrowModel</c>: several parts can share the model of one <c>func_prefab_model</c>.</summary>
    private string Model(MapEntitySpawnContext part)
        => part.GetString("target") is { Length: > 0 } target && _parts.Find(p => p.GetString("targetname") == target && p.ClassName is "func_prefab_model" or "func_template_model") is { } prefab
            ? prefab.GetString("model") : part.GetString("model");

    private static float WheelSize(string model)
    {
        if (!model.StartsWith('*')) return 14f;
        Entity probe = Qc.Spawn("vehicle_part", Vector3.Zero);
        Api.Entities.SetModel(probe, model);
        Vector3 size = probe.Maxs - probe.Mins;
        Qc.Remove(probe);
        return MathF.Max(size.Y, size.Z) * 0.5f;
    }

    private static float Or(MapEntitySpawnContext map, string key, float fallback) => map.GetFloat(key) is not 0f and var value ? value : fallback;
    private static Vector3 Or(MapEntitySpawnContext map, string key, Vector3 fallback) => map.GetVector(key) is var value && value != Vector3.Zero ? value : fallback;
}
