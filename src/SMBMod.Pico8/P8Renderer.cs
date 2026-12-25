using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace SMBMod.Pico8;

/// <summary>
/// Draws into the console's screen memory and converts it to display colours. All drawing state is read from the
/// registers in RAM, so a poke() and the matching function have the same effect.
/// </summary>
public sealed partial class P8Renderer(P8Memory memory, P8Audio audio)
{
    public const int Width = 128, Height = 128, PixelCount = Width * Height, RgbaSize = PixelCount * 4;

    /// <summary>The 16 standard colours, then the 16 alternative ones, as 0xRRGGBB.</summary>
    public static ReadOnlySpan<int> PaletteRgb =>
    [
        0x000000, 0x1d2b53, 0x7e2553, 0x008751, 0xab5236, 0x5f574f, 0xc2c3c7, 0xfff1e8,
        0xff004d, 0xffa300, 0xffec27, 0x00e436, 0x29adff, 0x83769c, 0xff77a8, 0xffccaa,
        0x291814, 0x111d35, 0x422136, 0x125359, 0x742f29, 0x49333b, 0xa28879, 0xf3ef7d,
        0xbe1250, 0xff6c24, 0xa8e72e, 0x00b543, 0x065ab5, 0x754665, 0xff6e59, 0xff9d81,
    ];

    private readonly byte[] _ram = memory.Ram;

    // copied from the registers by Begin()
    private int _screen, _clipX0, _clipY0, _clipX1, _clipY1, _cameraX, _cameraY, _bitplanes;
    // set by BeginShape()
    private int _inkLow, _inkHigh, _pattern;
    private bool _patternHoles;

    /// <summary>Drawing time not yet taken by <see cref="TakeCost"/>, in sixteenths of an instruction.</summary>
    private int _work;

    /// <summary>Texture coordinate scale of tline() as a shift; 3 counts in map cells.</summary>
    private int _tlineShift = 3;

    /// <summary>Drawing time since the last call, in interpreter instructions.</summary>
    internal int TakeCost()
    {
        int cost = _work >> 4;
        _work &= 15;
        return cost;
    }

    internal void PowerOn()
    {
        _tlineShift = 3;
        _work = 0;
        SetCursor(0, 0);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Begin()
    {
        byte[] ram = _ram;
        _screen = memory.ScreenBase;
        _clipX0 = ram[P8Memory.Clip];
        _clipY0 = ram[P8Memory.Clip + 1];
        _clipX1 = ram[P8Memory.Clip + 2];
        _clipY1 = ram[P8Memory.Clip + 3];
        _cameraX = (short)(ram[P8Memory.CameraX] | ram[P8Memory.CameraX + 1] << 8);
        _cameraY = (short)(ram[P8Memory.CameraY] | ram[P8Memory.CameraY + 1] << 8);
        _bitplanes = ram[P8Memory.Bitplanes];
    }

    private void BeginShape()
    {
        Begin();
        byte[] ram = _ram;
        int pen = ram[P8Memory.Pen], flags = ram[P8Memory.FillFlags];
        _pattern = ram[P8Memory.FillPattern] | ram[P8Memory.FillPattern + 1] << 8;
        _patternHoles = (flags & 1) != 0;
        int primary = ram[P8Memory.DrawPalette + (pen & 15)] & 15;
        if ((flags & 4) != 0)
        {
            int pair = ram[P8Memory.SecondaryPalette + primary];
            _inkLow = pair & 15;
            _inkHigh = pair >> 4;
        }
        else
        {
            _inkLow = primary;
            _inkHigh = ram[P8Memory.DrawPalette + (pen >> 4)] & 15;
        }
    }

    /// <summary>Sets the pen. With 0x5f34 enabled a colour can also carry a fill pattern; true asks for an inverted shape.</summary>
    internal bool SetPen(int color)
    {
        _ram[P8Memory.Pen] = (byte)(color >> 16);
        int settings = _ram[P8Memory.ColorFill];
        if (settings == 0 || (color & 0x1000_0000) == 0) return false;
        if ((settings & 1) != 0)
        {
            memory.Write16(P8Memory.FillPattern, color);
            _ram[P8Memory.FillFlags] = (byte)(color >> 24 & 7);
        }
        return (settings & 2) != 0 && (color & 0x0800_0000) != 0;
    }

    // ---- pixels and spans, in screen coordinates

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ref byte Row(int y) => ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_ram), (nint)(_screen + y * 64 & 0xffff));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Write(ref byte row, int x, int color)
    {
        ref byte b = ref Unsafe.Add(ref row, (nint)(x >> 1));
        b = (byte)((x & 1) == 0 ? b & 0xf0 | color : b & 0x0f | color << 4);
    }

    /// <summary>Writes a pixel inside the clip rectangle through the bitplane mask.</summary>
    private void Put(int x, int y, int color)
    {
        ref byte row = ref Row(y);
        if (_bitplanes != 255)
        {
            int old = Unsafe.Add(ref row, (nint)(x >> 1)) >> ((x & 1) << 2) & 15;
            int mask = _bitplanes & 15;
            color = old & ~mask | color & mask & _bitplanes >> 4;
        }
        Write(ref row, x, color);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool InClip(int x, int y) => x >= _clipX0 && y >= _clipY0 && x < _clipX1 && y < _clipY1;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool InPattern(int x, int y) => (_pattern >> (15 - ((y & 3) * 4 + (x & 3))) & 1) != 0;

    /// <summary>One pixel of a shape, if it is inside the clip rectangle.</summary>
    private void Plot(int x, int y)
    {
        _work += 12;
        if (!InClip(x, y)) return;
        if (_pattern != 0 && InPattern(x, y))
        {
            if (!_patternHoles) Put(x, y, _inkHigh);
        }
        else Put(x, y, _inkLow);
    }

    /// <summary>A horizontal run of a shape, both ends included.</summary>
    private void Span(int x0, int x1, int y)
    {
        if (y < _clipY0 || y >= _clipY1) return;
        x0 = Math.Max(x0, _clipX0);
        x1 = Math.Min(x1, _clipX1 - 1);
        if (x0 > x1) return;
        if (_bitplanes != 255 || _pattern != 0 && _patternHoles)
        {
            for (int x = x0; x <= x1; x++) Plot(x, y);
            return;
        }
        _work += 12 + (x1 - x0 >> 3);
        ref byte row = ref Row(y);
        int even = _inkLow * 17, odd = even;
        if (_pattern != 0)
        {
            int bits = _pattern >> (12 - (y & 3) * 4);
            even = ((bits & 8) != 0 ? _inkHigh : _inkLow) | ((bits & 4) != 0 ? _inkHigh : _inkLow) << 4;
            odd = ((bits & 2) != 0 ? _inkHigh : _inkLow) | ((bits & 1) != 0 ? _inkHigh : _inkLow) << 4;
        }
        if ((x0 & 1) != 0)
        {
            ref byte b = ref Unsafe.Add(ref row, (nint)(x0 >> 1));
            b = (byte)(b & 0x0f | ((x0 & 2) == 0 ? even : odd) & 0xf0);
            x0++;
        }
        if ((x1 & 1) == 0 && x1 >= x0)
        {
            ref byte b = ref Unsafe.Add(ref row, (nint)(x1 >> 1));
            b = (byte)(b & 0xf0 | ((x1 & 2) == 0 ? even : odd) & 0x0f);
            x1--;
        }
        if (x0 >= x1) return;
        int first = x0 >> 1, count = (x1 - x0 + 1) >> 1;
        if (even == odd) Unsafe.InitBlockUnaligned(ref Unsafe.Add(ref row, (nint)first), (byte)even, (uint)count);
        else for (int i = first; i < first + count; i++) Unsafe.Add(ref row, (nint)i) = (byte)((i & 1) == 0 ? even : odd);
    }

    private void FillOutsideRow(int y) => Span(_clipX0, _clipX1 - 1, y);

    // ---- shapes, in cartridge coordinates

    internal void Clear(int color)
    {
        color &= 15;
        int start = memory.ScreenBase;
        for (int page = 0; page < P8Memory.VideoSize; page += 256) _ram.AsSpan(start + page & 0xffff, 256).Fill((byte)(color * 17));
        _work += 16 * 160;
        ResetClip();
        SetCursor(0, 0);
    }

    internal void SetPixel(int x, int y)
    {
        BeginShape();
        Plot(x - _cameraX, y - _cameraY);
    }

    internal int GetPixel(int x, int y)
    {
        Begin();
        x -= _cameraX;
        y -= _cameraY;
        if ((uint)x >= Width || (uint)y >= Height) return OutOfBounds(P8Memory.PgetDefault);
        if (!InClip(x, y)) return 0;
        return Unsafe.Add(ref Row(y), (nint)(x >> 1)) >> ((x & 1) << 2) & 15;
    }

    private int OutOfBounds(int register) => (_ram[P8Memory.DrawMisc] & 16) != 0 ? _ram[register] : 0;

    internal void FillRectangle(int x0, int y0, int x1, int y1, bool invert)
    {
        BeginShape();
        FillBox(Math.Min(x0, x1) - _cameraX, Math.Min(y0, y1) - _cameraY, Math.Max(x0, x1) - _cameraX, Math.Max(y0, y1) - _cameraY, invert);
    }

    private void FillBox(int left, int top, int right, int bottom, bool invert)
    {
        if (!invert)
        {
            bottom = Math.Min(bottom, _clipY1 - 1);
            for (int y = Math.Max(top, _clipY0); y <= bottom; y++) Span(left, right, y);
            return;
        }
        for (int y = _clipY0; y < _clipY1; y++)
        {
            if (y < top || y > bottom) FillOutsideRow(y);
            else
            {
                Span(_clipX0, left - 1, y);
                Span(right + 1, _clipX1 - 1, y);
            }
        }
    }

    internal void Rectangle(int x0, int y0, int x1, int y1)
    {
        BeginShape();
        int left = Math.Min(x0, x1) - _cameraX, right = Math.Max(x0, x1) - _cameraX;
        int top = Math.Min(y0, y1) - _cameraY, bottom = Math.Max(y0, y1) - _cameraY;
        Span(left, right, top);
        if (bottom != top) Span(left, right, bottom);
        int last = Math.Min(bottom - 1, _clipY1 - 1);
        for (int y = Math.Max(top + 1, _clipY0); y <= last; y++)
        {
            Plot(left, y);
            if (right != left) Plot(right, y);
        }
    }

    internal void ResetLine()
    {
        memory.Write16(P8Memory.LineX, 0);
        memory.Write16(P8Memory.LineY, 0);
        _ram[P8Memory.LineState] |= 1;
    }

    /// <summary>Draws on from the end of the last line, or sets the first point.</summary>
    internal void LineTo(int x, int y)
    {
        if ((_ram[P8Memory.LineState] & 1) == 0)
        {
            Line(memory.Read16(P8Memory.LineX), memory.Read16(P8Memory.LineY), x, y);
            return;
        }
        memory.Write16(P8Memory.LineX, x);
        memory.Write16(P8Memory.LineY, y);
        _ram[P8Memory.LineState] &= 0xfe;
    }

    /// <summary>The change of the minor coordinate per step, in 1/65536 pixels rounded toward zero.</summary>
    private static long Slope(int a0, int a1, int b0, int b1)
    {
        if (a0 == a1) return 0;
        long slope = (long)Math.Abs(b1 - b0) * 65536 / Math.Abs(a1 - a0);
        return a1 < a0 != b1 < b0 ? -slope : slope;
    }

    internal void Line(int x0, int y0, int x1, int y1)
    {
        memory.Write16(P8Memory.LineX, x1);
        memory.Write16(P8Memory.LineY, y1);
        _ram[P8Memory.LineState] &= 0xfe;
        BeginShape();
        x0 -= _cameraX;
        x1 -= _cameraX;
        y0 -= _cameraY;
        y1 -= _cameraY;
        if (Math.Max(x0, x1) < _clipX0 || Math.Min(x0, x1) >= _clipX1 || Math.Max(y0, y1) < _clipY0 || Math.Min(y0, y1) >= _clipY1) return;
        if (y0 == y1)
        {
            Span(Math.Min(x0, x1), Math.Max(x0, x1), y0);
            return;
        }
        bool steep = Math.Abs(y1 - y0) > Math.Abs(x1 - x0);
        (int a0, int a1, int b0, int b1) = steep ? (y0, y1, x0, x1) : (x0, x1, y0, y1);
        int first = Math.Max(Math.Min(a0, a1), steep ? _clipY0 : _clipX0);
        int last = Math.Min(Math.Max(a0, a1), (steep ? _clipY1 : _clipX1) - 1);
        // The slope is anchored at the upper end.
        (int startA, int startB) = y0 <= y1 ? (a0, b0) : (a1, b1);
        long slope = Slope(a0, a1, b0, b1);
        for (int a = first; a <= last; a++)
        {
            int b = startB + (int)((a - startA) * slope + 0x8000 >> 16);
            if (steep) Plot(b, a);
            else Plot(a, b);
        }
    }

    internal void Circle(int x, int y, int rawRadius, bool fill, bool invert)
    {
        if (rawRadius < 0) return;
        int r = rawRadius >> 16;
        int extra = (_ram[P8Memory.DrawMisc] & 2) != 0 && (rawRadius & 0x8000) != 0 ? 1 : 0;
        Oval(x - r, y - r, x + r + extra, y + r + extra, fill, invert);
    }

    internal void Oval(int x0, int y0, int x1, int y1, bool fill, bool invert)
    {
        BeginShape();
        int left = Math.Min(x0, x1) - _cameraX, right = Math.Max(x0, x1) - _cameraX;
        int top = Math.Min(y0, y1) - _cameraY, bottom = Math.Max(y0, y1) - _cameraY;
        int rx = right - left >> 1, ry = bottom - top >> 1;
        invert &= fill;
        if (rx == 0 || ry == 0)
        {
            FillBox(left, top, right, bottom, invert);
            return;
        }
        if (!invert && (right < _clipX0 || left >= _clipX1 || bottom < _clipY0 || top >= _clipY1)) return;
        int cx0 = left + rx, cx1 = right - rx, cy0 = top + ry, cy1 = bottom - ry;
        int first = invert ? _clipY0 : Math.Max(top, _clipY0), last = invert ? _clipY1 - 1 : Math.Min(bottom, _clipY1 - 1);
        for (int y = first; y <= last; y++)
        {
            if (y < top || y > bottom)
            {
                FillOutsideRow(y);
                continue;
            }
            int d = Math.Max(0, Math.Max(cy0 - y, y - cy1));
            int dx = Extent(rx, ry, d, 0.5);
            _work += 8;
            if (!fill)
            {
                Plot(cx0 - dx, y);
                Plot(cx1 + dx, y);
                continue;
            }
            // Include the pixels that the column pass of the outline rounds onto this row.
            dx = Math.Max(dx, Extent(rx, ry, Math.Max(0, d - 0.5), 0));
            if (invert)
            {
                Span(_clipX0, cx0 - dx - 1, y);
                Span(cx1 + dx + 1, _clipX1 - 1, y);
            }
            else Span(cx0 - dx, cx1 + dx, y);
        }
        if (fill) return;
        last = Math.Min(right, _clipX1 - 1);
        for (int x = Math.Max(left, _clipX0); x <= last; x++)
        {
            int dy = Extent(ry, rx, Math.Max(0, Math.Max(cx0 - x, x - cx1)), 0.5);
            Plot(x, cy0 - dy);
            Plot(x, cy1 + dy);
        }
    }

    /// <summary>Half width of an ellipse at distance <paramref name="d"/> along its other axis.</summary>
    private static int Extent(int radius, int other, double d, double rounding)
    {
        double part = d / other;
        return (int)Math.Floor(radius * Math.Sqrt(Math.Max(0, 1 - part * part)) + rounding);
    }

    internal void RoundedRectangle(int x, int y, int w, int h, int radius, bool fill, bool invert)
    {
        BeginShape();
        invert &= fill;
        int left = (short)(x - _cameraX), top = (short)(y - _cameraY), right = left + w - 1, bottom = top + h - 1;
        if (w <= 0 || h <= 0)
        {
            if (invert) for (int row = _clipY0; row < _clipY1; row++) FillOutsideRow(row);
            return;
        }
        radius = Math.Max(0, Math.Min(radius, Math.Min(w, h) - 2 >> 1));
        // The corners come from a circle one pixel larger, sampled along both axes.
        int r = radius > 0 ? radius + 1 : 0;
        int first = invert ? _clipY0 : Math.Max(top, _clipY0), last = invert ? _clipY1 - 1 : Math.Min(bottom, _clipY1 - 1);
        for (int row = first; row <= last; row++)
        {
            if (row < top || row > bottom)
            {
                FillOutsideRow(row);
                continue;
            }
            int d = Math.Min(r, Math.Min(row - top, bottom - row));
            long squared = (long)d * (2 * r - d);
            int extent = (int)Math.Floor(Math.Sqrt(squared) + 0.5);
            if (!fill)
            {
                Plot(left + r - extent, row);
                Plot(right - r + extent, row);
                continue;
            }
            extent = Math.Max(extent, (int)Math.Sqrt(Math.Max(0, squared + r - d - 1)));
            int inset = r - extent;
            if (invert)
            {
                Span(_clipX0, left + inset - 1, row);
                Span(right - inset + 1, _clipX1 - 1, row);
            }
            else Span(left + inset, right - inset, row);
        }
        if (fill) return;
        last = Math.Min(right, _clipX1 - 1);
        for (int column = Math.Max(left, _clipX0); column <= last; column++)
        {
            int d = Math.Min(r, Math.Min(column - left, right - column));
            int inset = r - (int)Math.Floor(Math.Sqrt((long)d * (2 * r - d)) + 0.5);
            Plot(column, top + inset);
            Plot(column, bottom - inset);
        }
    }

    // ---- sprites and map

    private bool SecondarySprites => (_ram[P8Memory.FillFlags] & 2) != 0;

    /// <param name="w">Width in sprites, as a raw number.</param>
    /// <param name="h">Height in sprites, as a raw number.</param>
    internal void Sprite(int n, int x, int y, int w, int h, bool flipX, bool flipY)
    {
        if ((uint)n > 255 || w <= 0 || h <= 0) return;
        Begin();
        int width = (int)((long)w * 8 >> 16), height = (int)((long)h * 8 >> 16);
        Blit((n & 15) * 8, (n >> 4) * 8, width, height, x - _cameraX, y - _cameraY, width, height, flipX, flipY);
    }

    internal void StretchSprite(int sx, int sy, int sw, int sh, int dx, int dy, int dw, int dh, bool flipX, bool flipY)
    {
        Begin();
        Blit(sx, sy, sw, sh, dx - _cameraX, dy - _cameraY, dw, dh, flipX, flipY);
    }

    private void Blit(int sx, int sy, int sw, int sh, int dx, int dy, int dw, int dh, bool flipX, bool flipY)
    {
        if (dw < 0) { dx += dw; dw = -dw; flipX = !flipX; }
        if (dh < 0) { dy += dh; dh = -dh; flipY = !flipY; }
        if ((uint)sx >= 128 || (uint)sy >= 128 || dw <= 0 || dh <= 0 || sw <= 0 || sh <= 0) return;
        int sourceW = Math.Min(sw, 128 - sx), sourceH = Math.Min(sh, 128 - sy);
        int i0 = Math.Max(0, _clipX0 - dx), i1 = Math.Min(dw, _clipX1 - dx);
        int j0 = Math.Max(0, _clipY0 - dy), j1 = Math.Min(dh, _clipY1 - dy);
        if (i0 >= i1 || j0 >= j1) return;
        bool plain = _bitplanes == 255 && !SecondarySprites;
        int sheet = memory.GfxBase;
        ref byte ram = ref MemoryMarshal.GetArrayDataReference(_ram);
        ref byte palette = ref Unsafe.Add(ref ram, P8Memory.DrawPalette);
        if (dw == sw && dh == sh && plain)
        {
            i1 = Math.Min(i1, sourceW);
            j1 = Math.Min(j1, sourceH);
            _work += 32 + Math.Max(0, (i1 - i0) * (j1 - j0)) * 4;
            for (int j = j0; j < j1; j++)
            {
                ref byte from = ref Unsafe.Add(ref ram, (nint)(sheet + (sy + (flipY ? sourceH - 1 - j : j)) * 64 & 0xffff));
                ref byte to = ref Row(dy + j);
                int u = flipX ? sx + sourceW - 1 - i0 : sx + i0, step = flipX ? -1 : 1;
                for (int x = dx + i0, end = dx + i1; x < end; x++, u += step)
                {
                    int color = Unsafe.Add(ref palette, (nint)(Unsafe.Add(ref from, (nint)(u >> 1)) >> ((u & 1) << 2) & 15));
                    if (color < 16) Write(ref to, x, color);
                }
            }
            return;
        }
        // Stretched pixels sample the source at their centres, in 1/65536 pixels.
        long stepX = ((long)sw << 16) / dw, stepY = ((long)sh << 16) / dh;
        _work += 32 + (i1 - i0) * (j1 - j0) * (plain ? 6 : 14);
        for (int j = j0; j < j1; j++)
        {
            int v = (int)(j * stepY + (stepY >> 1) >> 16);
            if (v >= sourceH) break;
            if (flipY) v = sourceH - 1 - v;
            ref byte from = ref Unsafe.Add(ref ram, (nint)(sheet + (sy + v) * 64 & 0xffff));
            ref byte to = ref Row(dy + j);
            long position = i0 * stepX + (stepX >> 1);
            for (int i = i0; i < i1; i++, position += stepX)
            {
                int u = (int)(position >> 16);
                if (u >= sourceW) break;
                u = sx + (flipX ? sourceW - 1 - u : u);
                int color = Unsafe.Add(ref palette, (nint)(Unsafe.Add(ref from, (nint)(u >> 1)) >> ((u & 1) << 2) & 15));
                if (color >= 16) continue;
                if (plain) Write(ref to, dx + i, color);
                else PutSprite(dx + i, dy + j, color, color);
            }
        }
    }

    /// <summary>A sprite pixel through the fill pattern and bitplanes.</summary>
    private void PutSprite(int x, int y, int color, int secondary)
    {
        int flags = _ram[P8Memory.FillFlags];
        if ((flags & 2) != 0)
        {
            int pair = _ram[P8Memory.SecondaryPalette + secondary];
            _pattern = _ram[P8Memory.FillPattern] | _ram[P8Memory.FillPattern + 1] << 8;
            if (InPattern(x, y))
            {
                if ((flags & 1) != 0) return;
                color = pair >> 4;
            }
            else color = pair & 15;
        }
        Put(x, y, color);
    }

    internal void Map(int cellX, int cellY, int x, int y, int columns, int rows, int layers)
    {
        Begin();
        x -= _cameraX;
        y -= _cameraY;
        bool drawZero = (_ram[P8Memory.DrawMisc] & 8) != 0;
        int j0 = Math.Max(0, _clipY0 - y >> 3), j1 = Math.Min(rows, _clipY1 - y + 7 >> 3);
        int i0 = Math.Max(0, _clipX0 - x >> 3), i1 = Math.Min(columns, _clipX1 - x + 7 >> 3);
        if (i0 >= i1 || j0 >= j1) return;
        _work += (i1 - i0) * (j1 - j0) * 16;
        for (int j = j0; j < j1; j++)
        {
            for (int i = i0; i < i1; i++)
            {
                int tile = MapGet(cellX + i, cellY + j);
                if (tile == 0 && !drawZero || layers != 0 && (_ram[P8Memory.Flags + tile] & layers) == 0) continue;
                Blit((tile & 15) * 8, (tile >> 4) * 8, 8, 8, x + i * 8, y + j * 8, 8, 8, false, false);
            }
        }
    }

    internal int MapGet(int x, int y)
    {
        int address = memory.MapAddress(x, y);
        return address < 0 ? OutOfBounds(P8Memory.MgetDefault) : _ram[address];
    }

    internal void MapSet(int x, int y, int tile)
    {
        int address = memory.MapAddress(x, y);
        if (address >= 0) _ram[address] = (byte)tile;
    }

    internal int SheetGet(int x, int y)
    {
        if ((uint)x >= 128 || (uint)y >= 128) return OutOfBounds(P8Memory.SgetDefault);
        return _ram[memory.GfxBase + y * 64 + (x >> 1) & 0xffff] >> ((x & 1) << 2) & 15;
    }

    internal void SheetSet(int x, int y, int color)
    {
        if ((uint)x < 128 && (uint)y < 128) Write(ref _ram[memory.GfxBase + y * 64 & 0xffff], x, color & 15);
    }

    /// <summary>tline(n): the number of fraction bits in its coordinates, or 0 to go back to map cells.</summary>
    internal void SetTlinePrecision(int bits) => _tlineShift = bits > 0 ? 16 - Math.Min(32, bits) : 3;

    private long ScaleTexture(int raw) => _tlineShift >= 0 ? (long)raw << _tlineShift : (long)raw >> -_tlineShift;

    /// <summary>A line textured from the map. Texture coordinates are raw numbers.</summary>
    internal void TexturedLine(int x0, int y0, int x1, int y1, int mapX, int mapY, int stepX, int stepY, int layers)
    {
        Begin();
        x0 -= _cameraX;
        x1 -= _cameraX;
        y0 -= _cameraY;
        y1 -= _cameraY;
        bool steep = Math.Abs(y1 - y0) > Math.Abs(x1 - x0);
        (int a0, int a1, int b0, int b1) = steep ? (y0, y1, x0, x1) : (x0, x1, y0, y1);
        int low = steep ? _clipY0 : _clipX0, high = (steep ? _clipY1 : _clipX1) - 1;
        int direction = a1 >= a0 ? 1 : -1;
        int first = Math.Max(0, direction > 0 ? low - a0 : a0 - high);
        int last = Math.Min(Math.Abs(a1 - a0), direction > 0 ? high - a0 : a0 - low);
        if (first > last) return;
        (int startA, int startB) = y0 <= y1 ? (a0, b0) : (a1, b1);
        long slope = Slope(a0, a1, b0, b1);
        long du = ScaleTexture(stepX), dv = ScaleTexture(stepY);
        long u = ScaleTexture(mapX) + du * first, v = ScaleTexture(mapY) + dv * first;
        int maskX = _ram[P8Memory.TlineMask] - 1 & 255, maskY = _ram[P8Memory.TlineMask + 1] - 1 & 255;
        int offsetX = _ram[P8Memory.TlineMask + 2], offsetY = _ram[P8Memory.TlineMask + 3];
        bool drawZero = (_ram[P8Memory.DrawMisc] & 8) != 0, plain = _bitplanes == 255 && !SecondarySprites;
        int sheet = memory.GfxBase;
        int cell = -1, tile = 0;
        bool visible = false;
        _work += 48 + (last - first + 1) * 12;
        for (int i = first; i <= last; i++, u += du, v += dv)
        {
            int a = a0 + i * direction, b = startB + (int)((a - startA) * slope + 0x8000 >> 16);
            (int x, int y) = steep ? (b, a) : (a, b);
            if (!InClip(x, y)) continue;
            int px = (int)(u >> 16) & 2047, py = (int)(v >> 16) & 2047;
            int at = (py >> 3) * 256 + (px >> 3);
            if (at != cell)
            {
                cell = at;
                tile = MapGet((px >> 3 & maskX) + offsetX, (py >> 3 & maskY) + offsetY);
                visible = (tile != 0 || drawZero) && (layers == 0 || (_ram[P8Memory.Flags + tile] & layers) != 0);
            }
            if (!visible) continue;
            int sx = (tile & 15) * 8 + (px & 7), sy = (tile >> 4) * 8 + (py & 7);
            int source = _ram[sheet + sy * 64 + (sx >> 1) & 0xffff] >> ((sx & 1) << 2) & 15;
            int color = _ram[P8Memory.DrawPalette + source];
            if (color >= 16) continue;
            if (plain) Write(ref Row(y), x, color);
            // Unlike sprites, textured lines look up the undrawn colour in the secondary palette.
            else PutSprite(x, y, color, source);
        }
    }

    // ---- draw state

    internal void ResetClip()
    {
        _ram[P8Memory.Clip] = _ram[P8Memory.Clip + 1] = 0;
        _ram[P8Memory.Clip + 2] = _ram[P8Memory.Clip + 3] = 128;
    }

    internal void SetClip(int x, int y, int w, int h, bool withinPrevious)
    {
        int left = 0, top = 0, right = 128, bottom = 128;
        if (withinPrevious)
        {
            left = _ram[P8Memory.Clip];
            top = _ram[P8Memory.Clip + 1];
            right = Math.Max(left, _ram[P8Memory.Clip + 2]);
            bottom = Math.Max(top, _ram[P8Memory.Clip + 3]);
        }
        _ram[P8Memory.Clip] = (byte)Math.Clamp(x, left, right);
        _ram[P8Memory.Clip + 1] = (byte)Math.Clamp(y, top, bottom);
        _ram[P8Memory.Clip + 2] = (byte)Math.Clamp(x + w, left, right);
        _ram[P8Memory.Clip + 3] = (byte)Math.Clamp(y + h, top, bottom);
    }

    /// <summary>Changes one entry of the draw (0), display (1) or secondary (2) palette and returns the old one.</summary>
    internal int SetPalette(int palette, int index, int color)
    {
        index &= 15;
        if (palette is < 0 or > 2) return 0;
        ref byte entry = ref _ram[(palette switch { 0 => P8Memory.DrawPalette, 1 => P8Memory.DisplayPalette, _ => P8Memory.SecondaryPalette }) + index];
        int old = entry;
        if (palette != 0) entry = (byte)color;
        else
        {
            // Transparency shares the byte and stays as it was.
            entry = (byte)(old & 0xf0 | color & 15);
            old &= 15;
        }
        return old;
    }

    // ---- display

    /// <summary>
    /// Converts screen memory to display colours 0-31, applying the display palette, screen mode and per-line effects.
    /// </summary>
    /// <param name="screen">8192 bytes, two pixels each.</param>
    /// <param name="colors">128x128 results.</param>
    public void Scanout(ReadOnlySpan<byte> screen, Span<byte> colors)
    {
        ReadOnlySpan<byte> display = _ram.AsSpan(P8Memory.DisplayPalette, 16), secondary = _ram.AsSpan(P8Memory.SecondaryPalette, 16);
        ReadOnlySpan<byte> lines = _ram.AsSpan(P8Memory.RasterLines, 16);
        Span<byte> main = stackalloc byte[16], other = stackalloc byte[16];
        for (int i = 0; i < 16; i++)
        {
            main[i] = ToDisplayColor(display[i]);
            other[i] = ToDisplayColor(secondary[i]);
        }
        int mode = _ram[P8Memory.VideoMode] & 0x87, raster = _ram[P8Memory.RasterMode];
        if (mode == 0 && raster == 0)
        {
            for (int i = 0, o = 0; i < P8Memory.VideoSize; i++)
            {
                int b = screen[i];
                colors[o++] = main[b & 15];
                colors[o++] = main[b >> 4];
            }
            return;
        }
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                (int sx, int sy) = SourcePixel(mode, x, y);
                int ink = Pixel(screen, sx, sy);
                bool marked = (lines[sy >> 3 & 15] >> (sy & 7) & 1) != 0;
                byte color = main[ink];
                if (raster == 0x20 && mode == 1)
                {
                    // Two half-width screens: the right one selects the palette of the left one.
                    if (Pixel(screen, sx + 64, sy) != 0) color = other[ink];
                }
                else if (raster == 0x10)
                {
                    if (marked) color = other[ink];
                }
                else if ((raster & 0xf0) == 0x30 && ink == (raster & 15))
                    color = other[(sy >> 3) + (marked ? 1 : 0) & 15];
                colors[y * Width + x] = color;
            }
        }
    }

    private static byte ToDisplayColor(byte entry) => (byte)((entry & 0x80) != 0 ? 16 + (entry & 15) : entry & 15);

    private static int Pixel(ReadOnlySpan<byte> screen, int x, int y) => screen[(y & 127) * 64 + ((x & 127) >> 1)] >> ((x & 1) << 2) & 15;

    private static (int X, int Y) SourcePixel(int mode, int x, int y)
    {
        if (mode < 8)
        {
            bool mirror = (mode & 4) != 0;
            if ((mode & 1) != 0) x = mirror ? Math.Min(x, 127 - x) : x >> 1;
            if ((mode & 2) != 0) y = mirror ? Math.Min(y, 127 - y) : y >> 1;
            return (x, y);
        }
        switch (mode)
        {
            case 0x85: return (y, 127 - x);
            case 0x87: return (127 - y, x);
        }
        if (mode is 0x81 or 0x83 or 0x86) x = 127 - x;
        if (mode is 0x82 or 0x83 or 0x86) y = 127 - y;
        return (x, y);
    }

    private static readonly uint[] s_rgba = CreateRgba();

    private static uint[] CreateRgba()
    {
        var table = new uint[256];
        for (int i = 0; i < table.Length; i++)
        {
            int rgb = PaletteRgb[i & 31];
            Span<byte> bytes = [(byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255];
            table[i] = MemoryMarshal.Read<uint>(bytes);
        }
        return table;
    }

    /// <summary>Expands display colours to RGBA8 for a texture.</summary>
    public static void ToRgba(ReadOnlySpan<byte> colors, Span<byte> rgba)
    {
        Span<uint> pixels = MemoryMarshal.Cast<byte, uint>(rgba)[..colors.Length];
        uint[] table = s_rgba;
        for (int i = 0; i < pixels.Length; i++) pixels[i] = table[colors[i]];
    }
}
