namespace SMBMod.Shared;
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
}
