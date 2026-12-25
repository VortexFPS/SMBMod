namespace SMBMod.Pico8;

/// <summary>Reads the text cartridge format (<c>.p8</c>): a header followed by <c>__section__</c> blocks.</summary>
public static class P8CartParser
{
    private enum Section { None, Lua, Gfx, Gff, Label, Map, Sfx, Music, Unknown }

    public static P8Cart Parse(string path, ReadOnlySpan<byte> file, IP8CartSource? includes = null)
    {
        var cart = new P8Cart(path);
        byte[] text = P8Charset.FromFile(file);
        byte[] rom = cart.Rom;
        var code = new ByteBuffer(text.Length);
        var section = Section.None;
        bool sawSection = false;
        int gfxRow = 0, mapRow = 0, sfxRow = 0, musicRow = 0, gffAt = 0, labelRow = 0;
        // Includes are not looked for inside a long string or comment.
        int longBracket = -1;

        var reader = new LineReader(text);
        while (reader.Next(out var line))
        {
            if (TryReadHeader(line, out var next))
            {
                section = next;
                sawSection = true;
                continue;
            }
            if (section == Section.Lua)
            {
                AppendCode(code, line, ref longBracket, path, includes);
                continue;
            }
            if (section == Section.None)
            {
                if (line.StartsWith("version "u8) && TryReadInt(line[8..], out int version)) cart.Version = version;
                continue;
            }
            line = Trim(line);
            if (line.IsEmpty) continue;
            switch (section)
            {
                case Section.Gfx:
                    if (gfxRow < 128) ReadPixels(line, rom.AsSpan(gfxRow++ * 64, 64));
                    break;
                case Section.Map:
                    if (mapRow < 32) ReadHex(line, rom.AsSpan(P8Memory.Map + mapRow++ * 128, 128));
                    break;
                case Section.Gff:
                    // The section is one run of digits; line breaks may fall anywhere, even inside a byte.
                    foreach (byte c in line)
                    {
                        int digit = P8Fix.HexDigit(c);
                        if (digit < 0 || gffAt >= 512) continue;
                        rom[P8Memory.Flags + gffAt / 2] |= (byte)((gffAt & 1) == 0 ? digit << 4 : digit);
                        gffAt++;
                    }
                    break;
                case Section.Sfx:
                    if (sfxRow < 64) ReadSfx(line, rom.AsSpan(P8Memory.Sfx + sfxRow++ * 68, 68));
                    break;
                case Section.Music:
                    if (musicRow < 64) ReadMusic(line, rom.AsSpan(P8Memory.Music + musicRow++ * 4, 4));
                    break;
                case Section.Label:
                    if (labelRow < 128)
                    {
                        cart.Label ??= new byte[128 * 128];
                        ReadLabel(line, cart.Label.AsSpan(labelRow++ * 128, 128));
                    }
                    break;
            }
        }

        if (!sawSection)
        {
            // A bare Lua file runs as a cartridge without assets.
            reader = new LineReader(text);
            while (reader.Next(out var line)) AppendCode(code, line, ref longBracket, path, includes);
        }
        cart.Code = code.ToArray();
        return cart;
    }

    private static bool TryReadHeader(ReadOnlySpan<byte> line, out Section section)
    {
        section = Section.None;
        line = line.TrimEnd(" \t"u8);
        if (line.Length < 5 || !line.StartsWith("__"u8) || !line.EndsWith("__"u8)) return false;
        var name = line[2..^2];
        foreach (byte c in name)
            if (!(c is >= (byte)'a' and <= (byte)'z' or >= (byte)'A' and <= (byte)'Z' or >= (byte)'0' and <= (byte)'9' or (byte)'_')) return false;
        section = name.SequenceEqual("lua"u8) ? Section.Lua
            : name.SequenceEqual("gfx"u8) ? Section.Gfx
            : name.SequenceEqual("gff"u8) ? Section.Gff
            : name.SequenceEqual("label"u8) ? Section.Label
            : name.SequenceEqual("map"u8) ? Section.Map
            : name.SequenceEqual("sfx"u8) ? Section.Sfx
            : name.SequenceEqual("music"u8) ? Section.Music
            : Section.Unknown;
        return true;
    }

    // ---- code and #include

    private static void AppendCode(ByteBuffer code, ReadOnlySpan<byte> line, ref int longBracket, string cartPath, IP8CartSource? includes)
    {
        if (longBracket < 0 && includes != null && TryReadInclude(line, out var spec))
        {
            AppendInclude(code, spec, ref longBracket, cartPath, includes);
            return;
        }
        code.Append(line);
        code.Append((byte)'\n');
        longBracket = ScanLongBracket(line, longBracket);
    }

    private static bool TryReadInclude(ReadOnlySpan<byte> line, out ReadOnlySpan<byte> spec)
    {
        spec = Trim(line);
        if (!spec.StartsWith("#include "u8)) return false;
        spec = Trim(spec[9..]);
        return !spec.IsEmpty;
    }

    private static void AppendInclude(ByteBuffer code, ReadOnlySpan<byte> spec, ref int longBracket, string cartPath, IP8CartSource includes)
    {
        string name = P8Charset.ToString(spec);
        string file = name;
        int wantedTab = -1;
        int colon = name.LastIndexOf(':');
        if (colon > 0 && int.TryParse(name.AsSpan(colon + 1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int tab))
        {
            wantedTab = tab;
            file = name[..colon];
        }
        byte[]? bytes = IsSafeRelativePath(file) ? ReadBeside(includes, cartPath, file) : null;
        if (bytes == null) throw new P8CartException("could not #include " + name, code.LineCount + 1);

        byte[] source;
        if (P8PngParser.IsPng(bytes)) source = P8PngParser.Parse(file, bytes).Code;
        else if (file.EndsWith(".p8", StringComparison.OrdinalIgnoreCase)) source = Parse(file, bytes).Code;
        else source = P8Charset.FromFile(bytes);

        var reader = new LineReader(source);
        int currentTab = 0;
        while (reader.Next(out var line))
        {
            if (wantedTab >= 0)
            {
                if (line.StartsWith("-->8"u8)) { currentTab++; continue; }
                if (currentTab != wantedTab) continue;
            }
            // The last line of a file that ends in a newline is not a line of code.
            if (reader.AtEnd && line.IsEmpty) break;
            code.Append(line);
            code.Append((byte)'\n');
            longBracket = ScanLongBracket(line, longBracket);
        }
    }

    private static byte[]? ReadBeside(IP8CartSource source, string cartPath, string file)
    {
        string folder = P8Cart.FolderOf(cartPath);
        return (folder.Length > 0 ? source.ReadFile(folder + "/" + file) : null) ?? source.ReadFile(file);
    }

    /// <summary>True for a relative path that cannot leave the cartridge folder.</summary>
    public static bool IsSafeRelativePath(string path)
    {
        if (path.Length is 0 or > 128 || path[0] == '/' || path.Contains('\\') || path.Contains(':')) return false;
        foreach (char c in path) if (c < 32 || c is '*' or '?' or '"' or '<' or '>' or '|') return false;
        int start = 0;
        for (int i = 0; i <= path.Length; i++)
        {
            if (i < path.Length && path[i] != '/') continue;
            var part = path.AsSpan(start, i - start);
            if (part.IsEmpty || part is "." or "..") return false;
            start = i + 1;
        }
        return true;
    }

    /// <summary>Tracks whether a line ends inside a long string or comment. -1 means outside, else the '=' count.</summary>
    private static int ScanLongBracket(ReadOnlySpan<byte> line, int level)
    {
        int i = 0;
        while (i < line.Length)
        {
            byte c = line[i];
            if (level >= 0)
            {
                if (c == ']')
                {
                    int k = i + 1;
                    while (k < line.Length && line[k] == '=') k++;
                    if (k < line.Length && line[k] == ']' && k - i - 1 == level) { level = -1; i = k + 1; continue; }
                }
                i++;
                continue;
            }
            if (c is (byte)'"' or (byte)'\'')
            {
                i++;
                while (i < line.Length)
                {
                    if (line[i] == '\\') { i += 2; continue; }
                    if (line[i++] == c) break;
                }
                continue;
            }
            byte following = i + 1 < line.Length ? line[i + 1] : (byte)0;
            if (c == '-' && following == '-')
            {
                int opened = OpenBracket(line[(i + 2)..], out int used);
                if (opened < 0) return level;
                level = opened;
                i += 2 + used;
                continue;
            }
            if (c == '/' && following == '/') return level;
            if (c == '[')
            {
                int opened = OpenBracket(line[i..], out int used);
                if (opened >= 0) { level = opened; i += used; continue; }
            }
            i++;
        }
        return level;
    }

    internal static int OpenBracket(ReadOnlySpan<byte> s, out int used)
    {
        used = 0;
        if (s.Length < 2 || s[0] != '[') return -1;
        int k = 1;
        while (k < s.Length && s[k] == '=') k++;
        if (k >= s.Length || s[k] != '[') return -1;
        used = k + 1;
        return k - 1;
    }

    // ---- assets

    private static int Hex(ReadOnlySpan<byte> s, int at) => at < s.Length ? Math.Max(0, P8Fix.HexDigit(s[at])) : 0;
    private static int Hex2(ReadOnlySpan<byte> s, int at) => Hex(s, at) * 16 + Hex(s, at + 1);

    private static void ReadPixels(ReadOnlySpan<byte> line, Span<byte> dest)
    {
        // The left pixel of each pair is the low nibble in memory.
        for (int i = 0; i < dest.Length; i++) dest[i] = (byte)(Hex(line, i * 2) | Hex(line, i * 2 + 1) << 4);
    }

    private static void ReadHex(ReadOnlySpan<byte> line, Span<byte> dest)
    {
        for (int i = 0; i < dest.Length; i++) dest[i] = (byte)Hex2(line, i * 2);
    }

    private static void ReadLabel(ReadOnlySpan<byte> line, Span<byte> dest)
    {
        for (int i = 0; i < dest.Length && i < line.Length; i++)
        {
            int c = line[i];
            int color = c is >= '0' and <= '9' ? c - '0' : c is >= 'a' and <= 'v' ? c - 'a' + 10 : 0;
            dest[i] = (byte)(color < 16 ? color : 128 + color - 16);
        }
    }

    private static void ReadSfx(ReadOnlySpan<byte> line, Span<byte> dest)
    {
        for (int i = 0; i < 4; i++) dest[64 + i] = (byte)Hex2(line, i * 2);
        for (int note = 0; note < 32; note++)
        {
            int at = 8 + note * 5;
            int pitch = Hex2(line, at) & 63, wave = Hex(line, at + 2), volume = Hex(line, at + 3) & 7, effect = Hex(line, at + 4) & 7;
            int word = pitch | (wave & 7) << 6 | volume << 9 | effect << 12 | (wave >> 3) << 15;
            dest[note * 2] = (byte)word;
            dest[note * 2 + 1] = (byte)(word >> 8);
        }
    }

    private static void ReadMusic(ReadOnlySpan<byte> line, Span<byte> dest)
    {
        if (line.Length < 10) return;
        int flags = Hex2(line, 0);
        int at = 2;
        while (at < line.Length && line[at] is (byte)' ' or (byte)'\t') at++;
        if (at + 8 > line.Length) return;
        for (int channel = 0; channel < 4; channel++)
            dest[channel] = (byte)(Hex2(line, at + channel * 2) & 127 | (flags >> channel & 1) << 7);
    }

    // ---- text helpers

    private static ReadOnlySpan<byte> Trim(ReadOnlySpan<byte> line) => line.Trim(" \t"u8);

    private static bool TryReadInt(ReadOnlySpan<byte> s, out int value)
    {
        value = 0;
        s = Trim(s);
        if (s.IsEmpty) return false;
        foreach (byte c in s)
        {
            if (c is < (byte)'0' or > (byte)'9' || value > 1000000) return false;
            value = value * 10 + c - '0';
        }
        return true;
    }

    /// <summary>Splits text at newlines and drops carriage returns before them.</summary>
    private ref struct LineReader(ReadOnlySpan<byte> text)
    {
        private ReadOnlySpan<byte> _rest = text;
        private bool _done;

        public readonly bool AtEnd => _done;

        public bool Next(out ReadOnlySpan<byte> line)
        {
            line = default;
            if (_done) return false;
            int end = _rest.IndexOf((byte)'\n');
            if (end < 0) { line = _rest; _done = true; }
            else { line = _rest[..end]; _rest = _rest[(end + 1)..]; }
            if (line.Length > 0 && line[^1] == '\r') line = line[..^1];
            return true;
        }
    }

    private sealed class ByteBuffer(int capacity)
    {
        private byte[] _data = new byte[Math.Max(64, capacity)];
        private int _length;

        public int LineCount { get; private set; }

        public void Append(ReadOnlySpan<byte> bytes)
        {
            Reserve(bytes.Length);
            bytes.CopyTo(_data.AsSpan(_length));
            _length += bytes.Length;
        }

        public void Append(byte value)
        {
            Reserve(1);
            _data[_length++] = value;
            if (value == '\n') LineCount++;
        }

        private void Reserve(int count)
        {
            if (_length + count > _data.Length) Array.Resize(ref _data, Math.Max(_data.Length * 2, _length + count));
        }

        public byte[] ToArray() => _data.AsSpan(0, _length).ToArray();
    }
}
