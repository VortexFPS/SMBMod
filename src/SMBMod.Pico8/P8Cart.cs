namespace SMBMod.Pico8;

/// <summary>A cartridge that could not be read, with a message fit to show on the console's screen.</summary>
public sealed class P8CartException(string message, int line = 0)
    : Exception(line > 0 ? "line " + line.ToString(System.Globalization.CultureInfo.InvariantCulture) + ": " + message : message)
{
    public int Line { get; } = line;
}

/// <summary>Where the console finds cartridges. Paths are relative to the cartridge folder and use '/'.</summary>
public interface IP8CartSource
{
    /// <summary>Paths of every cartridge (<c>.p8</c> or <c>.p8.png</c>), in any order.</summary>
    IReadOnlyList<string> ListCarts();

    /// <summary>A file's bytes, or null when it does not exist. Also asked for <c>#include</c> files.</summary>
    byte[]? ReadFile(string path);
}

/// <summary>Keeps cartdata() and cstore() contents between sessions. Keys use only [a-z0-9_-./ ].</summary>
public interface IP8Storage
{
    byte[]? Load(string key);
    void Save(string key, ReadOnlySpan<byte> data);
}

/// <summary>Storage for a session that keeps nothing on disk.</summary>
public sealed class P8MemoryStorage : IP8Storage
{
    private readonly Dictionary<string, byte[]> _items = new(StringComparer.Ordinal);
    public byte[]? Load(string key) => _items.TryGetValue(key, out var data) ? data : null;
    public void Save(string key, ReadOnlySpan<byte> data) => _items[key] = data.ToArray();
}

/// <summary>A decoded cartridge: P8SCII source code, the 0x4300-byte asset ROM and the optional label picture.</summary>
public sealed class P8Cart
{
    public const int RomSize = 0x4300;

    public P8Cart(string path) => Path = path;

    /// <summary>Path relative to the cartridge folder, as <see cref="IP8CartSource"/> lists it.</summary>
    public string Path { get; }

    /// <summary>Lua source in P8SCII with every #include expanded.</summary>
    public byte[] Code { get; set; } = [];

    /// <summary>The bytes that appear at 0x0000-0x42ff when the cartridge starts.</summary>
    public byte[] Rom { get; } = CreateBlankRom();

    /// <summary>128x128 display colours (bit 7 selects the second palette), or null without a label.</summary>
    public byte[]? Label { get; set; }

    public int Version { get; set; }

    /// <summary>File name without folder and extension.</summary>
    public string Name => BaseName(Path);

    /// <summary>The first two comment lines, which PICO-8 treats as title and author.</summary>
    public string Title => HeaderComment(0);
    public string Author => HeaderComment(1);

    private string HeaderComment(int wanted)
    {
        ReadOnlySpan<byte> rest = Code;
        for (int i = 0; ; i++)
        {
            int end = rest.IndexOf((byte)'\n');
            var line = end < 0 ? rest : rest[..end];
            if (!line.StartsWith("--"u8) || line.StartsWith("--[["u8)) return "";
            if (i == wanted) return P8Charset.ToString(line[2..].Trim((byte)' ')).Trim();
            if (end < 0) return "";
            rest = rest[(end + 1)..];
        }
    }

    public static byte[] CreateBlankRom()
    {
        var rom = new byte[RomSize];
        for (int i = 0; i < 256; i++) rom[P8Memory.Music + i] = (byte)(0x41 + (i & 3));
        for (int i = 0; i < 64; i++) rom[P8Memory.Sfx + i * 68 + 65] = (byte)(i == 0 ? 1 : 16);
        return rom;
    }

    public static bool IsCartPath(string path) =>
        path.EndsWith(".p8", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".p8.png", StringComparison.OrdinalIgnoreCase);

    public static string StripExtension(string path)
    {
        foreach (string ext in s_extensions)
            if (path.Length > ext.Length && path.EndsWith(ext, StringComparison.OrdinalIgnoreCase)) return path[..^ext.Length];
        return path;
    }
    private static readonly string[] s_extensions = [".p8.png", ".png", ".p8", ".txt"];

    public static string BaseName(string path) => StripExtension(path[(path.LastIndexOf('/') + 1)..]);

    public static string FolderOf(string path)
    {
        int slash = path.LastIndexOf('/');
        return slash < 0 ? "" : path[..slash];
    }

    /// <summary>Decodes a <c>.p8</c> or <c>.p8.png</c> file.</summary>
    public static P8Cart Parse(string path, ReadOnlySpan<byte> file, IP8CartSource? includes = null) =>
        P8PngParser.IsPng(file) ? P8PngParser.Parse(path, file) : P8CartParser.Parse(path, file, includes);
}
