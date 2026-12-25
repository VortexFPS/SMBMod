using SMBMod.Shared;

namespace SMBMod.Client.Logic;

public enum Face { Hurt5, Hurt4, Hurt3, Hurt2, Healthy, Quad, Invisible, Invulnerable, InvisibleInvulnerable }

/// <summary>The rules of the status bar and crosshair that are arithmetic rather than drawing.</summary>
public static class HudMath
{
    /// <summary>The face for a state. Powerups come before health; the first five values are health in steps of 20.</summary>
    public static Face FaceFor(float health, bool quad, bool invisible, bool invulnerable)
    {
        if (invisible && invulnerable) return Face.InvisibleInvulnerable;
        if (quad) return Face.Quad;
        if (invisible) return Face.Invisible;
        if (invulnerable) return Face.Invulnerable;
        return (Face)Math.Clamp((int)MathF.Round(health / 20f), 0, 4);
    }

    public static readonly uint NumberColor = Tint.Rgba(0.6f, 0.2f, 0f), LowColor = Tint.Rgba(1f, 0.1f, 0.05f), CyanColor = Tint.Rgba(0f, 0.8f, 1f);

    public static uint HealthDigitsColor(float health, bool withering, bool fieldGenerator) =>
        withering ? Tint.Rgba(0.3f, 0.3f, 0.3f) : fieldGenerator ? CyanColor : health <= 25f ? LowColor : NumberColor;

    public static uint ArmorDigitsColor(float armor, ArmorKind kind, bool invulnerable) =>
        invulnerable ? CyanColor : kind == ArmorKind.Tech ? armor <= 0f ? LowColor : CyanColor : armor <= 25f ? LowColor : NumberColor;

    public static uint AmmoDigitsColor(int ammo) => ammo <= 10 ? LowColor : NumberColor;

    /// <summary>Digits of a status bar number, right-aligned in three places. Out of range is shown as the nearest that fits.</summary>
    public static int Digits(int value, Span<char> places)
    {
        value = Math.Clamp(value, -99, 999);
        value.TryFormat(places, out int count, default, System.Globalization.CultureInfo.InvariantCulture);
        return count;
    }

    /// <summary>The classic pick-up flash: a new weapon's icon blinks for a second. True = draw the highlighted picture.</summary>
    public static bool PickupFlash(float secondsSincePickup) => secondsSincePickup is >= 0f and < 1f && (int)(secondsSincePickup * 10f) % 2 == 0;

    /// <summary>The crosshair's colour by health: red, yellow, white, green, as Xonotic's.</summary>
    public static uint CrosshairHealthColor(float x)
    {
        if (x > 200f) return Tint.Rgba(0f, 1f, 0f);
        if (x > 150f) return Tint.Rgba(0.4f - (x - 150f) * 0.02f * 0.4f, 0.9f + (x - 150f) * 0.02f * 0.1f, 0f);
        if (x > 100f) return Tint.Rgba(1f - (x - 100f) * 0.02f * 0.6f, 1f - (x - 100f) * 0.02f * 0.1f, 1f - (x - 100f) * 0.02f);
        if (x > 50f) return Tint.Rgba(1f, 1f, 0.2f + (x - 50f) * 0.02f * 0.8f);
        if (x > 20f) return Tint.Rgba(1f, (x - 20f) * 90f / 27f / 100f, (x - 20f) * 90f / 27f / 100f * 0.2f);
        return Tint.Rgba(1f, 0f, 0f);
    }

    public static string PlaceSuffix(int place) => (place % 100 is 11 or 12 or 13 ? 0 : place % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };

    /// <summary>Share of a bar that is full.</summary>
    public static float Fraction(float value, float max) => max > 0f ? Math.Clamp(value / max, 0f, 1f) : 0f;
}

/// <summary>One point of the 3D world on the 2D screen.</summary>
public struct ScreenPoint
{
    public float X, Y;
    /// <summary>Distance along the view direction.</summary>
    public float Depth;
}

/// <summary>
/// Turns world positions into screen positions. Quake axes: x forward, y left, z up; angles in degrees with
/// positive pitch looking down and positive yaw turning left.
/// </summary>
public readonly struct ViewProjection
{
    /// <summary>The eye's height above a player's origin.</summary>
    public const float EyeHeight = 22f;

    private readonly float _x, _y, _z, _fx, _fy, _fz, _rx, _ry, _rz, _ux, _uy, _uz, _scale, _width, _height;

    /// <param name="fov">The <c>fov</c> setting: the horizontal angle on a 4:3 screen. Wider screens see more at the sides.</param>
    public ViewProjection(float eyeX, float eyeY, float eyeZ, float pitch, float yaw, float roll, float fov, float width, float height)
    {
        (_x, _y, _z, _width, _height) = (eyeX, eyeY, eyeZ, width, height);
        (float sp, float cp) = MathF.SinCos(pitch * (MathF.PI / 180f));
        (float sy, float cy) = MathF.SinCos(yaw * (MathF.PI / 180f));
        (float sr, float cr) = MathF.SinCos(roll * (MathF.PI / 180f));
        (_fx, _fy, _fz) = (cp * cy, cp * sy, -sp);
        (_rx, _ry, _rz) = (-sr * sp * cy + cr * sy, -sr * sp * sy - cr * cy, -sr * cp);
        (_ux, _uy, _uz) = (cr * sp * cy + sr * sy, cr * sp * sy - sr * cy, cr * cp);
        float tanY = MathF.Tan(Math.Clamp(fov, 10f, 170f) * (MathF.PI / 360f)) * 0.75f;
        _scale = height * 0.5f / tanY;
    }

    /// <summary>False when the point is behind the eye or outside the screen by more than <paramref name="margin"/>.</summary>
    public bool TryProject(float x, float y, float z, out ScreenPoint point, float margin = 0f)
    {
        float dx = x - _x, dy = y - _y, dz = z - _z;
        point = default;
        float depth = dx * _fx + dy * _fy + dz * _fz;
        if (!(depth > 1f)) return false; // also when a coordinate is not a number
        point.Depth = depth;
        point.X = _width * 0.5f + (dx * _rx + dy * _ry + dz * _rz) / depth * _scale;
        point.Y = _height * 0.5f - (dx * _ux + dy * _uy + dz * _uz) / depth * _scale;
        return point.X >= -margin && point.X <= _width + margin && point.Y >= -margin && point.Y <= _height + margin;
    }

    /// <summary>Virtual pixels one unit covers at a depth.</summary>
    public float UnitsToPixels(float depth) => _scale / Math.Max(depth, 1f);
}

/// <summary>Which slice of the wheel the pointer is on. Slice 0 starts to the right and they go clockwise, as on screen y points down.</summary>
public static class RadialMath
{
    public const float Radius = 180f, DeadZone = 70f;

    /// <summary>-1 inside the dead zone or on an empty wheel.</summary>
    public static int SliceAt(float dx, float dy, int count)
    {
        if (count <= 0 || dx * dx + dy * dy < DeadZone * DeadZone) return -1;
        float angle = MathF.Atan2(dy, dx);
        if (angle < 0f) angle += MathF.Tau;
        return Math.Min((int)(angle / MathF.Tau * count), count - 1);
    }

    public static float SliceMiddle(int index, int count) => (index + 0.5f) / count * MathF.Tau;
}

/// <summary>How fast screen tints come and go, and what the liquids look like.</summary>
public static class ViewEffectMath
{
    public static float Approach(float value, float target, float perSecond, float dt) =>
        value < target ? Math.Min(target, value + perSecond * dt) : Math.Max(target, value - perSecond * dt);

    /// <summary>0 at or above 35 health, rising to 1 at death's door, with a heartbeat on top.</summary>
    public static float LowHealthVignette(float health, double time)
    {
        if (health is <= 0f or >= 35f) return 0f;
        float strength = 1f - health / 35f;
        float beat = 0.5f + 0.5f * MathF.Sin((float)(time % 1000.0) * (3f + 5f * strength));
        return strength * (0.7f + 0.3f * beat);
    }

    /// <summary>Opacity of a powerup's tint: steady, blinking in the last three seconds.</summary>
    public static float PowerupTint(float timeLeft) =>
        timeLeft == 0f ? 0f : timeLeft is > 0f and < 3f && (int)(timeLeft * 4f) % 2 == 1 ? 0f : 1f;
}
