using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using SMBMod.Pico8;
using Xunit;
using Xunit.Abstractions;

namespace SMBMod.Tests.Pico8;

internal static class TestPaths
{
    public static readonly string Root = FindRoot();
    public static readonly string Games = Path.Combine(Root, "assets", "gameboy", "data", "p8");
    public static readonly string References = Path.Combine(Root, "tests", "SMBMod.Tests", "Pico8", "carts");

    /// <summary>The cartridges in the repository, by name.</summary>
    public static readonly string[] BundledCarts = ["conformance", "devkit-input", "elephant", "frog", "starfall"];

    /// <summary>Where scripts/download-packs puts the cartridges that the repository may not hold.</summary>
    public static readonly string OptionalCarts = Environment.GetEnvironmentVariable("SMBMOD_CARTS_DIR") is { Length: > 0 } set
        ? set
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "XonData", "mods", "smbmod", "carts");

    /// <summary>
    /// The folder with a cartridge. Null when it is an optional one that this computer does not have, and the test has
    /// nothing to do; a bundled one must be there.
    /// </summary>
    public static string? FolderOf(string cart, ITestOutputHelper output)
    {
        string file = cart + ".p8";
        if (BundledCarts.Contains(cart) || File.Exists(Path.Combine(Games, file))) return Games;
        if (File.Exists(Path.Combine(OptionalCarts, file))) return OptionalCarts;
        output.WriteLine($"NOT RUN: no {file} in {OptionalCarts}; scripts/download-packs --optional-carts gets it");
        return null;
    }

    private static string FindRoot()
    {
        for (DirectoryInfo? d = new(AppContext.BaseDirectory); d != null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, "SMBMod.slnx"))) return d.FullName;
        throw new DirectoryNotFoundException("SMBMod.slnx is not above the test folder");
    }
}

internal sealed class FolderCarts(string root) : IP8CartSource
{
    public IReadOnlyList<string> ListCarts() =>
        [.. Directory.GetFiles(root, "*", SearchOption.AllDirectories).Select(p => Path.GetRelativePath(root, p).Replace('\\', '/'))];

    public byte[]? ReadFile(string path)
    {
        string full = Path.Combine(root, path);
        return File.Exists(full) ? File.ReadAllBytes(full) : null;
    }
}

internal sealed class MemoryCarts : IP8CartSource
{
    private readonly Dictionary<string, byte[]> _files = [];

    public MemoryCarts Add(string path, byte[] file)
    {
        _files[path] = file;
        return this;
    }

    public MemoryCarts Add(string path, string code) =>
        Add(path, Encoding.UTF8.GetBytes("pico-8 cartridge // http://www.pico-8.com\nversion 42\n__lua__\n" + code + "\n"));

    public IReadOnlyList<string> ListCarts() => [.. _files.Keys];
    public byte[]? ReadFile(string path) => _files.GetValueOrDefault(path);
}

/// <summary>A console with everything it printed to its log.</summary>
internal sealed class Bench
{
    public readonly P8Console Console;
    public readonly List<string> Log = [];
    public readonly P8MemoryStorage Storage;

    public Bench(IP8CartSource carts, string? cart = null, P8MemoryStorage? storage = null)
    {
        var library = new P8CartLibrary(carts);
        library.Refresh();
        Storage = storage ?? new P8MemoryStorage();
        Console = new P8Console(library, Storage) { Seed = 1, Log = Log.Add };
        if (cart != null) Console.Load(cart);
    }

    /// <summary>Runs until this many frames are finished, or the cartridge ends.</summary>
    public Bench Frames(int count)
    {
        for (int steps = 0; count > 0; steps++)
        {
            Assert.True(steps < 100_000, "the cartridge never finishes a frame");
            if (Console.Step()) count--;
            if (Console.State is P8State.Failed or P8State.Stopped or P8State.Off) break;
        }
        return this;
    }

    /// <summary>Runs Lua code as a cartridge and returns what it logged. Any error in it fails the test.</summary>
    public static List<string> Run(string code, int frames = 2)
    {
        var bench = new Bench(new MemoryCarts().Add("test.p8", code), "test.p8").Frames(frames);
        Assert.Equal("", bench.Console.Error);
        return bench.Log;
    }

    /// <summary>What each expression gives, as tostr() shows it.</summary>
    public static string Eval(string expression) => string.Join("|", Run($"for v in all(pack({expression})) do printh(tostr(v)) end"));

    /// <summary>Runs code that must fail, and returns the message.</summary>
    public static string Error(string code)
    {
        var bench = new Bench(new MemoryCarts().Add("test.p8", code), "test.p8").Frames(3);
        Assert.Equal(P8State.Failed, bench.Console.State);
        return bench.Console.Error;
    }
}

/// <summary>Makes .p8.png cartridges, since the repository holds none.</summary>
internal static class PngCart
{
    public static byte[] Create(byte[] rom, byte[] codeArea, int version = 42)
    {
        var data = new byte[P8PngParser.Width * P8PngParser.Height];
        rom.CopyTo(data, 0);
        codeArea.CopyTo(data, P8PngParser.CodeStart);
        data[0x8000] = (byte)version;
        var rgba = new byte[data.Length * 4];
        for (int i = 0; i < data.Length; i++)
        {
            // The picture itself must not matter, only the two lowest bits of each channel.
            int noise = i * 37 & 0xfc;
            rgba[i * 4] = (byte)(noise | data[i] >> 4 & 3);
            rgba[i * 4 + 1] = (byte)(noise | data[i] >> 2 & 3);
            rgba[i * 4 + 2] = (byte)(noise | data[i] & 3);
            rgba[i * 4 + 3] = (byte)(0xfc | data[i] >> 6 & 3);
        }
        return EncodePng(rgba, P8PngParser.Width, P8PngParser.Height);
    }

    /// <summary>An RGBA PNG that uses all five row filters.</summary>
    public static byte[] EncodePng(byte[] rgba, int width, int height)
    {
        int stride = width * 4;
        var raw = new MemoryStream();
        for (int y = 0; y < height; y++)
        {
            int filter = y % 5;
            raw.WriteByte((byte)filter);
            for (int x = 0; x < stride; x++)
            {
                int left = x >= 4 ? rgba[y * stride + x - 4] : 0, up = y > 0 ? rgba[(y - 1) * stride + x] : 0;
                int corner = x >= 4 && y > 0 ? rgba[(y - 1) * stride + x - 4] : 0;
                int guess = filter switch { 1 => left, 2 => up, 3 => (left + up) / 2, 4 => Paeth(left, up, corner), _ => 0 };
                raw.WriteByte((byte)(rgba[y * stride + x] - guess));
            }
        }
        var packed = new MemoryStream();
        using (var z = new ZLibStream(packed, CompressionLevel.Optimal, true)) z.Write(raw.ToArray());

        var png = new MemoryStream();
        png.Write([0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10]);
        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        (header[8], header[9]) = (8, 6);
        Chunk(png, "IHDR", header);
        byte[] body = packed.ToArray();
        Chunk(png, "IDAT", body[..(body.Length / 2)]);
        Chunk(png, "IDAT", body[(body.Length / 2)..]);
        Chunk(png, "IEND", []);
        return png.ToArray();
    }

    private static int Paeth(int a, int b, int c)
    {
        int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
    }

    private static void Chunk(Stream png, string type, byte[] data)
    {
        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        png.Write(number);
        byte[] body = [.. Encoding.ASCII.GetBytes(type), .. data];
        png.Write(body);
        uint crc = 0xffffffff;
        foreach (byte b in body)
        {
            crc ^= b;
            for (int i = 0; i < 8; i++) crc = (crc & 1) != 0 ? crc >> 1 ^ 0xedb88320 : crc >> 1;
        }
        BinaryPrimitives.WriteUInt32BigEndian(number, ~crc);
        png.Write(number);
    }

    /// <summary>The compression of current PICO-8 versions: bits, lowest first, of literals and copies.</summary>
    public static byte[] CompressPxa(byte[] code)
    {
        var bits = new List<bool>();
        var order = Enumerable.Range(0, 256).Select(i => (byte)i).ToList();
        for (int i = 0; i < code.Length;)
        {
            (int offset, int length) = LongestCopy(code, i);
            if (length >= 3)
            {
                bits.Add(false);
                int width = offset <= 32 ? 5 : offset <= 1024 ? 10 : 15;
                bits.Add(width < 15);
                if (width < 15) bits.Add(width == 5);
                Number(offset - 1, width);
                int rest = length - 3;
                for (; rest >= 7; rest -= 7) Number(7, 3);
                Number(rest, 3);
                i += length;
                continue;
            }
            bits.Add(true);
            int index = order.IndexOf(code[i]), size = 4;
            while (index >= (1 << size + 1) - 16)
            {
                bits.Add(true);
                size++;
            }
            bits.Add(false);
            Number(index - ((1 << size) - 16), size);
            order.RemoveAt(index);
            order.Insert(0, code[i++]);
        }
        var packed = new byte[8 + (bits.Count + 7) / 8];
        packed[1] = (byte)'p';
        packed[2] = (byte)'x';
        packed[3] = (byte)'a';
        BinaryPrimitives.WriteUInt16BigEndian(packed.AsSpan(4), (ushort)code.Length);
        BinaryPrimitives.WriteUInt16BigEndian(packed.AsSpan(6), (ushort)packed.Length);
        for (int i = 0; i < bits.Count; i++) if (bits[i]) packed[8 + i / 8] |= (byte)(1 << i % 8);
        return packed;

        void Number(int value, int count)
        {
            for (int b = 0; b < count; b++) bits.Add((value >> b & 1) != 0);
        }
    }

    private static (int Offset, int Length) LongestCopy(byte[] code, int at)
    {
        int offset = 0, longest = 0;
        for (int from = Math.Max(0, at - 32768); from < at; from++)
        {
            int length = 0;
            while (at + length < code.Length && code[from + length] == code[at + length]) length++;
            if (length > longest) (offset, longest) = (at - from, length);
        }
        return (offset, longest);
    }

    /// <summary>The compression of PICO-8 before 0.2.0, without copies.</summary>
    public static byte[] CompressOld(byte[] code)
    {
        const string Common = "\n 0123456789abcdefghijklmnopqrstuvwxyz!#%(){}[]<>+=/*:;.,~_";
        var packed = new List<byte> { (byte)':', (byte)'c', (byte)':', 0, (byte)(code.Length >> 8), (byte)code.Length, 0, 0 };
        foreach (byte c in code)
        {
            int index = Common.IndexOf((char)c);
            if (index >= 0) packed.Add((byte)(index + 1));
            else packed.AddRange([0, c]);
        }
        return [.. packed];
    }
}
