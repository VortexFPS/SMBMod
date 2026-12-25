using System.Numerics;
using SMBMod.Server.Weapons;
using VortexArena.Common.Framework;
using VortexArena.Common.Math;
using VortexArena.Common.Physics;
using VortexArena.Common.Services;

namespace SMBMod.Server.Vehicles;

internal sealed class Particle(ParticleSpec spec)
{
    public ParticleSpec Spec { get; } = spec;
    public float InverseMass { get; } = spec.Mass > 0f ? 1f / spec.Mass : 0f;
    public Vector3 Origin, Velocity, Destination;
    public Basis Axes = Basis.World, Relative = Basis.World;
    public Vector3 FrictionMult = Vector3.One;
    public float SpringMult = 1f;
    /// <summary>Distance from the point to what its spring stands on.</summary>
    public float FloorDistance = spec.Size + spec.SpringLength;
    public bool OnGround, SpringTouches, InWater;
    public Vector3 FloorNormal = Vector3.UnitZ;
    public bool Powered = spec.Powered;

    public void Teleport(Vector3 origin)
    {
        Origin = Destination = origin;
        Velocity = Vector3.Zero;
    }
}

internal sealed class Stick(Particle a, Particle b)
{
    public Particle A { get; } = a;
    public Particle B { get; } = b;
    public float Length { get; } = Vector3.Distance(a.Spec.Offset, b.Spec.Offset);
    /// <summary>Joins two wheels of an axle: the spring that is less compressed lets go, so the body leans less.</summary>
    public bool Stabilizer;
}

/// <summary>
/// phys_exec.qc: a body made of point masses, held together by sticks of fixed length and tetrahedra of fixed volume.
/// Its position and direction are read from three of the points.
/// </summary>
internal sealed class SoftBody
{
    private const float Stability = 0.75f;
    private const int Steps = 4, MostBumps = 24;

    private readonly record struct Tetra(Particle A, Particle B, Particle C, Particle D, float Volume);

    private readonly Entity _self;
    private readonly List<Tetra> _tetras = [];
    private readonly Particle _p1, _p2, _p3;
    private readonly Vector3 _pose1;
    private Basis _seen;
    private bool _mayRest;

    public SoftBody(Entity self, IEnumerable<ParticleSpec> particles)
    {
        _self = self;
        Particles = [.. particles.Select(p => new Particle(p))];
        if (Particles.Length < 3) throw new ArgumentException("a vehicle needs at least three particles");
        foreach ((int a, int b, int c, int d) in Tetrahedra.Build([.. Particles.Select(p => p.Spec.Offset)]))
        {
            Particle pa = Particles[a], pb = Particles[b], pc = Particles[c], pd = Particles[d];
            _tetras.Add(new Tetra(pa, pb, pc, pd, Tetrahedra.Volume6(pa.Spec.Offset, pb.Spec.Offset, pc.Spec.Offset, pd.Spec.Offset)));
            Join(pa, pb); Join(pb, pc); Join(pc, pa); Join(pd, pa); Join(pd, pb); Join(pd, pc);
        }
        // Points in one plane have no tetrahedra; without sticks they would drift apart.
        foreach (Particle loose in Particles)
            if (!Sticks.Exists(s => s.A == loose || s.B == loose))
                foreach (Particle other in Particles)
                    if (other != loose) Join(loose, other);
        (_p1, _p2, _p3) = Orientation(Particles);
        _pose1 = _p1.Spec.Offset;
        _seen = AxesOf(_p1.Spec.Offset, _p2.Spec.Offset, _p3.Spec.Offset);
        float mass = Particles.Sum(p => p.Spec.Mass);
        CenterOfMass = mass > 0f ? Particles.Aggregate(Vector3.Zero, (sum, p) => sum + p.Spec.Offset * p.Spec.Mass) / mass : Vector3.Zero;
    }

    public Particle[] Particles { get; }
    public List<Stick> Sticks { get; } = [];
    public int Tetras => _tetras.Count;
    public Basis Axes { get; private set; } = Basis.World;
    public Vector3 Origin { get; private set; }
    public Vector3 Velocity => _p1.Velocity;
    /// <summary>Relative to the origin of the vehicle.</summary>
    public Vector3 CenterOfMass { get; }
    public bool Resting { get; set; }

    /// <summary>A point ran into something, or is about to.</summary>
    public Action<Particle, Entity>? Impact { get; set; }
    /// <summary>A point hit an entity: mass of the point's vehicle that pushes, its velocity, where, and the surface.</summary>
    public Action<Particle, Entity, Vector3, Vector3>? Push { get; set; }

    /// <summary>The place in the world of an offset from the vehicle's origin.</summary>
    public Vector3 PointAt(Vector3 offset) => _p1.Origin + Axes.Apply(offset - _pose1);

    public Stick Join(Particle a, Particle b)
    {
        Stick? stick = Sticks.Find(s => s.A == a && s.B == b || s.A == b && s.B == a);
        if (stick is null) Sticks.Add(stick = new Stick(a, b));
        return stick;
    }

    public void Place(Vector3 origin, Vector3 angles)
    {
        Resting = false;
        Axes = Basis.From(angles);
        Origin = origin;
        foreach (Particle p in Particles)
        {
            p.Teleport(origin + Axes.Apply(p.Spec.Offset));
            p.Velocity = Vector3.UnitZ;
            p.Axes = p.Relative.In(Axes);
        }
    }

    /// <summary><c>Phys_Force</c>: a blow at a point, strongest on the particles near it.</summary>
    public void Force(float share, Vector3 force, Vector3 at, Vector3 normal)
    {
        Resting = false;
        float closest = MathF.Max(0.01f, Particles.Min(p => Vector3.Distance(p.Origin, at)));
        Vector3 blow = normal * (force.Length() * Vector3.Dot(QMath.Normalize(force), normal) * MathF.Min(1f, share) * 0.8f);
        foreach (Particle p in Particles)
        {
            p.Velocity += blow * (closest / MathF.Max(closest, Vector3.Distance(p.Origin, at)));
            p.OnGround = false;
        }
    }

    public void Step(float dt)
    {
        if (dt <= 0f) return;
        CheckStatus();
        if (Resting) return;
        float step = dt / Steps;
        _mayRest = true;
        for (int i = 0; i < Steps; i++)
        {
            Accelerate(step * 0.5f, i == 0);
            KeepOffFloor(step);
            KeepVolumes();
            KeepLengths();
            Move(step);
            Accelerate(step * 0.5f, true);
        }
        Resting = _mayRest;
        Basis now = AxesOf(_p1.Origin, _p2.Origin, _p3.Origin);
        // The axes the three points show, turned back by how they lie in the vehicle.
        Axes = new Basis(
            now.Forward * _seen.Forward.X + now.Left * _seen.Left.X + now.Up * _seen.Up.X,
            now.Forward * _seen.Forward.Y + now.Left * _seen.Left.Y + now.Up * _seen.Up.Y,
            now.Forward * _seen.Forward.Z + now.Left * _seen.Left.Z + now.Up * _seen.Up.Z);
        foreach (Particle p in Particles) p.Axes = p.Relative.In(Axes);
        Origin = PointAt(Vector3.Zero);
    }

    private static Basis AxesOf(Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 forward = QMath.Normalize(b - a);
        Vector3 up = QMath.Normalize(Vector3.Cross(forward, c - a));
        return new Basis(forward, QMath.Normalize(Vector3.Cross(forward, up)), up);
    }

    /// <summary><c>Phys_FindNiceOrientationParticles</c>: a rear right low point, one ahead of it and one to its left.</summary>
    private static (Particle, Particle, Particle) Orientation(Particle[] all)
    {
        Particle? p1 = null, p2 = null, p3 = null;
        Vector3 v = new(10000f);
        foreach (Particle p in all)
        {
            Vector3 o = p.Spec.Offset;
            if (o.X <= v.X && o.Y <= v.Y && o.Z <= v.Z) (p1, v) = (p, o);
        }
        p1 ??= all[0];
        v = p1.Spec.Offset;
        foreach (Particle p in all)
            if (p != p1 && p.Spec.Offset.X > v.X) (p2, v) = (p, p.Spec.Offset);
        p2 ??= all.First(p => p != p1);
        v = p2.Spec.Offset;
        foreach (Particle p in all)
            if (p != p1 && p != p2 && p.Spec.Offset.Y > v.Y) (p3, v) = (p, p.Spec.Offset);
        foreach (Particle p in all)
            if (p3 is null && p != p1 && p != p2) p3 = p;
        // Three points on a line show no direction; take the one furthest off it.
        Vector3 line = QMath.Normalize(p2.Spec.Offset - p1.Spec.Offset);
        float Off(Particle p) => Vector3.Cross(line, p.Spec.Offset - p1.Spec.Offset).Length();
        if (Off(p3!) < 1f) p3 = all.Where(p => p != p1 && p != p2).MaxBy(Off)!;
        return (p1, p2, p3!);
    }

    private void CheckStatus()
    {
        int grounded = 0;
        foreach (Particle p in Particles)
        {
            CheckGround(p);
            if (p.OnGround) grounded++;
            if (!Qc.Trace(p.Origin, p.Origin, _self, MoveFilter.WorldOnly).StartSolid) continue;
            // Pushed into a wall: bring it back to the vehicle's side.
            TraceResult back = Qc.Trace(Origin, p.Origin, _self, MoveFilter.WorldOnly);
            if (back.StartSolid || back.Fraction >= 1f) continue;
            p.Origin = back.EndPos + QMath.Normalize(Origin - p.Origin);
            Resting = false;
        }
        if (grounded < 3) Resting = false;
    }

    private void CheckGround(Particle p)
    {
        ParticleSpec s = p.Spec;
        TraceResult down = Qc.Trace(p.Origin, p.Origin - Vector3.UnitZ * (1f + s.Size), _self);
        if (s.SpringLength > 0f)
        {
            float length = s.Size + s.SpringLength;
            down = Qc.Trace(p.Origin, p.Origin - p.Axes.Up * length, _self);
            p.FloorDistance = length * down.Fraction;
        }
        p.OnGround = down.Fraction < 1f && down.PlaneNormal.Z > 0.7f;
        p.SpringTouches = p.OnGround && s.SpringLength > 0f;
        if (p.OnGround) p.FloorNormal = down.PlaneNormal;
    }

    private void Accelerate(float dt, bool checkGround)
    {
        float gravity = Api.Cvars.GetFloat("sv_gravity");
        foreach (Particle p in Particles)
        {
            ParticleSpec s = p.Spec;
            if (checkGround)
            {
                CheckGround(p);
                p.InWater = Qc.InLiquid(p.Origin);
            }
            if (p.InverseMass == 0f)
            {
                p.Velocity = Vector3.Zero;
                p.Destination = p.Origin;
                continue;
            }
            p.Velocity.Z += gravity * dt * (p.InWater ? s.Buoyancy : -1f);
            if (p.SpringTouches)
            {
                float pressed = 1f - MathF.Max(0f, p.FloorDistance - s.Size) / s.SpringLength;
                float lift = float.Lerp(s.SpringForce.X, s.SpringForce.Y, Math.Clamp(pressed, 0f, 1f)) * p.SpringMult;
                float damping = Vector3.Dot(p.Velocity, p.Axes.Up) * s.SpringForce.Z;
                p.Velocity += p.Axes.Up * (gravity * MathF.Max(0f, lift - damping) * dt);
            }
            p.Destination = p.Origin + p.Velocity * dt * 2f;
            Rub(p, dt);
        }
    }

    private static float Slow(float speed, float drop) => MathF.Abs(speed) <= drop ? 0f : speed - MathF.Sign(speed) * drop;

    private static void Rub(Particle p, float dt)
    {
        ParticleSpec s = p.Spec;
        if (p.OnGround)
        {
            Vector3 normal = p.FloorNormal, left = p.Axes.Left, friction = s.FrictionGround * p.FrictionMult;
            Vector3 along = p.Velocity - normal * Vector3.Dot(p.Velocity, normal);
            float side = Vector3.Dot(along, left);
            if (friction.X != 0f)
            {
                Vector3 rolling = along - left * side;
                Vector3 axis = QMath.Normalize(rolling);
                along += axis * (Slow(Vector3.Dot(rolling, axis), friction.X * dt) - Vector3.Dot(along, axis));
            }
            if (friction.Y != 0f) along += left * (Slow(side, friction.Y * dt) - Vector3.Dot(along, left));
            p.Velocity = along + normal * Vector3.Dot(p.Velocity, normal);
            if (friction.Z != 0f)
                p.Velocity -= left * (Vector3.Dot(p.Velocity, left) * MathF.Min(1f, friction.Z * 4f * dt * (1f - MathF.Abs(Vector3.Dot(left, normal)))));
        }
        if (!Qc.InLiquid(p.Origin)) return;
        Vector3 speed = p.Axes.Local(p.Velocity);
        p.Velocity -= p.Axes.Apply(speed * s.FrictionWater * dt);
    }

    private void KeepOffFloor(float dt)
    {
        foreach (Particle p in Particles)
        {
            float size = p.Spec.Size;
            if (size == 0f || p.InverseMass == 0f) continue;
            Vector3 end = Qc.Trace(p.Origin, p.Destination, _self).EndPos;
            TraceResult floor = Qc.Trace(end, end - Vector3.UnitZ * size, _self);
            if (floor.Fraction < 1f && floor.PlaneNormal.Z > 0.7f)
                p.Destination += floor.PlaneNormal * (size * (1f - floor.Fraction) * MathF.Min(1f, dt * 10f));
        }
    }

    private void KeepVolumes()
    {
        foreach (Tetra t in _tetras)
        {
            Vector3 a = t.A.Origin, b = t.B.Origin, c = t.C.Origin, d = t.D.Origin;
            Vector3 ga = Vector3.Cross(d - b, c - b), gb = Vector3.Cross(c - a, d - a), gc = Vector3.Cross(d - a, b - a), gd = Vector3.Cross(b - a, c - a);
            float total = t.A.InverseMass * ga.LengthSquared() + t.B.InverseMass * gb.LengthSquared()
                + t.C.InverseMass * gc.LengthSquared() + t.D.InverseMass * gd.LengthSquared();
            if (total == 0f) continue;
            float back = (t.Volume - Tetrahedra.Volume6(a, b, c, d)) / total;
            t.A.Destination += ga * (back * t.A.InverseMass);
            t.B.Destination += gb * (back * t.B.InverseMass);
            t.C.Destination += gc * (back * t.C.InverseMass);
            t.D.Destination += gd * (back * t.D.InverseMass);
        }
    }

    private void KeepLengths()
    {
        foreach (Stick s in Sticks)
        {
            Particle a = s.A, b = s.B;
            if (s.Stabilizer && a.Spec.SpringLength > 0f && b.Spec.SpringLength > 0f)
            {
                float lean = MathF.Max(0f, b.FloorDistance - b.Spec.Size) / b.Spec.SpringLength - MathF.Max(0f, a.FloorDistance - a.Spec.Size) / a.Spec.SpringLength;
                a.SpringMult = lean < 0f ? float.Lerp(-0.5f, 1f, Math.Clamp(lean + 1f, 0f, 1f)) : 1f;
                b.SpringMult = lean > 0f ? float.Lerp(-0.5f, 1f, Math.Clamp(1f - lean, 0f, 1f)) : 1f;
            }
            Vector3 offset = a.Destination - b.Destination;
            float length = offset.Length(), mass = a.InverseMass + b.InverseMass;
            if (length == 0f || mass == 0f) continue;
            if (MathF.Abs(length - s.Length) > s.Length * 0.05f) _mayRest = false;
            Vector3 fix = offset * ((length - s.Length) / (length * mass) * Stability);
            a.Destination -= fix * a.InverseMass;
            b.Destination += fix * b.InverseMass;
        }
    }

    private void Move(float dt)
    {
        int grounded = 0;
        foreach (Particle p in Particles)
        {
            Vector3 from = p.Origin;
            p.Velocity = (p.Destination - p.Origin) / dt;
            float left = dt;
            for (int bump = 0; bump < MostBumps; bump++)
            {
                TraceResult hit = Qc.Trace(p.Origin, p.Origin + p.Velocity * left, _self);
                if (hit.Fraction >= 1f)
                {
                    TraceResult ahead = Qc.Trace(p.Origin, p.Origin + p.Velocity * dt * 5f, _self);
                    if (ahead.Fraction < 1f && ahead.Ent is not null) Impact?.Invoke(p, ahead.Ent);
                    p.Origin = hit.EndPos;
                    break;
                }
                Vector3 normal = hit.PlaneNormal, end = hit.EndPos, bounceOff = normal;
                Entity? other = hit.Ent;
                left *= 1f - hit.Fraction;
                if (p.Spec.StepUp > 0f && normal.Z <= 0f)
                {
                    Vector3 high = p.Origin + Vector3.UnitZ * p.Spec.StepUp;
                    TraceResult over = Qc.Trace(high, high + p.Velocity with { Z = 0f } * left, _self);
                    if (!over.StartSolid && over.Fraction > 0.0001f)
                    {
                        TraceResult down = Qc.Trace(over.EndPos, over.EndPos - Vector3.UnitZ * p.Spec.StepUp, _self);
                        end = down.EndPos;
                        bounceOff = down.Fraction < 1f ? down.PlaneNormal : Vector3.Zero;
                        other = over.Ent ?? other;
                        left *= 1f - over.Fraction;
                    }
                }
                if (other is not null)
                {
                    Push?.Invoke(p, other, end, normal);
                    Impact?.Invoke(p, other);
                }
                p.Velocity -= bounceOff * (p.Spec.Bounce * Vector3.Dot(bounceOff, p.Velocity));
                p.Origin = end;
            }
            if (Vector3.Distance(p.Origin, from) > dt * 5f) _mayRest = false;
            else if (p.OnGround) grounded++;
        }
        if (grounded < 3) _mayRest = false;
    }
}
