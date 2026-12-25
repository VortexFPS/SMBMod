using System.Text;

namespace SMBMod.Pico8;

/// <summary>
/// P8SCII, PICO-8's 8-bit character set. Text cartridges are UTF-8 and spell characters 16-31, 127 and
/// 128-255 as Unicode symbols; everything inside the console is one byte per character.
/// </summary>
public static class P8Charset
{
    private const string Low = "▮■□⁙⁘‖◀▶「」¥•、。゛゜";
    private const string High =
        "█▒🐱⬇░✽●♥☉웃⌂⬅😐♪🅾◆…➡★⧗⬆ˇ∧❎▤▥" +
        "あいうえおかきくけこさしすせそたちつてとなにぬねのはひふへほまみむめもやゆよらりるれろわをんっゃゅょ" +
        "アイウエオカキクケコサシスセソタチツテトナニヌネノハヒフヘホマミムメモヤユヨラリルレロワヲンッャュョ◜◝";
    private const int VariationSelector = 0xfe0f;

    private static readonly int[] s_toUnicode = BuildToUnicode();
    private static readonly Dictionary<int, byte> s_fromUnicode = BuildFromUnicode();

    private static int[] BuildToUnicode()
    {
        var map = new int[256];
        for (int i = 0; i < 128; i++) map[i] = i;
        int code = 16;
        foreach (Rune r in Low.EnumerateRunes()) map[code++] = r.Value;
        map[127] = '○';
        code = 128;
        foreach (Rune r in High.EnumerateRunes()) map[code++] = r.Value;
        return map;
    }

    private static Dictionary<int, byte> BuildFromUnicode()
    {
        var map = new Dictionary<int, byte>(160);
        for (int i = 16; i < 256; i++)
            if (s_toUnicode[i] >= 128) map[s_toUnicode[i]] = (byte)i;
        return map;
    }

    /// <summary>Converts cartridge file bytes to P8SCII. Bytes that are not valid UTF-8 are taken as P8SCII already.</summary>
    public static byte[] FromFile(ReadOnlySpan<byte> file)
    {
        if (file.Length >= 3 && file[0] == 0xef && file[1] == 0xbb && file[2] == 0xbf) file = file[3..];
        if (!file.ContainsAnyInRange((byte)128, (byte)255)) return file.ToArray();
        var output = new byte[file.Length];
        int at = 0;
        for (int i = 0; i < file.Length;)
        {
            byte c = file[i];
            if (c < 128) { output[at++] = c; i++; continue; }
            if (Rune.DecodeFromUtf8(file[i..], out Rune rune, out int used) != System.Buffers.OperationStatus.Done)
                return file.ToArray();
            i += used;
            if (rune.Value == VariationSelector) continue;
            output[at++] = s_fromUnicode.TryGetValue(rune.Value, out byte code) ? code : (byte)'?';
        }
        return output.AsSpan(0, at).ToArray();
    }

    /// <summary>One character, or '?' for one that PICO-8 does not have. False for a mark that stands for nothing by itself.</summary>
    public static bool TryFromRune(Rune rune, out byte code)
    {
        code = rune.IsAscii ? (byte)rune.Value : s_fromUnicode.TryGetValue(rune.Value, out byte known) ? known : (byte)'?';
        return rune.Value != VariationSelector;
    }

    public static byte[] FromString(string text)
    {
        bool plain = true;
        foreach (char c in text) if (c >= 128) { plain = false; break; }
        if (!plain) return FromFile(Encoding.UTF8.GetBytes(text));
        var bytes = new byte[text.Length];
        for (int i = 0; i < bytes.Length; i++) bytes[i] = (byte)text[i];
        return bytes;
    }

    public static string ToString(ReadOnlySpan<byte> text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (byte c in text)
        {
            int code = s_toUnicode[c];
            if (code < 0x10000) sb.Append((char)code);
            else sb.Append(char.ConvertFromUtf32(code));
        }
        return sb.ToString();
    }
}
