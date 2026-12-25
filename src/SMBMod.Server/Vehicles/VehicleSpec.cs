using System.Numerics;

namespace SMBMod.Server.Vehicles;

/// <summary>One point mass of a vehicle (<c>phys_particle</c>, <c>phys_wheel</c>). Offsets are forward, left, up.</summary>
internal sealed record ParticleSpec(string Name, Vector3 Offset)
{
    /// <summary>How far the point stays above the floor: the radius of a wheel.</summary>
    public float Size { get; init; }
    public float SpringLength { get; init; }
    /// <summary>Lift of the spring in multiples of gravity when extended (X) and compressed (Y), and its damping (Z).</summary>
    public Vector3 SpringForce { get; init; }
    public float StepUp { get; init; }
    /// <summary>0 nails the point to the world.</summary>
    public float Mass { get; init; } = 1f;
    /// <summary>Slowdown along the point's direction (X), sideways (Y), and extra sideways grip (Z).</summary>
    public Vector3 FrictionGround { get; init; } = new(400f, 400f, 0f);
    public Vector3 FrictionWater { get; init; } = new(2f);
    public float Bounce { get; init; } = 1.025f;
    /// <summary>Share of gravity that acts in water; negative sinks.</summary>
    public float Buoyancy { get; init; } = -0.75f;
    public bool Powered { get; init; }
}

/// <summary>A visible part, a seat or an exit (<c>phys_static</c>); it moves with the vehicle.</summary>
internal sealed record StaticSpec(string Name, Vector3 Offset)
{
    public string Model { get; init; } = "";
    /// <summary>Angles relative to the vehicle.</summary>
    public Vector3 Pose { get; init; }
}

/// <summary>A solid part that stops shots and bodies (<c>phys_hitmodel</c>): a brush model, or a box of a given width.</summary>
internal sealed record HitSpec(Vector3 Offset, float Width)
{
    public string Model { get; init; } = "";
    public Vector3 Pose { get; init; }
}

/// <summary>Everything that makes one kind of vehicle.</summary>
internal sealed record VehicleSpec
{
    public string Name { get; init; } = "";
    public float Mass { get; init; } = 1000f;
    /// <summary>How far the driver sits above the wheels.</summary>
    public float Lip { get; init; } = 16f;
    public float MaxForward { get; init; }
    public float MaxReverse { get; init; }
    public float MaxRoll { get; init; } = 350f;
    public float AccelerateForward { get; init; }
    public float AccelerateReverse { get; init; }
    public float AccelerateRoll { get; init; } = 2000f;
    /// <summary>Steering angle; for tracked vehicles, the share of the speed that the inner track keeps.</summary>
    public float MaxTurn { get; init; }
    public float TurnSpeed { get; init; }
    public Vector3 FrictionRolling { get; init; } = new(2f, 1f, 1f);
    public Vector3 FrictionBraking { get; init; } = new(22.25f, 1f, 1f);
    public Vector3 AutoLevelForce { get; init; }
    public Vector3 AutoLevelMaxAngle { get; init; }
    public ParticleSpec[] Particles { get; init; } = [];
    public StaticSpec[] Statics { get; init; } = [];
    public HitSpec[] Hits { get; init; } = [];
}
