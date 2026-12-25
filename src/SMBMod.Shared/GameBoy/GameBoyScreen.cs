namespace SMBMod.Shared.GameBoy;

/// <summary>
/// The format of the picture stream for spectators. The picture is 128×128 display colours, 0 to 31, handled as
/// 256 tiles of 8×8. Each chunk changes the picture the previous chunks built up, and is complete in itself:
/// a frame that does not fit in one chunk arrives as several, and no chunk ever waits for another.
/// </summary>
/// <remarks>
/// <code>
/// byte  session         a new session starts a new picture
/// byte  sequence        counts chunks; a gap means the picture may be wrong until the next key chunk
/// byte  flags           bit 0 key (clear the picture to colour 0 first), bit 1 a shift follows the palette,
///                       bit 2 every tile was brought up to date since the last such chunk or the key,
///                       bits 4-7 palette size - 1
/// byte  palette[1-16]   display colours that the records refer to
/// shift                 sbyte dx, sbyte dy, byte rows (first tile row in the high nibble, last in the low):
///                       within those rows, pixel (x, y) becomes the old pixel (x + dx, y + dy) where there is one
/// records               each a byte with the kind in the top 3 bits and a count - 1 in the low 5
/// </code>
/// Records apply to consecutive tiles from tile 0, wrapping after 255. See <see cref="Record"/>.
/// </remarks>
public static class GameBoyScreen
{
    public const int Size = 128;
    public const int Pixels = Size * Size;
    public const int HeaderSize = 4;
    internal const int TileSize = 8;
    internal const int TilePixels = TileSize * TileSize;
    internal const int Columns = Size / TileSize;
    internal const int Tiles = Columns * Columns;
    internal const int MaxRun = 32;

    internal const byte KeyFlag = 1, ShiftFlag = 2, EndFlag = 4;

    internal enum Record : byte
    {
        /// <summary>The tiles stay as they are.</summary>
        Skip,
        /// <summary>One palette index for all of them.</summary>
        Solid,
        /// <summary>The number of another tile, to copy as it is now; the following tiles copy the following ones.</summary>
        Copy,
        /// <summary>For each tile two palette indices in a byte and a bit per pixel: 9 bytes.</summary>
        OneBit,
        /// <summary>For each tile four palette indices and two bits per pixel: 18 bytes.</summary>
        TwoBit,
        /// <summary>For each tile a palette index per pixel: 32 bytes.</summary>
        FourBit,
        /// <summary>For each tile runs of one colour, as length - 1 and palette index, until 64 pixels are covered.</summary>
        Runs,
        /// <summary>For each tile a display colour of five bits per pixel, not using the palette: 40 bytes.</summary>
        Direct,
    }

    internal static int TileOffset(int tile) => (tile & 15) * TileSize + (tile >> 4) * TileSize * Size;

    internal static void LoadTile(ReadOnlySpan<byte> picture, int tile, Span<byte> pixels)
    {
        int at = TileOffset(tile);
        for (int y = 0; y < TileSize; y++) picture.Slice(at + y * Size, TileSize).CopyTo(pixels[(y * TileSize)..]);
    }

    internal static void StoreTile(Span<byte> picture, int tile, ReadOnlySpan<byte> pixels)
    {
        int at = TileOffset(tile);
        for (int y = 0; y < TileSize; y++) pixels.Slice(y * TileSize, TileSize).CopyTo(picture[(at + y * Size)..]);
    }

    internal static bool SameTile(ReadOnlySpan<byte> a, int tileA, ReadOnlySpan<byte> b, int tileB)
    {
        int atA = TileOffset(tileA), atB = TileOffset(tileB);
        for (int y = 0; y < Pixels / Columns; y += Size)
            if (!a.Slice(atA + y, TileSize).SequenceEqual(b.Slice(atB + y, TileSize))) return false;
        return true;
    }

    /// <summary>Moves a band of tile rows. <paramref name="scratch"/> holds a whole picture.</summary>
    internal static void Shift(Span<byte> picture, int dx, int dy, int firstRow, int lastRow, Span<byte> scratch)
    {
        int top = firstRow * TileSize, bottom = (lastRow + 1) * TileSize;
        picture[(top * Size)..(bottom * Size)].CopyTo(scratch[(top * Size)..]);
        int x0 = Math.Max(0, -dx), x1 = Math.Min(Size, Size - dx);
        if (x1 <= x0) return;
        for (int y = Math.Max(top, top - dy); y < Math.Min(bottom, bottom - dy); y++)
            scratch.Slice((y + dy) * Size + x0 + dx, x1 - x0).CopyTo(picture[(y * Size + x0)..]);
    }
}

/// <summary>Builds up a picture from chunks. Safe with any input: a malformed chunk is refused.</summary>
public sealed class GameBoyScreenDecoder
{
    private readonly byte[] _picture = new byte[GameBoyScreen.Pixels];
    private readonly byte[] _scratch = new byte[GameBoyScreen.Pixels];
    private int _next = -1;

    /// <summary>128×128 display colours, 0 to 31.</summary>
    public ReadOnlySpan<byte> Picture => _picture;

    public byte Session { get; private set; }

    /// <summary>False until a key chunk arrives, and again after a chunk went missing.</summary>
    public bool InSync => _next >= 0;

    /// <summary>
    /// A key chunk started the picture over and parts of it are still missing. Show the previous picture meanwhile.
    /// </summary>
    public bool Rebuilding { get; private set; }

    /// <summary>The number of the last chunk applied.</summary>
    public byte Sequence => (byte)(_next - 1);

    public void Reset()
    {
        Array.Clear(_picture);
        _next = -1;
        Rebuilding = false;
    }

    /// <summary>
    /// Applies a chunk. False when it was refused: malformed, or not the continuation of what came before. The picture
    /// then keeps its last state, except that a chunk found malformed half way has changed some tiles.
    /// </summary>
    public bool Apply(ReadOnlySpan<byte> chunk)
    {
        if (chunk.Length < GameBoyScreen.HeaderSize) return false;
        byte session = chunk[0], sequence = chunk[1], flags = chunk[2];
        bool key = (flags & GameBoyScreen.KeyFlag) != 0;
        if (!key && (_next != sequence || session != Session))
        {
            _next = -1;
            return false;
        }
        int colors = (flags >> 4) + 1;
        int at = 3 + colors;
        if (chunk.Length < at) return Fail();
        Span<byte> palette = stackalloc byte[16];
        palette.Clear();
        for (int i = 0; i < colors; i++) palette[i] = (byte)(chunk[3 + i] & 31);

        if (key) Array.Clear(_picture);
        if ((flags & GameBoyScreen.ShiftFlag) != 0)
        {
            if (chunk.Length < at + 3) return Fail();
            int first = chunk[at + 2] >> 4, last = chunk[at + 2] & 15;
            if (first > last) return Fail();
            GameBoyScreen.Shift(_picture, (sbyte)chunk[at], (sbyte)chunk[at + 1], first, last, _scratch);
            at += 3;
        }
        if (!ReadRecords(chunk[at..], palette)) return Fail();

        Session = session;
        _next = sequence + 1 & 255;
        Rebuilding = (Rebuilding || key) && (flags & GameBoyScreen.EndFlag) == 0;
        return true;
    }

    private bool Fail()
    {
        _next = -1;
        return false;
    }

    private bool ReadRecords(ReadOnlySpan<byte> records, ReadOnlySpan<byte> palette)
    {
        Span<byte> pixels = stackalloc byte[GameBoyScreen.TilePixels];
        int tile = 0;
        while (!records.IsEmpty)
        {
            var kind = (GameBoyScreen.Record)(records[0] >> 5);
            int count = (records[0] & 31) + 1;
            records = records[1..];
            if (kind == GameBoyScreen.Record.Skip)
            {
                tile = tile + count & 255;
                continue;
            }
            if (kind is GameBoyScreen.Record.Solid or GameBoyScreen.Record.Copy)
            {
                if (records.IsEmpty) return false;
                int value = records[0];
                records = records[1..];
                if (kind == GameBoyScreen.Record.Solid) pixels.Fill(palette[value & 15]);
                for (int i = 0; i < count; i++)
                {
                    if (kind == GameBoyScreen.Record.Copy) GameBoyScreen.LoadTile(_picture, value + i & 255, pixels);
                    GameBoyScreen.StoreTile(_picture, tile, pixels);
                    tile = tile + 1 & 255;
                }
                continue;
            }
            for (int i = 0; i < count; i++)
            {
                int used = ReadTile(kind, records, palette, pixels);
                if (used == 0) return false;
                records = records[used..];
                GameBoyScreen.StoreTile(_picture, tile, pixels);
                tile = tile + 1 & 255;
            }
        }
        return true;
    }

    /// <summary>Unpacks one tile. Returns the bytes used, or 0 when there are too few.</summary>
    private static int ReadTile(GameBoyScreen.Record kind, ReadOnlySpan<byte> source, ReadOnlySpan<byte> palette, Span<byte> pixels)
    {
        switch (kind)
        {
            case GameBoyScreen.Record.OneBit:
            {
                if (source.Length < 9) return 0;
                byte zero = palette[source[0] & 15], one = palette[source[0] >> 4];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = (source[1 + (i >> 3)] >> (i & 7) & 1) != 0 ? one : zero;
                return 9;
            }
            case GameBoyScreen.Record.TwoBit:
            {
                if (source.Length < 18) return 0;
                ReadOnlySpan<byte> four = [palette[source[0] & 15], palette[source[0] >> 4], palette[source[1] & 15], palette[source[1] >> 4]];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = four[source[2 + (i >> 2)] >> (i & 3) * 2 & 3];
                return 18;
            }
            case GameBoyScreen.Record.FourBit:
            {
                if (source.Length < 32) return 0;
                for (int i = 0; i < pixels.Length; i++) pixels[i] = palette[source[i >> 1] >> (i & 1) * 4 & 15];
                return 32;
            }
            case GameBoyScreen.Record.Runs:
            {
                int filled = 0, used = 0;
                while (filled < pixels.Length)
                {
                    if (used >= source.Length) return 0;
                    int length = (source[used] >> 4) + 1;
                    if (length > pixels.Length - filled) return 0;
                    pixels.Slice(filled, length).Fill(palette[source[used] & 15]);
                    filled += length;
                    used++;
                }
                return used;
            }
            default:
            {
                if (source.Length < 40) return 0;
                for (int i = 0; i < pixels.Length; i++)
                {
                    int bit = i * 5, at = bit >> 3;
                    int word = source[at] | (at + 1 < 40 ? source[at + 1] << 8 : 0);
                    pixels[i] = (byte)(word >> (bit & 7) & 31);
                }
                return 40;
            }
        }
    }
}
