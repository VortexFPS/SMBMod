namespace SMBMod.Pico8;

/// <summary>Draws the Game Boy's own screens: 128x128 display colours 0-31, with the console's font.</summary>
internal sealed class GameBoyCanvas
{
    private const int Size = P8Renderer.Width;
    private readonly byte[] _pixels = new byte[P8Renderer.PixelCount];

    public ReadOnlySpan<byte> Pixels => _pixels;

    public void Rect(int x, int y, int width, int height, byte color)
    {
        int left = Math.Max(0, x), right = Math.Min(Size, x + width);
        if (right <= left) return;
        for (int row = Math.Max(0, y); row < Math.Min(Size, y + height); row++) _pixels.AsSpan(row * Size + left, right - left).Fill(color);
    }

    /// <summary>Writes text up to the right border and returns where it ended.</summary>
    public int Text(int x, int y, ReadOnlySpan<char> text, byte color)
    {
        const int Right = Size - 2;
        foreach (char c in text)
        {
            // The font has its capitals where ASCII has the small letters.
            int code = c is >= 'A' and <= 'Z' ? c + 32 : c is >= ' ' and < (char)127 ? c : '?';
            if (x + 4 > Right) break;
            for (int row = 0; row < P8Font.Rows; row++)
            {
                if ((uint)(y + row) >= Size) continue;
                int bits = P8Font.Bits[code * P8Font.Rows + row];
                for (int column = 0; column < 4; column++)
                    if ((bits >> column & 1) != 0 && x + column >= 0) _pixels[(y + row) * Size + x + column] = color;
            }
            x += 4;
        }
        return x;
    }

    public void Star(int x, int y, byte color)
    {
        Rect(x + 2, y, 1, 1, color);
        Rect(x + 1, y + 1, 3, 1, color);
        Rect(x, y + 2, 5, 1, color);
        Rect(x + 1, y + 3, 3, 1, color);
        Rect(x, y + 4, 1, 1, color);
        Rect(x + 4, y + 4, 1, 1, color);
    }

    public void ScrollBar(int y, int height, int first, int visible, int total)
    {
        if (total <= visible) return;
        int thumb = Math.Max(7, height * visible / total);
        Rect(123, y, 2, height, 5);
        Rect(123, y + (height - thumb) * first / (total - visible), 2, thumb, 10);
    }
}
