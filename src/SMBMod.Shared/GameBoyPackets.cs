namespace SMBMod.Shared;

public enum GameBoyMode : byte { Closed = 0, Playing = 1, Menu = 2 }

/// <summary><see cref="SmbNetEvents.GameBoyState"/>.</summary>
public sealed class GameBoyStateMessage
{
    /// <summary>The Game Boy is the weapon in hand.</summary>
    public bool Equipped;
    /// <summary>It is raised to the face: the player's keys go to the cartridge.</summary>
    public bool Active;
    /// <summary>This client watches somebody else's screen, which arrives as <see cref="SmbNetEvents.GameBoyScreenDelta"/>.</summary>
    public bool Watching;
    /// <summary>The server wants this client's screen, for spectators.</summary>
    public bool Broadcast;
    public int Player1Buttons, Player2Buttons;
    /// <summary>The cartridge's file name without folder or extension; empty = the client's own choice.</summary>
    public readonly FixedText Cart = new(64), OwnerName = new(48);

    public void Write(ref PacketWriter w)
    {
        w.U8(SmbPackets.Version);
        w.U8((Equipped ? 1 : 0) | (Active ? 2 : 0) | (Watching ? 4 : 0) | (Broadcast ? 8 : 0));
        w.U8(Player1Buttons); w.U8(Player2Buttons); w.Text(Cart); w.Text(OwnerName);
    }

    public bool TryRead(ReadOnlySpan<byte> payload)
    {
        PacketReader r = new(payload);
        if (!SmbPackets.Begin(ref r)) return false;
        int flags = r.U8();
        (Equipped, Active, Watching, Broadcast) = ((flags & 1) != 0, (flags & 2) != 0, (flags & 4) != 0, (flags & 8) != 0);
        Player1Buttons = r.U8(); Player2Buttons = r.U8(); r.Text(Cart); r.Text(OwnerName);
        return !r.Failed;
    }
}

public enum GameBoyAudioCue : byte { Sfx, Music, StopAll }

/// <summary><see cref="SmbNetEvents.GameBoyAudioHint"/>.</summary>
public struct GameBoyAudioHintMessage
{
    public GameBoyAudioCue Cue;
    public int Index, Channel;

    public readonly void Write(ref PacketWriter w) { w.U8(SmbPackets.Version); w.U8((int)Cue); w.I16(Index); w.U8(Channel); }

    public bool TryRead(ReadOnlySpan<byte> payload)
    {
        PacketReader r = new(payload);
        if (!SmbPackets.Begin(ref r)) return false;
        Cue = (GameBoyAudioCue)r.U8(); Index = r.I16(); Channel = r.U8();
        return !r.Failed;
    }
}

/// <summary>
/// The spectator picture. The 128x128 screen is 256 tiles of 8x8 pixels, one palette index per pixel; only
/// changed tiles are sent. A tile of one colour takes 3 bytes, any other 34.
///
/// The body is the same in both directions: <see cref="SmbNetEvents.C2S_GameBoyScreenFrame"/> is its opcode
/// followed by the body, <see cref="SmbNetEvents.GameBoyScreenDelta"/> is the version byte followed by the
/// body, so the server relays the bytes without decoding them.
/// </summary>
public static class GameBoyScreenCodec
{
    public const int Size = 128, Pixels = Size * Size, TileSize = 8, TilesPerRow = Size / TileSize, Tiles = TilesPerRow * TilesPerRow, PaletteSize = 16;

    private const int Solid = 0, Packed = 1;

    /// <summary>
    /// Writes the tiles of <paramref name="current"/> that differ from <paramref name="sent"/>, starting the
    /// search at <paramref name="cursor"/>, until <paramref name="w"/> has no room for another, and copies
    /// what it wrote into <paramref name="sent"/>. Pixels are 0 to 15, positions in <paramref name="palette"/>,
    /// whose values are PICO-8 colours (0 to 15, or 128 to 143 for the second set). Returns the tiles written.
    /// </summary>
    public static int WriteChanged(ref PacketWriter w, int capacity, ReadOnlySpan<byte> current, Span<byte> sent, ReadOnlySpan<byte> palette, ref int cursor)
    {
        w.Bytes(palette[..PaletteSize]);
        int written = 0;
        Span<byte> packed = stackalloc byte[TileSize * TileSize / 2];
        for (int step = 0; step < Tiles && w.Length + 3 + packed.Length <= capacity; step++)
        {
            int tile = cursor;
            cursor = (cursor + 1) % Tiles;
            int origin = Origin(tile);
            if (SameTile(current, sent, origin)) continue;
            byte first = current[origin];
            bool solid = true;
            for (int y = 0, p = 0; y < TileSize; y++)
            {
                ReadOnlySpan<byte> row = current.Slice(origin + y * Size, TileSize);
                for (int x = 0; x < TileSize; x += 2)
                {
                    solid &= row[x] == first && row[x + 1] == first;
                    packed[p++] = (byte)((row[x] & 15) | (row[x + 1] & 15) << 4);
                }
                row.CopyTo(sent.Slice(origin + y * Size, TileSize));
            }
            w.U8(tile); w.U8(solid ? Solid : Packed);
            if (solid) w.U8(first & 15); else w.Bytes(packed);
            written++;
        }
        return written;
    }

    /// <summary>Applies a body to <paramref name="pixels"/>. False = malformed; tiles before the fault are applied.</summary>
    public static bool TryApply(ReadOnlySpan<byte> body, Span<byte> pixels, Span<byte> palette)
    {
        PacketReader r = new(body);
        ReadOnlySpan<byte> colors = r.Bytes(PaletteSize);
        if (r.Failed || pixels.Length < Pixels) return false;
        colors.CopyTo(palette);
        while (r.Remaining > 0)
        {
            int origin = Origin(r.U8()), kind = r.U8();
            if (kind == Solid)
            {
                byte color = (byte)(r.U8() & 15);
                if (r.Failed) return false;
                for (int y = 0; y < TileSize; y++) pixels.Slice(origin + y * Size, TileSize).Fill(color);
            }
            else if (kind == Packed)
            {
                ReadOnlySpan<byte> packed = r.Bytes(TileSize * TileSize / 2);
                if (r.Failed) return false;
                for (int i = 0; i < packed.Length; i++)
                {
                    int at = origin + i / 4 * Size + i % 4 * 2;
                    pixels[at] = (byte)(packed[i] & 15);
                    pixels[at + 1] = (byte)(packed[i] >> 4);
                }
            }
            else return false;
        }
        return !r.Failed;
    }

    private static int Origin(int tile) => tile / TilesPerRow * TileSize * Size + tile % TilesPerRow * TileSize;

    private static bool SameTile(ReadOnlySpan<byte> a, ReadOnlySpan<byte> b, int origin)
    {
        for (int y = 0; y < TileSize; y++, origin += Size)
            if (!a.Slice(origin, TileSize).SequenceEqual(b.Slice(origin, TileSize))) return false;
        return true;
    }
}

/// <summary>
/// What the client mod sends: an opcode (<c>SmbNetEvents.C2S_*</c>) and a few bytes. The server reads the
/// opcode itself and hands the rest to the matching <c>TryRead</c>. All of it is a request from a program the
/// player controls: the server checks price, ownership and timing itself.
/// </summary>
public static class SmbClientMessages
{
    public const int CancelledRadial = 255;

    public static void ShopPurchase(ref PacketWriter w, int itemId) { w.U8(SmbNetEvents.C2S_ShopPurchase); w.U16(itemId); }
    public static void ShopClose(ref PacketWriter w) => w.U8(SmbNetEvents.C2S_ShopClose);
    public static void SelectChampion(ref PacketWriter w, int championId) { w.U8(SmbNetEvents.C2S_SelectChampion); w.U8(championId); }
    public static void ChampionAbility(ref PacketWriter w, int ability) { w.U8(SmbNetEvents.C2S_ChampionAbility); w.U8(ability); }
    public static void RadialSelect(ref PacketWriter w, int menuId, int entryId) { w.U8(SmbNetEvents.C2S_RadialSelect); w.U8(menuId); w.U8(entryId); }
    /// <summary><paramref name="vote"/>: 1 yes, -1 no.</summary>
    public static void VoteCast(ref PacketWriter w, int vote) { w.U8(SmbNetEvents.C2S_VoteCast); w.U8(vote + 1); }
    public static void GameBoyActive(ref PacketWriter w, GameBoyMode mode, ReadOnlySpan<char> cart) { w.U8(SmbNetEvents.C2S_GameBoyActive); w.U8((int)mode); w.Text(cart); }
    public static void GameBoyLaunchCart(ref PacketWriter w, ReadOnlySpan<char> cart) { w.U8(SmbNetEvents.C2S_GameBoyLaunchCart); w.Text(cart); }
    public static void GameBoyButtons(ref PacketWriter w, int player1, int player2) { w.U8(SmbNetEvents.C2S_GameBoyButtonSync); w.U8(player1); w.U8(player2); }

    // Each takes the payload WITHOUT its opcode byte.

    /// <summary>For the messages that carry one number: purchase (item id).</summary>
    public static bool TryReadShopPurchase(ReadOnlySpan<byte> body, out int itemId)
    {
        PacketReader r = new(body);
        itemId = r.U16();
        return !r.Failed;
    }

    /// <summary>Champion selection (champion id) and champion ability (ability number).</summary>
    public static bool TryReadByte(ReadOnlySpan<byte> body, out int value)
    {
        PacketReader r = new(body);
        value = r.U8();
        return !r.Failed;
    }

    public static bool TryReadRadialSelect(ReadOnlySpan<byte> body, out int menuId, out int entryId)
    {
        PacketReader r = new(body);
        menuId = r.U8(); entryId = r.U8();
        return !r.Failed;
    }

    public static bool TryReadVoteCast(ReadOnlySpan<byte> body, out int vote)
    {
        PacketReader r = new(body);
        vote = r.U8() - 1;
        return !r.Failed && vote is (1 or -1);
    }

    public static bool TryReadGameBoyActive(ReadOnlySpan<byte> body, out GameBoyMode mode, FixedText cart)
    {
        PacketReader r = new(body);
        mode = (GameBoyMode)r.U8(); r.Text(cart);
        return !r.Failed && mode <= GameBoyMode.Menu;
    }

    public static bool TryReadGameBoyLaunchCart(ReadOnlySpan<byte> body, FixedText cart)
    {
        PacketReader r = new(body);
        r.Text(cart);
        return !r.Failed;
    }

    public static bool TryReadGameBoyButtons(ReadOnlySpan<byte> body, out int player1, out int player2)
    {
        PacketReader r = new(body);
        player1 = r.U8(); player2 = r.U8();
        return !r.Failed;
    }
}
