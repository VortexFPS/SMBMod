using SMBMod.Shared;

namespace SMBMod.Client.Logic;

/// <summary>
/// The PICO-8 console as the client's Game Boy sees it. <c>SMBMod.Pico8.GameBoyController</c> plugs in here:
/// implement this over it and pass the object to <c>GameBoyHostAdapter</c> in <c>ModEntry</c>.
/// Everything is called from <c>mod_frame</c>, which has 8 ms for the whole mod, so <see cref="Step"/> must
/// limit its own work.
/// </summary>
public interface IGameBoyClientBridge
{
    /// <summary>Something is on the screen: a cartridge is loaded, or loading.</summary>
    bool IsRunning { get; }

    /// <summary>What went wrong, for the player to read; empty when nothing did.</summary>
    ReadOnlySpan<char> Error { get; }

    /// <summary>Starts a cartridge from the text of its .p8 file. The bytes are the caller's and are only good during the call.</summary>
    bool Load(ReadOnlySpan<char> cart, ReadOnlySpan<byte> source);

    /// <summary>
    /// Runs the console for <paramref name="dt"/> seconds. Buttons are PICO-8's bits: 1 left, 2 right, 4 up, 8 down, 16 O, 32 X.
    /// Returns true when the screen changed.
    /// </summary>
    bool Step(float dt, int player1, int player2);

    /// <summary>128x128 pixels, each a position (0 to 15) in <see cref="Palette"/>.</summary>
    ReadOnlySpan<byte> Screen { get; }

    /// <summary>16 PICO-8 colours: 0 to 15, or 128 to 143 for the second set.</summary>
    ReadOnlySpan<byte> Palette { get; }

    int SampleRate { get; }

    /// <summary>Takes finished sound, mono 16-bit; returns how many samples were written.</summary>
    int ReadAudio(Span<short> destination);

    /// <summary>Puts a spectated player's sound cue through this console's sound chip.</summary>
    void PlayCue(in GameBoyAudioHintMessage cue);

    void Stop();
}

/// <summary>PICO-8's 32 fixed colours.</summary>
public static class Pico8Palette
{
    private static ReadOnlySpan<uint> Rgb =>
    [
        0x000000, 0x1D2B53, 0x7E2553, 0x008751, 0xAB5236, 0x5F574F, 0xC2C3C7, 0xFFF1E8,
        0xFF004D, 0xFFA300, 0xFFEC27, 0x00E436, 0x29ADFF, 0x83769C, 0xFF77A8, 0xFFCCAA,
        0x291814, 0x111D35, 0x422136, 0x125359, 0x742F29, 0x49333B, 0xA28879, 0xF3EF7D,
        0xBE1250, 0xFF6C24, 0xA8E72E, 0x00B543, 0x065AB5, 0x754665, 0xFF6E59, 0xFF9D81,
    ];

    /// <summary>A pixel for a dynamic texture: bytes R, G, B, A in memory.</summary>
    public static uint TexturePixel(byte color)
    {
        uint rgb = Rgb[(color & 15) | (color & 128) >> 3];
        return 0xFF000000 | (rgb & 255) << 16 | (rgb & 0xFF00) | rgb >> 16;
    }

    /// <summary>Colours for a whole screen.</summary>
    public static void Convert(ReadOnlySpan<byte> screen, ReadOnlySpan<byte> palette, Span<uint> pixels)
    {
        Span<uint> lookup = stackalloc uint[16];
        for (int i = 0; i < 16; i++) lookup[i] = TexturePixel(palette[i]);
        for (int i = 0; i < pixels.Length; i++) pixels[i] = lookup[screen[i] & 15];
    }
}

/// <summary>
/// Stands in until the PICO-8 interpreter is connected: it does not run the cartridge. It shows the
/// cartridge's own label picture (or its sprite sheet) sliding in, and plays a two-note start-up chime.
/// </summary>
public sealed class CartPreviewConsole : IGameBoyClientBridge
{
    private const int Rate = 22050, ChimeSamples = Rate / 2;
    private const float ScrollSeconds = 0.8f;

    private readonly byte[] _picture = new byte[GameBoyScreenCodec.Pixels], _screen = new byte[GameBoyScreenCodec.Pixels];
    private static readonly byte[] s_palette = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15];
    private readonly FixedText _error = new(64);
    private float _time, _owed;
    private int _shown = -1, _sample;

    public bool IsRunning { get; private set; }
    public ReadOnlySpan<char> Error => _error.Span;
    public ReadOnlySpan<byte> Screen => _screen;
    public ReadOnlySpan<byte> Palette => s_palette;
    public int SampleRate => Rate;

    public bool Load(ReadOnlySpan<char> cart, ReadOnlySpan<byte> source)
    {
        Stop();
        if (source.IndexOf("__lua__"u8) < 0) { _error.Set("NOT A PICO-8 CARTRIDGE"); return false; }
        _error.Clear();
        if (!ReadPicture(source, _picture)) DrawTestCard(_picture);
        (_time, _owed, _shown, _sample) = (0f, 0f, -1, 0);
        return IsRunning = true;
    }

    public bool Step(float dt, int player1, int player2)
    {
        if (!IsRunning) return false;
        _time += dt;
        _owed = Math.Min(_owed + dt * Rate, 4096f);
        int rows = (int)(Math.Clamp(_time / ScrollSeconds, 0f, 1f) * GameBoyScreenCodec.Size);
        if (rows == _shown) return false;
        _shown = rows;
        int split = rows * GameBoyScreenCodec.Size;
        _screen.AsSpan(split).Clear();
        _picture.AsSpan(GameBoyScreenCodec.Pixels - split).CopyTo(_screen);
        return true;
    }

    public int ReadAudio(Span<short> destination)
    {
        int count = Math.Min(Math.Min(destination.Length, (int)_owed), ChimeSamples - _sample);
        if (!IsRunning || count <= 0) return 0;
        for (int i = 0; i < count; i++, _sample++)
        {
            float t = _sample / (float)Rate;
            float tone = t < 0.08f ? 1046.5f : 2093f;
            float volume = 5000f * (1f - _sample / (float)ChimeSamples);
            destination[i] = (short)(t * tone % 1f < 0.5f ? volume : -volume);
        }
        _owed -= count;
        return count;
    }

    public void PlayCue(in GameBoyAudioHintMessage cue) { }

    public void Stop()
    {
        IsRunning = false;
        _screen.AsSpan().Clear();
    }

    /// <summary>The <c>__label__</c> section, or <c>__gfx__</c> where there is no label: 128 lines of 128 digits.</summary>
    public static bool ReadPicture(ReadOnlySpan<byte> source, Span<byte> pixels)
    {
        pixels.Clear();
        return ReadSection(source, "\n__label__"u8, pixels) || ReadSection(source, "\n__gfx__"u8, pixels);
    }

    private static bool ReadSection(ReadOnlySpan<byte> source, ReadOnlySpan<byte> header, Span<byte> pixels)
    {
        int at = source.IndexOf(header);
        if (at < 0) return false;
        ReadOnlySpan<byte> rest = source[(at + 1)..];
        bool any = false;
        for (int y = -1; y < GameBoyScreenCodec.Size && !rest.IsEmpty; y++)
        {
            int end = rest.IndexOf((byte)'\n');
            ReadOnlySpan<byte> line = end < 0 ? rest : rest[..end];
            rest = end < 0 ? default : rest[(end + 1)..];
            if (y < 0) continue; // the header itself
            if (line.StartsWith("__"u8)) break;
            for (int x = 0; x < Math.Min(line.Length, GameBoyScreenCodec.Size); x++)
            {
                int digit = line[x] switch
                {
                    >= (byte)'0' and <= (byte)'9' => line[x] - '0',
                    >= (byte)'a' and <= (byte)'v' => line[x] - 'a' + 10, // g to v: the second set, shown as the first
                    _ => 0,
                };
                pixels[y * GameBoyScreenCodec.Size + x] = (byte)(digit & 15);
                any |= digit != 0;
            }
        }
        return any;
    }

    private static void DrawTestCard(Span<byte> pixels)
    {
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = (byte)(i % GameBoyScreenCodec.Size / TileSize);
    }

    private const int TileSize = GameBoyScreenCodec.TileSize;
}
