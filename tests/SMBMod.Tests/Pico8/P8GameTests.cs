using System.Diagnostics;
using SMBMod.Pico8;
using Xunit;
using Xunit.Abstractions;

namespace SMBMod.Tests.Pico8;

/// <summary>The cartridges the mod ships, and the optional ones where they are downloaded, played with changing buttons.</summary>
public class P8GameTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("conformance")]
    [InlineData("devkit-input")]
    [InlineData("starfall")]
    [InlineData("frog")]
    [InlineData("elephant")]
    [InlineData("goat")]
    [InlineData("smb")]
    public void Game_runs(string cart)
    {
        if (TestPaths.FolderOf(cart, output) is not { } folder) return;
        var bench = new Bench(new FolderCarts(folder), cart + ".p8");
        P8Console console = bench.Console;
        var random = new Random(7);
        var pictures = new HashSet<int>();
        var rgba = new byte[P8Renderer.RgbaSize];
        var pcm = new short[P8Audio.SampleRate / 30];
        int colors = 0, loudest = 0, steps = 0;
        double total = 0, worst = 0;
        const int Frames = 600;
        for (int frame = 0; frame < Frames; steps++)
        {
            Assert.True(steps < Frames * 20, "the cartridge is far too slow");
            // Press start now and then, else run around.
            console.Input.Player1 = (frame / 10 % 6) switch { 0 => P8Input.X, 1 => 0, 2 => P8Input.O, _ => 1 << random.Next(6) };
            console.Input.Player2 = 1 << random.Next(6);
            (console.Input.MouseX, console.Input.MouseY, console.Input.Mouse) = (frame % 128, 64, frame / 20 % 2);
            long start = Stopwatch.GetTimestamp();
            bool finished = console.Step();
            double ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            Assert.Equal("", console.Error);
            Assert.InRange(console.InstructionsUsed, 0, console.MaxInstructionsPerFrame * 11 / 10);
            if (frame > 60)
            {
                total += ms;
                worst = Math.Max(worst, ms);
            }
            if (!finished) continue;
            frame++;
            int samples = P8Audio.SampleRate / console.FrameRate;
            console.Audio.Render(pcm.AsSpan(0, samples));
            foreach (short s in pcm) loudest = Math.Max(loudest, Math.Abs((int)s));
            if (frame % 10 != 0) continue;
            P8Renderer.ToRgba(console.Pixels, rgba);
            var hash = new HashCode();
            hash.AddBytes(rgba);
            pictures.Add(hash.ToHashCode());
            colors = Math.Max(colors, console.Pixels.ToArray().Distinct().Count());
        }
        double mean = total / (Frames - 60);
        output.WriteLine($"{cart}: {Frames} frames, {steps} steps, {mean:0.000} ms mean, {worst:0.0} ms worst, {pictures.Count} pictures, {colors} colours, peak {loudest}");
        Assert.True(colors >= 3, "the screen is blank");
        Assert.True(pictures.Count >= 2, "the picture never changes");
        Assert.True(mean < 8, $"{mean} ms per frame");
        // The other three have no sounds, or only play one when something is found.
        if (cart is "conformance" or "smb" or "goat" or "elephant") Assert.True(loudest > 500, "no sound");
    }
}
