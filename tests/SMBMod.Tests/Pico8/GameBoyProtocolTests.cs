using SMBMod.Pico8;
using SMBMod.Shared;
using SMBMod.Shared.GameBoy;
using Xunit;
using Xunit.Abstractions;

namespace SMBMod.Tests.Pico8;

public class GameBoyProtocolTests(ITestOutputHelper output)
{
    private const int ChunkSize = GameBoyProtocol.MaxToServer - 1;

    [Fact]
    public void Small_messages_round_trip()
    {
        var buffer = new byte[GameBoyProtocol.MaxToServer];
        var status = new GameBoyStatus(GameBoyMode.Playing, 200, GameBoyFlags.Muted, "folder/game-é");
        int length = GameBoyProtocol.WriteActive(buffer, status);
        Assert.Equal(SmbNetEvents.C2S_GameBoyActive, buffer[0]);
        Assert.True(GameBoyProtocol.TryReadActive(buffer.AsSpan(0, length), out GameBoyStatus active));
        Assert.Equal(status, active);

        length = GameBoyProtocol.WriteState(buffer, 7, status, new GameBoyButtons(33, 4));
        Assert.True(GameBoyProtocol.TryReadState(buffer.AsSpan(0, length), out byte slot, out GameBoyStatus state, out GameBoyButtons buttons));
        Assert.Equal((7, status, new GameBoyButtons(33, 4)), (slot, state, buttons));

        length = GameBoyProtocol.WriteLaunchCart(buffer, 9, "goat");
        Assert.True(GameBoyProtocol.TryReadLaunchCart(buffer.AsSpan(0, length), out byte shot, out string cart));
        Assert.Equal((9, "goat"), (shot, cart));

        GameBoyAudioCue[] cues = [new(GameBoyAudioCueKind.Sfx, 5, -1, 8, 4), new(GameBoyAudioCueKind.Music, -1, 3, 0, 60)];
        var read = new GameBoyAudioCue[GameBoyProtocol.MaxCues];
        length = GameBoyProtocol.WriteButtonSync(buffer, new GameBoyButtons(1, 2), cues);
        Assert.True(GameBoyProtocol.TryReadButtonSync(buffer.AsSpan(0, length), out buttons, read, out int count));
        Assert.Equal(cues, read[..count]);
        Assert.Equal(new GameBoyButtons(1, 2), buttons);

        length = GameBoyProtocol.WriteAudioHint(buffer, 3, cues);
        Assert.True(GameBoyProtocol.TryReadAudioHint(buffer.AsSpan(0, length), out slot, read, out count));
        Assert.Equal((3, 2), (slot, count));
        Assert.Equal(cues, read[..count]);
    }

    [Fact]
    public void Long_names_are_cut_and_still_fit()
    {
        var buffer = new byte[GameBoyProtocol.MaxToServer];
        int length = GameBoyProtocol.WriteLaunchCart(buffer, 0, new string('é', 500));
        Assert.InRange(length, 1, GameBoyProtocol.MaxCartName + 8);
        Assert.True(GameBoyProtocol.TryReadLaunchCart(buffer.AsSpan(0, length), out _, out string cart));
        Assert.All(cart, c => Assert.Equal('é', c));
    }

    [Fact]
    public void Cut_off_or_random_messages_never_throw()
    {
        var random = new Random(1);
        var cues = new GameBoyAudioCue[4]; // fewer than a message can hold
        var decoder = new GameBoyScreenDecoder();
        var encoder = new GameBoyScreenEncoder();
        var picture = Noise(random, 16);
        encoder.Restart(1);
        for (int i = 0; i < 30_000; i++)
        {
            var m = new byte[random.Next(0, 64)];
            random.NextBytes(m);
            for (byte opcode = 16; m.Length > 0 && opcode < 26; opcode++)
            {
                m[0] = opcode;
                GameBoyProtocol.TryReadActive(m, out _);
                GameBoyProtocol.TryReadLaunchCart(m, out _, out _);
                GameBoyProtocol.TryReadButtonSync(m, out _, cues, out int count);
                Assert.InRange(count, 0, cues.Length);
                GameBoyProtocol.TryReadScreenFrame(m, out _);
            }
            GameBoyProtocol.TryReadState(m, out _, out _, out _);
            GameBoyProtocol.TryReadAudioHint(m, out _, cues, out _);
            GameBoyProtocol.TryReadScreenDelta(m, out _, out _);
            if (m.Length > 2) m[2] |= 1;
            decoder.Apply(m);
        }
        // Good chunks with a few wrong bytes reach much deeper.
        var chunk = new byte[ChunkSize];
        for (int i = 0; i < 5000; i++)
        {
            picture[random.Next(picture.Length)] = (byte)random.Next(32);
            int length = encoder.Encode(picture, chunk);
            if (length == 0) continue;
            encoder.Commit();
            byte[] bad = chunk[..length];
            for (int n = 0; n < 3; n++) bad[random.Next(2, bad.Length)] = (byte)random.Next(256);
            decoder.Apply(bad.AsSpan(0, random.Next(bad.Length + 1)));
            foreach (byte color in decoder.Picture) Assert.InRange(color, 0, 31);
        }
    }

    // ---- pictures

    private static byte[] Noise(Random random, int colors)
    {
        var picture = new byte[GameBoyScreen.Pixels];
        for (int i = 0; i < picture.Length; i++) picture[i] = (byte)random.Next(colors);
        return picture;
    }

    /// <summary>Sends pictures until the receiver has the last one, and checks sizes and the result.</summary>
    private static int Send(GameBoyScreenEncoder encoder, GameBoyScreenDecoder decoder, byte[] picture, int size = ChunkSize)
    {
        var chunk = new byte[size];
        int bytes = 0;
        for (int i = 0, length; (length = encoder.Encode(picture, chunk)) > 0; i++)
        {
            Assert.True(i < 1000, "the picture never arrives");
            Assert.InRange(length, GameBoyScreen.HeaderSize, size);
            Assert.True(decoder.Apply(chunk.AsSpan(0, length)));
            encoder.Commit();
            bytes += length;
        }
        Assert.True(decoder.Picture.SequenceEqual(picture));
        Assert.False(decoder.Rebuilding);
        return bytes;
    }

    [Theory]
    [InlineData(GameBoyScreenEncoder.MinChunk)]
    [InlineData(100)]
    [InlineData(767)]
    [InlineData(1023)]
    [InlineData(4095)]
    public void Any_picture_arrives_exactly_in_chunks_of_any_size(int size)
    {
        var random = new Random(size);
        var encoder = new GameBoyScreenEncoder();
        var decoder = new GameBoyScreenDecoder();
        encoder.Restart(3);
        Send(encoder, decoder, new byte[GameBoyScreen.Pixels], size); // all black, still a key
        Assert.True(decoder.InSync);
        byte[] picture = Noise(random, 32);
        Send(encoder, decoder, picture, size);
        for (int round = 0; round < 200; round++)
        {
            // Rectangles, copies of other parts, scrolling and stray pixels.
            int x = random.Next(128), y = random.Next(128), w = random.Next(1, 129 - x), h = random.Next(1, 129 - y);
            var old = (byte[])picture.Clone();
            int dx = random.Next(-8, 9), dy = random.Next(-8, 9), kind = random.Next(4), color = random.Next(32);
            for (int py = y; py < y + h; py++)
                for (int px = x; px < x + w; px++)
                    picture[py * 128 + px] = kind switch
                    {
                        0 => (byte)color,
                        1 => old[(py + dy & 127) * 128 + (px + dx & 127)],
                        2 => (byte)((px ^ py) & 1) == 0 ? (byte)color : old[py * 128 + px],
                        _ => random.Next(20) == 0 ? (byte)random.Next(32) : old[py * 128 + px],
                    };
            Send(encoder, decoder, picture, size);
        }
    }

    [Fact]
    public void Chunks_that_were_not_sent_are_not_counted()
    {
        var random = new Random(4);
        var encoder = new GameBoyScreenEncoder();
        var decoder = new GameBoyScreenDecoder();
        encoder.Restart(1);
        var chunk = new byte[ChunkSize];
        byte[] picture = Noise(random, 6);
        for (int i = 0; i < 400; i++)
        {
            if (i % 7 == 0) picture[random.Next(picture.Length)] ^= 1;
            int length = encoder.Encode(picture, chunk);
            if (length == 0 || random.Next(3) == 0) continue; // dropped by the rate limit
            Assert.True(decoder.Apply(chunk.AsSpan(0, length)));
            encoder.Commit();
        }
        Send(encoder, decoder, picture);
    }

    [Fact]
    public void A_lost_chunk_is_noticed_and_a_key_repairs_it()
    {
        var random = new Random(4);
        var encoder = new GameBoyScreenEncoder();
        var decoder = new GameBoyScreenDecoder();
        encoder.Restart(1);
        byte[] picture = Noise(random, 4);
        Send(encoder, decoder, picture);
        var chunk = new byte[ChunkSize];
        for (int i = 0; i < 2; i++)
        {
            picture[i * 900] ^= 1;
            int length = encoder.Encode(picture, chunk);
            encoder.Commit();
            if (i == 1) Assert.False(decoder.Apply(chunk.AsSpan(0, length)));
        }
        Assert.False(decoder.InSync);
        encoder.Restart();
        Send(encoder, decoder, picture);
    }

    [Fact]
    public void Somebody_who_joins_later_gets_the_picture_and_can_follow()
    {
        var random = new Random(9);
        var encoder = new GameBoyScreenEncoder();
        var relay = new GameBoyScreenRelay();
        encoder.Restart(5);
        Assert.Empty(relay.Snapshot(2));
        byte[] picture = Noise(random, 32);
        var chunk = new byte[ChunkSize];
        void Play()
        {
            for (int length; (length = encoder.Encode(picture, chunk)) > 0; encoder.Commit()) Assert.True(relay.Accept(chunk.AsSpan(0, length)));
        }
        Play();
        var late = new GameBoyScreenDecoder();
        List<byte[]> snapshot = relay.Snapshot(2);
        Assert.NotEmpty(snapshot);
        foreach (byte[] payload in snapshot)
        {
            Assert.InRange(payload.Length, 1, GameBoyProtocol.MaxToClient);
            Assert.True(GameBoyProtocol.TryReadScreenDelta(payload, out byte slot, out ReadOnlySpan<byte> part));
            Assert.Equal(2, slot);
            Assert.True(late.Apply(part));
        }
        Assert.True(late.Picture.SequenceEqual(picture));
        picture[77] ^= 1;
        int next = encoder.Encode(picture, chunk);
        Assert.True(late.Apply(chunk.AsSpan(0, next)));
        Assert.True(late.Picture.SequenceEqual(picture));
    }

    /// <summary>The stream has 6 KiB a second. Real games must look right with that.</summary>
    [Theory]
    [InlineData("starfall")]
    [InlineData("frog")]
    [InlineData("elephant")]
    [InlineData("goat")]
    [InlineData("smb")]
    public void Real_games_stream_within_the_limits(string cart)
    {
        if (TestPaths.FolderOf(cart, output) is not { } folder) return;
        var bench = new Bench(new FolderCarts(folder), cart + ".p8").Frames(5);
        var encoder = new GameBoyScreenEncoder();
        var decoder = new GameBoyScreenDecoder();
        encoder.Restart(1);
        var chunk = new byte[767];
        int bytes = 0, sent = 0, exact = 0;
        double worst = 0;
        int every = bench.Console.FrameRate / 8 + 1;
        const int Pictures = 240;
        for (int i = 0; i < Pictures; i++)
        {
            bench.Console.Input.Player1 = (i / 4 % 4) switch { 0 => P8Input.X, 1 => P8Input.Right, 2 => P8Input.O | P8Input.Right, _ => 0 };
            bench.Frames(every);
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            int length = encoder.Encode(bench.Console.Pixels, chunk);
            if (i > 20) worst = Math.Max(worst, System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            if (length > 0)
            {
                Assert.InRange(length, 1, chunk.Length);
                Assert.True(decoder.Apply(chunk.AsSpan(0, length)));
                encoder.Commit();
                bytes += length;
                sent++;
            }
            if (decoder.Picture.SequenceEqual(bench.Console.Pixels)) exact++;
        }
        output.WriteLine($"{cart}: {sent} chunks, {bytes / Math.Max(1, sent)} bytes each, {exact * 100 / Pictures}% of the pictures exact at once, {worst:0.00} ms worst");
        Send(encoder, decoder, bench.Console.Pixels.ToArray());
    }
}
