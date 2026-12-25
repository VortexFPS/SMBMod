using System.Runtime.CompilerServices;
using SMBMod.Shared;
using SMBMod.Shared.GameBoy;
using VortexArena.Modding;
using Xunit;
using Xunit.Abstractions;

namespace SMBMod.Tests.Client;

/// <summary>
/// The published SMBMod.Client.wasm inside the sandbox the game runs it in.
///
/// The module is a build output. Where it has not been published the tests report that and stop, except with
/// WASI_SDK_PATH set: whoever has the toolchain is expected to have used it, so there its absence is a failure,
/// and so is a module older than the sources it is made from.
/// </summary>
[Collection("GlobalState")]
public partial class SandboxTests(ITestOutputHelper output)
{
    private const float Tick = 1f / 60f;

    private static string Root([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", ".."));

    private bool TryStart(out RecordingHost host, out WasmModSandbox sandbox, ModPackScope? scope = null)
    {
        (host, sandbox) = (null!, null!);
        string root = Root(), client = Path.Combine(root, "src", "SMBMod.Client");
        string path = Environment.GetEnvironmentVariable("SMBMOD_CLIENT_WASM") is { Length: > 0 } given ? given
            : Path.Combine(client, "bin", "Release", "net10.0", "wasi-wasm", "publish", "SMBMod.Client.wasm");
        bool required = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WASI_SDK_PATH")) || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SMBMOD_CLIENT_WASM"));
        if (!File.Exists(path) || !WasmModSandbox.IsAvailable)
        {
            Assert.False(required, $"no module at {path}, or no sandbox on this machine; publish src/SMBMod.Client first");
            output.WriteLine($"NOT RUN: no module at {path}");
            return false;
        }
        DateTime newest = new[] { client, Path.Combine(root, "src", "SMBMod.Pico8"), Path.Combine(root, "src", "SMBMod.Shared") }
            .SelectMany(d => Directory.EnumerateFiles(d, "*.cs", SearchOption.AllDirectories))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")).Max(File.GetLastWriteTimeUtc);
        Assert.True(File.GetLastWriteTimeUtc(path) >= newest, "SMBMod.Client.wasm is older than its sources; publish src/SMBMod.Client again");

        host = new RecordingHost(Path.Combine(root, "assets", "gameboy"), scope);
        sandbox = WasmModSandbox.Load("smbmod", File.ReadAllBytes(path), host);
        Assert.True(sandbox.Init(), sandbox.DisabledReason);
        Assert.Contains("SMBMod client loaded", host.Logs);
        return true;
    }

    private static void Frames(WasmModSandbox sandbox, RecordingHost host, int count = 1)
    {
        for (int i = 0; i < count; i++)
        {
            host.Draws.Clear();
            host.Clock += Tick;
            Assert.True(sandbox.Frame(Tick), $"frame {i}: {sandbox.DisabledReason}");
            // A press lasts one frame.
            (host.Input.JustPressed, host.Input.JustReleased, host.Input.MouseWheelDelta) = (0, 0, 0f);
        }
    }

    private static void Press(WasmModSandbox sandbox, RecordingHost host, ModInputButtons button)
    {
        host.Input.Buttons |= (int)button;
        host.Input.JustPressed = (int)button;
        Frames(sandbox, host);
        host.Input.Buttons &= ~(int)button;
        host.Input.JustReleased = (int)button;
        Frames(sandbox, host);
    }

    private static void Send(WasmModSandbox sandbox, int id, byte[] payload) => Assert.True(sandbox.Event(id, payload), sandbox.DisabledReason);

    private static byte[] Hud(Action<HudSnapshotMessage>? change = null)
    {
        HudSnapshotMessage hud = SampleMessages.Hud();
        change?.Invoke(hud);
        return SampleMessages.Encode((ref PacketWriter w) => hud.Write(ref w));
    }

    private static void Stop(WasmModSandbox sandbox, RecordingHost host)
    {
        sandbox.Shutdown();
        Assert.Equal("shut down", sandbox.DisabledReason); // a trap would leave its own reason
        Assert.DoesNotContain(host.Logs, l => l.Contains("Exception", StringComparison.Ordinal));
        Assert.Contains(host.Logs, l => l.StartsWith("SMBMod client stopped", StringComparison.Ordinal));
        Assert.Equal((0, 0, 0), (host.Textures.Count, host.BoundTexture, host.Capture));
    }

    [Fact]
    public void WholeClient_TakesEveryEvent_DrawsSixtyFrames_AndStopsCleanly()
    {
        if (!TryStart(out RecordingHost host, out WasmModSandbox sandbox)) return;
        using (sandbox)
        {
            host.Entities.Add(new ModEntityState { EntityIndex = 9, OriginX = 300, OriginY = 20, OriginZ = 0 });
            Send(sandbox, SmbNetEvents.HudSnapshot, Hud());
            Send(sandbox, SmbNetEvents.CenterPrint, SampleMessages.CenterPrint("^1You got the ^3Quad", duration: 10f, title: "Powerup"));
            Send(sandbox, SmbNetEvents.VoteState, SampleMessages.Vote());
            Send(sandbox, SmbNetEvents.ChampionState, SampleMessages.Champion());
            Send(sandbox, SmbNetEvents.HordeWaveState, SampleMessages.Wave());
            Send(sandbox, SmbNetEvents.StatusEffectsSync, SampleMessages.Effects((StatusEffect.Quad, 20f), (StatusEffect.Burning, 5f), (StatusEffect.JumpBoots, -1f)));
            Send(sandbox, SmbNetEvents.ParticleEffect, SampleMessages.Particle(ParticleKind.Explosion, 200, 0, 0));
            Send(sandbox, SmbNetEvents.ParticleEffect, SampleMessages.Particle(ParticleKind.Lightning, 200, 0, 0));
            Send(sandbox, SmbNetEvents.Nameplates, SampleMessages.Nameplates((9, "Shambler", NameplateFlags.Monster, 60)));
            Send(sandbox, SmbNetEvents.Scoreboard, SampleMessages.Scores());
            Frames(sandbox, host, 60);
            foreach (string text in new[] { "You got the ", "Quad", "Powerup", "map ", "Ranger", "Chthon", "17 monsters left", "Wave 6/10", "Shambler", "Baron" })
                Assert.True(host.Drew(text), $"\"{text}\" was not drawn");
            Assert.True(host.Draws.Count is > 100 and < 16384, $"{host.Draws.Count} drawing commands");
            Assert.Equal(0, host.Capture);

            Send(sandbox, SmbNetEvents.GameBoyState, SampleMessages.GameBoy());
            Send(sandbox, SmbNetEvents.ShopState, SampleMessages.ShopBytes(SampleMessages.Shop(open: false)));
            Frames(sandbox, host, 60);
            Assert.Contains(host.Draws, d => d.Op == "tex");
            Assert.True(host.TextureUpdates > 1);
            Assert.Equal(host.BoundTexture, Assert.Single(host.Textures).Key);
            Assert.Equal((int)ModInputCapture.Keyboard, host.Capture);
            Stop(sandbox, host);
            output.WriteLine(string.Join('\n', host.Logs));
        }
    }

    [Fact]
    public void AMinuteOfFrames_AllocatesOnlyForTheFovSetting_AndKeepsTheBudget()
    {
        if (!TryStart(out RecordingHost host, out WasmModSandbox sandbox)) return;
        using (sandbox)
        {
            host.Entities.Add(new ModEntityState { EntityIndex = 9, OriginX = 300 });
            Send(sandbox, SmbNetEvents.HudSnapshot, Hud());
            Send(sandbox, SmbNetEvents.CenterPrint, SampleMessages.CenterPrint("^1forever ^COUNT", duration: -1f, count: 3));
            Send(sandbox, SmbNetEvents.VoteState, SampleMessages.Vote());
            Send(sandbox, SmbNetEvents.ChampionState, SampleMessages.Champion());
            Send(sandbox, SmbNetEvents.HordeWaveState, SampleMessages.Wave());
            Send(sandbox, SmbNetEvents.StatusEffectsSync, SampleMessages.Effects((StatusEffect.Quad, 200f)));
            Send(sandbox, SmbNetEvents.Nameplates, SampleMessages.Nameplates((9, "Shambler", NameplateFlags.Monster, 60)));
            // Every message kind, over and over, as a server sends them. The fov setting is read every 5 seconds and
            // is the one thing that may make a string.
            Frames(sandbox, host, 120);
            long memory = sandbox.MemoryBytes;
            for (int i = 0; i < 600; i++)
            {
                Send(sandbox, SmbNetEvents.HudSnapshot, Hud(h => h.HitCounter = i & 255));
                Send(sandbox, SmbNetEvents.ParticleEffect, SampleMessages.Particle(ParticleKind.Blood, 200, 0, 0));
                Frames(sandbox, host, 6);
            }
            Assert.Equal(memory, sandbox.MemoryBytes);
            Stop(sandbox, host);
            string last = host.Logs[^1];
            output.WriteLine(last);
            long allocated = long.Parse(last.Split(", ")[1].Split(' ')[0]);
            Assert.InRange(allocated, 0, 512); // over 3700 frames: the fov text, 12 times
        }
    }

    [Fact]
    public void Shop_HoldsTheInputOnlyWhileOpen_AndBuysOnce()
    {
        if (!TryStart(out RecordingHost host, out WasmModSandbox sandbox)) return;
        using (sandbox)
        {
            Send(sandbox, SmbNetEvents.HudSnapshot, Hud());
            Send(sandbox, SmbNetEvents.ShopState, SampleMessages.ShopBytes(SampleMessages.Shop()));
            Frames(sandbox, host);
            Assert.Equal((int)(ModInputCapture.GameplayKeys | ModInputCapture.MouseCursor), host.Capture);
            Assert.True(host.Drew("Super Nailgun"));
            Press(sandbox, host, ModInputButtons.Menu);
            Press(sandbox, host, ModInputButtons.Menu); // too soon after the first
            Assert.Equal([SmbNetEvents.C2S_ShopPurchase, 101, 0], Assert.Single(host.Sent));
            Frames(sandbox, host, 30);
            Press(sandbox, host, ModInputButtons.Down); // costs more than there is
            Press(sandbox, host, ModInputButtons.Menu);
            Assert.Single(host.Sent);

            Press(sandbox, host, ModInputButtons.Shop);
            Assert.Equal((0, SmbNetEvents.C2S_ShopClose), (host.Capture, host.Sent[^1][0]));
            // The server repeats its state before it has heard of the close: the shop stays closed.
            Send(sandbox, SmbNetEvents.ShopState, SampleMessages.ShopBytes(SampleMessages.Shop()));
            Frames(sandbox, host);
            Assert.False(host.Drew("SHOP"));
            Press(sandbox, host, ModInputButtons.Shop);
            Assert.True(host.Drew("SHOP"));
            Send(sandbox, SmbNetEvents.ShopState, SampleMessages.ShopBytes(SampleMessages.Shop(open: false)));
            Frames(sandbox, host);
            Assert.Equal(0, host.Capture);
            Stop(sandbox, host);
        }
    }

    [Fact]
    public void Wheel_SelectsOnRelease_AndNothingInTheMiddle()
    {
        if (!TryStart(out RecordingHost host, out WasmModSandbox sandbox)) return;
        using (sandbox)
        {
            Send(sandbox, SmbNetEvents.RadialMenuState, SampleMessages.Radial());
            Frames(sandbox, host);
            Assert.Equal(0, host.Capture);
            Hold();
            Assert.NotEqual(0, host.Capture);
            (host.Input.MouseX, host.Input.MouseY) = (533.5f - 80f, 300f + 80f); // lower left: the second of four
            Frames(sandbox, host);
            Assert.True(host.Drew("Wall"));
            LetGo();
            Assert.Equal([SmbNetEvents.C2S_RadialSelect, 7, 41], Assert.Single(host.Sent));
            Assert.Equal(0, host.Capture);
            Hold();
            (host.Input.MouseX, host.Input.MouseY) = (533f, 300f);
            LetGo();
            Assert.Single(host.Sent);
            Stop(sandbox, host);

            void Hold() { host.Input.Buttons = host.Input.JustPressed = (int)ModInputButtons.RadialMenu; Frames(sandbox, host); }
            void LetGo() { host.Input.Buttons = 0; host.Input.JustReleased = (int)ModInputButtons.RadialMenu; Frames(sandbox, host); }
        }
    }

    [Fact]
    public void Vote_IsCastWithTheBracketKeys()
    {
        if (!TryStart(out RecordingHost host, out WasmModSandbox sandbox)) return;
        using (sandbox)
        {
            Send(sandbox, SmbNetEvents.VoteState, SampleMessages.Vote());
            Frames(sandbox, host, 5);
            Press(sandbox, host, ModInputButtons.NextCart);
            Press(sandbox, host, ModInputButtons.NextCart); // the same again says nothing new
            Assert.Equal([SmbNetEvents.C2S_VoteCast, 2], Assert.Single(host.Sent));
            Press(sandbox, host, ModInputButtons.PrevCart);
            Assert.Equal([SmbNetEvents.C2S_VoteCast, 0], host.Sent[^1]);
            Send(sandbox, SmbNetEvents.VoteState, SampleMessages.Vote(active: false));
            Frames(sandbox, host, 60);
            Assert.False(host.Drew("A vote has been called"));
            Stop(sandbox, host);
        }
    }

    [Fact]
    public void GameBoy_PlaysACartridge_StreamsIt_AndGivesTheControlsBack()
    {
        if (!TryStart(out RecordingHost host, out WasmModSandbox sandbox)) return;
        using (sandbox)
        {
            Send(sandbox, SmbNetEvents.GameBoyState, SampleMessages.GameBoy(broadcast: true, cart: "conformance"));
            Frames(sandbox, host, 120);
            Assert.Contains("sound/weapons/gameboy_poweron.wav", host.Sounds);
            Assert.True(host.PcmSamples > 1000 && host.PcmPeak > 0, $"{host.PcmSamples} samples, peak {host.PcmPeak}, {string.Join(", ", host.Logs)}");
            byte[] picture = Assert.Single(host.Textures).Value!;
            Assert.True(picture.Chunk(4).Select(p => BitConverter.ToUInt32(p)).Distinct().Count() > 3, "the cartridge's picture is not on the screen");
            Assert.Contains(host.Sent, m => m[0] == SmbNetEvents.C2S_GameBoyActive && m[1] == (byte)GameBoyMode.Playing);

            // A spectator's client, given the relayed messages, sees the same picture.
            var decoder = new GameBoyScreenDecoder();
            List<byte[]> frames = host.Sent.Where(m => m[0] == SmbNetEvents.C2S_GameBoyScreenFrame).ToList();
            Assert.NotEmpty(frames);
            Assert.All(frames, m => Assert.True(m.Length <= SmbPackets.MaxClientPayload && decoder.Apply(m.AsSpan(1))));
            Assert.InRange(host.Sent.Count, 2, 40);
            Send(sandbox, SmbNetEvents.GameBoyState, SampleMessages.GameBoy(equipped: false, active: false));
            Send(sandbox, SmbNetEvents.GameBoyState, SampleMessages.GameBoy(equipped: false, watching: true, cart: "conformance"));
            Frames(sandbox, host);
            Assert.Equal((0, 0), (host.Capture, host.BoundTexture));
            foreach (byte[] frame in frames) Send(sandbox, SmbNetEvents.GameBoyScreenDelta, [2, .. frame.AsSpan(1)]);
            Frames(sandbox, host);
            Assert.True(host.Drew("WATCHING conformance"));
            byte[] seen = new byte[picture.Length];
            SMBMod.Pico8.P8Renderer.ToRgba(decoder.Picture, seen);
            Assert.Equal(seen, host.Textures.Values.Single());

            // Menu, sound and putting it away.
            Send(sandbox, SmbNetEvents.GameBoyState, SampleMessages.GameBoy());
            Frames(sandbox, host, 2);
            Press(sandbox, host, ModInputButtons.Shop);
            Assert.True(host.Drew("MUTE"));
            Press(sandbox, host, ModInputButtons.SecondaryFire);
            Assert.True(host.Drew("Up/Down"));
            Assert.True(host.Drew("F: favourite"));
            Assert.True(host.Drew("R/Backspace: back"));
            Press(sandbox, host, ModInputButtons.Back);
            Assert.False(host.Drew("Up/Down"));
            Press(sandbox, host, ModInputButtons.Menu);
            Assert.True(host.Drew("Up/Down"));
            Press(sandbox, host, ModInputButtons.RadialMenu);
            Assert.Equal(0, host.Capture);
            Frames(sandbox, host, 18);
            Assert.Equal((SmbNetEvents.C2S_GameBoyActive, (byte)GameBoyMode.Closed), (host.Sent[^1][0], host.Sent[^1][1]));
            Stop(sandbox, host);
        }
    }

    [Fact]
    public void ACartridgeTheClientDoesNotHave_IsAMessageAndNotAFault()
    {
        if (!TryStart(out RecordingHost host, out WasmModSandbox sandbox)) return;
        using (sandbox)
        {
            int reads = host.DataReads;
            Assert.True(reads > 0);
            Assert.Empty(host.Sent);
            Assert.Empty(host.Sounds);
            Assert.Equal(0, host.Capture);
            Send(sandbox, SmbNetEvents.GameBoyState, SampleMessages.GameBoy(cart: "../../../etc/passwd"));
            host.Draws.Clear();
            host.Clock += Tick;
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            bool ran = sandbox.Frame(Tick);
            double milliseconds = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            Assert.True(ran, $"frame 0: {sandbox.DisabledReason}");
            output.WriteLine($"Cold frame {milliseconds:F3} ms");
            Frames(sandbox, host, 119);
            Assert.Equal(reads, host.DataReads);
            Assert.Contains("PICO-8 running elephant", host.Logs);
            Stop(sandbox, host);
        }
    }

    [Fact]
    public void WithoutAServerHalf_TheBarShowsWhatTheClientKnows()
    {
        if (!TryStart(out RecordingHost host, out WasmModSandbox sandbox)) return;
        using (sandbox)
        {
            (host.Connected, host.ServerListens) = (false, false);
            Frames(sandbox, host, 5);
            Assert.Empty(host.Draws);
            host.Connected = true;
            host.Extra.QuadTime = 12f;
            Frames(sandbox, host, 5);
            Assert.True(host.Draws.Count > 20);
            Assert.True(host.Drew("12")); // the powerup's seconds
            host.Player.Health = 0;
            host.Extra.AliveState = 0;
            Frames(sandbox, host, 5);
            Assert.True(host.Drew("RANKINGS"));
            Stop(sandbox, host);
        }
    }

    [Fact]
    public void Garbage_FromServerAndClientState_NeverStopsTheMod()
    {
        if (!TryStart(out RecordingHost host, out WasmModSandbox sandbox)) return;
        using (sandbox)
        {
            Random random = new(99);
            byte[] bytes = new byte[SmbPackets.MaxServerPayload];
            (host.Player.OriginX, host.Player.Yaw, host.Player.Health) = (float.NaN, float.PositiveInfinity, float.NaN);
            host.Entities.Add(new ModEntityState { EntityIndex = 9, OriginX = float.NaN });
            Send(sandbox, SmbNetEvents.Nameplates, SampleMessages.Nameplates((9, "Shambler", NameplateFlags.Monster, 60)));
            for (int i = 0; i < 1500; i++)
            {
                random.NextBytes(bytes);
                bytes[0] = SmbPackets.Version;
                int id = random.Next(-3, 30);
                byte[] payload = bytes[..random.Next(bytes.Length)];
                // Ids below zero are the client's own; from a server the sandbox refuses them.
                if (id < 0) Assert.False(sandbox.Event(id, payload));
                else Send(sandbox, id, payload);
                host.Input = new ModInputState { Buttons = random.Next(1 << 21), JustPressed = random.Next(1 << 21), MouseX = random.Next(1067), MouseY = random.Next(600), MouseButtons = random.Next(8), MouseWheelDelta = random.Next(-1, 2) };
                Frames(sandbox, host);
                Assert.True(host.Draws.Count < 16384);
                Assert.All(host.Draws, d => Assert.True(float.IsFinite(d.A + d.B + d.C + d.D + d.Size)));
            }
            Stop(sandbox, host);
        }
    }
}
