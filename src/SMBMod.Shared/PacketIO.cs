using System.Buffers.Binary;
using System.Text;

namespace SMBMod.Shared;

/// <summary>
/// A reusable piece of text: a character buffer that is overwritten instead of replaced, so state that
/// arrives many times a second costs the client no garbage.
/// </summary>
public sealed class FixedText
{
    private readonly char[] _chars;

    public FixedText(int capacity) => _chars = new char[capacity];

    public int Length { get; private set; }
    public int Capacity => _chars.Length;
    public bool IsEmpty => Length == 0;
    public ReadOnlySpan<char> Span => _chars.AsSpan(0, Length);

    public void Clear() => Length = 0;

    /// <summary>Copies <paramref name="text"/>, cutting off what does not fit.</summary>
    public void Set(ReadOnlySpan<char> text)
    {
        Length = Math.Min(text.Length, _chars.Length);
        text[..Length].CopyTo(_chars);
    }

    public bool Is(ReadOnlySpan<char> text) => Span.SequenceEqual(text);

    internal void SetUtf8(ReadOnlySpan<byte> utf8)
    {
        // UTF-8 never decodes to more characters than it has bytes, so a text that long always fits.
        if (utf8.Length <= _chars.Length) { Length = Encoding.UTF8.GetChars(utf8, _chars); return; }
        System.Text.Unicode.Utf8.ToUtf16(utf8, _chars, out _, out int written);
        Length = written;
    }

    public override string ToString() => new(_chars, 0, Length);
}

/// <summary>
/// Writes one message, little-endian. Running out of room sets <see cref="Failed"/> and drops the rest; it
/// never throws. Check <see cref="Failed"/> before sending.
/// </summary>
public ref struct PacketWriter(Span<byte> buffer)
{
    private readonly Span<byte> _buffer = buffer;

    public int Length { get; private set; }
    public bool Failed { get; private set; }
    public readonly ReadOnlySpan<byte> Written => _buffer[..Length];

    private Span<byte> Take(int count)
    {
        if (Failed || count > _buffer.Length - Length) { Failed = true; return default; }
        Span<byte> span = _buffer.Slice(Length, count);
        Length += count;
        return span;
    }

    public void U8(int value) { Span<byte> s = Take(1); if (!s.IsEmpty) s[0] = (byte)value; }
    public void U16(int value) { Span<byte> s = Take(2); if (!s.IsEmpty) BinaryPrimitives.WriteUInt16LittleEndian(s, (ushort)Math.Clamp(value, 0, ushort.MaxValue)); }
    public void I16(int value) { Span<byte> s = Take(2); if (!s.IsEmpty) BinaryPrimitives.WriteInt16LittleEndian(s, (short)Math.Clamp(value, short.MinValue, short.MaxValue)); }
    public void I32(int value) { Span<byte> s = Take(4); if (!s.IsEmpty) BinaryPrimitives.WriteInt32LittleEndian(s, value); }
    public void F32(float value) { Span<byte> s = Take(4); if (!s.IsEmpty) BinaryPrimitives.WriteSingleLittleEndian(s, value); }
    public void Bytes(scoped ReadOnlySpan<byte> value) { Span<byte> s = Take(value.Length); if (!s.IsEmpty) value.CopyTo(s); }

    /// <summary>A text with a 16-bit byte count in front.</summary>
    public void Text(scoped ReadOnlySpan<char> value)
    {
        int count = Encoding.UTF8.GetByteCount(value);
        if (count > ushort.MaxValue) { Failed = true; return; }
        U16(count);
        Span<byte> s = Take(count);
        if (!s.IsEmpty) Encoding.UTF8.GetBytes(value, s);
    }

    public void Text(FixedText value) => Text(value.Span);
}

/// <summary>
/// Reads one message. The bytes come from the other end of a network connection, so nothing about them is
/// trusted: reading past the end sets <see cref="Failed"/> and yields zeros, and a float that is not a finite
/// number is read as 0 (the client's host disables a mod that draws at NaN).
/// </summary>
public ref struct PacketReader(ReadOnlySpan<byte> buffer)
{
    private ReadOnlySpan<byte> _rest = buffer;

    public bool Failed { get; private set; }
    public readonly int Remaining => _rest.Length;

    public ReadOnlySpan<byte> Bytes(int count)
    {
        if (Failed || count < 0 || count > _rest.Length) { Failed = true; return default; }
        ReadOnlySpan<byte> span = _rest[..count];
        _rest = _rest[count..];
        return span;
    }

    public int U8() { ReadOnlySpan<byte> s = Bytes(1); return s.IsEmpty ? 0 : s[0]; }
    public int U16() { ReadOnlySpan<byte> s = Bytes(2); return s.IsEmpty ? 0 : BinaryPrimitives.ReadUInt16LittleEndian(s); }
    public int I16() { ReadOnlySpan<byte> s = Bytes(2); return s.IsEmpty ? 0 : BinaryPrimitives.ReadInt16LittleEndian(s); }
    public int I32() { ReadOnlySpan<byte> s = Bytes(4); return s.IsEmpty ? 0 : BinaryPrimitives.ReadInt32LittleEndian(s); }

    public float F32()
    {
        ReadOnlySpan<byte> s = Bytes(4);
        if (s.IsEmpty) return 0f;
        float value = BinaryPrimitives.ReadSingleLittleEndian(s);
        return float.IsFinite(value) ? value : 0f;
    }

    public void Text(FixedText destination)
    {
        ReadOnlySpan<byte> utf8 = Bytes(U16());
        if (Failed) destination.Clear();
        else destination.SetUtf8(utf8);
    }
}
