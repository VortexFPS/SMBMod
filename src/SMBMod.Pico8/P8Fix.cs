using System.Runtime.CompilerServices;

namespace SMBMod.Pico8;

/// <summary>
/// PICO-8 numbers: signed 16.16 fixed point held in a raw <see cref="int"/>.
/// Every operation works on raw bits and reproduces PICO-8 0.2.x rounding, wrapping and saturation.
/// </summary>
public static class P8Fix
{
    public const int One = 0x10000;
    public const int Half = 0x8000;
    public const int MaxRaw = 0x7fffffff;
    public const int MinRaw = unchecked((int)0x80000000);
    /// <summary>The value division by zero saturates to for a negative dividend.</summary>
    public const int NegativeInfinity = unchecked((int)0x80000001);

    private const int QuarterWave = 4096;
    private static readonly int[] s_sine = BuildSine();

    private static int[] BuildSine()
    {
        var table = new int[QuarterWave + 1];
        for (int i = 0; i <= QuarterWave; i++)
            table[i] = (int)Math.Floor(65536.0 * Math.Sin(i * Math.PI / 8192.0) + 0.5);
        return table;
    }

    // ---- conversions

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int FromInt(int value) => value << 16;

    /// <summary>Floor to an integer.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int ToInt(int raw) => raw >> 16;

    public static double ToDouble(int raw) => raw / 65536.0;

    /// <summary>Floors to the 1/65536 grid and wraps into range, as assigning an out-of-range result does.</summary>
    public static int FromDouble(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value)) return 0;
        double scaled = Math.Floor(value * 65536.0);
        if (scaled >= int.MinValue && scaled <= int.MaxValue) return (int)scaled;
        scaled %= 4294967296.0;
        return unchecked((int)(uint)(long)(scaled < 0 ? scaled + 4294967296.0 : scaled));
    }

    // ---- arithmetic

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Add(int a, int b) => unchecked(a + b);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Sub(int a, int b) => unchecked(a - b);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Mul(int a, int b) => unchecked((int)(((long)a * b) >> 16));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Neg(int a) => unchecked(-a);

    /// <summary>Division truncates toward zero and saturates. Dividing by zero gives the largest magnitude.</summary>
    public static int Div(int a, int b)
    {
        if (b == One) return a;
        if (b == 0) return a >= 0 ? MaxRaw : NegativeInfinity;
        long q = ((long)a << 16) / b;
        if (q > MaxRaw) return MaxRaw;
        if (q < -(long)MaxRaw) return NegativeInfinity;
        return (int)q;
    }

    /// <summary>The <c>\</c> operator: the quotient, truncated to 1/65536 and saturated as <see cref="Div"/> does, rounded down.</summary>
    public static int IDiv(int a, int b)
    {
        return Div(a, b) & ~0xffff;
    }

    /// <summary>The <c>%</c> operator: never negative; the divisor's sign is ignored and x % 0 is 0.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Mod(int a, int b)
    {
        if (b == 0) return 0;
        long d = b < 0 ? -(long)b : b;
        long r = a % d;
        return (int)(r < 0 ? r + d : r);
    }

    public static int Pow(int x, int y)
    {
        if (y == 0) return One;
        if ((y & 0xffff) == 0)
        {
            int n = y >> 16;
            if (n < 0) { x = Div(One, x); n = -n; }
            int result = One;
            while (n > 0)
            {
                if ((n & 1) != 0) result = Mul(result, x);
                x = Mul(x, x);
                n >>= 1;
            }
            return result;
        }
        if (x < 0) return 0;
        double value;
        if (x == 0)
        {
            if (y > 0) return 0;
            value = Math.Pow(32768.0, -ToDouble(y));
        }
        else value = Math.Pow(ToDouble(x), ToDouble(y));
        return double.IsNaN(value) || Math.Abs(value) > 1e9 ? 0 : FromDouble(value);
    }

    public static int Abs(int a) => a == MinRaw ? MaxRaw : a < 0 ? -a : a;
    public static int Sgn(int a) => a < 0 ? -One : One;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Flr(int a) => a & unchecked((int)0xffff0000);
    public static int Ceil(int a) => unchecked((a + 0xffff) & (int)0xffff0000);
    public static int Min(int a, int b) => a < b ? a : b;
    public static int Max(int a, int b) => a > b ? a : b;
    public static int Mid(int a, int b, int c) => Max(Min(a, b), Min(Max(a, b), c));

    public static int Sqrt(int a) => a <= 0 ? 0 : (int)Math.Sqrt((double)a * 65536.0);

    // ---- bitwise; shift counts are whole numbers and a negative count shifts the other way

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Shl(int a, int by)
    {
        int n = by >> 16;
        return n < 0 ? ShiftRight(a, n) : n >= 32 ? 0 : a << n;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Shr(int a, int by)
    {
        int n = by >> 16;
        return n < 0 ? ShiftLeft(a, n) : a >> (n >= 31 ? 31 : n);
    }

    public static int Lshr(int a, int by)
    {
        int n = by >> 16;
        return n < 0 ? ShiftLeft(a, n) : n >= 32 ? 0 : (int)((uint)a >> n);
    }

    private static int ShiftRight(int a, int negative) => negative <= -31 ? a >> 31 : a >> -negative;
    private static int ShiftLeft(int a, int negative) => negative <= -32 ? 0 : a << -negative;

    public static int Rotl(int a, int by) => (int)uint.RotateLeft((uint)a, (by >> 16) & 31);
    public static int Rotr(int a, int by) => (int)uint.RotateRight((uint)a, (by >> 16) & 31);

    // ---- trigonometry; one turn is 1.0 and sin() is inverted because the screen's y axis points down

    private static int Sample(int index)
    {
        // round(-65536 * sin(index * 2pi / 16384))
        index &= 16383;
        int quadrant = index >> 12, step = index & 4095;
        return quadrant switch
        {
            0 => -s_sine[step],
            1 => -s_sine[QuarterWave - step],
            2 => s_sine[step],
            _ => s_sine[QuarterWave - step],
        };
    }

    public static int Sin(int angle) => Sample(unchecked(angle + 2) >> 2);
    public static int Cos(int angle) => Sample((unchecked(angle + 2) >> 2) - 4096);

    public static int Atan2(int dx, int dy)
    {
        if (dx == 0) return dy > 0 ? 0xc000 : 0x4000;
        long x = dx < 0 ? -(long)dx : dx;
        long y = Math.Min(dy < 0 ? -(long)dy : dy, MaxRaw);
        bool steep = x < y;
        // The steep octant quantises y/x before taking its reciprocal.
        long index = steep ? 134217728L / (65536L * y / x) : 2048L * y / x;
        int angle = (int)Math.Floor(Math.Atan(index / 2048.0) * 65536.0 / (2.0 * Math.PI) + 0.5);
        if (steep) angle = 16384 - angle;
        if (dx < 0) angle = 32768 - angle;
        if (dy > 0) angle = -angle & 0xffff;
        return angle;
    }

    // ---- text

    /// <summary>Longest output of <see cref="Format"/> and <see cref="FormatHex"/>.</summary>
    public const int MaxTextLength = 16;

    /// <summary>Writes a number the way print() shows it: at most four decimals, no trailing zeros.</summary>
    public static int Format(int raw, Span<byte> dest)
    {
        long magnitude = raw < 0 ? -(long)raw : raw;
        int whole = (int)(magnitude >> 16);
        int frac = (int)(((magnitude & 0xffff) * 10000 + 32768) >> 16);
        if (frac == 10000) { whole++; frac = 0; }
        int at = 0;
        if (raw < 0 && (whole | frac) != 0) dest[at++] = (byte)'-';
        at += FormatUnsigned((uint)whole, dest[at..]);
        if (frac == 0) return at;
        dest[at++] = (byte)'.';
        for (int div = 1000; frac > 0; div /= 10)
        {
            dest[at++] = (byte)('0' + frac / div);
            frac %= div;
        }
        return at;
    }

    public static int FormatUnsigned(uint value, Span<byte> dest)
    {
        int digits = 1;
        for (uint v = value; v >= 10; v /= 10) digits++;
        for (int i = digits - 1; i >= 0; i--) { dest[i] = (byte)('0' + value % 10); value /= 10; }
        return digits;
    }

    /// <summary>tostr() flags: 1 gives 0xHHHH.LLLL, 3 gives 0xHHHHLLLL and 2 gives the raw bits as a decimal int32.</summary>
    public static int FormatFlags(int raw, int flags, Span<byte> dest)
    {
        if ((flags & 1) != 0)
        {
            int at = 0;
            dest[at++] = (byte)'0';
            dest[at++] = (byte)'x';
            for (int shift = 28; shift >= 0; shift -= 4)
            {
                int digit = (int)((uint)raw >> shift) & 15;
                dest[at++] = (byte)(digit < 10 ? '0' + digit : 'a' + digit - 10);
                if (shift == 16 && (flags & 2) == 0) dest[at++] = (byte)'.';
            }
            return at;
        }
        if ((flags & 2) != 0)
        {
            if (raw >= 0) return FormatUnsigned((uint)raw, dest);
            dest[0] = (byte)'-';
            return 1 + FormatUnsigned((uint)-(long)raw, dest[1..]);
        }
        return Format(raw, dest);
    }

    public static int HexDigit(int c) => c switch
    {
        >= '0' and <= '9' => c - '0',
        >= 'a' and <= 'f' => c - 'a' + 10,
        >= 'A' and <= 'F' => c - 'A' + 10,
        _ => -1,
    };

    private static bool IsSpace(byte c) => c == 32 || (c >= 9 && c <= 13);

    /// <summary>Reads an unsigned literal (decimal, 0x or 0b, with a fraction). The integer part wraps at 16 bits.</summary>
    public static bool TryParseLiteral(ReadOnlySpan<byte> s, out int raw)
    {
        raw = 0;
        int radix = 10;
        if (s.Length >= 2 && s[0] == '0')
        {
            if (s[1] is (byte)'x' or (byte)'X') radix = 16;
            else if (s[1] is (byte)'b' or (byte)'B') radix = 2;
            if (radix != 10) s = s[2..];
        }
        int dot = s.IndexOf((byte)'.');
        var whole = dot < 0 ? s : s[..dot];
        var fraction = dot < 0 ? default : s[(dot + 1)..];
        if (whole.Length + fraction.Length == 0) return false;
        int hi = 0;
        foreach (byte c in whole)
        {
            int digit = HexDigit(c);
            if ((uint)digit >= (uint)radix) return false;
            hi = (hi * radix + digit) & 0xffff;
        }
        int lo = 0;
        for (int i = fraction.Length - 1; i >= 0; i--)
        {
            int digit = HexDigit(fraction[i]);
            if ((uint)digit >= (uint)radix) return false;
            lo = (digit * 65536 + lo) / radix;
        }
        raw = unchecked((hi << 16) + lo);
        return true;
    }

    /// <summary>String to number as tonum(s) and arithmetic coercion read it.</summary>
    public static bool TryParse(ReadOnlySpan<byte> s, out int raw)
    {
        raw = 0;
        while (s.Length > 0 && IsSpace(s[0])) s = s[1..];
        while (s.Length > 0 && IsSpace(s[^1])) s = s[..^1];
        bool negative = s.Length > 0 && s[0] == '-';
        if (negative) s = s[1..];
        if (s.Length == 0 || !TryParseLiteral(s, out raw)) return false;
        if (negative) raw = unchecked(-raw);
        return true;
    }

    /// <summary>tonum(s, flags): bit 0 reads bare hex, bit 1 yields raw 32-bit values.</summary>
    public static bool TryParseFlags(ReadOnlySpan<byte> s, int flags, out int raw)
    {
        if ((flags & 3) == 0) return TryParse(s, out raw);
        raw = 0;
        if ((flags & 1) != 0)
        {
            uint bits = 0;
            foreach (byte c in s) bits = (bits << 4) | (uint)Math.Max(0, HexDigit(c));
            raw = (flags & 2) != 0 ? (int)bits : (int)(bits << 16);
            return true;
        }
        int i = 0;
        while (i < s.Length && IsSpace(s[i])) i++;
        bool negative = i < s.Length && s[i] == '-';
        if (i < s.Length && s[i] is (byte)'-' or (byte)'+') i++;
        uint value = 0;
        for (; i < s.Length && s[i] is >= (byte)'0' and <= (byte)'9'; i++) value = unchecked(value * 10 + (uint)(s[i] - '0'));
        raw = unchecked((int)(negative ? 0u - value : value));
        return true;
    }
}

/// <summary>PICO-8's random number generator. Its two words live in RAM at 0x5f44 and 0x5f48.</summary>
public struct P8Rng
{
    public uint A, B;

    public void Seed(int raw)
    {
        uint bits = (uint)raw & 0x7fffffff;
        B = bits != 0 ? bits : 0xdeadbeef;
        A = B ^ 0xbead29ba;
        for (int i = 0; i < 32; i++) Next();
    }

    public uint Next()
    {
        unchecked
        {
            A = uint.RotateLeft(A, 16) + B;
            B += A;
            return A;
        }
    }

    /// <summary>A raw value in [0, limit). The limit is read as unsigned, so negative limits give large ranges.</summary>
    public int Range(int limit) => limit == 0 ? 0 : (int)(Next() % (uint)limit);
}
