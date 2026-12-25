using SMBMod.Shared;
using Vortex.Modding;

namespace SMBMod.Client;

/// <summary>Sends the mod's requests. Each returns false when it did not go out (rate limit, no server half), so the caller can try again.</summary>
internal static class ServerLink
{
    public static bool ShopPurchase(int itemId) { PacketWriter w = new(stackalloc byte[8]); SmbClientMessages.ShopPurchase(ref w, itemId); return Send(w); }
    public static bool ShopClose() { PacketWriter w = new(stackalloc byte[8]); SmbClientMessages.ShopClose(ref w); return Send(w); }
    public static bool SelectChampion(int id) { PacketWriter w = new(stackalloc byte[8]); SmbClientMessages.SelectChampion(ref w, id); return Send(w); }
    public static bool ChampionAbility(int ability) { PacketWriter w = new(stackalloc byte[8]); SmbClientMessages.ChampionAbility(ref w, ability); return Send(w); }
    public static bool RadialSelect(int menuId, int entryId) { PacketWriter w = new(stackalloc byte[8]); SmbClientMessages.RadialSelect(ref w, menuId, entryId); return Send(w); }
    public static bool VoteCast(int vote) { PacketWriter w = new(stackalloc byte[8]); SmbClientMessages.VoteCast(ref w, vote); return Send(w); }
    public static bool GameBoyActive(GameBoyMode mode, ReadOnlySpan<char> cart) { PacketWriter w = new(stackalloc byte[256]); SmbClientMessages.GameBoyActive(ref w, mode, cart); return Send(w); }
    public static bool GameBoyLaunchCart(ReadOnlySpan<char> cart) { PacketWriter w = new(stackalloc byte[256]); SmbClientMessages.GameBoyLaunchCart(ref w, cart); return Send(w); }
    public static bool GameBoyButtons(int player1, int player2) { PacketWriter w = new(stackalloc byte[8]); SmbClientMessages.GameBoyButtons(ref w, player1, player2); return Send(w); }

    public static bool Send(in PacketWriter w) => !w.Failed && Mod.SendToServer(w.Written);
}
