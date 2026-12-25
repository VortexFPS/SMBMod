using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Weapons;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Physics;
using VortexArena.Common.Services;

namespace SMBMod.Server.Vehicles;

/// <summary>The spawnflags of a <c>func_vehicle</c>.</summary>
[Flags]
public enum VehicleFlags
{
    None = 0,
    NoRoof = 1,
    /// <summary>Its gun is mounted; without this a vehicle with a gun hides it.</summary>
    Gun = 2,
    /// <summary>On tracks: steers by driving the two sides at different speeds.</summary>
    Tracked = 4,
    /// <summary>Not a vehicle yet but the pattern a <c>func_vehicle_spawner</c> copies.</summary>
    Template = 8,
    SeatPlayer = 16,
    /// <summary>The driver sets off the triggers the vehicle passes through.</summary>
    DriverTouchesTriggers = 32,
}

/// <summary>A visible part, a seat or an exit of one vehicle.</summary>
internal sealed class VehiclePart(StaticSpec spec, Entity? edict)
{
    public StaticSpec Spec { get; } = spec;
    public string Name => Spec.Name;
    public Entity? Edict { get; } = edict;
    public bool Visible { get; set; } = edict is not null;
    public Vector3 Offset = spec.Offset;
    public Basis Relative = Basis.From(spec.Pose), Axes = Basis.World;
    public Vector3 Origin, OldOrigin;
    /// <summary>How far it has turned and how fast it turns: the roll of a wheel, or the aim of a gun.</summary>
    public float Turn, TurnSpeed;
    /// <summary>How far a wheel hangs below its point, and where its spring puts it.</summary>
    public float Hang;
    public Vector3 Sag;
}

/// <summary>A <c>func_vehicle</c>: a car or tracked vehicle players drive (common/func_vehicle/func_vehicle.qc).</summary>
public sealed class QuakeVehicle
{
    private const float TopInput = 320f, InputThreshold = 100f, GunTurnSpeed = 125f, GunRefire = 0.06f, GunDamage = 10f, BarrelLength = 29f;

    private readonly QuakeVehicleSystem _system;
    private readonly List<VehiclePart> _parts = [];
    private readonly List<(Entity Edict, HitSpec Spec)> _hits = [];
    private readonly List<Entity> _passengers = [];
    private readonly Particle? _frontRight, _frontLeft, _backRight, _backLeft;
    private readonly VehiclePart? _swivel, _gunBody, _barrel;
    private float _steer, _gunReady, _startAt;
    private bool _seatNext;
    private Entity? _seatWho;

    internal QuakeVehicle(QuakeVehicleSystem system, VehicleSpec spec, VehicleFlags flags, Entity edict, Vector3 origin, Vector3 angles)
    {
        _system = system;
        Spec = spec;
        Flags = flags;
        Edict = edict;
        Body = new SoftBody(edict, spec.Particles) { Impact = (p, e) => system.RunInto(this, p.Velocity, e) };
        Body.Push = (p, e, at, normal) => system.Shove(this, p, e, at, normal);

        _frontRight = Wheel("frontright");
        _frontLeft = Wheel("frontleft");
        _backRight = Wheel("backright");
        _backLeft = Wheel("backleft");
        if (_frontRight is not null && _frontLeft is not null) Body.Join(_frontRight, _frontLeft).Stabilizer = true;
        if (_backRight is not null && _backLeft is not null)
        {
            Body.Join(_backRight, _backLeft).Stabilizer = true;
            if (!Array.Exists(Body.Particles, p => p.Powered)) _backRight.Powered = _backLeft.Powered = true;
        }
        Wheels = [.. new[] { _backLeft, _backRight, _frontLeft, _frontRight }.OfType<Particle>()];

        foreach (StaticSpec part in spec.Statics) _parts.Add(new VehiclePart(part, part.Model.Length > 0 ? SpawnPart("vehicle_part", part.Model, origin) : null));
        foreach (HitSpec hit in spec.Hits) _hits.Add((SpawnHit(hit, origin), hit));
        if (flags.HasFlag(VehicleFlags.NoRoof) && Part("roof") is { } roof) roof.Visible = false;
        if (Part("driver") is { } driver) driver.Visible = false;
        if (Part("turretbase") is { } gunBase && Part("turretswivel") is { } swivel && Part("turretbody") is { } body && Part("turretbarrel") is { } barrel)
        {
            (_swivel, _gunBody, _barrel) = (swivel, body, barrel);
            HasGun = flags.HasFlag(VehicleFlags.Gun);
            gunBase.Visible = swivel.Visible = body.Visible = barrel.Visible = HasGun;
        }
        Place(origin, angles);
        _startAt = Qc.Time + 0.2f;
    }

    internal VehicleSpec Spec { get; }
    internal SoftBody Body { get; }
    internal Particle[] Wheels { get; }
    internal IReadOnlyList<VehiclePart> Parts => _parts;
    internal IEnumerable<Entity> HitEdicts => _hits.Select(h => h.Edict);
    public string Name => Spec.Name;
    public VehicleFlags Flags { get; internal set; }
    public Entity Edict { get; }
    public Entity? Driver { get; private set; }
    public IReadOnlyList<Entity> Passengers => _passengers;
    public bool HasGun { get; }
    public bool IsRemoved { get; private set; }
    public int ShotsFired { get; private set; }
    /// <summary>False for a <c>phys_object</c>, which only rolls about.</summary>
    public bool CanEnter { get; internal set; } = true;
    public Vector3 Origin => Body.Origin;
    public Vector3 Velocity => Body.Velocity;
    public Vector3 Forward => Body.Axes.Forward;
    public Vector3 Up => Body.Axes.Up;
    /// <summary>Where its front wheels point, in degrees to the right.</summary>
    public float Steering => _steer;
    /// <summary>The spawner that made it.</summary>
    internal VehicleSpawner? Spawner { get; set; }
    private bool Tracked => Flags.HasFlag(VehicleFlags.Tracked);

    internal VehiclePart? Part(string name) => _parts.Find(p => p.Name == name);

    private Particle? Wheel(string name) => Array.Find(Body.Particles, p => p.Spec.Name == name);

    private Entity SpawnPart(string className, string model, Vector3 origin)
    {
        Entity e = Qc.Spawn(className, origin, Edict);
        e.Solid = Solid.Not;
        e.MoveType = MoveType.None;
        if (model.Length > 0) Api.Entities.SetModel(e, model);
        return e;
    }

    private Entity SpawnHit(HitSpec hit, Vector3 origin)
    {
        Entity e = SpawnPart("vehicle_hitmodel", hit.Model, origin);
        if (hit.Model.Length == 0)
        {
            Vector3 half = new(hit.Width * 0.5f);
            Api.Entities.SetSize(e, -half, half);
        }
        e.Effects |= QuakeVehicleSystem.NoDraw;
        e.TakeDamage = DamageMode.Aim;
        e.Health = e.MaxHealth = 99999999f;
        // Car_Pain: the driver feels half of what hits the body.
        MapMover.InstallEventDamage(e, (_, inflictor, attacker, deathType, damage, _, _) =>
        {
            if (Driver is { } driver && damage > 0f && attacker != driver) Qc.Damage(driver, inflictor, attacker, damage * 0.5f, deathType);
        });
        return e;
    }

    /// <summary><c>TeleportPhysObject</c>.</summary>
    public void Place(Vector3 origin, Vector3 angles)
    {
        Body.Place(origin, angles);
        foreach (VehiclePart part in _parts) part.Origin = Body.PointAt(part.Offset);
        Follow(0f);
    }

    // ----- Getting in and out -----

    /// <summary>Takes the wheel, or a passenger seat when somebody else drives.</summary>
    public bool Enter(Entity player)
    {
        if (IsRemoved || !CanEnter || !Qc.IsAlive(player) || _system.VehicleOf(player) is not null) return false;
        if (Driver is null)
        {
            Driver = player;
            if (Part("driver") is { } figure) figure.Visible = figure.Edict is not null;
        }
        else if (_passengers.Count < _system.PassengerSeats) _passengers.Add(player);
        else return false;
        player.Solid = Solid.Not;
        player.MoveType = MoveType.None;
        player.Effects |= QuakeVehicleSystem.NoDraw;
        player.Velocity = Vector3.Zero;
        Api.Entities.SetOrigin(player, SeatOrigin());
        _system.Seated(player, this);
        return true;
    }

    /// <summary><c>Car_SeatWhenReady</c>: this player, or else the first there is, gets in on the next frame.</summary>
    internal void SeatNext(Entity? player)
    {
        _seatNext = true;
        _seatWho = player;
    }

    /// <summary>Leaves by the first exit with room.</summary>
    public void Leave(Entity player)
    {
        if (player == Driver)
        {
            Driver = null;
            if (Part("driver") is { } figure) figure.Visible = false;
        }
        else if (!_passengers.Remove(player)) return;
        _system.Unseated(player);
        if (player.IsFreed) return;
        player.Effects &= ~QuakeVehicleSystem.NoDraw;
        // The dead have been given their corpse's movement already.
        if (!Qc.IsAlive(player)) return;
        player.Solid = Solid.SlideBox;
        player.MoveType = MoveType.Walk;
        foreach (string exit in (ReadOnlySpan<string>)["rightdoor", "leftdoor", "topexit", "botexit", "backexit", "frontexit"])
            if (Part(exit) is { } part && TryExit(player, part)) return;
        player.Velocity = Velocity;
    }

    private bool TryExit(Entity player, VehiclePart exit)
    {
        if (Api.Trace.Trace(exit.Origin, player.Mins, player.Maxs, exit.Origin, MoveFilter.NoMonsters, player).StartSolid) return false;
        Api.Entities.SetOrigin(player, exit.Origin);
        player.OldOrigin = exit.Origin;
        Qc.LeaveGround(player);
        Vector3 velocity = (exit.Origin - exit.OldOrigin) / MathF.Max(Qc.FrameTime, 0.001f);
        float scale = velocity.Length() * 0.3f;
        player.Velocity = velocity + QMath.Normalize(Origin - exit.Origin) * scale + Vector3.UnitZ * scale;
        return true;
    }

    /// <summary>Whether a player at this point is close enough to get in.</summary>
    internal bool InReach(Vector3 eye, float range)
        => Vector3.Distance(eye, Origin) <= range || _parts.Exists(p => p.Name is "leftdoor" or "rightdoor" or "topexit" or "frontexit" or "backexit"
            && Vector3.Distance(eye, p.Origin) <= range);

    /// <summary><c>Car_SpringyOrigin</c>: between the wheels, so the driver's view follows the springs.</summary>
    private Vector3 SeatOrigin()
    {
        if (Wheels.Length == 0) return Origin + Up * Spec.Lip;
        Vector3 sum = Vector3.Zero;
        foreach (Particle wheel in Wheels) sum += Part(wheel.Spec.Name)?.Origin ?? wheel.Origin;
        return sum / Wheels.Length + Up * Spec.Lip;
    }

    internal void Remove()
    {
        if (IsRemoved) return;
        foreach (Entity rider in _passengers.ToArray()) Leave(rider);
        if (Driver is { } driver) Leave(driver);
        IsRemoved = true;
        foreach (VehiclePart part in _parts)
            if (part.Edict is { IsFreed: false } e) Qc.Remove(e);
        foreach ((Entity e, _) in _hits) if (!e.IsFreed) Qc.Remove(e);
        if (!Edict.IsFreed) Qc.Remove(Edict);
    }

    // ----- Every frame -----

    internal void Update(float dt)
    {
        foreach (Entity rider in _passengers.ToArray())
            if (rider.IsFreed || !Qc.IsAlive(rider)) Leave(rider);
        if (_seatNext && Driver is null && (_seatWho ?? Qc.Players().Find(Qc.IsAlive)) is { } next)
        {
            _seatNext = false;
            _system.Leave(next);
            Enter(next);
        }
        if (Driver is { } driver)
        {
            if (driver.IsFreed || !Qc.IsAlive(driver)) Leave(driver);
            else Drive(driver, dt);
        }
        if (Driver is null)
            foreach (Particle wheel in Wheels) wheel.FrictionMult = Spec.FrictionRolling;

        if (Qc.Time >= _startAt)
        {
            foreach ((Entity e, _) in _hits) e.Solid = Solid.Not;
            Body.Step(dt);
        }
        Follow(dt);
        if (Driver is not null) Ride(Driver);
        foreach (Entity rider in _passengers) Ride(rider);
    }

    private void Ride(Entity player)
    {
        Api.Entities.SetOrigin(player, SeatOrigin());
        player.OldOrigin = player.Origin;
        player.Velocity = Vector3.Zero;
        player.Solid = Solid.Not;
        player.MoveType = MoveType.None;
        player.Effects |= QuakeVehicleSystem.NoDraw;
        WeaponContext weapon = QuakeWeaponRegistry.Context(player, 0);
        weapon.AttackFinished = MathF.Max(weapon.AttackFinished, Qc.Time + 0.2f);
        if (Flags.HasFlag(VehicleFlags.DriverTouchesTriggers) && player == Driver) _system.TouchTriggers(player);
    }

    /// <summary>Moves the visible and solid parts along with the body.</summary>
    private void Follow(float dt)
    {
        Edict.Angles = Body.Axes.Angles(brush: true);
        Edict.Velocity = Velocity;
        Api.Entities.SetOrigin(Edict, Origin);
        foreach (VehiclePart part in _parts)
        {
            part.OldOrigin = part.Origin;
            part.Axes = part.Relative.In(Body.Axes);
            part.Origin = Body.PointAt(part.Offset);
        }
        foreach (Particle wheel in Wheels) PlaceWheel(wheel, dt);
        foreach (VehiclePart part in _parts)
        {
            if (part.Edict is not { IsFreed: false } e) continue;
            e.Effects = part.Visible ? e.Effects & ~QuakeVehicleSystem.NoDraw : e.Effects | QuakeVehicleSystem.NoDraw;
            e.Angles = part.Axes.Angles(part.Spec.Model.StartsWith('*'));
            Api.Entities.SetOrigin(e, part.Origin);
        }
        foreach ((Entity e, HitSpec spec) in _hits)
        {
            bool brush = spec.Model.Length > 0;
            e.Solid = brush ? Solid.Bsp : Solid.BBox;
            if (brush) e.Angles = Basis.From(spec.Pose).In(Body.Axes).Angles(brush: true);
            Api.Entities.SetOrigin(e, Body.PointAt(spec.Offset));
        }
    }

    /// <summary><c>Car_TirePlace</c> and <c>Spin_A_Tire</c>: a wheel hangs on its spring and rolls with the ground.</summary>
    private void PlaceWheel(Particle wheel, float dt)
    {
        if (Part(wheel.Spec.Name) is not { } tire) return;
        float reach = wheel.Spec.SpringLength + wheel.Spec.Size;
        TraceResult floor = Qc.Trace(wheel.Origin, wheel.Origin - wheel.Axes.Up * tire.Hang, Edict, MoveFilter.WorldOnly);
        if (floor.Fraction >= 1f || floor.PlaneNormal.Z > 0.7f)
        {
            tire.Sag = floor.EndPos + wheel.Axes.Up * wheel.Spec.Size - wheel.Origin;
            tire.Hang = MathF.Min(tire.Hang + dt * 30f, reach * floor.Fraction);
        }
        tire.Origin += tire.Sag;
        if (dt > 0f && wheel.Spec.Size > 0f)
        {
            if (wheel.OnGround) tire.TurnSpeed = Vector3.Dot(wheel.Velocity, wheel.Axes.Forward) * 180f / (MathF.PI * wheel.Spec.Size);
            else tire.TurnSpeed = Basis.Toward(tire.TurnSpeed, 0f, 10f * dt);
            tire.Turn = Basis.Mod180(tire.Turn - Math.Clamp(tire.TurnSpeed * dt, -150f, 150f));
        }
        Basis rolled = wheel.Relative.Turned(wheel.Relative.Left, tire.Turn);
        tire.Axes = Basis.From(tire.Spec.Pose).In(rolled).In(Body.Axes);
    }

    // ----- Driving -----

    /// <summary><c>TryUpdateVehicle</c> and <c>BrakingAndAccelerating</c>.</summary>
    private void Drive(Entity driver, float dt)
    {
        Vector2 input = new(PlayerKeys.Forward(driver), PlayerKeys.Side(driver));
        if (input != Vector2.Zero) input *= TopInput / MathF.Max(1f, input.Length());
        bool jump = PlayerKeys.Jump(driver);
        if (Spec.AutoLevelMaxAngle.X != 0f) AutoLevel(dt);
        Body.Resting = false;
        Accelerate(input.X, input.Y, dt);
        if (!Tracked)
        {
            float want = jump ? 0f : Math.Clamp(input.Y / 350f, -1f, 1f) * Spec.MaxTurn;
            _steer = Basis.TowardAngle(_steer, want, Spec.TurnSpeed * dt);
            Basis turned = Basis.World.Turned(Vector3.UnitZ, _steer);
            if (_frontLeft is not null) _frontLeft.Relative = turned;
            if (_frontRight is not null) _frontRight.Relative = turned;
        }
        AimGun(driver, dt);
        if (Spec.AutoLevelMaxAngle.X == 0f && (Tracked || jump) && MathF.Abs(input.Y) > InputThreshold)
            Roll(input.Y > 0f ? -Spec.AccelerateRoll : Spec.AccelerateRoll, dt);
    }

    private void Accelerate(float forward, float side, float dt)
    {
        float speed = Vector3.Dot(Velocity, Forward);
        int way = forward > InputThreshold ? 1 : forward < -InputThreshold ? -1 : 0, turn = side > InputThreshold ? 1 : side < -InputThreshold ? -1 : 0;
        float accelerate = way < 0 ? Spec.AccelerateReverse : Spec.AccelerateForward, top = way < 0 ? Spec.MaxReverse : Spec.MaxForward;
        if (way != 0 && speed * way < -InputThreshold)
        {
            // Rolling the other way: brake, and let one track of a tracked vehicle keep pulling.
            foreach (Particle wheel in Wheels)
            {
                wheel.FrictionMult = Spec.FrictionBraking;
                if (!Tracked || turn == 0 || !wheel.Powered) continue;
                bool right = IsRight(wheel);
                if (way > 0 && right == turn > 0) Pull(wheel, -Spec.AccelerateReverse, Spec.MaxReverse, dt);
                else if (way < 0 && right != turn > 0) Pull(wheel, Spec.AccelerateForward, Spec.MaxForward, dt);
            }
            return;
        }
        if (way != 0)
        {
            foreach (Particle wheel in Wheels)
            {
                wheel.FrictionMult = Vector3.One;
                if (!wheel.Powered) continue;
                float share = 1f, topShare = 1f;
                if (Tracked && turn != 0)
                {
                    bool inner = IsRight(wheel) == turn > 0;
                    if (inner) wheel.FrictionMult = Spec.FrictionBraking;
                    (share, topShare) = inner ? (Spec.TurnSpeed, Spec.MaxTurn) : (2f - Spec.TurnSpeed, 2f - Spec.MaxTurn);
                }
                Pull(wheel, way * accelerate * share, top * topShare, dt);
            }
            return;
        }
        bool spinning = Tracked && turn != 0;
        foreach (Particle wheel in Wheels)
        {
            wheel.FrictionMult = spinning ? Vector3.One : Spec.FrictionRolling;
            if (!spinning || !wheel.Powered) continue;
            // On the spot: the inner track goes back, the outer one forward.
            if (IsRight(wheel) == turn > 0) Pull(wheel, -Spec.AccelerateReverse, Spec.MaxReverse, dt);
            else Pull(wheel, Spec.AccelerateForward, Spec.MaxForward, dt);
        }
    }

    private bool IsRight(Particle wheel) => wheel == _frontRight || wheel == _backRight;

    /// <summary><c>Car_Accelerate</c>: pushes one wheel along while it is on the ground and below its top speed.</summary>
    private static void Pull(Particle wheel, float acceleration, float top, float dt)
    {
        if (!wheel.OnGround) return;
        Vector3 normal = wheel.FloorNormal;
        Vector3 along = wheel.Velocity - normal * Vector3.Dot(wheel.Velocity, normal);
        Vector3 side = QMath.Normalize(wheel.Axes.Left - normal * Vector3.Dot(wheel.Axes.Left, normal));
        if ((along - side * Vector3.Dot(along, side)).Length() < top) wheel.Velocity += wheel.Axes.Forward * (acceleration * dt);
    }

    /// <summary><c>Car_Roll</c>: with a wheel in the air, the driver can turn the vehicle back over.</summary>
    private void Roll(float acceleration, float dt)
    {
        if (Wheels.Length < 4 || Array.TrueForAll(Wheels, w => w.OnGround)) return;
        float Lift(Particle p) => Vector3.Dot(p.Velocity, p.Axes.Up);
        if (MathF.Abs(Lift(_frontRight!) - Lift(_frontLeft!)) >= Spec.MaxRoll || MathF.Abs(Lift(_backRight!) - Lift(_backLeft!)) >= Spec.MaxRoll) return;
        foreach (Particle wheel in Wheels) wheel.Velocity += wheel.Axes.Up * ((IsRight(wheel) ? acceleration : -acceleration) * dt);
    }

    /// <summary><c>Car_AutoLevel</c>: some vehicles right themselves in the air.</summary>
    private void AutoLevel(float dt)
    {
        if (dt <= 0f || Wheels.Count(w => w.OnGround) > 2) return;
        Basis axes = Body.Axes;
        Vector3 forward = axes.Forward.Z > 0.7f ? -axes.Up : axes.Forward.Z < -0.7f ? axes.Up : axes.Forward;
        Vector3 left = axes.Left.Z > 0.7f ? -axes.Up : axes.Left.Z < -0.7f ? axes.Up : axes.Up.Z < 0f ? -axes.Left : axes.Left;
        forward = QMath.Normalize(forward with { Z = 0f });
        left = QMath.Normalize(left with { Z = 0f });
        bool upsideDown = axes.Up.Z < 0f, steep = MathF.Abs(axes.Forward.Z) > 0.7f;
        Level(forward, axes.Forward, upsideDown && steep);
        Level(left, axes.Left, upsideDown && !steep);

        void Level(Vector3 want, Vector3 have, bool strong)
        {
            Vector3 axis = Vector3.Cross(want, have);
            float angle = MathF.Atan2(axis.Length(), Vector3.Dot(want, have)) * 180f / MathF.PI;
            angle = strong ? MathF.Min(Spec.AutoLevelMaxAngle.Y, angle) * dt * Spec.AutoLevelForce.Y : MathF.Min(Spec.AutoLevelMaxAngle.X, angle) * dt * Spec.AutoLevelForce.X;
            if (angle <= 0f || axis == Vector3.Zero) return;
            Vector3 center = Body.PointAt(Body.CenterOfMass);
            foreach (Particle wheel in Wheels)
                wheel.Velocity += (Basis.Rotate(wheel.Origin - center, -axis, angle) + center - wheel.Origin) / dt;
        }
    }

    // ----- The gun -----

    /// <summary><c>Gun_Turn</c>: the gun follows the driver's view, and fires with the attack button.</summary>
    private void AimGun(Entity driver, float dt)
    {
        if (!HasGun || _swivel is null || _gunBody is null || _barrel is null) return;
        Vector3 car = Body.Axes.Angles(brush: true), view = driver.ViewAngles;
        _swivel.Turn = Basis.TowardAngle(_swivel.Turn, car.Y - view.Y - _swivel.Spec.Pose.Y, GunTurnSpeed * dt);
        Basis aim = Basis.From(_swivel.Spec.Pose).Turned(Vector3.UnitZ, _swivel.Turn);
        _swivel.Relative = aim;
        Vector3 pivot = _swivel.Spec.Offset;
        _gunBody.Offset = Basis.Rotate(_gunBody.Spec.Offset - pivot, Vector3.UnitZ, -_swivel.Turn) + pivot;
        _barrel.Offset = Basis.Rotate(_barrel.Spec.Offset - pivot, Vector3.UnitZ, -_swivel.Turn) + pivot;
        float pitch = Math.Clamp(Basis.Mod180(car.X - view.X + 25f), -25f, 90f) - _gunBody.Spec.Pose.X;
        _gunBody.Turn = Basis.TowardAngle(_gunBody.Turn, pitch, GunTurnSpeed * dt);
        aim = aim.Turned(aim.Left, _gunBody.Turn);
        _gunBody.Relative = aim;
        _barrel.Offset = Basis.Rotate(_barrel.Offset - _gunBody.Offset, aim.Left, -_gunBody.Turn) + _gunBody.Offset;
        bool fire = PlayerKeys.Attack(driver);
        _barrel.TurnSpeed = fire ? -1500f * dt : Basis.Toward(_barrel.TurnSpeed, 0f, 10f * dt);
        _barrel.Turn = Basis.Mod180(_barrel.Turn + _barrel.TurnSpeed);
        _barrel.Relative = aim.Turned(aim.Forward, _barrel.Turn);
        if (fire && Qc.Time >= _gunReady) FireGun(driver, aim.In(Body.Axes));
    }

    private void FireGun(Entity driver, in Basis aim)
    {
        _gunReady = Qc.Time + GunRefire;
        ShotsFired++;
        Entity noise = _barrel!.Edict ?? Edict;
        Qc.Sound(noise, SoundChannel.WeaponSingle, "weapons/grenade.wav");
        Vector3 from = Body.PointAt(_gunBody!.Offset) + aim.Forward * 10f;
        Vector3 dir = aim.Forward - aim.Left * (Qc.Crandom() * 0.01f) + aim.Up * (Qc.Crandom() * 0.01f);
        foreach ((Entity e, _) in _hits) e.Solid = Solid.Not; // it does not shoot itself
        TraceResult hit = Qc.Trace(from, from + dir * 4096f, driver);
        foreach ((Entity e, HitSpec spec) in _hits) e.Solid = spec.Model.Length > 0 ? Solid.Bsp : Solid.BBox;

        float length = Vector3.Distance(from, hit.EndPos) - BarrelLength;
        if (length >= 32f)
        {
            Entity tracer = SpawnPart("tracer", "progs/tracer.mdl", from + dir * BarrelLength);
            tracer.Frame = MathF.Min(15f, length / 32f) - 1f;
            tracer.MoveType = MoveType.Fly;
            tracer.Velocity = QMath.Normalize(dir) * 10000f;
            tracer.Angles = aim.Angles(brush: false);
            Qc.RemoveAfter(tracer, MathF.Min(3f, length / 10000f));
        }
        if (hit.Fraction >= 1f) return;
        Vector3 at = hit.EndPos - dir * 4f;
        if (Qc.Damageable(hit.Ent))
        {
            Qc.Blood(hit.Ent!, at, dir * 40f, GunDamage);
            Qc.Damage(hit.Ent!, driver, driver, GunDamage, DeathTypes.VhCrush);
        }
        else Qc.Gunshot(at);
    }
}
