using SMBMod.Pico8;
using Xunit;

namespace SMBMod.Tests.Pico8;

public class P8ConsoleTests
{
    [Fact]
    public void Held_buttons_repeat_after_15_frames_and_then_every_4()
    {
        var bench = new Bench(new MemoryCarts().Add("a.p8", """
            n=0
            function _update() n+=1 if (btnp(0)) printh(n) end
            function _draw() end
            """), "a.p8").Frames(5);
        int before = 0;
        bench.Console.Input.Player1 = P8Input.Left;
        bench.Frames(30);
        int[] at = [.. bench.Log.Select(int.Parse)];
        before = at[0];
        Assert.Equal([0, 15, 19, 23, 27], at.Select(n => n - before));
    }

    [Fact]
    public void Both_players_have_their_own_buttons()
    {
        var bench = new Bench(new MemoryCarts().Add("a.p8", "function _update() printh(btn()) printh(tostr(btn(4))..tostr(btn(5,1))) end function _draw() end"), "a.p8").Frames(3);
        bench.Log.Clear();
        (bench.Console.Input.Player1, bench.Console.Input.Player2) = (P8Input.O, P8Input.X | P8Input.Up);
        bench.Frames(1);
        Assert.Equal([(16 | 36 << 8).ToString(), "truetrue"], bench.Log);
    }

    [Fact]
    public void Devkit_mouse_and_keyboard()
    {
        var bench = new Bench(new MemoryCarts().Add("a.p8", """
            poke(0x5f2d,1)
            function _update()
              local k=""
              while stat(30) do k..=stat(31) end
              printh(stat(32)..","..stat(33)..","..stat(34)..","..stat(36)..","..k..","..tostr(stat(28,4)))
            end
            function _draw() end
            """), "a.p8").Frames(3);
        Assert.True(bench.Console.Input.WantsMouse);
        bench.Log.Clear();
        P8Input input = bench.Console.Input;
        (input.MouseX, input.MouseY, input.Mouse) = (12, 34, 5);
        input.Scroll(1);
        input.SetKey(4, true);
        input.Type((byte)'h');
        input.Type((byte)'i');
        bench.Frames(2);
        Assert.Equal(["12,34,5,1,hi,true", "12,34,5,0,,true"], bench.Log);
    }

    [Fact]
    public void Without_devkit_the_mouse_is_hidden()
    {
        var bench = new Bench(new MemoryCarts().Add("a.p8", "function _update() printh(stat(32)..tostr(stat(30))) end"), "a.p8").Frames(2);
        bench.Log.Clear();
        bench.Console.Input.MouseX = 50;
        bench.Console.Input.Type((byte)'h');
        Assert.Equal("0false", bench.Frames(1).Log[0]);
        Assert.False(bench.Console.Input.WantsMouse);
    }

    [Fact]
    public void Load_passes_a_parameter_and_leaves_a_way_back()
    {
        var bench = new Bench(new MemoryCarts()
            .Add("menu.p8", "printh(\"menu:\"..stat(6)) function _update() if (btnp(4)) load(\"game\",\"back to menu\",\"level 3\") end")
            .Add("game.p8", "printh(\"game:\"..stat(6)) function _update() end"), "menu.p8").Frames(3);
        Assert.Equal(["menu:"], bench.Log);
        Assert.Null(bench.Console.BackLabel);
        bench.Console.Input.Player1 = P8Input.O;
        bench.Frames(3);
        bench.Console.Input.Player1 = 0;
        Assert.Equal(["menu:", "game:level 3"], bench.Log);
        Assert.Equal("game.p8", bench.Console.CartPath);
        Assert.NotNull(bench.Console.BackLabel);
        bench.Console.GoBack();
        bench.Frames(3);
        Assert.Equal("menu.p8", bench.Console.CartPath);
        Assert.Null(bench.Console.BackLabel);
        Assert.Equal(3, bench.Log.Count);
    }

    [Fact]
    public void Loading_a_missing_cartridge_leaves_the_program_running()
    {
        var bench = new Bench(new MemoryCarts().Add("a.p8", "load(\"nothing\") printh(\"still here\") function _update() end"), "a.p8").Frames(5);
        Assert.Equal(P8State.Running, bench.Console.State);
        Assert.Contains("still here", bench.Log);
    }

    [Fact]
    public void Run_starts_the_same_cartridge_again()
    {
        var bench = new Bench(new MemoryCarts().Add("a.p8", "printh(stat(6)) function _update() if (stat(6)==\"\") run(\"again\") end"), "a.p8").Frames(5);
        Assert.Equal(["", "again"], bench.Log);
        Assert.Equal(P8State.Running, bench.Console.State);
    }

    [Fact]
    public void Cartridge_data_is_kept()
    {
        var carts = new MemoryCarts().Add("a.p8", "cartdata(\"test_save\") printh(dget(3)) dset(3,dget(3)+1.5) function _update() end");
        var storage = new P8MemoryStorage();
        for (int i = 0; i < 3; i++)
        {
            var bench = new Bench(carts, "a.p8", storage).Frames(3);
            Assert.Equal([(i * 1.5).ToString()], bench.Log);
            bench.Console.TurnOff();
        }
    }

    [Fact]
    public void Menu_items_call_back()
    {
        var bench = new Bench(new MemoryCarts().Add("a.p8", "menuitem(1,\"hello\",function(b) printh(b) return true end) function _update() end"), "a.p8").Frames(3);
        Assert.Equal("hello", bench.Console.MenuLabel(1)!.ToString(), ignoreCase: true);
        Assert.True(bench.Console.ActivateMenuItem(1, P8Input.Right));
        Assert.Equal(["2"], bench.Log);
    }

    [Theory]
    [InlineData("while true do end")]
    [InlineData("function _init() while true do end end")]
    [InlineData("function _update() repeat until false end")]
    [InlineData("function _draw() while true do cls() end end")]
    [InlineData("function _update() while true do rectfill(0,0,127,127,8) end end")]
    [InlineData("function _update() local s=\"\" while true do s=sub(s..\"x\",-1000) end end")]
    [InlineData("function _update() while true do memcpy(0,0x8000,0x7fff) end end")]
    [InlineData("function _update() local c=cocreate(function() while true do end end) coresume(c) end")]
    [InlineData("setmetatable(_ENV,{__index=function() while true do end end}) x=y")]
    [InlineData("a=\"\" for i=1,15 do a..=a..\"x\" end b=a..1 function _update() while true do x=a<b end end")]
    [InlineData("a=\"\" for i=1,15 do a..=a..\"x\" end b=sub(a..1,1,-2) function _update() while true do x=a==b end end")]
    [InlineData("a=\"\" for i=1,14 do a..=a..\"x\" end function _update() while true do x=split(a,1) end end")]
    [InlineData("a=\"\\^w\\^t\" for i=1,200 do a..=\"w\" end function _update() while true do print(a,0,0,7) end end")]
    [InlineData("function _update() while true do cstore(0,0,0x4300) end end")]
    [InlineData("function _update() while true do x=stat(1)+stat(80) end end")]
    public void An_endless_loop_never_holds_up_the_host(string code)
    {
        var bench = new Bench(new MemoryCarts().Add("a.p8", code), "a.p8");
        var time = System.Diagnostics.Stopwatch.StartNew();
        int steps = 0;
        for (; steps < 5000 && bench.Console.State != P8State.Failed; steps++)
        {
            bench.Console.Step();
            Assert.InRange(bench.Console.InstructionsUsed, 0, bench.Console.MaxInstructionsPerFrame * 11 / 10);
        }
        // It is stopped in the end, with a message, instead of hanging for good.
        Assert.Equal(P8State.Failed, bench.Console.State);
        Assert.Contains("too long", bench.Console.Error);
        Assert.True(time.Elapsed.TotalMilliseconds / steps < 50, $"{time.Elapsed.TotalMilliseconds / steps} ms per step");
    }

    [Fact]
    public void A_small_budget_changes_speed_and_not_results()
    {
        const string Code = "function _draw() cls() srand(5) for i=1,3000 do pset(rnd(128),rnd(128),i) end print(\"done\",40,60,7) end";
        var fast = new Bench(new MemoryCarts().Add("a.p8", Code), "a.p8");
        var slow = new Bench(new MemoryCarts().Add("a.p8", Code), "a.p8") { Console = { MaxInstructionsPerFrame = 5000 } };
        Assert.Equal(fast.Frames(3).Console.Pixels.ToArray(), slow.Frames(3).Console.Pixels.ToArray());
    }

    [Fact]
    public void Pictures_convert_to_rgba()
    {
        var bench = new Bench(new MemoryCarts().Add("a.p8", "function _draw() cls(1) pset(5,2,8) pal(9,137,1) pset(6,2,9) end"), "a.p8").Frames(3);
        var rgba = new byte[P8Renderer.RgbaSize];
        P8Renderer.ToRgba(bench.Console.Pixels, rgba);
        Assert.Equal([0x1d, 0x2b, 0x53, 0xff], rgba[..4]);
        Assert.Equal([0xff, 0x00, 0x4d, 0xff], rgba[((2 * 128 + 5) * 4)..((2 * 128 + 6) * 4)]);
        Assert.Equal(16 + 9, bench.Console.Pixels[2 * 128 + 6]);
    }

    [Fact]
    public void Sound_has_four_channels_at_once()
    {
        // Four sustained notes of different pitch and wave, one on each channel, written straight to memory.
        var bench = new Bench(new MemoryCarts().Add("a.p8", """
            for s=0,3 do
              for n=0,31 do poke2(0x3200+s*68+n*2, (12+s*7) | (s<<6) | (5<<9)) end
              poke(0x3200+s*68+65,16)
            end
            function _update() end
            """), "a.p8").Frames(3);
        P8Audio audio = bench.Console.Audio;
        var pcm = new short[P8Audio.SampleRate / 10];
        audio.Render(pcm);
        Assert.All(pcm, s => Assert.Equal(0, s));
        var levels = new List<double>();
        for (int channel = 0; channel < 4; channel++)
        {
            audio.Sfx(channel, channel, 0, 0);
            audio.Render(pcm);
            levels.Add(pcm.Average(s => (double)s * s));
            Assert.Equal(channel, audio.Status(46 + channel));
        }
        Assert.True(levels[0] > 1000);
        for (int i = 1; i < 4; i++) Assert.True(levels[i] > levels[i - 1], "channel " + i + " adds nothing");
        audio.Muted = true;
        audio.Render(pcm);
        Assert.All(pcm, s => Assert.Equal(0, s));
    }
}
