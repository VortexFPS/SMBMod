using System.Text;

namespace SMBMod.Shared.GameBoy;

/// <summary>What a player is doing with the Game Boy.</summary>
public enum GameBoyMode : byte
{
    /// <summary>Lowered or not held.</summary>
    Closed = 0,
    /// <summary>Raised, running a cartridge.</summary>
    Playing = 1,
    /// <summary>Raised, showing the cartridge menu.</summary>
    Menu = 2,
}

[Flags]
public enum GameBoyFlags : byte
{
    None = 0,
    /// <summary>The player turned the sound off.</summary>
    Muted = 1,
    /// <summary>From the server to the player: somebody is watching, so send the picture and the sounds.</summary>
    Watched = 2,
    /// <summary>From the server to the player: put the Game Boy away (death, another weapon, intermission).</summary>
    PutAway = 4,
    // Server-only flags. The host does not expose a local player slot to the guest.
    Equipped = 8,
    Watching = 16,
    Spectator = 32,
    HasTarget = 64,
}

/// <summary>What a spectator should hear.</summary>
public enum GameBoyAudioCueKind : byte
{
    /// <summary>sfx(Id, Channel, Offset, Length); an Id of -1 stops the channel and -2 ends its loop.</summary>
    Sfx = 0,
    /// <summary>music(Id, Length × 16 ms, Channel as the mask); an Id of -1 stops the music.</summary>
    Music = 1,
    /// <summary>One of the console's own sounds, numbered by <see cref="Id"/>.</summary>
    Interface = 2,
}

/// <summary>One sound to play on a spectator's machine.</summary>
public readonly record struct GameBoyAudioCue(GameBoyAudioCueKind Kind, sbyte Id, sbyte Channel, byte Offset, byte Length)
{
    public const int Size = 5;
}

/// <summary>A player's Game Boy as other players see it.</summary>
/// <param name="Session">Changes whenever another cartridge starts; screen chunks of other sessions are void.</param>
/// <param name="Cart">Path of the cartridge without its extension, or empty.</param>
public readonly record struct GameBoyStatus(GameBoyMode Mode, byte Session, GameBoyFlags Flags, string Cart);

/// <summary>Both players' buttons, as in btn(): left 1, right 2, up 4, down 8, O 16, X 32, pause 64.</summary>
public readonly record struct GameBoyButtons(byte Player1, byte Player2);

/// <summary>
/// The Game Boy's messages, apart from the picture stream in <see cref="GameBoyScreenEncoder"/>. Every Write method
/// returns the number of bytes written, or 0 when the destination is too small. Every TryRead method rejects malformed
/// input without throwing, because the bytes come from another machine.
/// </summary>
/// <remarks>
/// Messages to the server start with their opcode. Messages to clients have their number outside the payload and start
/// with the slot of the player whose Game Boy they describe.
/// </remarks>
public static class GameBoyProtocol
{
    /// <summary>Largest message a client mod may send.</summary>
    public const int MaxToServer = 1024;
    /// <summary>Largest message a server mod may send.</summary>
    public const int MaxToClient = 4096;
    /// <summary>Longest cartridge name in UTF-8 bytes.</summary>
    public const int MaxCartName = 96;
    /// <summary>Most sounds in one message.</summary>
    public const int MaxCues = 32;

    // ---- client to server

    /// <summary>C2S_GameBoyActive: opcode, mode, session, flags, name length, name.</summary>
    public static int WriteActive(Span<byte> dest, in GameBoyStatus status) => WriteStatus(dest, SmbNetEvents.C2S_GameBoyActive, status);

    public static bool TryReadActive(ReadOnlySpan<byte> message, out GameBoyStatus status) =>
        TryReadStatus(message, SmbNetEvents.C2S_GameBoyActive, out status);

    /// <summary>C2S_GameBoyLaunchCart: opcode, shot number, name length, name. The number tells repeated shots apart.</summary>
    public static int WriteLaunchCart(Span<byte> dest, byte shot, string cart)
    {
        if (dest.Length < 3) return 0;
        dest[0] = SmbNetEvents.C2S_GameBoyLaunchCart;
        dest[1] = shot;
        int name = WriteName(dest[2..], cart);
        return name == 0 ? 0 : 2 + name;
    }

    public static bool TryReadLaunchCart(ReadOnlySpan<byte> message, out byte shot, out string cart)
    {
        shot = 0;
        cart = "";
        if (message.Length < 3 || message[0] != SmbNetEvents.C2S_GameBoyLaunchCart) return false;
        shot = message[1];
        return TryReadName(message[2..], out cart);
    }

    /// <summary>C2S_GameBoyButtonSync: opcode, player 1, player 2, then the sounds started since the last one.</summary>
    public static int WriteButtonSync(Span<byte> dest, GameBoyButtons buttons, ReadOnlySpan<GameBoyAudioCue> cues = default)
    {
        cues = cues[..Math.Min(cues.Length, MaxCues)];
        int length = 3 + cues.Length * GameBoyAudioCue.Size;
        if (dest.Length < length) return 0;
        dest[0] = SmbNetEvents.C2S_GameBoyButtonSync;
        dest[1] = buttons.Player1;
        dest[2] = buttons.Player2;
        WriteCues(dest[3..], cues);
        return length;
    }

    /// <summary>Reads the buttons and up to <paramref name="cues"/>.Length sounds.</summary>
    public static bool TryReadButtonSync(ReadOnlySpan<byte> message, out GameBoyButtons buttons, Span<GameBoyAudioCue> cues, out int cueCount)
    {
        buttons = default;
        cueCount = 0;
        if (message.Length < 3 || message[0] != SmbNetEvents.C2S_GameBoyButtonSync) return false;
        if (!TryReadCues(message[3..], cues, out cueCount)) return false;
        buttons = new GameBoyButtons(message[1], message[2]);
        return true;
    }

    // ---- server to client

    /// <summary>GameBoyState: slot, mode, session, flags, player 1, player 2, name length, name.</summary>
    public static int WriteState(Span<byte> dest, byte slot, in GameBoyStatus status, GameBoyButtons buttons)
    {
        if (dest.Length < 7) return 0;
        dest[0] = slot;
        dest[1] = (byte)status.Mode;
        dest[2] = status.Session;
        dest[3] = (byte)status.Flags;
        dest[4] = buttons.Player1;
        dest[5] = buttons.Player2;
        int name = WriteName(dest[6..], status.Cart);
        return name == 0 ? 0 : 6 + name;
    }

    public static bool TryReadState(ReadOnlySpan<byte> payload, out byte slot, out GameBoyStatus status, out GameBoyButtons buttons)
    {
        slot = 0;
        status = default;
        buttons = default;
        if (payload.Length < 7 || payload[1] > (byte)GameBoyMode.Menu || !TryReadName(payload[6..], out string cart)) return false;
        slot = payload[0];
        status = new GameBoyStatus((GameBoyMode)payload[1], payload[2], (GameBoyFlags)payload[3], cart);
        buttons = new GameBoyButtons(payload[4], payload[5]);
        return true;
    }

    /// <summary>GameBoyAudioHint: slot, then the sounds.</summary>
    public static int WriteAudioHint(Span<byte> dest, byte slot, ReadOnlySpan<GameBoyAudioCue> cues)
    {
        cues = cues[..Math.Min(cues.Length, MaxCues)];
        int length = 1 + cues.Length * GameBoyAudioCue.Size;
        if (dest.Length < length) return 0;
        dest[0] = slot;
        WriteCues(dest[1..], cues);
        return length;
    }

    public static bool TryReadAudioHint(ReadOnlySpan<byte> payload, out byte slot, Span<GameBoyAudioCue> cues, out int cueCount)
    {
        slot = 0;
        cueCount = 0;
        if (payload.IsEmpty || !TryReadCues(payload[1..], cues, out cueCount)) return false;
        slot = payload[0];
        return true;
    }

    /// <summary>
    /// GameBoyScreenDelta: slot, then a picture chunk exactly as the playing client sent it in C2S_GameBoyScreenFrame.
    /// The server can pass chunks on without unpacking them.
    /// </summary>
    public static int WriteScreenDelta(Span<byte> dest, byte slot, ReadOnlySpan<byte> chunk)
    {
        if (dest.Length < chunk.Length + 1) return 0;
        dest[0] = slot;
        chunk.CopyTo(dest[1..]);
        return chunk.Length + 1;
    }

    public static bool TryReadScreenDelta(ReadOnlySpan<byte> payload, out byte slot, out ReadOnlySpan<byte> chunk)
    {
        slot = payload.IsEmpty ? (byte)0 : payload[0];
        chunk = payload.IsEmpty ? default : payload[1..];
        return chunk.Length >= GameBoyScreen.HeaderSize;
    }

    /// <summary>The picture chunk in a C2S_GameBoyScreenFrame message.</summary>
    public static bool TryReadScreenFrame(ReadOnlySpan<byte> message, out ReadOnlySpan<byte> chunk)
    {
        chunk = message.Length > 0 && message[0] == SmbNetEvents.C2S_GameBoyScreenFrame ? message[1..] : default;
        return chunk.Length >= GameBoyScreen.HeaderSize;
    }

    // ---- shared pieces

    private static int WriteStatus(Span<byte> dest, byte opcode, in GameBoyStatus status)
    {
        if (dest.Length < 5) return 0;
        dest[0] = opcode;
        dest[1] = (byte)status.Mode;
        dest[2] = status.Session;
        dest[3] = (byte)status.Flags;
        int name = WriteName(dest[4..], status.Cart);
        return name == 0 ? 0 : 4 + name;
    }

    private static bool TryReadStatus(ReadOnlySpan<byte> message, byte opcode, out GameBoyStatus status)
    {
        status = default;
        if (message.Length < 5 || message[0] != opcode || message[1] > (byte)GameBoyMode.Menu) return false;
        if (!TryReadName(message[4..], out string cart)) return false;
        status = new GameBoyStatus((GameBoyMode)message[1], message[2], (GameBoyFlags)message[3], cart);
        return true;
    }

    private static int WriteName(Span<byte> dest, string name)
    {
        // Longer names are cut at a character, never inside one.
        Span<byte> bytes = stackalloc byte[MaxCartName];
        Encoding.UTF8.GetEncoder().Convert(name, bytes, true, out _, out int length, out _);
        if (dest.Length < 1 + length) return 0;
        dest[0] = (byte)length;
        bytes[..length].CopyTo(dest[1..]);
        return 1 + length;
    }

    private static bool TryReadName(ReadOnlySpan<byte> source, out string name)
    {
        name = "";
        if (source.IsEmpty || source[0] > MaxCartName || source.Length != 1 + source[0]) return false;
        ReadOnlySpan<byte> bytes = source[1..];
        // Names are shown on screen and used to look up files: control characters have no place in them.
        foreach (byte b in bytes) if (b < 32 || b == 127) return false;
        if (!System.Text.Unicode.Utf8.IsValid(bytes)) return false;
        name = Encoding.UTF8.GetString(bytes);
        return true;
    }

    private static void WriteCues(Span<byte> dest, ReadOnlySpan<GameBoyAudioCue> cues)
    {
        for (int i = 0; i < cues.Length; i++)
        {
            Span<byte> at = dest.Slice(i * GameBoyAudioCue.Size, GameBoyAudioCue.Size);
            GameBoyAudioCue cue = cues[i];
            at[0] = (byte)cue.Kind;
            at[1] = (byte)cue.Id;
            at[2] = (byte)cue.Channel;
            at[3] = cue.Offset;
            at[4] = cue.Length;
        }
    }

    private static bool TryReadCues(ReadOnlySpan<byte> source, Span<GameBoyAudioCue> cues, out int count)
    {
        count = 0;
        if (source.Length % GameBoyAudioCue.Size != 0 || source.Length > MaxCues * GameBoyAudioCue.Size) return false;
        int total = Math.Min(source.Length / GameBoyAudioCue.Size, cues.Length);
        for (int i = 0; i < total; i++)
        {
            ReadOnlySpan<byte> at = source.Slice(i * GameBoyAudioCue.Size, GameBoyAudioCue.Size);
            if (at[0] > (byte)GameBoyAudioCueKind.Interface) return false;
            cues[i] = new GameBoyAudioCue((GameBoyAudioCueKind)at[0], (sbyte)at[1], (sbyte)at[2], at[3], at[4]);
        }
        count = total;
        return true;
    }
}
