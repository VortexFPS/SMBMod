using System.Text;
using SMBMod.Pico8;
using Xunit;

namespace SMBMod.Tests.Pico8;

public class P8CartTests
{
    private static P8Cart Parse(string text) => P8Cart.Parse("a/test.p8", Encoding.UTF8.GetBytes(text));

    [Fact]
    public void Text_cartridge_sections()
    {
        P8Cart cart = Parse("""
            pico-8 cartridge // http://www.pico-8.com
            version 42
            __lua__
            -- title
            -- by someone
            x=1
            __gfx__
            0123456789abcdef
            __gff__
            0102ff
            __map__
            a0b1
            __sfx__
            010a0b0c0c0550000000000000
            __music__
            01 41424344
            """);
        Assert.Equal("title", cart.Title);
        Assert.Equal("by someone", cart.Author);
        Assert.Equal("test", cart.Name);
        Assert.Contains("x=1", P8Charset.ToString(cart.Code));
        // Two pixels a byte, the left one in the low half.
        Assert.Equal([0x10, 0x32, 0x54, 0x76, 0x98, 0xba, 0xdc, 0xfe], cart.Rom[..8]);
        Assert.Equal([1, 2, 255], cart.Rom[0x3000..0x3003]);
        Assert.Equal([0xa0, 0xb1], cart.Rom[0x2000..0x2002]);
        Assert.Equal([0xc1, 0x42, 0x43, 0x44], cart.Rom[0x3100..0x3104]);
        // Settings of a sound come after its 32 notes; first note: pitch 0x0c, wave 0, volume 5, effect 5.
        Assert.Equal([1, 0x0a, 0x0b, 0x0c], cart.Rom[0x3240..0x3244]);
        Assert.Equal(0x0c | 5 << 9 | 5 << 12, cart.Rom[0x3200] | cart.Rom[0x3201] << 8);
    }

    [Fact]
    public void Every_shipped_cartridge_parses()
    {
        foreach (string file in Directory.GetFiles(TestPaths.Games, "*.p8"))
        {
            P8Cart cart = P8Cart.Parse(Path.GetFileName(file), File.ReadAllBytes(file));
            Assert.NotEmpty(cart.Code);
            Assert.Contains(cart.Rom, b => b != 0);
        }
    }

    [Fact]
    public void A_bare_Lua_file_runs_too() =>
        Assert.Equal(["bare"], new Bench(new MemoryCarts().Add("a.p8", "printh(\"bare\")"u8.ToArray()), "a.p8").Frames(2).Log);

    [Theory]
    [InlineData("../secret.lua")]
    [InlineData("/etc/passwd")]
    [InlineData("a/../../b.lua")]
    [InlineData("c:\\x.lua")]
    public void Includes_stay_inside_the_library(string path)
    {
        Assert.False(P8CartParser.IsSafeRelativePath(path));
        var bench = new Bench(new MemoryCarts().Add("a.p8", "#include " + path).Add(path, "printh(\"leaked\")"), "a.p8").Frames(2);
        Assert.DoesNotContain("leaked", bench.Log);
    }

    public static TheoryData<string> Compressions => ["raw", "old", "pxa"];

    [Theory]
    [MemberData(nameof(Compressions))]
    public void Picture_cartridges(string compression)
    {
        byte[] source = File.ReadAllBytes(Path.Combine(TestPaths.Games, "conformance.p8"));
        P8Cart text = P8Cart.Parse("c.p8", source);
        byte[] code = compression == "raw" ? Encoding.ASCII.GetBytes("printh(\"raw\")\n") : text.Code;
        byte[] area = compression switch { "old" => PngCart.CompressOld(code), "pxa" => PngCart.CompressPxa(code), _ => code };
        byte[] png = PngCart.Create(text.Rom, area);

        Assert.True(P8PngParser.IsPng(png));
        P8Cart cart = P8Cart.Parse("c.p8.png", png);
        Assert.Equal(text.Rom, cart.Rom);
        Assert.Equal(P8Charset.ToString(code).TrimEnd(), P8Charset.ToString(cart.Code).TrimEnd('\0', '\n', ' '));

        var bench = new Bench(new MemoryCarts().Add("c.p8.png", png), "c.p8.png").Frames(5);
        Assert.Equal("", bench.Console.Error);
        if (compression == "raw") Assert.Equal(["raw"], bench.Log);
        else Assert.True(bench.Log.Count > 20 && bench.Log.TrueForAll(l => l.EndsWith(":ok")));
    }

    [Fact]
    public void Every_game_survives_the_picture_format()
    {
        foreach (string file in Directory.GetFiles(TestPaths.Games, "*.p8"))
        {
            P8Cart text = P8Cart.Parse("c.p8", File.ReadAllBytes(file));
            byte[] area = PngCart.CompressPxa(text.Code);
            if (area.Length > P8PngParser.CodeEnd - P8PngParser.CodeStart) continue; // too large for a real cartridge too
            P8Cart picture = P8Cart.Parse("c.p8.png", PngCart.Create(text.Rom, area));
            Assert.Equal(text.Code, picture.Code);
            Assert.Equal(text.Rom, picture.Rom);
        }
    }

    [Fact]
    public void Damaged_pictures_fail_cleanly()
    {
        byte[] good = PngCart.Create(new byte[P8Cart.RomSize], PngCart.CompressPxa(Encoding.ASCII.GetBytes("x=1 x=1 x=1 x=1")));
        var random = new Random(5);
        for (int i = 0; i < 400; i++)
        {
            byte[] bad = i % 2 == 0 ? good[..random.Next(good.Length)] : (byte[])good.Clone();
            for (int n = 0; n < 3 && bad.Length > 0; n++) bad[random.Next(bad.Length)] = (byte)random.Next(256);
            try { P8Cart.Parse("bad.p8.png", bad); }
            catch (P8CartException) { }
        }
        // The code area alone: any bytes at all.
        for (int i = 0; i < 2000; i++)
        {
            var area = new byte[P8PngParser.CodeEnd - P8PngParser.CodeStart];
            random.NextBytes(area);
            (i % 2 == 0 ? "\0pxa"u8 : ":c:\0"u8).CopyTo(area);
            try { P8PngParser.DecodeCode(area); }
            catch (P8CartException) { }
        }
    }
}
