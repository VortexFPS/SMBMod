namespace SMBMod.Shared;

/// <summary>A colour over the screen, fog around the player, or a shaking view.</summary>
/// <param name="Red">Red from 0 to 1, like the other two.</param>
/// <param name="Alpha">How much the colour covers in the end.</param>
/// <param name="Seconds">Time until the colour is at full strength; 0 for at once.</param>
/// <param name="FogDensity">Density of fog instead of a flat colour, when above 0.</param>
/// <param name="Shake">Strength of a shaking view.</param>
public readonly record struct SmbScreenChange(
    float Red, float Green, float Blue, float Alpha, float Seconds, float FogDensity = 0f, float Shake = 0f)
{
    public const int Size = 28;

    public int Write(Span<byte> destination)
    {
        var w = new PacketWriter(destination);
        w.F32(Red);
        w.F32(Green);
        w.F32(Blue);
        w.F32(Alpha);
        w.F32(Seconds);
        w.F32(FogDensity);
        w.F32(Shake);
        return w.Failed ? -1 : w.Length;
    }

    public static bool TryRead(ReadOnlySpan<byte> source, out SmbScreenChange change)
    {
        var r = new PacketReader(source);
        change = new SmbScreenChange(r.F32(), r.F32(), r.F32(), r.F32(), r.F32(), r.F32(), r.F32());
        if (!r.Failed && r.Remaining == 0) return true;
        change = default;
        return false;
    }
}

/// <summary>Other music for a player; an empty track stops it.</summary>
public readonly record struct SmbMusicChange(string Track, float Volume, float FadeIn, float FadeOut)
{
    public const int MaxTrackBytes = 128;
    public const int MaxSize = MaxTrackBytes + 14;

    public int Write(Span<byte> destination)
    {
        var w = new PacketWriter(destination);
        w.F32(Volume);
        w.F32(FadeIn);
        w.F32(FadeOut);
        Span<byte> bytes = stackalloc byte[MaxTrackBytes];
        System.Text.Unicode.Utf8.FromUtf16(Track, bytes, out _, out int length);
        w.U16(length);
        w.Bytes(bytes[..length]);
        return w.Failed ? -1 : w.Length;
    }

    public static bool TryRead(ReadOnlySpan<byte> source, out SmbMusicChange change)
    {
        var r = new PacketReader(source);
        float volume = r.F32();
        float fadeIn = r.F32();
        float fadeOut = r.F32();
        int length = r.U16();
        if (r.Failed || length > MaxTrackBytes || r.Remaining != length) { change = default; return false; }
        string track = System.Text.Encoding.UTF8.GetString(r.Bytes(length));
        change = r.Failed ? default : new SmbMusicChange(track, volume, fadeIn, fadeOut);
        return !r.Failed;
    }
}
