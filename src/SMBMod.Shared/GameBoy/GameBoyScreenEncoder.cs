using System.Numerics;
using Record = SMBMod.Shared.GameBoy.GameBoyScreen.Record;

namespace SMBMod.Shared.GameBoy;

/// <summary>
/// Turns a changing picture into chunks for <see cref="GameBoyScreenDecoder"/>. It keeps a copy of what the receiver
/// has, so each chunk carries the newest pixels of the tiles that differ, however few chunks may be sent. When a chunk
/// fills up, the next one goes on with the following tiles. Works without allocating.
/// </summary>
/// <remarks>Call <see cref="Encode"/>, send the chunk, and call <see cref="Commit"/> only if it was really sent.</remarks>
public sealed class GameBoyScreenEncoder
{
    /// <summary>Room for the largest header, palette and shift and one tile of any kind.</summary>
    public const int MinChunk = 3 + 16 + 3 + 41 + 8;

    private const int MaxShift = 16;
    private const int ShiftThreshold = 64;

    private byte[] _sent = new byte[GameBoyScreen.Pixels];
    private byte[] _work = new byte[GameBoyScreen.Pixels];
    private readonly byte[] _scratch = new byte[GameBoyScreen.Pixels];
    private readonly byte[] _records = new byte[GameBoyProtocol.MaxToClient];

    // Tiles of the working picture by content, to find copies. Entries can be stale and are checked when used.
    private readonly short[] _buckets = new short[512];
    private readonly short[] _nextTile = new short[GameBoyScreen.Tiles];

    private readonly byte[] _paletteIndex = new byte[32]; // display colour -> index + 1
    private readonly byte[] _palette = new byte[16];
    private int _paletteSize;

    private bool _key = true;
    private byte _sequence;
    private int _cursor;
    private int _passLeft = GameBoyScreen.Tiles;

    // the chunk waiting for Commit
    private bool _pending;
    private int _pendingCursor, _pendingPassLeft;

    // the record being extended
    private int _length;
    private int _recordAt;
    private Record _recordKind;
    private int _recordValue;

    public byte Session { get; private set; }

    /// <summary>Starts a new picture, for a new cartridge or a receiver that has nothing yet.</summary>
    public void Restart(byte session)
    {
        Session = session;
        Restart();
    }

    /// <summary>Makes the next chunk start the picture over.</summary>
    public void Restart()
    {
        _key = true;
        _pending = false;
        _cursor = 0;
        _passLeft = GameBoyScreen.Tiles;
        Array.Clear(_sent);
    }

    /// <summary>
    /// Writes a chunk that brings the receiver closer to <paramref name="picture"/>, which holds 128×128 display
    /// colours. Returns its length, or 0 when the receiver already has this picture.
    /// </summary>
    /// <param name="dest">At least <see cref="MinChunk"/> bytes; the chunk fills no more than this.</param>
    public int Encode(ReadOnlySpan<byte> picture, Span<byte> dest)
    {
        if (picture.Length != GameBoyScreen.Pixels) throw new ArgumentException("The picture must be 128x128 pixels.", nameof(picture));
        if (dest.Length < MinChunk) throw new ArgumentException("The chunk buffer is too small.", nameof(dest));
        _pending = false;
        if (!_key && picture.SequenceEqual(_sent)) return 0;

        _sent.CopyTo(_work, 0);
        (int dx, int dy, int rows) = _key ? default : FindShift(picture);
        bool shifted = dx != 0 || dy != 0;
        int fixedSize = 3 + (shifted ? 3 : 0);

        _paletteSize = 0;
        _paletteIndex.AsSpan().Clear();
        _length = 0;
        _recordAt = -1;
        IndexTiles();

        int covered = 0, skipped = _cursor;
        Span<byte> pixels = stackalloc byte[GameBoyScreen.TilePixels];
        for (; covered < GameBoyScreen.Tiles; covered++)
        {
            int tile = _cursor + covered & 255;
            if (GameBoyScreen.SameTile(_work, tile, picture, tile)) { skipped++; continue; }
            GameBoyScreen.LoadTile(picture, tile, pixels);
            int room = Math.Min(dest.Length, _records.Length) - fixedSize - _length - (skipped + GameBoyScreen.MaxRun - 1) / GameBoyScreen.MaxRun;
            if (!WriteTile(tile, picture, pixels, skipped, room)) break;
            skipped = 0;
            GameBoyScreen.StoreTile(_work, tile, pixels);
            IndexTile(tile);
        }

        // Even an unused palette has one entry.
        if (_paletteSize == 0) _palette[_paletteSize++] = 0;
        int passLeft = _passLeft - covered;
        dest[0] = Session;
        dest[1] = _sequence;
        dest[2] = (byte)((_key ? GameBoyScreen.KeyFlag : 0) | (shifted ? GameBoyScreen.ShiftFlag : 0)
            | (passLeft <= 0 ? GameBoyScreen.EndFlag : 0) | _paletteSize - 1 << 4);
        int at = 3;
        _palette.AsSpan(0, _paletteSize).CopyTo(dest[at..]);
        at += _paletteSize;
        if (shifted)
        {
            dest[at++] = (byte)dx;
            dest[at++] = (byte)dy;
            dest[at++] = (byte)rows;
        }
        _records.AsSpan(0, _length).CopyTo(dest[at..]);
        _pending = true;
        _pendingCursor = _cursor + covered & 255;
        _pendingPassLeft = passLeft <= 0 ? GameBoyScreen.Tiles : passLeft;
        return at + _length;
    }

    /// <summary>The last chunk is on its way: later ones build on it.</summary>
    public void Commit()
    {
        if (!_pending) return;
        _pending = false;
        _key = false;
        _sequence++;
        _cursor = _pendingCursor;
        _passLeft = _pendingPassLeft;
        (_sent, _work) = (_work, _sent);
    }

    /// <summary>
    /// Chunks that give a newcomer the whole of <paramref name="picture"/> and end just before the chunk numbered
    /// <paramref name="nextSequence"/>, so that the running stream continues from there.
    /// </summary>
    public static List<byte[]> Snapshot(ReadOnlySpan<byte> picture, byte session, byte nextSequence, int chunkSize = GameBoyProtocol.MaxToClient - 1)
    {
        var encoder = new GameBoyScreenEncoder();
        encoder.Restart(session);
        var chunks = new List<byte[]>();
        Span<byte> buffer = new byte[chunkSize];
        for (int length; (length = encoder.Encode(picture, buffer)) > 0; encoder.Commit()) chunks.Add(buffer[..length].ToArray());
        for (int i = 0; i < chunks.Count; i++) chunks[i][1] = (byte)(nextSequence - chunks.Count + i);
        return chunks;
    }

    // ---- tiles

    /// <summary>Writes the shortest record for a tile. False when it does not fit.</summary>
    private bool WriteTile(int tile, ReadOnlySpan<byte> picture, ReadOnlySpan<byte> pixels, int skipped, int room)
    {
        // Colours used, and the length as runs.
        uint used = 0;
        int runs = 0, run = 0, previous = -1;
        foreach (byte color in pixels)
        {
            used |= 1u << (color & 31);
            if (color == previous && run < 16) run++;
            else { runs++; run = 1; previous = color; }
        }
        int colors = BitOperations.PopCount(used);
        int added = 0;
        for (uint left = used; left != 0; left &= left - 1) if (_paletteIndex[BitOperations.TrailingZeroCount(left)] == 0) added++;
        bool indexed = _paletteSize + added <= 16;

        int source = colors == 1 && indexed ? -1 : FindCopy(tile, picture);
        Record kind;
        int size;
        if (source >= 0) (kind, size, added) = (Record.Copy, 1, 0);
        else if (!indexed) (kind, size, added) = (Record.Direct, 40, 0);
        else if (colors == 1) (kind, size) = (Record.Solid, 1);
        else
        {
            (kind, size) = colors switch { 2 => (Record.OneBit, 9), <= 4 => (Record.TwoBit, 18), _ => (Record.FourBit, 32) };
            if (runs < size) (kind, size) = (Record.Runs, runs);
        }
        if (size + 1 + Math.Max(1, added + _paletteSize) > room) return false;

        while (skipped > 0)
        {
            int count = Math.Min(skipped, GameBoyScreen.MaxRun);
            _records[_length++] = (byte)((int)Record.Skip << 5 | count - 1);
            skipped -= count;
            _recordAt = -1;
        }
        if (added > 0)
        {
            for (uint left = used; left != 0; left &= left - 1)
            {
                int color = BitOperations.TrailingZeroCount(left);
                if (_paletteIndex[color] != 0) continue;
                _palette[_paletteSize++] = (byte)color;
                _paletteIndex[color] = (byte)_paletteSize;
            }
        }

        int value = kind == Record.Solid ? _paletteIndex[pixels[0]] - 1 : kind == Record.Copy ? source : 0;
        int count2 = _recordAt >= 0 ? (_records[_recordAt] & 31) + 1 : 0;
        bool extends = count2 is > 0 and < GameBoyScreen.MaxRun && kind == _recordKind
            && (kind != Record.Solid || value == _recordValue) && (kind != Record.Copy || value == (_recordValue + count2 & 255));
        if (extends)
        {
            _records[_recordAt]++;
            if (kind is Record.Solid or Record.Copy) return true;
        }
        else
        {
            _recordAt = _length;
            _recordKind = kind;
            _recordValue = value;
            _records[_length++] = (byte)((int)kind << 5);
            if (kind is Record.Solid or Record.Copy)
            {
                _records[_length++] = (byte)value;
                return true;
            }
        }
        Pack(kind, used, pixels);
        return true;
    }

    private void Pack(Record kind, uint used, ReadOnlySpan<byte> pixels)
    {
        Span<byte> dest = _records.AsSpan(_length);
        switch (kind)
        {
            case Record.OneBit:
            {
                int zero = BitOperations.TrailingZeroCount(used), one = 31 - BitOperations.LeadingZeroCount(used);
                dest[0] = (byte)(_paletteIndex[zero] - 1 | _paletteIndex[one] - 1 << 4);
                for (int y = 0; y < 8; y++)
                {
                    int bits = 0;
                    for (int x = 0; x < 8; x++) if (pixels[y * 8 + x] == one) bits |= 1 << x;
                    dest[1 + y] = (byte)bits;
                }
                _length += 9;
                return;
            }
            case Record.TwoBit:
            {
                Span<byte> number = stackalloc byte[32];
                int n = 0;
                int indices = 0;
                for (uint left = used; left != 0; left &= left - 1)
                {
                    int color = BitOperations.TrailingZeroCount(left);
                    indices |= _paletteIndex[color] - 1 << n * 4;
                    number[color] = (byte)n++;
                }
                dest[0] = (byte)indices;
                dest[1] = (byte)(indices >> 8);
                for (int i = 0; i < 16; i++)
                    dest[2 + i] = (byte)(number[pixels[i * 4]] | number[pixels[i * 4 + 1]] << 2 | number[pixels[i * 4 + 2]] << 4 | number[pixels[i * 4 + 3]] << 6);
                _length += 18;
                return;
            }
            case Record.FourBit:
                for (int i = 0; i < 32; i++) dest[i] = (byte)(_paletteIndex[pixels[i * 2]] - 1 | _paletteIndex[pixels[i * 2 + 1]] - 1 << 4);
                _length += 32;
                return;
            case Record.Runs:
                for (int i = 0; i < pixels.Length;)
                {
                    byte color = pixels[i];
                    int start = i;
                    while (i < pixels.Length && pixels[i] == color && i - start < 16) i++;
                    _records[_length++] = (byte)(i - start - 1 << 4 | _paletteIndex[color] - 1);
                }
                return;
            default:
                dest[..40].Clear();
                for (int i = 0; i < pixels.Length; i++)
                {
                    int bit = i * 5, at = bit >> 3, word = (pixels[i] & 31) << (bit & 7);
                    dest[at] |= (byte)word;
                    if (word > 255) dest[at + 1] |= (byte)(word >> 8);
                }
                _length += 40;
                return;
        }
    }

    // ---- copies

    private void IndexTiles()
    {
        Array.Fill(_buckets, (short)-1);
        for (int tile = 0; tile < GameBoyScreen.Tiles; tile++) IndexTile(tile);
    }

    private void IndexTile(int tile)
    {
        // A tile already in another list stays reachable there only through this one's link, which is harmless.
        int bucket = Hash(_work, tile);
        if (_buckets[bucket] == tile) return;
        _nextTile[tile] = _buckets[bucket];
        _buckets[bucket] = (short)tile;
    }

    private int FindCopy(int tile, ReadOnlySpan<byte> picture)
    {
        // Going on with the tiles after the last copied one costs nothing.
        if (_recordAt >= 0 && _recordKind == Record.Copy)
        {
            int next = _recordValue + (_records[_recordAt] & 31) + 1 & 255;
            if (GameBoyScreen.SameTile(_work, next, picture, tile)) return next;
        }
        int at = _buckets[Hash(picture, tile)];
        // Relinked tiles can make the lists long or circular, so the search is short.
        for (int tries = 0; at >= 0 && tries < 6; tries++)
        {
            if (GameBoyScreen.SameTile(_work, at, picture, tile)) return at;
            at = _nextTile[at];
        }
        return -1;
    }

    private static int Hash(ReadOnlySpan<byte> picture, int tile)
    {
        int at = GameBoyScreen.TileOffset(tile);
        ulong hash = 0;
        for (int y = 0; y < GameBoyScreen.TileSize; y++)
            hash = (hash ^ BitConverter.ToUInt64(picture.Slice(at + y * GameBoyScreen.Size, 8))) * 0x9E3779B97F4A7C15UL + (hash >> 29);
        return (int)(hash >> 55);
    }

    // ---- scrolling

    /// <summary>
    /// Finds how a band of the picture moved since the last chunk, by comparing one line in every tile row, and applies
    /// the movement to the working picture.
    /// </summary>
    private (int Dx, int Dy, int Rows) FindShift(ReadOnlySpan<byte> picture)
    {
        const int Rows = GameBoyScreen.Columns, Size = GameBoyScreen.Size;
        Span<int> still = stackalloc int[Rows];
        int changed = 0;
        for (int row = 0; row < Rows; row++) changed += still[row] = Mismatches(picture, row, 0, 0);
        if (changed < ShiftThreshold) return default;

        int best = ShiftThreshold, bestDx = 0, bestDy = 0, first = 0, last = 0;
        for (int candidate = 0; candidate < MaxShift * 4; candidate++)
        {
            int distance = (candidate >> 2) + 1;
            (int dx, int dy) = (candidate & 3) switch { 0 => (distance, 0), 1 => (-distance, 0), 2 => (0, distance), _ => (0, -distance) };
            // The run of rows that gains most.
            int sum = 0, start = 0;
            for (int row = 0; row < Rows; row++)
            {
                int gain = still[row] - Mismatches(picture, row, dx, dy);
                if (sum <= 0) { sum = 0; start = row; }
                sum += gain;
                if (sum > best) (best, bestDx, bestDy, first, last) = (sum, dx, dy, start, row);
            }
        }
        if (bestDx == 0 && bestDy == 0) return default;

        int before = DifferentTiles(picture);
        GameBoyScreen.Shift(_work, bestDx, bestDy, first, last, _scratch);
        if (DifferentTiles(picture) < before) return (bestDx, bestDy, first << 4 | last);
        _sent.CopyTo(_work, 0);
        return default;

        int DifferentTiles(ReadOnlySpan<byte> now)
        {
            int count = 0;
            for (int tile = 0; tile < GameBoyScreen.Tiles; tile++) if (!GameBoyScreen.SameTile(_work, tile, now, tile)) count++;
            return count;
        }

        int Mismatches(ReadOnlySpan<byte> now, int row, int dx, int dy)
        {
            int y = row * GameBoyScreen.TileSize + 4;
            if ((uint)(y + dy) >= Size) return Size;
            int x0 = Math.Max(0, -dx), x1 = Math.Min(Size, Size - dx);
            ReadOnlySpan<byte> a = now.Slice(y * Size + x0, x1 - x0), b = _sent.AsSpan((y + dy) * Size + x0 + dx, x1 - x0);
            int count = Size - a.Length;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) count++;
            return count;
        }
    }
}

/// <summary>
/// The server's copy of one player's picture, so that somebody who starts watching later gets all of it at once.
/// </summary>
public sealed class GameBoyScreenRelay
{
    private readonly GameBoyScreenDecoder _decoder = new();

    /// <summary>The picture as watchers have it.</summary>
    public ReadOnlySpan<byte> Picture => _decoder.Picture;

    /// <summary>Takes a chunk from the player. True when it should be passed on to the watchers.</summary>
    public bool Accept(ReadOnlySpan<byte> chunk) => _decoder.Apply(chunk);

    /// <summary>
    /// The GameBoyScreenDelta payloads for a new watcher, to send before any further chunk. Empty while there is no
    /// complete picture; the watcher then picks the stream up at the next key chunk.
    /// </summary>
    public List<byte[]> Snapshot(byte slot)
    {
        if (!_decoder.InSync || _decoder.Rebuilding) return [];
        List<byte[]> chunks = GameBoyScreenEncoder.Snapshot(_decoder.Picture, _decoder.Session, (byte)(_decoder.Sequence + 1));
        for (int i = 0; i < chunks.Count; i++)
        {
            var payload = new byte[chunks[i].Length + 1];
            GameBoyProtocol.WriteScreenDelta(payload, slot, chunks[i]);
            chunks[i] = payload;
        }
        return chunks;
    }

    public void Reset() => _decoder.Reset();
}
