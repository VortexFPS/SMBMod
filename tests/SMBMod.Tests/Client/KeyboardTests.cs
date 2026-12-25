using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using SMBMod.Client.Logic;
using SMBMod.Pico8;
using SMBMod.Shared;
using SMBMod.Tests.Pico8;
using VortexArena.Modding;
using Xunit;

namespace SMBMod.Tests.Client;

/// <summary>The player's keyboard, from the client's key and text events to what a cartridge draws.</summary>
public partial class SandboxTests
{
    private const string Devkit = "devkit-input", HeldKeys = "devkit-held";

    private static byte[] KeyPayload(ModKeyCode code, ModKeyFlags flags)
    {
        byte[] payload = new byte[ModAbi.ClientKeyEventBytes];
        BinaryPrimitives.WriteInt32LittleEndian(payload, (int)code);
        BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(4), (int)flags);
        return payload;
    }

    private static void Key(WasmModSandbox sandbox, ModKeyCode code, ModKeyFlags flags = ModKeyFlags.Pressed) =>
        Assert.True(sandbox.DeliverClientEvent(ModAbi.ClientEventKey, KeyPayload(code, flags)), sandbox.DisabledReason);

    private static void Text(WasmModSandbox sandbox, string text) =>
        Assert.True(sandbox.DeliverClientEvent(ModAbi.ClientEventText, Encoding.UTF8.GetBytes(text)), sandbox.DisabledReason);

    /// <summary>A key pressed and let go, with the text it types and the button that the client also reports for it.</summary>
    private static void Type(WasmModSandbox sandbox, RecordingHost host, ModKeyCode code, string text = "", ModInputButtons button = 0)
    {
        Key(sandbox, code);
        if (text.Length > 0) Text(sandbox, text);
        (host.Input.Buttons, host.Input.JustPressed) = ((int)button, (int)button);
        Frames(sandbox, host, 2);
        Key(sandbox, code, ModKeyFlags.None);
        (host.Input.Buttons, host.Input.JustReleased) = (0, (int)button);
        Frames(sandbox, host, 2);
    }

    /// <summary>Compares lines of the Game Boy's picture with what PICO-8 code draws on the cartridge's background.</summary>
    private static void AssertShows(RecordingHost host, int top, string code)
    {
        const int Height = 5, Row = P8Renderer.Width * 4;
        var bench = new Bench(new MemoryCarts().Add("expected.p8", $"function _draw() cls(1) {code} end"), "expected.p8").Frames(2);
        Assert.Equal("", bench.Console.Error);
        byte[] expected = new byte[P8Renderer.RgbaSize];
        P8Renderer.ToRgba(bench.Console.Pixels, expected);
        byte[] picture = Assert.Single(host.Textures).Value!;
        // Without the frame that the cartridge draws around the edge.
        for (int y = top; y < top + Height; y++)
            Assert.True(expected.AsSpan(y * Row + 4, Row - 8).SequenceEqual(picture.AsSpan(y * Row + 4, Row - 8)), $"line {y} is not that of: {code}");
    }

    private static void AssertTyped(RecordingHost host, params int[] codes) =>
        AssertShows(host, 43, "print(\"keys:\",3,43,11) " + string.Join(' ', codes.Select((c, i) => $"print(\"{c}\",{24 + i * 17},43,11)")));

    private static void AssertHeld(RecordingHost host, params int[] scancodes) =>
        AssertShows(host, 59, $"print(\"held:{string.Concat(scancodes.Order().Select(c => $" {c}"))}\",3,59,10)");

    private static void StopWithoutKeyAllocations(WasmModSandbox sandbox, RecordingHost host)
    {
        Stop(sandbox, host);
        Assert.EndsWith(", 0 by keys", host.Logs[^1]);
    }

    [Fact]
    public void Devkit_SeesWhatIsTyped_AndNoLetterIsAShortcut()
    {
        if (!TryStart(out RecordingHost host, out WasmModSandbox sandbox)) return;
        using (sandbox)
        {
            Frames(sandbox, host);
            Assert.False(sandbox.DeliverClientEvent(ModAbi.ClientEventText, "x"u8)); // nothing holds the keyboard yet
            Send(sandbox, SmbNetEvents.GameBoyState, SampleMessages.GameBoy(cart: Devkit));
            Frames(sandbox, host, 120);
            Assert.Contains("PICO-8 running " + Devkit, host.Logs);
            Assert.Equal((int)(ModInputCapture.Keyboard | ModInputCapture.MouseCursor), host.Capture);
            AssertTyped(host);

            Type(sandbox, host, (ModKeyCode)'h', "h");
            Type(sandbox, host, (ModKeyCode)'a', "A"); // a capital is one of PICO-8's symbols
            Type(sandbox, host, ModKeyCode.Enter, button: ModInputButtons.Menu);
            Type(sandbox, host, ModKeyCode.Backspace, button: ModInputButtons.Back);
            Type(sandbox, host, ModKeyCode.Tab);
            Type(sandbox, host, (ModKeyCode)'1', "!");
            AssertTyped(host, 'h', 128, 13, 8, 9, '!');

            // Each of these does something to the Game Boy while no cartridge reads the keyboard.
            Type(sandbox, host, (ModKeyCode)'q', "q", ModInputButtons.RadialMenu);
            Type(sandbox, host, (ModKeyCode)'v', "v", ModInputButtons.ToggleView);
            Type(sandbox, host, (ModKeyCode)'b', "b", ModInputButtons.Shop);
            Type(sandbox, host, (ModKeyCode)'p', "p", ModInputButtons.Pause);
            Type(sandbox, host, (ModKeyCode)'[', "[", ModInputButtons.PrevCart);
            Type(sandbox, host, (ModKeyCode)']', "]", ModInputButtons.NextCart);
            AssertTyped(host, 'q', 'v', 'b', 'p', '[', ']');
            Assert.False(host.Drew("MUTE"));
            Assert.True(host.Drew("This cartridge reads the keyboard"));

            Text(sandbox, "\u2b05x\u00e9"); // PICO-8's left arrow, and a letter that it does not have
            Frames(sandbox, host, 2);
            AssertTyped(host, 'p', '[', ']', 139, 'x', '?');

            // With the pointer locked, the cartridge keeps the keyboard and gives the cursor back.
            Type(sandbox, host, (ModKeyCode)'l', "l");
            Assert.Equal((int)ModInputCapture.Keyboard, host.Capture);

            // Two quick taps sampled in consecutive frames must also open and close the menu.
            host.Input.JustPressed = (int)ModInputButtons.SecondaryFire;
            Frames(sandbox, host);
            Assert.True(host.Drew("Up/Down"));
            host.Input.JustPressed = (int)ModInputButtons.SecondaryFire;
            Frames(sandbox, host);
            Assert.False(host.Drew("Up/Down"));

            // Alt-fire still opens the menu. There the letters are shortcuts again, and none reach the cartridge.
            Press(sandbox, host, ModInputButtons.SecondaryFire);
            Assert.True(host.Drew("Up/Down"));
            Type(sandbox, host, (ModKeyCode)'z', "z");
            Press(sandbox, host, ModInputButtons.SecondaryFire);
            Frames(sandbox, host, 2);
            AssertTyped(host, '[', ']', 139, 'x', '?', 'l');
            Press(sandbox, host, ModInputButtons.SecondaryFire);
            Send(sandbox, SmbNetEvents.RadialMenuState, SampleMessages.Radial());
            Key(sandbox, (ModKeyCode)'q');
            Text(sandbox, "q");
            Press(sandbox, host, ModInputButtons.RadialMenu);
            Assert.Equal(0, host.Capture);
            Assert.False(sandbox.DeliverClientEvent(ModAbi.ClientEventText, "x"u8));
            StopWithoutKeyAllocations(sandbox, host);
        }
    }

    [Fact]
    public void Devkit_SeesWhichKeysAreHeld_AndNoneStick()
    {
        // The bundled cartridge shows what was typed, but never asks for held keys. This is the same one with a line for them.
        string source = File.ReadAllText(Path.Combine(TestPaths.Games, Devkit + ".p8"));
        const string After = " print(\"m map   l lock";
        Assert.Contains(After, source);
        source = source.Replace(After, " local held=\"held:\"\n for i=0,255 do if stat(28,i) then held..=\" \"..i end end\n print(held,3,59,10)\n" + After);
        string pack = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pk3");
        try
        {
            using (ZipArchive zip = ZipFile.Open(pack, ZipArchiveMode.Create))
            using (var file = new StreamWriter(zip.CreateEntry($"data/p8/{HeldKeys}.p8").Open())) file.Write(source);
            using var scope = ModPackScope.Open([pack]);
            if (!TryStart(out RecordingHost host, out WasmModSandbox sandbox, scope)) return;
            using (sandbox)
            {
                Send(sandbox, SmbNetEvents.GameBoyState, SampleMessages.GameBoy(cart: HeldKeys));
                Frames(sandbox, host, 120);
                Assert.Contains("PICO-8 running " + HeldKeys, host.Logs);
                AssertHeld(host);

                Hold((ModKeyCode)'a', (ModKeyCode)'0', (ModKeyCode)'/', ModKeyCode.Space, ModKeyCode.Up, ModKeyCode.Shift);
                AssertHeld(host, 4, 39, 56, 44, 82, 225);
                Key(sandbox, (ModKeyCode)'a', ModKeyFlags.Pressed | ModKeyFlags.Repeat);
                foreach (ModKeyCode code in new[] { (ModKeyCode)'0', (ModKeyCode)'/', ModKeyCode.Space, ModKeyCode.Up, ModKeyCode.Shift }) Key(sandbox, code, ModKeyFlags.None);
                Frames(sandbox, host, 2);
                AssertHeld(host, 4);
                Key(sandbox, (ModKeyCode)'a', ModKeyFlags.None);
                Hold(ModKeyCode.Enter, ModKeyCode.Backspace, ModKeyCode.Tab, ModKeyCode.Delete, ModKeyCode.Ctrl, ModKeyCode.Kp5);
                AssertHeld(host, 40, 42, 43, 76, 224, 93);

                // The console opens: the client reports the releases only when it closes again.
                host.InputElsewhere = true;
                Frames(sandbox, host, 2);
                AssertHeld(host);
                host.InputElsewhere = false;

                // The menu opens, and closes with the key still down and repeating.
                Hold((ModKeyCode)'w');
                AssertHeld(host, 26);
                Press(sandbox, host, ModInputButtons.SecondaryFire);
                Press(sandbox, host, ModInputButtons.SecondaryFire);
                Key(sandbox, (ModKeyCode)'w', ModKeyFlags.Pressed | ModKeyFlags.Repeat);
                Frames(sandbox, host, 2);
                AssertHeld(host);

                // Putting it away gives the keyboard back, after which no release is reported.
                Hold((ModKeyCode)'s');
                AssertHeld(host, 22);
                Send(sandbox, SmbNetEvents.GameBoyState, SampleMessages.GameBoy(equipped: false, active: false));
                Frames(sandbox, host, 2);
                Assert.Equal(0, host.Capture);
                Send(sandbox, SmbNetEvents.GameBoyState, SampleMessages.GameBoy(cart: HeldKeys));
                Frames(sandbox, host, 2);
                Assert.Equal((int)(ModInputCapture.Keyboard | ModInputCapture.MouseCursor), host.Capture);
                AssertHeld(host);

                Hold((ModKeyCode)'e'); // still down when the mod stops
                StopWithoutKeyAllocations(sandbox, host);

                void Hold(params ModKeyCode[] codes)
                {
                    foreach (ModKeyCode code in codes) Key(sandbox, code);
                    Frames(sandbox, host, 2);
                }
            }
        }
        finally { File.Delete(pack); }
    }

    [Fact]
    public void Scancodes_CoverEveryKeyThatTheClientReports()
    {
        const string Row = "abcdefghijklmnopqrstuvwxyz1234567890"; // scancodes 4 to 39, in this order
        for (int i = 0; i < Row.Length; i++) Assert.Equal(4 + i, Scancodes.FromKeyCode(Row[i]));
        (char Key, int Scancode)[] marks = [(' ', 44), ('-', 45), ('=', 46), ('[', 47), (']', 48), ('\\', 49), (';', 51), ('\'', 52), (',', 54), ('.', 55), ('/', 56)];
        Assert.All(marks, m => Assert.Equal(m.Scancode, Scancodes.FromKeyCode(m.Key)));
        for (char c = '!'; c < 127; c++) Assert.InRange(Scancodes.FromKeyCode(c), 4, 56);
        foreach (ModKeyCode code in Enum.GetValues<ModKeyCode>())
            if (code != ModKeyCode.None) Assert.InRange(Scancodes.FromKeyCode((int)code), 4, 231);
        Assert.Equal((40, 42, 43, 76), (Scancodes.FromKeyCode(13), Scancodes.FromKeyCode(8), Scancodes.FromKeyCode(9), Scancodes.FromKeyCode(127)));
        Assert.All(new[] { 0, 27, 128, 1000, -1, int.MinValue, 0x40000100, 0x40000204, 0x60000004, int.MaxValue }, code => Assert.Equal(0, Scancodes.FromKeyCode(code)));
    }
}
