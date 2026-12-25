using System.Buffers.Binary;
using System.Text;

namespace SMBMod.Shared;

/// <summary>
/// Little-endian writer over a caller-owned span. A write that does not fit sets <see cref="Failed"/> and
/// writes nothing, so callers check once at the end instead of after every field.
/// </summary>
public ref struct SmbWireWriter(Span<byte> buffer)
{
    private readonly Span<byte> _buffer = buffer;

    public int Length { get; private set; }

    public bool Failed { get; private set; }

    public readonly ReadOnlySpan<byte> Written => _buffer[..Length];

    public void Byte(byte value)
    {
        if (Take(1, out Span<byte> at)) at[0] = value;
    }

    public void Bool(bool value) => Byte(value ? (byte)1 : (byte)0);

    public void UInt16(int value)
    {
        if (Take(2, out Span<byte> at))
            BinaryPrimitives.WriteUInt16LittleEndian(at, (ushort)Math.Clamp(value, 0, ushort.MaxValue));
    }

    public void Int16(int value)
    {
        if (Take(2, out Span<byte> at))
            BinaryPrimitives.WriteInt16LittleEndian(at, (short)Math.Clamp(value, short.MinValue, short.MaxValue));
    }

    public void Int32(int value)
    {
        if (Take(4, out Span<byte> at)) BinaryPrimitives.WriteInt32LittleEndian(at, value);
    }

    public void Int64(long value)
    {
        if (Take(8, out Span<byte> at)) BinaryPrimitives.WriteInt64LittleEndian(at, value);
    }

    public void Single(float value)
    {
        if (Take(4, out Span<byte> at)) BinaryPrimitives.WriteSingleLittleEndian(at, value);
    }

    /// <summary>A 16-bit byte count followed by UTF-8, cut on a character boundary at <paramref name="maxBytes"/>.</summary>
    public void String(string? value, int maxBytes = 1024)
    {
        ReadOnlySpan<char> text = value ?? "";
        int bytes = 0, chars = 0;
        while (chars < text.Length)
        {
            Rune.DecodeFromUtf16(text[chars..], out Rune rune, out int used);
            if (bytes + rune.Utf8SequenceLength > maxBytes) break;
            bytes += rune.Utf8SequenceLength;
            chars += used;
        }

        if (!Take(2 + bytes, out Span<byte> at)) return;
        BinaryPrimitives.WriteUInt16LittleEndian(at, (ushort)bytes);
        Encoding.UTF8.GetBytes(text[..chars], at[2..]);
    }

    private bool Take(int count, out Span<byte> at)
    {
        if (Failed || _buffer.Length - Length < count)
        {
            Failed = true;
            at = default;
            return false;
        }

        at = _buffer.Slice(Length, count);
        Length += count;
        return true;
    }
}

/// <summary>Reader twin of <see cref="SmbWireWriter"/>. Reading past the end sets <see cref="Failed"/> and yields zeros.</summary>
public ref struct SmbWireReader(ReadOnlySpan<byte> buffer)
{
    private readonly ReadOnlySpan<byte> _buffer = buffer;
    private int _position;

    public bool Failed { get; private set; }

    public readonly int Remaining => _buffer.Length - _position;

    public byte Byte() => Take(1, out ReadOnlySpan<byte> at) ? at[0] : (byte)0;

    public bool Bool() => Byte() != 0;

    public int UInt16() => Take(2, out ReadOnlySpan<byte> at) ? BinaryPrimitives.ReadUInt16LittleEndian(at) : 0;

    public int Int16() => Take(2, out ReadOnlySpan<byte> at) ? BinaryPrimitives.ReadInt16LittleEndian(at) : 0;

    public int Int32() => Take(4, out ReadOnlySpan<byte> at) ? BinaryPrimitives.ReadInt32LittleEndian(at) : 0;

    public long Int64() => Take(8, out ReadOnlySpan<byte> at) ? BinaryPrimitives.ReadInt64LittleEndian(at) : 0;

    public float Single() => Take(4, out ReadOnlySpan<byte> at) ? BinaryPrimitives.ReadSingleLittleEndian(at) : 0f;

    public string String()
    {
        int bytes = UInt16();
        return Take(bytes, out ReadOnlySpan<byte> at) ? Encoding.UTF8.GetString(at) : "";
    }

    private bool Take(int count, out ReadOnlySpan<byte> at)
    {
        if (Failed || Remaining < count)
        {
            Failed = true;
            at = default;
            return false;
        }

        at = _buffer.Slice(_position, count);
        _position += count;
        return true;
    }
}
