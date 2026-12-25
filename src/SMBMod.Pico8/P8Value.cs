using System.Runtime.CompilerServices;

namespace SMBMod.Pico8;

/// <summary>What a <see cref="P8Value"/> holds. Nil and False sort first so truthiness is one comparison.</summary>
public enum P8Type : byte
{
    Nil, False, True, Number, String, Table,
    /// <summary>A Lua closure.</summary>
    Function,
    /// <summary>A function built into the console.</summary>
    Builtin,
    /// <summary>The stateful iterator that all() returns.</summary>
    Iterator,
    Thread,
}

/// <summary>
/// A Lua value. Numbers are stored inline, so arithmetic never allocates. For non-reference types
/// <see cref="Ref"/> may hold a stale object: registers skip clearing it to avoid a write barrier.
/// </summary>
public struct P8Value
{
    public object? Ref;
    public int Raw;
    public P8Type Type;

    public static P8Value Nil => default;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static P8Value Number(int raw) => new() { Raw = raw, Type = P8Type.Number };
    public static P8Value Int(int value) => new() { Raw = value << 16, Type = P8Type.Number };
    public static P8Value Bool(bool value) => new() { Type = value ? P8Type.True : P8Type.False };
    public static P8Value String(P8String value) => new() { Ref = value, Type = P8Type.String };
    public static P8Value Table(P8Table value) => new() { Ref = value, Type = P8Type.Table };
    public static P8Value Builtin(P8Builtin value) => new() { Ref = value, Type = P8Type.Builtin };

    public readonly bool IsNil => Type == P8Type.Nil;
    public readonly bool IsNumber => Type == P8Type.Number;
    public readonly bool IsTruthy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Type > P8Type.False;
    }
    public readonly bool IsFunction => Type is P8Type.Function or P8Type.Builtin or P8Type.Iterator;

    public readonly P8String AsString => Unsafe.As<P8String>(Ref!);
    public readonly P8Table AsTable => Unsafe.As<P8Table>(Ref!);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetNumber(int raw) { Raw = raw; Type = P8Type.Number; }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetBool(bool value) => Type = value ? P8Type.True : P8Type.False;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetNil() { Type = P8Type.Nil; }

    /// <summary>Equality without metamethods.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool RawEquals(in P8Value a, in P8Value b)
    {
        if (a.Type != b.Type) return false;
        if (a.Type == P8Type.Number) return a.Raw == b.Raw;
        if (a.Type < P8Type.Number || ReferenceEquals(a.Ref, b.Ref)) return true;
        return a.Type == P8Type.String && a.AsString.ContentEquals(b.AsString);
    }

    public readonly string TypeName => Type switch
    {
        P8Type.Nil => "nil",
        P8Type.False or P8Type.True => "boolean",
        P8Type.Number => "number",
        P8Type.String => "string",
        P8Type.Table => "table",
        P8Type.Thread => "thread",
        _ => "function",
    };

    public override readonly string ToString() => Type switch
    {
        P8Type.Nil => "nil",
        P8Type.False => "false",
        P8Type.True => "true",
        P8Type.Number => P8String.FromNumber(Raw).ToString(),
        P8Type.String => AsString.ToString(),
        _ => TypeName,
    };
}

/// <summary>An immutable P8SCII string.</summary>
public sealed class P8String
{
    public static readonly P8String Empty = new([]);
    private static readonly P8String[] s_single = BuildSingles();
    private static readonly P8String?[] s_smallNumbers = new P8String?[256];

    public byte[] Bytes;
    private int _hash;
    internal int Mark;

    public P8String(byte[] bytes) => Bytes = bytes;

    public int Length => Bytes.Length;
    public ReadOnlySpan<byte> Span => Bytes;

    private static P8String[] BuildSingles()
    {
        var all = new P8String[256];
        for (int i = 0; i < 256; i++) all[i] = new P8String([(byte)i]);
        return all;
    }

    /// <summary>The shared one-character string.</summary>
    public static P8String FromChar(int c) => s_single[c & 255];

    public static P8String From(ReadOnlySpan<byte> bytes) => bytes.Length switch
    {
        0 => Empty,
        1 => s_single[bytes[0]],
        _ => new P8String(bytes.ToArray()),
    };

    public static P8String From(string text) => From(P8Charset.FromString(text));

    public static P8String FromNumber(int raw)
    {
        bool small = (raw & 0xffff) == 0 && (uint)(raw >> 16) < 256;
        if (small && s_smallNumbers[raw >> 16] is { } cached) return cached;
        Span<byte> buffer = stackalloc byte[P8Fix.MaxTextLength];
        P8String made = From(buffer[..P8Fix.Format(raw, buffer)]);
        if (small) s_smallNumbers[raw >> 16] = made;
        return made;
    }

    public int Hash
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _hash != 0 ? _hash : ComputeHash();
    }

    private int ComputeHash()
    {
        uint h = 2166136261;
        foreach (byte b in Bytes) h = (h ^ b) * 16777619;
        h ^= h >> 15;
        return _hash = h == 0 ? 1 : (int)h;
    }

    public bool ContentEquals(P8String other)
    {
        if (ReferenceEquals(Bytes, other.Bytes)) return true;
        if (Hash != other.Hash || !Bytes.AsSpan().SequenceEqual(other.Bytes)) return false;
        // Long texts share their characters from now on, so comparing them again takes no time.
        if (Bytes.Length >= 64) other.Bytes = Bytes;
        return true;
    }

    /// <summary>Unicode text for logs and error messages.</summary>
    public override string ToString() => P8Charset.ToString(Bytes);
}

/// <summary>A function implemented by the console; <see cref="Id"/> selects it in the interpreter's switch.</summary>
public sealed class P8Builtin(P8Function id, string name)
{
    public readonly P8Function Id = id;
    public readonly string Name = name;
}

/// <summary>A local variable captured by a closure.</summary>
public sealed class P8Cell
{
    public P8Value Value;
    internal int Mark;
}

/// <summary>State of one all() loop, which tolerates deleting elements while iterating.</summary>
public sealed class P8Iterator(P8Table? table)
{
    public readonly P8Table? Table = table;
    public int Index;
    public int LastCount = table?.Length ?? 0;

    public bool Next(out P8Value value)
    {
        value = default;
        if (Table == null) return false;
        int count = Table.Length;
        if (count < LastCount) Index = Math.Max(0, Index - (LastCount - count));
        LastCount = count;
        while (++Index <= count)
        {
            ref P8Value item = ref Table.At(Index);
            if (item.IsNil) continue;
            value = item;
            return true;
        }
        Index = count;
        return false;
    }
}

/// <summary>A function value: compiled code plus the variables it captured.</summary>
public sealed class P8Closure(P8Proto proto, P8Cell[] captured)
{
    public readonly P8Proto Proto = proto;
    public readonly P8Cell[] Captured = captured;
    internal int Mark;
}
