namespace SMBMod.Pico8;

/// <summary>
/// A small managed DEFLATE decoder (RFC 1950 and 1951). The mod sandbox has no native zlib, and cartridge
/// images are at most a few hundred kilobytes, so this trades table size for simplicity.
/// </summary>
public static class P8Inflate
{
    private static ReadOnlySpan<ushort> LengthBase => [3, 4, 5, 6, 7, 8, 9, 10, 11, 13, 15, 17, 19, 23, 27, 31, 35, 43, 51, 59, 67, 83, 99, 115, 131, 163, 195, 227, 258];
    private static ReadOnlySpan<byte> LengthExtra => [0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5, 0];
    private static ReadOnlySpan<ushort> DistanceBase => [1, 2, 3, 4, 5, 7, 9, 13, 17, 25, 33, 49, 65, 97, 129, 193, 257, 385, 513, 769, 1025, 1537, 2049, 3073, 4097, 6145, 8193, 12289, 16385, 24577];
    private static ReadOnlySpan<byte> DistanceExtra => [0, 0, 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11, 12, 12, 13, 13];
    private static ReadOnlySpan<byte> CodeLengthOrder => [16, 17, 18, 0, 8, 7, 9, 6, 10, 5, 11, 4, 12, 3, 13, 2, 14, 1, 15];

    /// <summary>Canonical Huffman code with a direct table for short codes and a counted walk for the rest.</summary>
    private sealed class Huffman
    {
        private const int FastBits = 9;
        private readonly ushort[] _count = new ushort[16];
        private readonly ushort[] _symbol = new ushort[288];
        private readonly ushort[] _fast = new ushort[1 << FastBits]; // symbol << 4 | length, 0 = not here

        public void Build(ReadOnlySpan<byte> lengths)
        {
            Array.Clear(_count);
            Array.Clear(_fast);
            foreach (byte l in lengths) _count[l]++;
            _count[0] = 0;
            int left = 1;
            for (int l = 1; l < 16; l++)
            {
                left = (left << 1) - _count[l];
                if (left < 0) throw new P8CartException("the image data is damaged");
            }
            Span<ushort> offset = stackalloc ushort[16];
            Span<int> code = stackalloc int[16];
            for (int l = 1; l < 16; l++)
            {
                offset[l] = (ushort)(offset[l - 1] + _count[l - 1]);
                code[l] = (code[l - 1] + _count[l - 1]) << 1;
            }
            for (int s = 0; s < lengths.Length; s++)
            {
                int l = lengths[s];
                if (l == 0) continue;
                _symbol[offset[l]++] = (ushort)s;
                int c = code[l]++;
                if (l > FastBits) continue;
                int reversed = 0;
                for (int b = 0; b < l; b++) reversed |= (c >> b & 1) << (l - 1 - b);
                for (int fill = reversed; fill < 1 << FastBits; fill += 1 << l) _fast[fill] = (ushort)(s << 4 | l);
            }
        }

        public int Decode(ref BitReader bits)
        {
            int entry = _fast[bits.Peek(FastBits)];
            if (entry != 0) { bits.Skip(entry & 15); return entry >> 4; }
            int code = 0, first = 0, index = 0;
            for (int l = 1; l < 16; l++)
            {
                code |= bits.Read(1);
                int count = _count[l];
                if (code - count < first) return _symbol[index + (code - first)];
                index += count;
                first = (first + count) << 1;
                code <<= 1;
            }
            throw new P8CartException("the image data is damaged");
        }
    }

    private ref struct BitReader(ReadOnlySpan<byte> data)
    {
        private readonly ReadOnlySpan<byte> _data = data;
        private int _at;
        private ulong _bits;
        private int _held;

        private void Fill()
        {
            while (_held <= 48)
            {
                if (_at < _data.Length) _bits |= (ulong)_data[_at] << _held;
                else if (_at > _data.Length + 16) throw new P8CartException("the image data ends too early");
                _at++;
                _held += 8;
            }
        }

        public int Peek(int count)
        {
            if (_held < count) Fill();
            return (int)(_bits & ((1UL << count) - 1));
        }

        public void Skip(int count) { _bits >>= count; _held -= count; }

        public int Read(int count)
        {
            if (count == 0) return 0;
            int value = Peek(count);
            Skip(count);
            return value;
        }

        public void AlignToByte() => Skip(_held & 7);
    }

    /// <summary>Decodes a zlib stream into exactly <paramref name="size"/> bytes.</summary>
    public static byte[] DecodeZlib(ReadOnlySpan<byte> data, int size)
    {
        if (data.Length < 2 || (data[0] & 15) != 8 || (data[0] << 8 | data[1]) % 31 != 0 || (data[1] & 32) != 0)
            throw new P8CartException("the image data is not zlib");
        var output = new byte[size];
        int written = Decode(data[2..], output);
        if (written != size) throw new P8CartException("the image data ends too early");
        return output;
    }

    /// <summary>Decodes raw DEFLATE data and returns the number of bytes written. Extra output is an error.</summary>
    public static int Decode(ReadOnlySpan<byte> data, Span<byte> output)
    {
        var bits = new BitReader(data);
        var literals = new Huffman();
        var distances = new Huffman();
        Span<byte> lengths = stackalloc byte[320];
        int at = 0;
        bool last;
        do
        {
            last = bits.Read(1) != 0;
            switch (bits.Read(2))
            {
                case 0:
                {
                    bits.AlignToByte();
                    int count = bits.Read(16), check = bits.Read(16);
                    if ((count ^ 0xffff) != check || at + count > output.Length) throw new P8CartException("the image data is damaged");
                    for (int i = 0; i < count; i++) output[at++] = (byte)bits.Read(8);
                    continue;
                }
                case 1:
                    lengths[..144].Fill(8);
                    lengths[144..256].Fill(9);
                    lengths[256..280].Fill(7);
                    lengths[280..288].Fill(8);
                    literals.Build(lengths[..288]);
                    lengths[..30].Fill(5);
                    distances.Build(lengths[..30]);
                    break;
                case 2:
                    ReadDynamicCodes(ref bits, literals, distances, lengths);
                    break;
                default:
                    throw new P8CartException("the image data is damaged");
            }
            for (;;)
            {
                int symbol = literals.Decode(ref bits);
                if (symbol < 256)
                {
                    if (at >= output.Length) throw new P8CartException("the image data is too long");
                    output[at++] = (byte)symbol;
                    continue;
                }
                if (symbol == 256) break;
                symbol -= 257;
                if (symbol >= 29) throw new P8CartException("the image data is damaged");
                int length = LengthBase[symbol] + bits.Read(LengthExtra[symbol]);
                int code = distances.Decode(ref bits);
                if (code >= 30) throw new P8CartException("the image data is damaged");
                int distance = DistanceBase[code] + bits.Read(DistanceExtra[code]);
                if (distance > at || at + length > output.Length) throw new P8CartException("the image data is damaged");
                for (int i = 0; i < length; i++, at++) output[at] = output[at - distance];
            }
        } while (!last);
        return at;
    }

    private static void ReadDynamicCodes(ref BitReader bits, Huffman literals, Huffman distances, scoped Span<byte> lengths)
    {
        int literalCount = bits.Read(5) + 257, distanceCount = bits.Read(5) + 1, codeCount = bits.Read(4) + 4;
        if (literalCount > 286 || distanceCount > 30) throw new P8CartException("the image data is damaged");
        lengths[..19].Clear();
        for (int i = 0; i < codeCount; i++) lengths[CodeLengthOrder[i]] = (byte)bits.Read(3);
        literals.Build(lengths[..19]);
        int at = 0, total = literalCount + distanceCount;
        while (at < total)
        {
            int symbol = literals.Decode(ref bits);
            if (symbol < 16) { lengths[at++] = (byte)symbol; continue; }
            byte value = 0;
            int repeat;
            if (symbol == 16)
            {
                if (at == 0) throw new P8CartException("the image data is damaged");
                value = lengths[at - 1];
                repeat = 3 + bits.Read(2);
            }
            else repeat = symbol == 17 ? 3 + bits.Read(3) : 11 + bits.Read(7);
            if (at + repeat > total) throw new P8CartException("the image data is damaged");
            lengths.Slice(at, repeat).Fill(value);
            at += repeat;
        }
        // Both codes are built from copies of the shared scratch lengths.
        distances.Build(lengths.Slice(literalCount, distanceCount));
        literals.Build(lengths[..literalCount]);
    }
}
