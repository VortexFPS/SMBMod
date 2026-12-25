using SMBMod.Pico8;
using Xunit;

namespace SMBMod.Tests.Pico8;

/// <summary>Cartridges that check the emulator themselves and log the result.</summary>
public class P8ReferenceCartTests
{
    [Fact]
    public void Conformance_cartridge_passes_every_check()
    {
        var bench = new Bench(new FolderCarts(TestPaths.Games), "conformance.p8").Frames(60);
        Assert.Equal("", bench.Console.Error);
        Assert.True(bench.Log.Count >= 20, "only " + bench.Log.Count + " checks ran");
        Assert.All(bench.Log, line => Assert.EndsWith(":ok", line));
    }

    [Theory]
    [InlineData("api-surface")]
    [InlineData("audio-filters", 600)]
    [InlineData("audio-sequencer", 600)]
    [InlineData("audio-waveforms", 600)]
    [InlineData("beyond-spec")]
    [InlineData("callback-flip")]
    [InlineData("drawing-conformance")]
    [InlineData("expr-suspend")]
    [InlineData("game-fixes-regression")]
    [InlineData("include-main")]
    [InlineData("input-audio", 50, "0:1")]
    [InlineData("lazy-tables")]
    [InlineData("manual-flip", 90, "0:1,2:0,3:1")]
    [InlineData("mapped-display")]
    [InlineData("menuitem")]
    [InlineData("p8-dispatch-a")]
    [InlineData("p8-rom-a")]
    [InlineData("print-controls", 90, "0:0,4:16,5:0,6:4")]
    [InlineData("print-text")]
    [InlineData("register-storage")]
    [InlineData("rng-conformance")]
    [InlineData("spec-027")]
    [InlineData("trig-conformance")]
    [InlineData("vm-fixed-point")]
    [InlineData("wide-closure")]
    public void Reference_cartridge_reports_no_failure(string cart, int frames = 90, string keys = "")
    {
        var bench = new Bench(new FolderCarts(TestPaths.References), cart + ".p8");
        var schedule = keys.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(k => k.Split(':')).ToDictionary(k => int.Parse(k[0]), k => int.Parse(k[1]));
        var pcm = new short[P8Audio.SampleRate / 60];
        for (int done = 0, steps = 0; done < frames && steps < frames * 100; steps++)
        {
            if (schedule.TryGetValue(done, out int held)) bench.Console.Input.Player1 = held;
            bool finished = bench.Console.Step();
            if (bench.Console.State is P8State.Failed or P8State.Stopped) break;
            if (!finished) continue;
            done++;
            bench.Console.Audio.Render(pcm);
            if (bench.Console.FrameRate == 30) bench.Console.Audio.Render(pcm);
        }
        Assert.Equal("", bench.Console.Error);
        Assert.NotEmpty(bench.Log);
        Assert.DoesNotContain(bench.Log, Failed);
    }

    private static bool Failed(string line)
    {
        line = line.ToLowerInvariant();
        foreach (string good in (string[])["failed=0", "fail=0", "failed:0", "fail:0", "failed 0", "failures: 0", "failures 0", "failures=0", "0 failed", "0 failures"]) line = line.Replace(good, "");
        return line.Contains("fail") || line.Contains("mismatch");
    }

    [Fact]
    public void Reference_picture_cartridges_draw()
    {
        foreach (string cart in (string[])["differential-graphics", "rounded-rectangles", "lcd_dense", "video-bank", "include-tabs"])
        {
            var bench = new Bench(new FolderCarts(TestPaths.References), cart + ".p8").Frames(10);
            Assert.Equal("", bench.Console.Error);
        }
    }
}
