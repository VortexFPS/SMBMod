using System.Numerics;
using VortexArena.Common.Math;

namespace SMBMod.Server.Vehicles;

/// <summary>Three axes: forward, left and up. The matrices of phys_matrix.qc.</summary>
internal readonly record struct Basis(Vector3 Forward, Vector3 Left, Vector3 Up)
{
    public static readonly Basis World = new(Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ);

    public static Basis From(Vector3 angles)
    {
        QMath.AngleVectors(angles, out Vector3 forward, out Vector3 right, out Vector3 up);
        return new Basis(forward, -right, up);
    }

    /// <summary>From offsets along the axes to a direction in the world.</summary>
    public Vector3 Apply(Vector3 offset) => Forward * offset.X + Left * offset.Y + Up * offset.Z;

    /// <summary>From a direction in the world to offsets along the axes.</summary>
    public Vector3 Local(Vector3 v) => new(Vector3.Dot(Forward, v), Vector3.Dot(Left, v), Vector3.Dot(Up, v));

    /// <summary>These axes, given relative to <paramref name="outer"/>, in the world.</summary>
    public Basis In(in Basis outer) => new(outer.Apply(Forward), outer.Apply(Left), outer.Apply(Up));

    /// <summary><c>Matrix_RotateByAxisAngle</c>: turns clockwise seen against the axis, so a positive angle around up is to the right.</summary>
    public Basis Turned(Vector3 axis, float degrees) => new(Rotate(Forward, axis, -degrees), Rotate(Left, axis, -degrees), Rotate(Up, axis, -degrees));

    /// <summary>Angles for an entity's model. The engine counts the pitch of point models the other way than that of brush models.</summary>
    public Vector3 Angles(bool brush) => brush ? QMath.FixedVecToAngles2(Forward, Up) : QMath.VecToAngles2(Forward, Up);

    public static Vector3 Rotate(Vector3 v, Vector3 axis, float degrees)
    {
        axis = QMath.Normalize(axis);
        (float sin, float cos) = MathF.SinCos(degrees * MathF.PI / 180f);
        return v * cos + Vector3.Cross(axis, v) * sin + axis * (Vector3.Dot(axis, v) * (1f - cos));
    }

    public static float Mod180(float degrees) => degrees - 360f * MathF.Floor((degrees + 180f) / 360f);

    public static float Toward(float current, float target, float most)
        => MathF.Abs(target - current) <= most ? target : current + MathF.Sign(target - current) * most;

    public static float TowardAngle(float current, float target, float most) => Toward(current, current + Mod180(target - current), most);
}
