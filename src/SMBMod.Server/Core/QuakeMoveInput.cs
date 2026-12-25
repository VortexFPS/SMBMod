using System.Numerics;
using VortexArena.Common.Framework;

namespace SMBMod.Server.Core;

/// <summary>What a player asks for in one movement step.</summary>
public struct QuakeMoveInput
{
    /// <summary>Wished speed forward and to the right, in units per second.</summary>
    public float Forward;

    public float Right;

    public float Up;

    public Vector3 ViewAngles;

    public bool Jump;
    public bool Crouch;
    public bool Attack;
    public bool Attack2;
    public bool Hook;

    /// <summary>Length of the step in seconds.</summary>
    public float Dt;

    /// <summary>A player's own machine runs this step ahead of the server: no sounds, damage or score.</summary>
    public bool Predicted;
}

/// <summary>The numbers a Quake movement step works with.</summary>
public struct QuakeMoveVars
{
    public float Gravity;
    public float MaxSpeed;
    public float MaxAirSpeed;
    public float StopSpeed;
    public float Accelerate;
    public float AirAccelerate;
    public float AirControl;
    public float Friction;
    public float EdgeFriction;
    public float WaterFriction;
    public float JumpVelocity;
    public float StepHeight;
    public bool BunnyHop;

    public static readonly QuakeMoveVars Quake = new()
    {
        Gravity = 800f,
        MaxSpeed = 320f,
        MaxAirSpeed = 30f,
        StopSpeed = 100f,
        Accelerate = 10f,
        AirAccelerate = 10f,
        Friction = 4f,
        EdgeFriction = 1f,
        WaterFriction = 4f,
        JumpVelocity = 270f,
        StepHeight = 18f,
    };

    public static QuakeMoveVars FromCvars() => new()
    {
        Gravity = QuakeCvars.Gravity.Value,
        MaxSpeed = QuakeCvars.MaxSpeed.Value,
        MaxAirSpeed = QuakeCvars.MaxAirSpeed.Value,
        StopSpeed = QuakeCvars.StopSpeed.Value,
        Accelerate = QuakeCvars.Accelerate.Value,
        AirAccelerate = QuakeCvars.AirAccelerate.Value,
        AirControl = QuakeCvars.AirControl.Value,
        Friction = QuakeCvars.Friction.Value,
        EdgeFriction = QuakeCvars.EdgeFriction.Value,
        WaterFriction = QuakeCvars.WaterFriction.Value,
        JumpVelocity = QuakeCvars.JumpVelocity.Value,
        StepHeight = QuakeCvars.StepHeight.Value,
        BunnyHop = QuakeCvars.BunnyHop.Bool,
    };

    public static QuakeMoveVars SlideFromCvars() => Quake with
    {
        Gravity = QuakeCvars.Gravity.Value,
        Friction = QuakeCvars.SlideFriction.Value,
        Accelerate = QuakeCvars.SlideAccelerate.Value,
        MaxSpeed = QuakeCvars.SlideMaxSpeed.Value,
        MaxAirSpeed = QuakeCvars.SlideMaxAirSpeed.Value,
        AirAccelerate = QuakeCvars.SlideAirAccelerate.Value,
        JumpVelocity = QuakeCvars.SlideJump.Value,
        StepHeight = QuakeCvars.StepHeight.Value,
    };
}
