using System.Buffers.Binary;

namespace SMBMod.Pico8;

/// <summary>
/// Reads image cartridges (<c>.p8.png</c>). The 32 KiB cartridge is hidden in a 160x205 picture, two bits in
/// each of the alpha, red, green and blue channels of every pixel.
/// </summary>
public static class P8PngParser
{
    public const int Width = 160, Height = 205;
    public const int CodeStart = 0x4300, CodeEnd = 0x8000;
    private const int MaxCodeLength = 0x10000;

    private static ReadOnlySpan<byte> Signature => [0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10];

    public static bool IsPng(ReadOnlySpan<byte> file) => file.StartsWith(Signature);

    public static P8Cart Parse(string path, ReadOnlySpan<byte> file)
    {
        byte[] rgba = DecodePng(file, out int width, out int height);
        if (width != Width || height != Height) throw new P8CartException("not a cartridge: the image is not 160x205");
        byte[] data = ExtractRom(rgba);
        var cart = new P8Cart(path) { Version = data[CodeEnd], Label = ExtractLabel(rgba) };
        data.AsSpan(0, P8Cart.RomSize).CopyTo(cart.Rom);
        cart.Code = DecodeCode(data.AsSpan(CodeStart, CodeEnd - CodeStart));
        return cart;
    }

    /// <summary>Collects the low two bits of each channel into bytes: 0x8000 bytes of ROM, then the version.</summary>
    public static byte[] ExtractRom(ReadOnlySpan<byte> rgba)
    {
        var data = new byte[Width * Height];
        for (int i = 0; i < data.Length; i++)
        {
            int p = i * 4;
            data[i] = (byte)((rgba[p + 3] & 3) << 6 | (rgba[p] & 3) << 4 | (rgba[p + 1] & 3) << 2 | rgba[p + 2] & 3);
        }
        return data;
    }

    private static byte[] ExtractLabel(ReadOnlySpan<byte> rgba)
    {
        // The label picture sits at (16, 24). Its colours differ from the palette by at most the hidden bits.
        var label = new byte[128 * 128];
        int lastKey = -1;
        byte lastColor = 0;
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                int p = ((y + 24) * Width + x + 16) * 4;
                int r = rgba[p] & 0xfc, g = rgba[p + 1] & 0xfc, b = rgba[p + 2] & 0xfc;
                int key = r << 16 | g << 8 | b;
                if (key != lastKey)
                {
                    lastKey = key;
                    int best = int.MaxValue, index = 0;
                    for (int c = 0; c < 32; c++)
                    {
                        int rgb = P8Renderer.PaletteRgb[c];
                        int dr = (rgb >> 16 & 0xfc) - r, dg = (rgb >> 8 & 0xfc) - g, db = (rgb & 0xfc) - b;
                        int distance = dr * dr + dg * dg + db * db;
                        if (distance < best) { best = distance; index = c; }
                    }
                    lastColor = (byte)(index < 16 ? index : 128 + index - 16);
                }
                label[y * 128 + x] = lastColor;
            }
        return label;
    }

    // ---- code compression

    /// <summary>Decodes the code area: the current <c>\0pxa</c> format, the older <c>:c:\0</c> one, or plain text.</summary>
    public static byte[] DecodeCode(ReadOnlySpan<byte> area)
    {
        byte[] code;
        if (area.StartsWith("\0pxa"u8)) code = DecodePxa(area);
        else if (area.StartsWith(":c:\0"u8)) code = DecodeLegacy(area);
        else
        {
            int end = area.IndexOf((byte)0);
            code = (end < 0 ? area : area[..end]).ToArray();
        }
        return code;
    }

    private static byte[] DecodePxa(ReadOnlySpan<byte> area)
    {
        int length = BinaryPrimitives.ReadUInt16BigEndian(area[4..]);
        int end = Math.Min(area.Length, Math.Max(8, (int)BinaryPrimitives.ReadUInt16BigEndian(area[6..])));
        var output = new byte[length];
        Span<byte> order = stackalloc byte[256];
        for (int i = 0; i < 256; i++) order[i] = (byte)i;
        int bit = 8 * 8, limit = end * 8, at = 0;

        while (at < length && bit < limit)
        {
            if (Read(area, ref bit, 1) != 0)
            {
                int extra = 0;
                while (extra < 4 && Read(area, ref bit, 1) != 0) extra++;
                int index = Read(area, ref bit, 4 + extra) + (((1 << extra) - 1) << 4);
                if (index > 255) throw new P8CartException("the code is damaged");
                byte c = order[index];
                order[..index].CopyTo(order[1..]);
                order[0] = c;
                output[at++] = c;
                continue;
            }
            int offsetBits = Read(area, ref bit, 1) == 0 ? 15 : Read(area, ref bit, 1) == 0 ? 10 : 5;
            int offset = Read(area, ref bit, offsetBits) + 1;
            if (offsetBits == 10 && offset == 1)
            {
                // A run of uncompressed bytes that ends with a zero.
                for (;;)
                {
                    int raw = Read(area, ref bit, 8);
                    if (raw == 0 || at >= length) break;
                    output[at++] = (byte)raw;
                }
                continue;
            }
            int count = 3, part;
            do { part = Read(area, ref bit, 3); count += part; } while (part == 7 && bit < limit);
            if (offset > at) throw new P8CartException("the code is damaged");
            for (int i = 0; i < count && at < length; i++, at++) output[at] = output[at - offset];
        }
        return at == length ? output : output.AsSpan(0, at).ToArray();
    }

    private static int Read(ReadOnlySpan<byte> data, ref int bit, int count)
    {
        int value = 0;
        for (int i = 0; i < count; i++, bit++)
            if (bit >> 3 < data.Length) value |= (data[bit >> 3] >> (bit & 7) & 1) << i;
        return value;
    }

    private static ReadOnlySpan<byte> LegacyCharacters => "\n 0123456789abcdefghijklmnopqrstuvwxyz!#%(){}[]<>+=/*:;.,~_"u8;

    private static byte[] DecodeLegacy(ReadOnlySpan<byte> area)
    {
        int length = Math.Min(MaxCodeLength, (int)BinaryPrimitives.ReadUInt16BigEndian(area[4..]));
        var output = new byte[length];
        int at = 0;
        for (int i = 8; i < area.Length && at < length;)
        {
            int b = area[i++];
            if (b == 0)
            {
                if (i >= area.Length) break;
                output[at++] = area[i++];
            }
            else if (b < 0x3c) output[at++] = LegacyCharacters[b - 1];
            else
            {
                if (i >= area.Length) break;
                int second = area[i++];
                int offset = (b - 0x3c) * 16 + (second & 15), count = (second >> 4) + 2;
                if (offset == 0 || offset > at) throw new P8CartException("the code is damaged");
                for (int k = 0; k < count && at < length; k++, at++) output[at] = output[at - offset];
            }
        }
        return at == length ? output : output.AsSpan(0, at).ToArray();
    }

    // ---- PNG

    /// <summary>Decodes a non-interlaced 8-bit PNG to RGBA.</summary>
    public static byte[] DecodePng(ReadOnlySpan<byte> file, out int width, out int height)
    {
        if (!IsPng(file)) throw new P8CartException("not a PNG image");
        width = height = 0;
        int colorType = -1;
        ReadOnlySpan<byte> palette = default, transparency = default;
        var data = new List<byte[]>();
        int dataLength = 0;
        for (int at = 8; at + 12 <= file.Length;)
        {
            uint size = BinaryPrimitives.ReadUInt32BigEndian(file[at..]);
            if (size > (uint)(file.Length - at - 12)) throw new P8CartException("the PNG file ends too early");
            var type = file.Slice(at + 4, 4);
            var body = file.Slice(at + 8, (int)size);
            at += 12 + (int)size;
            if (type.SequenceEqual("IHDR"u8))
            {
                if (size < 13) throw new P8CartException("the PNG header is damaged");
                uint w = BinaryPrimitives.ReadUInt32BigEndian(body), h = BinaryPrimitives.ReadUInt32BigEndian(body[4..]);
                if (w is 0 or > 1024 || h is 0 or > 1024) throw new P8CartException("not a cartridge: the image is not 160x205");
                if (body[8] != 8 || body[12] != 0 || body[9] is not (0 or 2 or 3 or 4 or 6))
                    throw new P8CartException("this kind of PNG is not supported");
                (width, height, colorType) = ((int)w, (int)h, body[9]);
            }
            else if (type.SequenceEqual("PLTE"u8)) palette = body;
            else if (type.SequenceEqual("tRNS"u8)) transparency = body;
            else if (type.SequenceEqual("IDAT"u8)) { data.Add(body.ToArray()); dataLength += body.Length; }
            else if (type.SequenceEqual("IEND"u8)) break;
        }
        if (colorType < 0 || dataLength == 0) throw new P8CartException("the PNG file has no picture");

        byte[] packed = data[0];
        if (data.Count > 1)
        {
            packed = new byte[dataLength];
            int to = 0;
            foreach (byte[] part in data) { part.CopyTo(packed, to); to += part.Length; }
        }
        int channels = colorType switch { 0 or 3 => 1, 4 => 2, 2 => 3, _ => 4 };
        int stride = width * channels;
        byte[] raw = P8Inflate.DecodeZlib(packed, (stride + 1) * height);
        Unfilter(raw, stride, height, channels);

        var rgba = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
        {
            var row = raw.AsSpan(y * (stride + 1) + 1, stride);
            var dest = rgba.AsSpan(y * width * 4, width * 4);
            for (int x = 0; x < width; x++)
            {
                int s = x * channels, d = x * 4;
                switch (colorType)
                {
                    case 6: row.Slice(s, 4).CopyTo(dest[d..]); break;
                    case 2: row.Slice(s, 3).CopyTo(dest[d..]); dest[d + 3] = 255; break;
                    case 3:
                        int index = row[s];
                        if (index * 3 + 2 < palette.Length) palette.Slice(index * 3, 3).CopyTo(dest[d..]);
                        dest[d + 3] = index < transparency.Length ? transparency[index] : (byte)255;
                        break;
                    default:
                        dest[d] = dest[d + 1] = dest[d + 2] = row[s];
                        dest[d + 3] = colorType == 4 ? row[s + 1] : (byte)255;
                        break;
                }
            }
        }
        return rgba;
    }

    private static void Unfilter(byte[] raw, int stride, int height, int step)
    {
        int line = stride + 1;
        for (int y = 0; y < height; y++)
        {
            int start = y * line;
            int filter = raw[start];
            if (filter > 4) throw new P8CartException("the PNG picture is damaged");
            for (int i = 1; i <= stride && filter != 0; i++)
            {
                int at = start + i;
                int left = i > step ? raw[at - step] : 0;
                int up = y > 0 ? raw[at - line] : 0;
                int corner = i > step && y > 0 ? raw[at - line - step] : 0;
                raw[at] += (byte)(filter switch
                {
                    1 => left,
                    2 => up,
                    3 => (left + up) >> 1,
                    _ => Paeth(left, up, corner),
                });
            }
        }
    }

    private static int Paeth(int a, int b, int c)
    {
        int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
    }
}
