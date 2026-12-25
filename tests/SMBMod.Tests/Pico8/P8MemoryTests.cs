using SMBMod.Pico8;
using Xunit;

namespace SMBMod.Tests.Pico8;

public class P8MemoryTests
{
    /// <summary>Block operations are the same as many single bytes, for every range and mapping.</summary>
    [Fact]
    public void Block_operations_match_single_bytes()
    {
        var random = new Random(3);
        int[] pages = [0x00, 0x60, 0x80, 0xa0, 0xf1];
        var rom = new byte[P8Cart.RomSize];
        random.NextBytes(rom);
        for (int round = 0; round < 400; round++)
        {
            P8Memory fast = new(), slow = new();
            random.NextBytes(fast.Ram);
            foreach (int register in (int[])[P8Memory.GfxPage, P8Memory.ScreenPage])
                fast.Poke(register, pages[random.Next(pages.Length)]);
            fast.Poke(P8Memory.MapPage, 0x20);
            fast.Ram.CopyTo(slow.Ram, 0);
            slow.Poke(P8Memory.MapPage, 0x20);

            int dest = random.Next(0x10000), source = random.Next(0x10000), length = random.Next(1 << random.Next(4, 17));
            if (round % 4 == 0) (dest, length) = (0x5d00 + random.Next(0x400), random.Next(0x600));
            switch (round % 3)
            {
                case 0:
                    fast.Copy(dest, source, length);
                    byte[] bytes = [.. Enumerable.Range(0, length).Select(i => (byte)slow.Peek(source + i))];
                    for (int i = 0; i < length; i++) slow.Poke(dest + i, bytes[i]);
                    break;
                case 1:
                    fast.Set(dest, round, length);
                    for (int i = 0; i < length; i++) slow.Poke(dest + i, round);
                    break;
                default:
                    fast.CopyFromRom(rom, dest, source, length);
                    for (int i = 0; i < length; i++) slow.Poke(dest + i, (source + i & 0xffff) is var at && at < rom.Length ? rom[at] : 0);
                    break;
            }
            Assert.True(fast.Ram.AsSpan().SequenceEqual(slow.Ram), $"round {round}: {dest:x} {source:x} {length:x}");
            Assert.Equal((slow.GfxBase, slow.ScreenBase), (fast.GfxBase, fast.ScreenBase));
        }
    }
}
