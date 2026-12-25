namespace SMBMod.Shared;

/// <summary>Messages from server to client that the core adds to those of <see cref="SmbNetEvents"/>.</summary>
public static class SmbCoreNetEvents
{
    /// <summary>A <see cref="SmbScreenChange"/>: fades, fog and shaking ground.</summary>
    public const int ScreenChange = 10;

    /// <summary>A <see cref="SmbMusicChange"/>.</summary>
    public const int MusicChange = 11;
}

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
        var w = new SmbWireWriter(destination);
        w.Single(Red);
        w.Single(Green);
        w.Single(Blue);
        w.Single(Alpha);
        w.Single(Seconds);
        w.Single(FogDensity);
        w.Single(Shake);
        return w.Failed ? -1 : w.Length;
    }

    public static bool TryRead(ReadOnlySpan<byte> source, out SmbScreenChange change)
    {
        var r = new SmbWireReader(source);
        change = new SmbScreenChange(r.Single(), r.Single(), r.Single(), r.Single(), r.Single(), r.Single(), r.Single());
        if (!r.Failed) return true;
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
        var w = new SmbWireWriter(destination);
        w.Single(Volume);
        w.Single(FadeIn);
        w.Single(FadeOut);
        w.String(Track, MaxTrackBytes);
        return w.Failed ? -1 : w.Length;
    }

    public static bool TryRead(ReadOnlySpan<byte> source, out SmbMusicChange change)
    {
        var r = new SmbWireReader(source);
        float volume = r.Single();
        float fadeIn = r.Single();
        float fadeOut = r.Single();
        string track = r.String();
        change = r.Failed ? default : new SmbMusicChange(track, volume, fadeIn, fadeOut);
        return !r.Failed;
    }
}
