namespace SMBMod.Client.Logic;

// Everything in Logic/ is free of the mod interface, so SMBMod.Tests compiles these files into itself and
// tests them without a sandbox.

/// <summary>Colours as the mod interface takes them, 0xRRGGBBAA, from the 0 to 1 components QuakeC uses.</summary>
public static class Tint
{
    public const uint White = 0xFFFFFFFF;

    public static uint Rgba(float r, float g, float b, float a = 1f) => Byte(r) << 24 | Byte(g) << 16 | Byte(b) << 8 | Byte(a);

    /// <summary>The same colour with its alpha multiplied by <paramref name="alpha"/>.</summary>
    public static uint Fade(uint rgba, float alpha) => (rgba & 0xFFFFFF00) | Byte((rgba & 255) / 255f * alpha);

    public static uint Lerp(uint from, uint to, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        uint result = 0;
        for (int shift = 0; shift < 32; shift += 8)
        {
            float a = from >> shift & 255, b = to >> shift & 255;
            result |= (uint)(a + (b - a) * t + 0.5f) << shift;
        }
        return result;
    }

    private static uint Byte(float value) => (uint)(Math.Clamp(value, 0f, 1f) * 255f + 0.5f);
}
