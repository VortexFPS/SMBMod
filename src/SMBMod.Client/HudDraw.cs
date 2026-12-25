using System.Text;
using SMBMod.Client.Logic;
using Vortex.Modding;

namespace SMBMod.Client;

/// <summary>What every part of the HUD draws with: coloured text, bars, frames, status bar digits. Nothing here allocates.</summary>
internal static unsafe class HudDraw
{
    public const uint Panel = 0x0A0F1AB8, PanelEdge = 0x8A6A3AFF, Dim = 0xB0A890FF, Gold = 0xFFD060FF;

    // Longer than any line this mod draws; also keeps one line within the interface's 4096-byte string limit.
    private const int MaxLine = 480;

    /// <summary>Width of a text as drawn, colour codes not counted.</summary>
    public static float Measure(ReadOnlySpan<char> text, float size)
    {
        float width = 0f;
        ColorRuns runs = new(Limit(text), 0);
        while (runs.Next()) width += MeasureRun(runs.Run, size);
        return width;
    }

    private static ReadOnlySpan<char> Limit(ReadOnlySpan<char> text) => text.Length > MaxLine ? text[..MaxLine] : text;

    private static float MeasureRun(ReadOnlySpan<char> run, float size)
    {
        Span<byte> utf8 = stackalloc byte[MaxLine * 3];
        int length = Encoding.UTF8.GetBytes(run, utf8);
        float width;
        fixed (byte* p = utf8) width = Native.TextWidth(Fonts.Default, size, p, length);
        return float.IsFinite(width) ? width : 0f;
    }

    /// <summary>
    /// Text with its Quake colour codes applied, from its left edge, with a shadow under it. Stops after
    /// <paramref name="visible"/> characters.
    /// </summary>
    public static void Text(float x, float y, float size, uint rgba, ReadOnlySpan<char> text, int visible = int.MaxValue)
    {
        if ((rgba & 255) == 0) return;
        ColorRuns runs = new(Limit(text), rgba);
        uint shadow = Tint.Fade(0x000000FF, (rgba & 255) / 255f * 0.7f);
        float offset = Math.Max(1f, size * 0.07f);
        while (visible > 0 && runs.Next())
        {
            ReadOnlySpan<char> run = runs.Run.Length > visible ? runs.Run[..visible] : runs.Run;
            visible -= run.Length;
            Draw.Text(Fonts.Default, x + offset, y + offset, size, shadow, run);
            Draw.Text(Fonts.Default, x, y, size, runs.Rgba, run);
            x += MeasureRun(run, size);
        }
    }

    public static void TextCentered(float x, float y, float size, uint rgba, ReadOnlySpan<char> text) =>
        Text(x - Measure(text, size) * 0.5f, y, size, rgba, text);

    public static void TextRight(float x, float y, float size, uint rgba, ReadOnlySpan<char> text) =>
        Text(x - Measure(text, size), y, size, rgba, text);

    /// <summary>Text made smaller where it would be wider than <paramref name="maxWidth"/>.</summary>
    public static void TextFitted(float x, float y, float size, float maxWidth, uint rgba, ReadOnlySpan<char> text, bool centered = false)
    {
        float width = Measure(text, size);
        if (width > maxWidth && width > 0f)
        {
            float fitted = size * maxWidth / width;
            y += (size - fitted) * 0.5f;
            (size, width) = (fitted, maxWidth);
        }
        Text(centered ? x + (maxWidth - width) * 0.5f : x, y, size, rgba, text);
    }

    /// <summary>Text broken at spaces into lines no wider than <paramref name="maxWidth"/>. Returns the height used.</summary>
    public static float TextWrapped(float x, float y, float size, float maxWidth, uint rgba, ReadOnlySpan<char> text)
    {
        float top = y;
        while (!text.IsEmpty)
        {
            int end = text.Length;
            while (end > 0 && Measure(text[..end], size) > maxWidth)
            {
                int space = text[..end].LastIndexOf(' ');
                if (space <= 0) { end = Math.Max(1, end * 3 / 4); continue; }
                end = space;
            }
            Text(x, y, size, rgba, text[..end]);
            text = text[end..].TrimStart(' ');
            y += size * 1.25f;
        }
        return y - top;
    }

    public static void Outline(float x, float y, float w, float h, float thickness, uint rgba)
    {
        Draw.Rect(x, y, w, thickness, rgba);
        Draw.Rect(x, y + h - thickness, w, thickness, rgba);
        Draw.Rect(x, y + thickness, thickness, h - 2f * thickness, rgba);
        Draw.Rect(x + w - thickness, y + thickness, thickness, h - 2f * thickness, rgba);
    }

    public static void PanelBox(float x, float y, float w, float h, float alpha = 1f)
    {
        Draw.Rect(x, y, w, h, Tint.Fade(Panel, alpha));
        Outline(x, y, w, h, 1.5f, Tint.Fade(PanelEdge, alpha));
    }

    public static void Bar(float x, float y, float w, float h, float fraction, uint fill, float alpha = 1f)
    {
        Draw.Rect(x, y, w, h, Tint.Fade(0x000000B0, alpha));
        fraction = Math.Clamp(fraction, 0f, 1f);
        if (fraction > 0f) Draw.Rect(x + 1f, y + 1f, (w - 2f) * fraction, h - 2f, Tint.Fade(fill, alpha));
    }

    /// <summary>A circle, or part of one, of straight pieces.</summary>
    public static void Arc(float x, float y, float radius, float from, float to, int pieces, float thickness, uint rgba)
    {
        (float s, float c) = MathF.SinCos(from);
        for (int i = 1; i <= pieces; i++)
        {
            (float s2, float c2) = MathF.SinCos(from + (to - from) * i / pieces);
            Draw.Line(x + c * radius, y + s * radius, x + c2 * radius, y + s2 * radius, thickness, rgba);
            (s, c) = (s2, c2);
        }
    }

    // Segments of 0 to 9: top, top left, top right, middle, bottom left, bottom right, bottom.
    private static ReadOnlySpan<byte> Segments => [0b1110111, 0b0100100, 0b1011101, 0b1101101, 0b0101110, 0b1101011, 0b1111011, 0b0100101, 0b1111111, 0b1101111];

    /// <summary>A number in the status bar's big digits, three places, right-aligned. The Quake pictures where there are any, drawn segments otherwise.</summary>
    public static void BigNumber(float x, float y, float cell, float height, int value, uint rgba)
    {
        Span<char> digits = stackalloc char[4];
        int count = HudMath.Digits(value, digits);
        x += (3 - count) * cell;
        for (int i = 0; i < count; i++, x += cell)
        {
            int digit = digits[i] == '-' ? 10 : digits[i] - '0';
            if (Art.Numbers[digit] is not 0 and int picture) { Draw.Pic(picture, x, y, cell, height, rgba); continue; }
            float t = cell * 0.17f, left = x + cell * 0.12f, w = cell * 0.76f, top = y + height * 0.08f, h = height * 0.84f, half = h * 0.5f;
            int on = digit == 10 ? 0b0001000 : Segments[digit];
            if ((on & 1) != 0) Draw.Rect(left, top, w, t, rgba);
            if ((on & 2) != 0) Draw.Rect(left, top, t, half, rgba);
            if ((on & 4) != 0) Draw.Rect(left + w - t, top, t, half, rgba);
            if ((on & 8) != 0) Draw.Rect(left, top + half - t * 0.5f, w, t, rgba);
            if ((on & 16) != 0) Draw.Rect(left, top + half, t, half, rgba);
            if ((on & 32) != 0) Draw.Rect(left + w - t, top + half, t, half, rgba);
            if ((on & 64) != 0) Draw.Rect(left, top + h - t, w, t, rgba);
        }
    }

    /// <summary>A picture, or a coloured tile with a short label where the picture is not installed.</summary>
    public static void Icon(int picture, float x, float y, float w, float h, uint fallback, ReadOnlySpan<char> label, float alpha = 1f)
    {
        if (picture != 0) { Draw.Pic(picture, x, y, w, h, Tint.Fade(Tint.White, alpha)); return; }
        float inset = Math.Min(w, h) * 0.08f;
        Draw.Rect(x + inset, y + inset, w - 2f * inset, h - 2f * inset, Tint.Fade(fallback, alpha * 0.55f));
        Outline(x + inset, y + inset, w - 2f * inset, h - 2f * inset, 1f, Tint.Fade(fallback, alpha));
        float size = h * 0.42f;
        TextFitted(x + inset * 2f, y + (h - size) * 0.5f, size, w - 4f * inset, Tint.Fade(Tint.White, alpha), label, centered: true);
    }

    /// <summary>The mouse pointer; the client draws none while a mod holds the mouse.</summary>
    public static void Cursor(float x, float y)
    {
        Draw.Line(x, y, x + 12f, y + 12f, 4f, 0x000000FF);
        Draw.Line(x, y, x, y + 17f, 4f, 0x000000FF);
        Draw.Line(x, y + 17f, x + 12f, y + 12f, 4f, 0x000000FF);
        Draw.Line(x, y, x + 12f, y + 12f, 2f, 0xFFE8A0FF);
        Draw.Line(x, y, x, y + 17f, 2f, 0xFFE8A0FF);
        Draw.Line(x, y + 17f, x + 12f, y + 12f, 2f, 0xFFE8A0FF);
    }
}
