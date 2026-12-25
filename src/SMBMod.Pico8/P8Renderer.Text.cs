using System.Numerics;

namespace SMBMod.Pico8;

public sealed partial class P8Renderer
{
    // Text attributes. The first eight have the bit positions of register 0x5f58.
    private const int Pad = 2, Wide = 4, Tall = 8, Solid = 16, Invert = 32, Stripe = 64, Custom = 128, Underline = 256;
    private const int InlineGlyph = 256;
    private const int NoWrap = 32768;

    /// <summary>A print() in progress. Text with delays continues over several frames.</summary>
    internal struct TextState
    {
        public byte[] Text;
        public int At, Flags, X, Y, Right, Bottom, HomeX, HomeY, Repeat, RepeatCharacter;
        public int Ink, Paper, OutlineInk, Outline, CharWidth, CharHeight, WideCharWidth, TabWidth, TabOverride, Wrap, Offsets;
        public int LineHeight, LastWidth, LastX, LastY, Delay, Wait;
        public bool Hollow, Scroll;
        public ulong Rows;
    }

    private TextState _text;
    private int _cursorX, _cursorY, _homeX;

    /// <summary>The cursor registers hold one byte each; coordinates outside that range are kept here.</summary>
    internal int CursorX => (byte)_cursorX == _ram[P8Memory.CursorX] ? _cursorX : _cursorX = _ram[P8Memory.CursorX];
    internal int CursorY => (byte)_cursorY == _ram[P8Memory.CursorY] ? _cursorY : _cursorY = _ram[P8Memory.CursorY];
    private int HomeX => (byte)_homeX == _ram[P8Memory.CursorHome] ? _homeX : _homeX = _ram[P8Memory.CursorHome];

    /// <summary>What the last print() returned: the right end of the text and the next line.</summary>
    internal int PrintedRight { get; private set; }
    internal int PrintedBottom { get; private set; }

    /// <summary>Lets a menu item print while the program waits inside its own print().</summary>
    internal TextState Printing { get => _text; set => _text = value; }

    internal void SetCursor(int x, int y)
    {
        SetHome(x);
        MoveCursor(x, y);
    }

    private void SetHome(int x)
    {
        _homeX = x;
        _ram[P8Memory.CursorHome] = (byte)x;
    }

    private void MoveCursor(int x, int y)
    {
        _cursorX = x;
        _cursorY = y;
        _ram[P8Memory.CursorX] = (byte)x;
        _ram[P8Memory.CursorY] = (byte)y;
    }

    /// <summary>Prints P8SCII text. False when it stopped to wait; <see cref="ContinuePrint"/> goes on.</summary>
    /// <param name="text">The characters. The array must not change while printing.</param>
    /// <param name="color">Raw colour number.</param>
    /// <param name="placed">The position was given, so the text does not scroll the screen.</param>
    internal bool Print(byte[] text, int x, int y, int color, bool placed)
    {
        int misc = _ram[P8Memory.DrawMisc], attributes = _ram[P8Memory.PrintAttributes];
        if (placed) SetHome(x);
        _ram[P8Memory.Pen] = (byte)(color >> 16);
        ref TextState s = ref _text;
        s = new TextState
        {
            Text = text,
            Flags = (attributes & 1) != 0 ? attributes : Pad,
            X = x, Y = y, Right = x, Bottom = y, HomeX = HomeX, HomeY = y, LastX = x, LastY = y,
            Ink = color >> 16 & 255,
            Wrap = (misc & 128) != 0 ? 128 : NoWrap,
            LineHeight = -1, LastWidth = -1,
            Scroll = !placed && (misc & 64) == 0,
        };
        if ((misc & 16) == 0)
        {
            int size = _ram[P8Memory.PrintSize], spacing = _ram[P8Memory.PrintSize + 1];
            s.CharWidth = size & 15;
            s.CharHeight = size >> 4;
            s.WideCharWidth = spacing & 15;
            s.TabWidth = (spacing >> 4) * 4;
            s.Offsets = _ram[P8Memory.PrintSize + 2];
        }
        return RunText(ref s);
    }

    /// <summary>Called once per frame while text is waiting. True when it is complete.</summary>
    internal bool ContinuePrint()
    {
        if (_text.Wait > 0)
        {
            _text.Wait--;
            return false;
        }
        return RunText(ref _text);
    }

    /// <summary>Next character, or -1 past the end.</summary>
    private static int Next(ref TextState s) => s.At < s.Text.Length ? s.Text[s.At++] : -1;

    private static int Parameter(int c) => c switch
    {
        >= '0' and <= '9' => c - '0',
        >= 'a' and <= 'z' => c - 'a' + 10,
        >= 'A' and <= 'Z' => c - 'A' + 10,
        _ => 0,
    };

    /// <summary>Durations and scores also allow characters after 'z'.</summary>
    private static int LongParameter(int c) => c >= 'a' ? c - 'a' + 10 : c is >= '0' and <= '9' ? c - '0' : 0;

    private static int Hex(int c) => c switch
    {
        >= '0' and <= '9' => c - '0',
        >= 'a' and <= 'f' => c - 'a' + 10,
        >= 'A' and <= 'F' => c - 'A' + 10,
        _ => 0,
    };

    private static int HexNumber(ref TextState s, int digits)
    {
        int value = 0;
        for (; digits > 0; digits--) value = value * 16 + Hex(Next(ref s));
        return value;
    }

    private int LineHeightOf(in TextState s) =>
        s.CharHeight != 0 ? s.CharHeight : (s.Flags & Custom) != 0 ? _ram[P8Memory.CustomFont + 2] : 6;

    private bool Complete(in TextState s, int bottom)
    {
        PrintedRight = s.Right;
        PrintedBottom = bottom;
        return true;
    }

    private bool RunText(ref TextState s)
    {
        Begin();
        while (s.At < s.Text.Length || s.Repeat > 0)
        {
            int c;
            if (s.Repeat > 0)
            {
                c = s.RepeatCharacter;
                s.Repeat--;
            }
            else c = Next(ref s);
            _work += 16;
            int wait = 0, decoration = -1;
            bool withoutPad = false;
            int baseHeight = LineHeightOf(s);
            int lineAdvance = s.LineHeight >= 0 ? s.LineHeight : baseHeight;
            switch (c)
            {
                case 0:
                    MoveCursor(s.X, s.Y);
                    return Complete(s, s.Bottom);
                case 1:
                {
                    int count = Parameter(Next(ref s));
                    s.RepeatCharacter = Next(ref s);
                    if (s.RepeatCharacter != 1) s.Repeat = count;
                    if (s.RepeatCharacter < 0)
                    {
                        s.RepeatCharacter = '\n';
                        s.Repeat = Math.Max(0, s.Repeat - 1);
                    }
                    continue;
                }
                case 2:
                    s.Paper = Parameter(Next(ref s));
                    s.Flags |= Solid;
                    continue;
                case 3: s.X += Parameter(Next(ref s)) - 16; break;
                case 4: s.Y += Parameter(Next(ref s)) - 16; break;
                case 5:
                    s.X += Parameter(Next(ref s)) - 16;
                    s.Y += Parameter(Next(ref s)) - 16;
                    break;
                case 6:
                    if (Command(ref s, ref c, ref wait, ref withoutPad)) return Complete(s, s.Bottom);
                    break;
                case 7: PlayScore(ref s); break;
                case 8:
                {
                    int back = s.CharWidth != 0 ? s.CharWidth : (s.Flags & Custom) != 0 ? _ram[P8Memory.CustomFont] : 4;
                    if ((s.Flags & Wide) != 0) back *= 2;
                    s.X -= s.LastWidth >= 0 ? s.LastWidth : back;
                    break;
                }
                case 9:
                {
                    int start = 0, tab = s.TabOverride;
                    if (tab == 0 && (s.Flags & Custom) != 0)
                    {
                        tab = _ram[P8Memory.CustomFont + 6];
                        if ((_ram[P8Memory.CustomFont + 5] & 2) != 0) start = s.HomeX;
                    }
                    if (tab == 0) tab = s.TabWidth != 0 ? s.TabWidth : 16;
                    s.X = start + ((int)Math.Floor((s.X - start) / (double)tab) + 1) * tab;
                    break;
                }
                case 10:
                    s.X = s.HomeX;
                    s.Y += lineAdvance;
                    if (s.Scroll && s.Y > 128 - lineAdvance)
                    {
                        Scroll(lineAdvance);
                        s.Y -= lineAdvance;
                    }
                    s.LineHeight = -1;
                    break;
                case 11:
                    decoration = Parameter(Next(ref s));
                    c = Next(ref s);
                    if (c < 16) continue;
                    break;
                case 12:
                    s.Ink = Parameter(Next(ref s));
                    _ram[P8Memory.Pen] = (byte)s.Ink;
                    continue;
                case 13: s.X = s.HomeX; break;
                case 14: s.Flags |= Custom; break;
                case 15: s.Flags &= ~Custom; break;
            }
            if (c >= 16)
            {
                PlaceGlyph(ref s, c, decoration, baseHeight, lineAdvance, withoutPad);
                wait = s.Delay;
            }
            s.Right = Math.Max(s.Right, s.X);
            s.Bottom = Math.Max(s.Bottom, s.Y);
            if (wait > 0)
            {
                s.Wait = wait - 1;
                return false;
            }
        }
        if ((_ram[P8Memory.DrawMisc] & 4) != 0)
        {
            MoveCursor(s.X, s.Y);
            return Complete(s, Math.Max(s.Bottom, s.Y));
        }
        int height = s.LineHeight >= 0 ? s.LineHeight : LineHeightOf(s);
        s.Y += height;
        if (s.Scroll && s.Y > 128 - height)
        {
            Scroll(height);
            s.Y -= height;
        }
        MoveCursor(s.HomeX, s.Y);
        return Complete(s, Math.Max(s.Bottom, s.Y));
    }

    /// <summary>A \^ command. True when it ends the text.</summary>
    private bool Command(ref TextState s, ref int c, ref int wait, ref bool withoutPad)
    {
        int command = Next(ref s);
        bool off = command == '-';
        if (off) command = Next(ref s);
        int bit = 0;
        switch (command)
        {
            case >= '1' and <= '9': wait = 1 << (command - '1'); break;
            case 'w': bit = Wide; break;
            case 't': bit = Tall; break;
            case '=': bit = Stripe; break;
            case 'p': bit = Wide | Tall | Stripe; break;
            case 'i': bit = Invert; break;
            case 'b': bit = Pad; break;
            case '#': bit = Solid; break;
            case 'u': bit = Underline; break;
            case 'c':
            {
                int color = Parameter(Next(ref s)) & 15;
                for (int y = _clipY0; y < _clipY1; y++) Box(_clipX0, y, _clipX1, y + 1, color, true);
                s.X = s.Y = 0;
                break;
            }
            case 'g':
                s.X = s.HomeX;
                s.Y = s.HomeY;
                break;
            case 'h':
                s.HomeX = s.X;
                s.HomeY = s.Y;
                break;
            case 'j':
                s.X = Parameter(Next(ref s)) * 4;
                s.Y = Parameter(Next(ref s)) * 4;
                break;
            case 'r': s.Wrap = Parameter(Next(ref s)) * 4; break;
            case 's': s.TabOverride = Parameter(Next(ref s)) * 4; break;
            case 'x': s.CharWidth = Parameter(Next(ref s)); break;
            case 'y': s.CharHeight = Parameter(Next(ref s)); break;
            case 'd': s.Delay = LongParameter(Next(ref s)); break;
            case 'o':
            {
                int color = Next(ref s);
                s.Hollow = color == '!';
                s.OutlineInk = color is '!' or '$' ? s.Ink : Parameter(color);
                s.Outline = HexNumber(ref s, 2);
                break;
            }
            case '@' or '!':
            {
                int start = s.At, address = HexNumber(ref s, 4), count = command == '@' ? HexNumber(ref s, 4) : s.Text.Length - s.At;
                if (command == '!') MoveCursor(s.X, s.Y);
                for (int i = 0; i < count && s.At < s.Text.Length; i++) memory.Poke(address + i, Next(ref s));
                _work += 6 * (s.At - start);
                Begin();
                if (command == '!') return true;
                break;
            }
            case '.' or ',' or ':' or ';':
                if (s.At >= s.Text.Length) break;
                s.Rows = 0;
                for (int row = 0; row < 8; row++)
                {
                    int bits = command is ':' or ';' ? HexNumber(ref s, 2) : Math.Max(0, Next(ref s));
                    s.Rows |= (ulong)bits << (row * 8);
                }
                withoutPad = command is '.' or ':';
                c = InlineGlyph;
                break;
        }
        s.Flags = off ? s.Flags & ~bit : s.Flags | bit;
        return false;
    }

    private void PlaceGlyph(ref TextState s, int c, int decoration, int baseHeight, int lineAdvance, bool withoutPad)
    {
        int sx = (s.Flags & Wide) != 0 ? 2 : 1, sy = (s.Flags & Tall) != 0 ? 2 : 1;
        int width = c < 128 ? 4 : 8, height = baseHeight, offsetX = s.Offsets & 15, offsetY = s.Offsets >> 4;
        bool custom = (s.Flags & Custom) != 0;
        if (c == InlineGlyph) width = height = 8;
        else
        {
            int adjust = 0;
            if (custom)
            {
                ReadOnlySpan<byte> font = _ram.AsSpan(P8Memory.CustomFont, 128);
                width = font[c >= 128 ? 1 : 0];
                offsetX += font[3];
                offsetY += font[4];
                if ((font[5] & 1) != 0)
                {
                    int nibble = font[8 + (c - 16 >> 1)] >> ((c & 1) * 4) & 15;
                    adjust = (nibble & 7) >= 4 ? (nibble & 7) - 8 : nibble & 7;
                    if ((nibble & 8) != 0) offsetY--;
                }
            }
            if (s.CharWidth != 0 && (c < 128 || !custom)) width = s.CharWidth + (c >= 128 ? 4 : 0);
            if (c >= 128 && s.WideCharWidth != 0) width = s.WideCharWidth;
            width += adjust;
        }
        int x, y;
        if (decoration >= 0)
        {
            // Drawn over the last character, moved by -2..1 across and up to 8 up.
            x = s.LastX + (decoration & 3) - 2;
            y = s.LastY + (decoration >> 2) - 8;
        }
        else
        {
            if (s.X >= s.Wrap)
            {
                s.X = s.HomeX;
                s.Y += lineAdvance;
                s.LineHeight = -1;
            }
            int excess = s.Y - (128 - height * sy);
            if (s.Scroll && excess > 0)
            {
                Scroll(excess);
                s.Y -= excess;
            }
            s.LastX = x = s.X;
            s.LastY = y = s.Y;
            s.LastWidth = width * sx;
            s.LineHeight = Math.Max(s.LineHeight, height * sy);
            s.X += s.LastWidth;
        }
        int rows = Math.Min(height, 8);
        ulong bits = 0;
        if (c == InlineGlyph) bits = s.Rows;
        else if (custom)
            for (int row = 0; row < rows; row++) bits |= (ulong)_ram[P8Memory.CustomFont + c * 8 + row] << (row * 8);
        else
        {
            rows = Math.Min(rows, P8Font.Rows);
            ReadOnlySpan<byte> font = P8Font.Bits.Slice(c * P8Font.Rows, P8Font.Rows);
            for (int row = 0; row < rows; row++) bits |= (ulong)font[row] << (row * 8);
        }
        DrawGlyph(s, bits, x + offsetX - _cameraX, y + offsetY - _cameraY, Math.Max(0, width), height, rows, withoutPad ? s.Flags & ~Pad : s.Flags);
    }

    /// <summary>A filled box in screen coordinates. Text ignores the fill pattern but not the clip rectangle or bitplanes.</summary>
    private void Box(int x0, int y0, int x1, int y1, int color, bool mapped = false)
    {
        if (!mapped) color = _ram[P8Memory.DrawPalette + (color & 15)] & 15;
        x0 = Math.Max(x0, _clipX0);
        y0 = Math.Max(y0, _clipY0);
        x1 = Math.Min(x1, _clipX1);
        y1 = Math.Min(y1, _clipY1);
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
                if (mapped) Write(ref Row(y), x, color);
                else Put(x, y, color);
        _work += 16 + 4 * Math.Max(0, x1 - x0) * Math.Max(0, y1 - y0);
    }

    private void DrawGlyph(in TextState s, ulong bits, int x, int y, int width, int height, int rows, int flags)
    {
        int columns = Math.Min(width, 8);
        if ((flags & ~(Pad | Custom)) == 0 && s.Outline == 0 && !s.Hollow)
        {
            // Plain text on the untouched background
            if (x >= _clipX1 || y >= _clipY1 || x + columns <= _clipX0 || y + rows <= _clipY0) return;
            int color = _ram[P8Memory.DrawPalette + (s.Ink & 15)] & 15;
            _work += 36;
            for (int row = 0; row < rows; row++)
            {
                uint line = (uint)(bits >> (row * 8)) & (1u << columns) - 1;
                int py = y + row;
                if (py < _clipY0 || py >= _clipY1) continue;
                for (; line != 0; line &= line - 1)
                {
                    int px = x + BitOperations.TrailingZeroCount(line);
                    if (px >= _clipX0 && px < _clipX1) Put(px, py, color);
                }
            }
            return;
        }
        int sx = (flags & Wide) != 0 ? 2 : 1, sy = (flags & Tall) != 0 ? 2 : 1, pad = (flags & Pad) != 0 ? 1 : 0;
        bool stripe = (flags & Stripe) != 0, solid = (flags & Solid) != 0;
        if ((flags & Invert) != 0)
        {
            for (int row = -pad; row < height; row++)
            {
                for (int column = -pad; column < width; column++)
                {
                    int px = x + column * sx, py = y + row * sy;
                    bool set = row >= 0 && row < rows && column >= 0 && column < columns && (bits >> (row * 8 + column) & 1) != 0;
                    if (!set)
                    {
                        if (!s.Hollow) Box(px, py, px + sx, py + sy, s.Ink);
                        continue;
                    }
                    for (int dy = 0; dy < sy; dy++)
                    {
                        for (int dx = 0; dx < sx; dx++)
                        {
                            bool inner = !stripe || dx == sx - 1 && dy == 0;
                            if (inner ? solid : !s.Hollow) Box(px + dx, py + dy, px + dx + 1, py + dy + 1, inner ? s.Paper : s.Ink);
                        }
                    }
                }
            }
            return;
        }
        if (solid) Box(x - pad * sx, y - pad * sy, x + width * sx, y + height * sy, s.Paper);
        int w = stripe ? 1 : sx, h = stripe ? 1 : sy, shift = stripe ? sx - 1 : 0;
        for (int pass = s.Outline != 0 ? 0 : 1; pass < 2; pass++)
        {
            if (pass == 1 && s.Hollow) break;
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    if ((bits >> (row * 8 + column) & 1) == 0) continue;
                    int px = x + column * sx + shift, py = y + row * sy;
                    if (pass == 1)
                    {
                        Box(px, py, px + w, py + h, s.Ink);
                        continue;
                    }
                    for (int n = 0; n < 8; n++)
                    {
                        if ((s.Outline >> n & 1) == 0) continue;
                        int index = n < 4 ? n : n + 1, dx = index % 3 - 1, dy = index / 3 - 1;
                        Box(px + dx, py + dy, px + dx + w, py + dy + h, s.OutlineInk);
                    }
                }
            }
        }
        if ((flags & Underline) != 0 && !s.Hollow) Box(x, y + height * sy, x + width * sx, y + height * sy + 1, s.Ink);
    }

    private void Scroll(int rows)
    {
        if (rows <= 0) return;
        int offset = Math.Min(rows, 128) * 64;
        _work += 16 * 128;
        if (_screen + P8Memory.VideoSize <= P8Memory.Size)
        {
            Span<byte> screen = _ram.AsSpan(_screen, P8Memory.VideoSize);
            screen[offset..].CopyTo(screen);
            screen[^offset..].Clear();
            return;
        }
        for (int i = 0; i < P8Memory.VideoSize; i++)
            _ram[_screen + i & 0xffff] = i + offset < P8Memory.VideoSize ? _ram[_screen + i + offset & 0xffff] : (byte)0;
    }

    /// <summary>
    /// The score after \a: an optional sound effect number, speed and loop, then notes that are written into that
    /// sound effect. It ends at a space, which belongs to it, or at the end of the line.
    /// </summary>
    private void PlayScore(ref TextState s)
    {
        int sfx = -1, speed = 4, loopStart = 0, loopEnd = 0;
        int before = s.At, c = Next(ref s);
        if (c is >= '0' and <= '9')
        {
            sfx = c - '0';
            before = s.At;
            c = Next(ref s);
            if (c is >= '0' and <= '9')
            {
                sfx = sfx * 10 + c - '0';
                before = s.At;
                c = Next(ref s);
            }
            if (sfx >= 64) sfx = -1;
        }
        while (c is 's' or 'l')
        {
            if (c == 's') speed = LongParameter(Next(ref s));
            else
            {
                loopStart = LongParameter(Next(ref s));
                loopEnd = LongParameter(Next(ref s));
            }
            before = s.At;
            c = Next(ref s);
        }
        bool score = c > 0 && c != '\n' && c != ' ', beep = !score && sfx < 0;
        if (sfx < 0) sfx = audio.InlineSlot();
        if (score || beep)
        {
            Span<byte> data = _ram.AsSpan(P8Memory.Sfx + 68 * sfx, 68);
            int count = 0, octave = 3, wave = 5, volume = 5, effect = 0;
            if (beep)
            {
                data[0] = 46;
                data[1] = 10;
                speed = 16;
                loopStart = loopEnd = 0;
                count = 1;
            }
            while (c > 0 && c != '\n' && c != ' ')
            {
                int symbol = c;
                if (symbol is 'i' or 'v' or 'x')
                {
                    int value = LongParameter(Next(ref s));
                    if (symbol == 'i') wave = value;
                    else if (symbol == 'v') volume = value;
                    else effect = value;
                    before = s.At;
                    c = Next(ref s);
                    continue;
                }
                before = s.At;
                c = Next(ref s);
                if (symbol is '<' or '>')
                {
                    volume = Math.Clamp(volume + (symbol == '>' ? 1 : -1), 0, 7);
                    continue;
                }
                int key = symbol switch { 'd' => 2, 'e' => 4, 'f' => 5, 'g' => 7, 'a' => 9, 'b' => 11, _ => 0 };
                if (symbol != '.')
                {
                    if (c is '#' or '-')
                    {
                        key += c == '#' ? 1 : -1;
                        before = s.At;
                        c = Next(ref s);
                    }
                    if (c is >= '0' and <= '5')
                    {
                        octave = c - '0';
                        before = s.At;
                        c = Next(ref s);
                    }
                }
                if (count == 32) break;
                int note = symbol == '.' ? 0 : Math.Clamp(octave * 12 + key, 0, 63) | (wave & 7) << 6 | (volume & 7) << 9 | (effect & 7) << 12;
                data[count * 2] = (byte)note;
                data[count * 2 + 1] = (byte)(note >> 8);
                count++;
            }
            data[(count * 2)..65].Clear();
            data[65] = (byte)speed;
            data[66] = (byte)loopStart;
            data[67] = (byte)loopEnd;
        }
        audio.PlayInline(sfx);
        if (c != ' ') s.At = before;
    }
}
