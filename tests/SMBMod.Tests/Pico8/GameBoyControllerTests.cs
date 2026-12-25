using SMBMod.Pico8;
using SMBMod.Shared;
using SMBMod.Shared.GameBoy;
using Xunit;

namespace SMBMod.Tests.Pico8;

public class GameBoyControllerTests
{
    private const float Tick = 1 / 60f;

    /// <summary>A game around the controller, with the rate limit a client mod has.</summary>
    private sealed class Host : IGameBoyHost
    {
        public readonly List<byte[]> Sent = [];
        public readonly List<GameBoySound> Sounds = [];
        public bool Drops;

        public bool SendToServer(ReadOnlySpan<byte> message)
        {
            Assert.InRange(message.Length, 1, GameBoyProtocol.MaxToServer);
            if (Drops) return false;
            Sent.Add(message.ToArray());
            return true;
        }

        public void PlaySound(GameBoySound sound, float volume) => Sounds.Add(sound);

        public IEnumerable<byte[]> Of(byte opcode) => Sent.Where(m => m[0] == opcode);

        public GameBoyStatus LastStatus()
        {
            Assert.True(GameBoyProtocol.TryReadActive(Of(SmbNetEvents.C2S_GameBoyActive).Last(), out GameBoyStatus status));
            return status;
        }
    }

    private sealed class Rig
    {
        public readonly Host Host = new();
        public readonly P8MemoryStorage Storage;
        public readonly GameBoyController Boy;
        public GameBoyInput Input;
        public readonly short[] Sound = new short[8192];
        public int Samples, Loudest;

        public Rig(IP8CartSource? carts = null, P8MemoryStorage? storage = null)
        {
            Storage = storage ?? new P8MemoryStorage();
            Boy = new GameBoyController(carts ?? new FolderCarts(TestPaths.Games), Storage, Host) { LocalSlot = 1 };
        }

        public Rig Play()
        {
            Boy.IsEquipped = true;
            Boy.Raise();
            return Run(1.6f);
        }

        public Rig Run(float seconds, float dt = Tick)
        {
            for (int i = 0; i < (int)MathF.Round(seconds / dt); i++)
            {
                Boy.Update(dt, Input);
                int count = Boy.ReadAudio(Sound);
                Samples += count;
                for (int s = 0; s < count; s++) Loudest = Math.Max(Loudest, Math.Abs((int)Sound[s]));
            }
            return this;
        }

        /// <summary>Presses and lets go.</summary>
        public Rig Tap(GameBoyKeys keys = 0, int player1 = 0)
        {
            (Input.Keys, Input.Player1) = (keys, player1);
            Run(2 * Tick);
            (Input.Keys, Input.Player1) = (0, 0);
            return Run(2 * Tick);
        }

        public byte[] State(GameBoyFlags flags, byte slot = 1)
        {
            var payload = new byte[64];
            int length = GameBoyProtocol.WriteState(payload, slot, new GameBoyStatus(GameBoyMode.Playing, 0, flags, "elephant"), default);
            return payload[..length];
        }
    }

    [Fact]
    public void Raising_switches_it_on_and_starts_the_default_game()
    {
        var rig = new Rig();
        rig.Boy.IsEquipped = true;
        rig.Boy.Raise();
        rig.Run(0.5f);
        Assert.Equal([GameBoySound.PowerOn], rig.Host.Sounds);
        Assert.Equal("elephant", rig.Boy.CartName);
        Assert.Contains(rig.Boy.Pixels.ToArray(), c => c != 0); // the boot picture
        Assert.Equal(0, rig.Boy.Console.FrameNumber);
        rig.Run(2);
        Assert.Equal(1, rig.Boy.RaiseAmount);
        Assert.True(rig.Boy.Console.FrameNumber > 20);
        Assert.True(rig.Boy.Pixels.SequenceEqual(rig.Boy.Console.Pixels));
        Assert.Equal(GameBoyMode.Playing, rig.Host.LastStatus().Mode);
        Assert.Equal("elephant", rig.Host.LastStatus().Cart);
        rig.Boy.Lower();
        rig.Run(1);
        Assert.Equal(0, rig.Boy.RaiseAmount);
        Assert.Equal(GameBoyMode.Closed, rig.Host.LastStatus().Mode);
        rig.Boy.Raise();
        Assert.Single(rig.Host.Sounds); // no second boot
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    [InlineData(240)]
    public void Games_and_sound_run_at_their_own_speed_whatever_the_frame_rate(int hostRate)
    {
        var rig = new Rig(new MemoryCarts().Add("elephant.p8", "n=0 function _update() n+=1 end")).Play();
        int before = rig.Boy.Console.FrameNumber;
        rig.Samples = 0;
        rig.Run(4, 1f / hostRate);
        Assert.InRange(rig.Boy.Console.FrameNumber - before, 118, 122);
        Assert.InRange(rig.Samples, 4 * P8Audio.SampleRate - 1500, 4 * P8Audio.SampleRate + 1500);
    }

    [Fact]
    public void The_budget_holds_for_an_endless_cartridge_at_any_frame_rate()
    {
        var rig = new Rig(new MemoryCarts().Add("elephant.p8", "function _update60() while true do end end").Add("ok.p8", "function _draw() cls(8) end"));
        rig.Boy.IsEquipped = true;
        rig.Boy.Raise();
        for (int i = 0; i < 200; i++)
        {
            rig.Boy.Update(0.1f, rig.Input);
            Assert.InRange(rig.Boy.Console.InstructionsUsed, 0, 220_000);
        }
        // The error is on the screen, and the menu still leads to another game.
        Assert.Equal(P8State.Failed, rig.Boy.Console.State);
        Assert.Contains(rig.Boy.Pixels.ToArray(), c => c != 0);
        Assert.True(rig.Boy.LoadCart("ok"));
        rig.Run(1);
        Assert.Equal(P8State.Running, rig.Boy.Console.State);
        Assert.Equal(8, rig.Boy.Pixels[0]);
    }

    [Fact]
    public void Buttons_reach_the_game_only_while_it_is_raised()
    {
        var rig = new Rig(new MemoryCarts().Add("elephant.p8", "function _draw() cls(btn()\\1%16+btn()\\256) end")).Play();
        (rig.Input.Player1, rig.Input.Player2) = (P8Input.Right, P8Input.Up);
        rig.Run(0.1f);
        Assert.Equal(2 + 4, rig.Boy.Pixels[0]);
        rig.Boy.Lower();
        rig.Run(1);
        Assert.Equal(0, rig.Boy.Pixels[0]);
    }

    [Fact]
    public void The_menu_starts_another_cartridge_without_leaking_the_button()
    {
        const string Counter = "n=0 function _update() if (btnp(4)) n+=1 poke(0x4300,n) end";
        var rig = new Rig(new MemoryCarts().Add("elephant.p8", Counter).Add("zebra.p8", Counter + " z=1")).Play();
        rig.Tap(GameBoyKeys.Menu);
        Assert.True(rig.Boy.IsMenuOpen);
        int frame = rig.Boy.Console.FrameNumber;
        rig.Run(0.5f);
        Assert.Equal(frame, rig.Boy.Console.FrameNumber); // paused
        Assert.Equal(GameBoyMode.Menu, rig.Host.LastStatus().Mode);
        // Up from the first row goes to the last: the last cartridge.
        rig.Tap(player1: P8Input.Up);
        rig.Input.Player1 = P8Input.O;
        rig.Run(1);
        Assert.False(rig.Boy.IsMenuOpen);
        Assert.Equal("zebra", rig.Boy.CartName);
        Assert.Equal(0, rig.Boy.Console.Memory.Ram[0x4300]);
        rig.Input.Player1 = 0;
        rig.Run(0.1f);
        rig.Tap(player1: P8Input.O);
        Assert.Equal(1, rig.Boy.Console.Memory.Ram[0x4300]);
        // It is remembered as recently played.
        Assert.NotNull(rig.Storage.Load("library"));
    }

    [Fact]
    public void Every_menu_row_can_be_chosen()
    {
        for (int row = 0; row < 16; row++)
        {
            var rig = new Rig { Input = default };
            rig.Boy.IsSpectator = row % 2 == 0;
            rig.Play().Tap(GameBoyKeys.Menu);
            for (int i = 0; i < row; i++) rig.Tap(player1: P8Input.Down);
            var before = rig.Boy.Pixels.ToArray();
            rig.Tap(player1: P8Input.Right);
            rig.Tap(GameBoyKeys.Favorite);
            rig.Tap(GameBoyKeys.Confirm);
            rig.Tap(player1: P8Input.Left);
            rig.Tap(GameBoyKeys.Back);
            rig.Run(1);
            Assert.Contains(before, c => c != 0);
            Assert.NotEqual(P8State.Failed, rig.Boy.Console.State);
        }
    }

    [Fact]
    public void Load_in_a_cartridge_leaves_a_way_back_in_the_menu()
    {
        var rig = new Rig(new MemoryCarts().Add("elephant.p8", "function _update() if (btnp(5)) load(\"b\",\"back to a\") end").Add("b.p8", "function _update() end")).Play();
        rig.Tap(player1: P8Input.X).Run(0.5f);
        Assert.Equal("b", rig.Boy.CartName);
        byte session = rig.Host.LastStatus().Session;
        rig.Tap(GameBoyKeys.Menu);
        for (int i = 0; i < 4; i++) rig.Tap(player1: P8Input.Down); // resume, lower, restart, sound, back
        rig.Tap(player1: P8Input.O).Run(0.5f);
        Assert.Equal("elephant", rig.Boy.CartName);
        Assert.Equal((byte)(session + 1), rig.Host.LastStatus().Session);
    }

    [Fact]
    public void Enter_opens_the_menu_unless_the_cartridge_takes_it()
    {
        var rig = new Rig(new MemoryCarts().Add("elephant.p8", "function _update() poke(0x5f30,1) if (btnp(6)) poke(0x4300,peek(0x4300)+1) end").Add("b.p8", "function _update() end")).Play();
        rig.Tap(GameBoyKeys.Pause);
        Assert.False(rig.Boy.IsMenuOpen);
        Assert.Equal(1, rig.Boy.Console.Memory.Ram[0x4300]);
        rig.Boy.LoadCart("b");
        rig.Run(0.5f).Tap(GameBoyKeys.Pause);
        Assert.True(rig.Boy.IsMenuOpen);
    }

    [Fact]
    public void Muting_stops_the_sound_and_not_the_music()
    {
        var rig = new Rig();
        rig.Play();
        rig.Boy.LoadCart("conformance");
        rig.Run(1);
        if (!rig.Boy.Console.Audio.IsMusicPlaying) rig.Tap(player1: P8Input.X).Run(1);
        Assert.True(rig.Loudest > 500);
        Assert.True(rig.Boy.Console.Audio.IsMusicPlaying);
        rig.Tap(GameBoyKeys.Mute);
        int tick = rig.Boy.Console.Audio.Status(56);
        rig.Samples = 0;
        rig.Run(0.5f);
        Assert.Equal(0, rig.Samples);
        Assert.NotEqual(tick, rig.Boy.Console.Audio.Status(56));
    }

    [Fact]
    public void Devkit_keyboard_and_mouse()
    {
        var rig = new Rig(new MemoryCarts().Add("elephant.p8", """
            poke(0x5f2d,1) s=""
            function _draw() while stat(30) do s..=ord(stat(31)).." " end cls(stat(32)\16) if (s=="104 128 13 8 ") cls(15) end
            """)).Play();
        Assert.True(rig.Boy.WantsMouse);
        rig.Input.MouseX = 100;
        rig.Run(0.1f);
        Assert.Equal(6, rig.Boy.Pixels[0]);
        rig.Boy.TypeText("hA");
        rig.Boy.SetKey(40, true);
        rig.Boy.SetKey(42, true);
        rig.Run(0.1f);
        Assert.Equal(15, rig.Boy.Pixels[0]);
        rig.Tap(GameBoyKeys.Menu);
        Assert.False(rig.Boy.WantsMouse);
    }

    [Fact]
    public void Devkit_keys_repeat_only_while_held_and_are_let_go()
    {
        var rig = new Rig(new MemoryCarts().Add("elephant.p8", """
            poke(0x5f2d,1) n=0
            function _draw() while stat(30) do stat(31) n+=1 end cls(n) if (stat(28,40)) pset(1,0,15) end
            """)).Play();
        Assert.True(rig.Boy.WantsKeyboard);
        rig.Boy.SetKey(40, true, repeat: true); // its press went to the menu
        See(0, held: false);
        rig.Boy.SetKey(40, true);
        rig.Boy.SetKey(40, true, repeat: true);
        See(2, held: true);
        rig.Boy.TypeText("x"u8); // still queued when focus is lost
        rig.Boy.ReleaseKeys();
        See(2, held: false);
        rig.Boy.TypeText("\u00e9\u2b05\ufe0f"u8); // two characters: the last mark belongs to the arrow
        rig.Boy.TypeText([0xff, (byte)'\n']);      // not UTF-8, and a control character
        See(5, held: false);

        void See(int typed, bool held)
        {
            rig.Run(0.1f);
            Assert.Equal((typed, held ? 15 : typed), (rig.Boy.Pixels[0], rig.Boy.Pixels[1]));
        }
    }

    [Fact]
    public void A_cartridge_with_only_the_mouse_leaves_the_keyboard_alone()
    {
        var rig = new Rig(new MemoryCarts().Add("elephant.p8", "poke(0x5f2d,1) function _draw() cls(stat(32)) end")).Play();
        Assert.True(rig.Boy.WantsMouse);
        Assert.False(rig.Boy.WantsKeyboard);
    }

    [Fact]
    public void Throwing_a_cartridge()
    {
        var rig = new Rig();
        Assert.False(rig.Boy.Launch());
        rig.Boy.IsEquipped = true;
        Assert.True(rig.Boy.Launch());
        Assert.False(rig.Boy.Launch());
        Assert.Equal(1, rig.Boy.Recoil);
        rig.Run(0.6f);
        Assert.Equal(0, rig.Boy.Recoil);
        Assert.True(rig.Boy.Launch());
        byte[][] shots = [.. rig.Host.Of(SmbNetEvents.C2S_GameBoyLaunchCart)];
        Assert.Equal([0, 1], shots.Select(m => { Assert.True(GameBoyProtocol.TryReadLaunchCart(m, out byte shot, out string cart)); Assert.Equal("elephant", cart); return shot; }));
        rig.Boy.Raise();
        rig.Run(1);
        Assert.False(rig.Boy.Launch());
    }

    [Fact]
    public void The_status_is_repeated_until_it_goes_out()
    {
        var rig = new Rig { Host = { Drops = true } }.Play();
        Assert.Empty(rig.Host.Sent);
        rig.Host.Drops = false;
        rig.Run(0.5f);
        Assert.Equal(GameBoyMode.Playing, rig.Host.LastStatus().Mode);
        int count = rig.Host.Sent.Count;
        rig.Run(3);
        Assert.Equal(count, rig.Host.Sent.Count); // nobody watches, nothing changed
    }

    [Fact]
    public void A_spectator_sees_and_hears_the_game_within_the_rate_limit()
    {
        var player = new Rig().Play();
        var watcher = new Rig { Boy = { LocalSlot = 9 } };
        watcher.Boy.Watcher.Watch(1);
        player.Boy.LoadCart("conformance");
        player.Run(1);
        Assert.True(player.Boy.Receive(SmbNetEvents.GameBoyState, player.State(GameBoyFlags.Watched)));
        Relay(player.Host.Of(SmbNetEvents.C2S_GameBoyActive).Last(), watcher.Boy);
        player.Host.Sent.Clear();

        const float Seconds = 6;
        int relayed = 0, bytes = 0;
        bool heard = false;
        for (float time = 0; time < Seconds; time += Tick)
        {
            player.Input.Player1 = time is > 1 and < 1.2f ? P8Input.X : time is > 2 and < 2.2f ? P8Input.O : 0;
            player.Run(Tick);
            for (; relayed < player.Host.Sent.Count; relayed++)
            {
                bytes += player.Host.Sent[relayed].Length;
                Relay(player.Host.Sent[relayed], watcher.Boy);
            }
            watcher.Run(Tick);
            heard |= watcher.Loudest > 500;
        }
        Assert.True(relayed / Seconds < 16, relayed / Seconds + " messages a second");
        Assert.True(bytes / Seconds < 7000, bytes / Seconds + " bytes a second");
        Assert.True(heard);
        Assert.True(watcher.Boy.IsWatching);
        Assert.Equal("conformance", watcher.Boy.Watcher.Status.Cart);
        // Once the player opens the menu it stands still, so the watcher has exactly the same picture.
        player.Tap(GameBoyKeys.Menu);
        for (int i = 0; i < 120; i++)
        {
            player.Run(Tick);
            for (; relayed < player.Host.Sent.Count; relayed++) Relay(player.Host.Sent[relayed], watcher.Boy);
            watcher.Run(Tick);
        }
        Assert.True(watcher.Boy.Pixels.SequenceEqual(player.Boy.Pixels));
        Assert.Equal(GameBoyMode.Menu, watcher.Boy.Watcher.Status.Mode);

        Assert.True(player.Boy.Receive(SmbNetEvents.GameBoyState, player.State(GameBoyFlags.PutAway)));
        Assert.False(player.Boy.IsRaised);
        Assert.False(watcher.Boy.Receive(SmbNetEvents.GameBoyState, player.State(0, slot: 4))); // somebody else
    }

    /// <summary>What a server does with a player's messages.</summary>
    private static void Relay(byte[] message, GameBoyController watcher)
    {
        var payload = new byte[GameBoyProtocol.MaxToClient];
        var cues = new GameBoyAudioCue[GameBoyProtocol.MaxCues];
        int length;
        switch (message[0])
        {
            case SmbNetEvents.C2S_GameBoyActive:
                Assert.True(GameBoyProtocol.TryReadActive(message, out GameBoyStatus status));
                length = GameBoyProtocol.WriteState(payload, 1, status, default);
                Assert.True(watcher.Receive(SmbNetEvents.GameBoyState, payload.AsSpan(0, length)));
                break;
            case SmbNetEvents.C2S_GameBoyButtonSync:
                Assert.True(GameBoyProtocol.TryReadButtonSync(message, out GameBoyButtons buttons, cues, out int count));
                length = GameBoyProtocol.WriteState(payload, 1, watcher.Watcher.Status, buttons);
                Assert.True(watcher.Receive(SmbNetEvents.GameBoyState, payload.AsSpan(0, length)));
                length = GameBoyProtocol.WriteAudioHint(payload, 1, cues.AsSpan(0, count));
                Assert.True(watcher.Receive(SmbNetEvents.GameBoyAudioHint, payload.AsSpan(0, length)));
                break;
            case SmbNetEvents.C2S_GameBoyScreenFrame:
                Assert.True(GameBoyProtocol.TryReadScreenFrame(message, out ReadOnlySpan<byte> chunk));
                length = GameBoyProtocol.WriteScreenDelta(payload, 1, chunk);
                Assert.True(watcher.Receive(SmbNetEvents.GameBoyScreenDelta, payload.AsSpan(0, length)));
                break;
        }
    }

    [Fact]
    public void Indexed_pictures_for_hosts_with_16_colours()
    {
        var rig = new Rig(new MemoryCarts().Add("elephant.p8", "pal({[0]=0,129,2,3,4,5,6,7,8,137,10,11,12,13,14,15},1) function _draw() for i=0,15 do rectfill(i*8,0,i*8+7,127,i) end end")).Play();
        byte[] pixels = new byte[GameBoyScreen.Pixels], palette = new byte[16];
        rig.Boy.CopyIndexed(pixels, palette);
        Assert.Contains((byte)129, palette);
        Assert.Contains((byte)137, palette);
        for (int i = 0; i < pixels.Length; i++) Assert.Equal(rig.Boy.Pixels[i], palette[pixels[i]] & 15 | (palette[pixels[i]] & 128) >> 3);
    }

    [Fact]
    public void The_screen_moves_with_the_view()
    {
        var rig = new Rig();
        Assert.Equal(default, rig.Boy.GetScreenRect(1920, 1080));
        rig.Play();
        (float x, float y, float size) = rig.Boy.GetScreenRect(1920, 1080);
        Assert.Equal((1920 - size) / 2, x, 1);
        Assert.Equal((64, 64), rig.Boy.PointAt(x + size / 2, y + size / 2, 1920, 1080));
        rig.Tap(GameBoyKeys.View).Run(1);
        Assert.Equal(GameBoyView.Corner, rig.Boy.View);
        Assert.True(rig.Boy.GetScreenRect(1920, 1080).Size < size);
        Assert.True(rig.Boy.GetScreenRect(1920, 1080).X > 1920 / 2);
        rig.Tap(GameBoyKeys.View);
        Assert.Equal(GameBoyView.Weapon, rig.Boy.View);
        Assert.Equal(default, rig.Boy.GetScreenRect(1920, 1080));
    }

    [Fact]
    public void It_works_without_any_cartridge()
    {
        var rig = new Rig(new MemoryCarts()).Play();
        Assert.Contains(rig.Boy.Pixels.ToArray(), c => c != 0);
        rig.Tap(GameBoyKeys.Menu).Tap(player1: P8Input.Up).Tap(GameBoyKeys.Confirm).Tap(GameBoyKeys.NextCart);
        Assert.False(rig.Boy.LoadCart("elephant"));
    }

    [Fact]
    public void A_steady_game_allocates_almost_nothing()
    {
        var rig = new Rig(new FolderCarts(TestPaths.Games)).Play();
        rig.Boy.LoadCart("starfall");
        rig.Boy.SetWatched(true);
        rig.Run(3);
        rig.Host.Drops = true;
        long before = GC.GetAllocatedBytesForCurrentThread();
        rig.Run(5);
        long perFrame = (GC.GetAllocatedBytesForCurrentThread() - before) / 300;
        Assert.InRange(perFrame, 0, 4096);
    }
}
