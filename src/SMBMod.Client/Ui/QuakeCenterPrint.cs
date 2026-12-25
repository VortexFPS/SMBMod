using SMBMod.Client.Logic;
using SMBMod.Shared;

namespace SMBMod.Client.Ui;

/// <summary>Draws the <see cref="CenterPrintQueue"/> in the upper middle of the screen, newest on top.</summary>
internal static class QuakeCenterPrint
{
    private const float FontSize = 16f, LineHeight = 1.3f, BoldScale = 1.2f, Spacing = 0.3f;

    public static void Render(FrameContext c)
    {
        CenterPrintQueue queue = c.State.CenterPrints;
        float y = c.Height * 0.22f, bottom = c.Height * 0.44f, x = c.Width * 0.5f;
        Span<char> expanded = stackalloc char[800];
        for (int i = 0; i < queue.Count && y < bottom; i++)
        {
            CenterPrintLine message = queue[i];
            float alpha = queue.Alpha(i), size = FontSize * ((message.Style & CenterPrintStyle.Bold) != 0 ? BoldScale : 1f);
            uint color = Tint.Rgba(1f, 1f, 1f, alpha);
            if (!message.Title.IsEmpty)
            {
                float width = Math.Min(HudDraw.Measure(message.Title.Span, size * 1.3f), c.Width * 0.65f);
                HudDraw.TextFitted(x - width * 0.5f, y, size * 1.3f, c.Width * 0.65f, color, message.Title.Span);
                y += size * 1.3f * LineHeight;
                Vortex.Modding.Draw.Rect(x - width * 0.5f, y - 3f, width, 1.5f, color);
                y += 4f;
            }

            ReadOnlySpan<char> text = CenterPrintQueue.Expand(message, message.Text.Span, expanded);
            int visible = CenterPrintQueue.VisibleCharacters(message, ColorRuns.VisibleLength(text));
            while (!text.IsEmpty)
            {
                int end = text.IndexOf('\n');
                ReadOnlySpan<char> line = end < 0 ? text : text[..end];
                text = end < 0 ? default : text[(end + 1)..];
                if (visible > 0)
                {
                    // Centred on the whole line, so that typing does not make it slide.
                    HudDraw.Text(x - HudDraw.Measure(line, size) * 0.5f, y, size, color, line, visible);
                    visible -= ColorRuns.VisibleLength(line) + 1;
                }
                y += size * LineHeight;
            }
            y += size * Spacing;
        }
    }
}
