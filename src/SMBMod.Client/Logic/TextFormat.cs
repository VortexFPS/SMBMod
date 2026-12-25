namespace SMBMod.Client.Logic;

/// <summary>Builds a line of text on the stack. What does not fit is cut off.</summary>
public ref struct LineBuilder(Span<char> buffer)
{
    private readonly Span<char> _buffer = buffer;

    public int Length { get; private set; }
    public readonly ReadOnlySpan<char> Text => _buffer[..Length];

    public void Add(scoped ReadOnlySpan<char> text)
    {
        int count = Math.Min(text.Length, _buffer.Length - Length);
        text[..count].CopyTo(_buffer[Length..]);
        Length += count;
    }

    public void Add(char c)
    {
        if (Length < _buffer.Length) _buffer[Length++] = c;
    }

    /// <summary>A number, padded with spaces on the left to <paramref name="width"/>.</summary>
    public void Add(int value, int width = 0)
    {
        Span<char> digits = stackalloc char[11];
        value.TryFormat(digits, out int count, default, System.Globalization.CultureInfo.InvariantCulture);
        for (int i = count; i < width; i++) Add(' ');
        Add(digits[..count]);
    }

    /// <summary>Minutes and seconds, "12:05".</summary>
    public void AddClock(float seconds)
    {
        int total = (int)Math.Clamp(seconds, 0f, 359_999f);
        Add(total / 60);
        Add(':');
        Add((char)('0' + total % 60 / 10));
        Add((char)('0' + total % 60 % 10));
    }

    /// <summary>One digit after the point.</summary>
    public void AddTenths(float value)
    {
        int tenths = (int)(Math.Clamp(value, 0f, 99_999f) * 10f + 0.5f);
        Add(tenths / 10);
        Add('.');
        Add((char)('0' + tenths % 10));
    }
}

/// <summary>
/// Splits a text at its Quake colour codes: <c>^0</c> to <c>^9</c>, <c>^xRGB</c>, and <c>^^</c> for a real caret.
/// <code>ColorRuns runs = new(text, rgb); while (runs.Next()) Draw(runs.Run, runs.Rgba);</code>
/// </summary>
public ref struct ColorRuns(ReadOnlySpan<char> text, uint baseRgba)
{
    private ReadOnlySpan<char> _rest = text;
    private readonly uint _alpha = baseRgba & 255;

    public ReadOnlySpan<char> Run { get; private set; }
    public uint Rgba { get; private set; } = baseRgba;

    // Black and grey are lightened a little, as Xonotic does, so a "^0" name stays readable on the dark HUD.
    private static ReadOnlySpan<uint> Digits =>
    [
        0x404040, 0xFF0000, 0x00FF00, 0xFFFF00, 0x3366FF, 0x33FFFF, 0xFF3366, 0xFFFFFF, 0x999999, 0x808080,
    ];

    public bool Next()
    {
        while (!_rest.IsEmpty)
        {
            if (TryCode(_rest, out uint rgb, out int length))
            {
                Rgba = rgb << 8 | _alpha;
                _rest = _rest[length..];
                continue;
            }
            if (_rest.StartsWith("^^")) { Run = _rest[..1]; _rest = _rest[2..]; return true; }
            int end = 1;
            while (end < _rest.Length && !(_rest[end] == '^' && (TryCode(_rest[end..], out _, out _) || _rest[end..].StartsWith("^^")))) end++;
            Run = _rest[..end];
            _rest = _rest[end..];
            return true;
        }
        Run = default;
        return false;
    }

    private static bool TryCode(ReadOnlySpan<char> text, out uint rgb, out int length)
    {
        (rgb, length) = (0, 0);
        if (text.Length < 2 || text[0] != '^') return false;
        if (char.IsAsciiDigit(text[1])) { (rgb, length) = (Digits[text[1] - '0'], 2); return true; }
        if (text[1] != 'x' || text.Length < 5) return false;
        for (int i = 2; i < 5; i++)
        {
            if (!char.IsAsciiHexDigit(text[i])) return false;
            uint nibble = (uint)(text[i] <= '9' ? text[i] - '0' : (text[i] | 32) - 'a' + 10);
            rgb = rgb << 8 | nibble * 17;
        }
        length = 5;
        return true;
    }

    /// <summary>Characters a reader sees, colour codes not counted.</summary>
    public static int VisibleLength(ReadOnlySpan<char> text)
    {
        int count = 0;
        ColorRuns runs = new(text, 0);
        while (runs.Next()) count += runs.Run.Length;
        return count;
    }
}
