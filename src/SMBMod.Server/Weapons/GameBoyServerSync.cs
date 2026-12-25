using System.Buffers.Binary;
using System.Text;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;

namespace SMBMod.Server.Weapons;

/// <summary>
/// The server half of the Game Boy (sv_pico8.qc): console commands, and passing the holder's cartridge name, buttons and
/// screen on to whoever spectates them. The game itself runs on the holder's machine; the server never looks at a frame.
/// </summary>
public sealed class GameBoyServerSync(IServerModChannel channel, Func<Player, int> peerOf, Func<IEnumerable<Player>> players)
{
    public const byte Version = 1;
    public const int MaxCartBytes = 64, MaxNameBytes = 48;
    /// <summary>Palette and 256 tiles of 34 bytes: the largest honest frame.</summary>
    public const int MaxFrameBytes = 16 + 256 * 34;
    /// <summary>At most 15 frames a second for each holder, whatever their client sends.</summary>
    public const float FrameInterval = 1f / 15f;
    /// <summary>Button changes go out at once but no faster than this.</summary>
    public const float StateInterval = 0.05f;

    public const byte FlagEquipped = 1, FlagActive = 2, FlagWatching = 4, FlagBroadcast = 8;

    /// <summary>The commands of sv_pico8.qc.</summary>
    public static readonly string[] Commands = ["gameboy", "gameboy_lower", "gameboy_spec_next", "gameboy_spec_free"];

    // ---- from clients -------------------------------------------------------------------------------------------------

    /// <summary>One message from a client. Returns whether it was a Game Boy message.</summary>
    public bool HandlePacket(Player sender, ReadOnlySpan<byte> payload)
    {
        if (payload.IsEmpty) return false;
        ReadOnlySpan<byte> body = payload[1..];
        GameBoyState s = GameBoy.Of(sender);
        switch (payload[0])
        {
            case SmbNetEvents.C2S_GameBoyActive:
                if (body.IsEmpty || !TryReadText(body[1..], MaxCartBytes, out string cart)) return true;
                if (body[0] == 0) GameBoy.ForceLower(sender);
                else if (CanPlay(sender) && !s.Active && Qc.Time >= s.RaiseCooldown) GameBoy.Raise(sender);
                string running = body[0] == 1 && s.Active ? cart : "";
                if (running != s.Cart) { s.Cart = running; s.Changed = true; }
                return true;
            case SmbNetEvents.C2S_GameBoyLaunchCart:
                // The cartridge in the slot; the throw itself comes from the attack button.
                if (CanPlay(sender) && TryReadText(body, MaxCartBytes, out string slot) && slot != s.Cart) { s.Cart = slot; s.Changed = true; }
                return true;
            case SmbNetEvents.C2S_GameBoyButtonSync:
                if (body.Length < 2 || !s.Active || s.Buttons1 == body[0] && s.Buttons2 == body[1]) return true;
                s.Buttons1 = body[0];
                s.Buttons2 = body[1];
                s.Changed = true;
                return true;
            case SmbNetEvents.C2S_GameBoyScreenFrame:
                RelayFrame(sender, s, body);
                return true;
            default:
                return false;
        }
    }

    private static bool CanPlay(Player player) => player.IsObserver || Qc.IsAlive(player) && GameBoy.Holding(player);

    private void RelayFrame(Player holder, GameBoyState s, ReadOnlySpan<byte> body)
    {
        if (!s.Active || body.Length is 0 or > MaxFrameBytes || Qc.Time < s.NextFrame) return;
        s.NextFrame = Qc.Time + FrameInterval;
        byte[]? message = null;
        foreach (Player viewer in players())
        {
            if (WatchedBy(viewer) != holder) continue;
            if (message is null)
            {
                message = new byte[body.Length + 1];
                message[0] = Version;
                body.CopyTo(message.AsSpan(1));
            }
            channel.SendToClient(peerOf(viewer), SmbNetEvents.GameBoyScreenDelta, message);
        }
    }

    // ---- to clients ---------------------------------------------------------------------------------------------------

    private static Player? WatchedBy(Player viewer) => viewer.IsObserver && viewer.Spectatee is { IsFreed: false } target && target != viewer ? target : null;

    /// <summary>Once a server tick: lowers consoles that cannot be up and sends what changed.</summary>
    public void Tick(bool intermission = false)
    {
        Player[] all = [.. players()];
        foreach (Player player in all)
        {
            GameBoyState s = GameBoy.Of(player);
            if (s.Active && (intermission || !CanPlay(player))) GameBoy.ForceLower(player);
        }
        var sent = new List<GameBoyState>();
        foreach (Player holder in all)
        {
            GameBoyState s = GameBoy.Of(holder);
            if (!s.Changed || Qc.Time < s.NextState) continue;
            s.NextState = Qc.Time + StateInterval;
            sent.Add(s);
            channel.SendToClient(peerOf(holder), SmbNetEvents.GameBoyState, Encode(holder, false));
            foreach (Player viewer in all)
                if (WatchedBy(viewer) == holder) SendWatching(viewer, holder);
        }
        foreach (GameBoyState s in sent) s.Changed = false;
        foreach (Player viewer in all)
        {
            // A spectator who has just changed cameras needs the new holder's state, or to be told there is none.
            GameBoyState s = GameBoy.Of(viewer);
            Player? target = WatchedBy(viewer);
            if (s.Watching == target) continue;
            s.Watching = target;
            if (target is not null) SendWatching(viewer, target);
            else channel.SendToClient(peerOf(viewer), SmbNetEvents.GameBoyState, Encode(viewer, false));
        }
    }

    private void SendWatching(Player viewer, Player holder)
        => channel.SendToClient(peerOf(viewer), SmbNetEvents.GameBoyState, Encode(holder, true));

    /// <summary>
    /// Version, flags, both pads' buttons, cartridge name, owner's name. Lengths are 16 bit, little endian.
    /// </summary>
    public static byte[] Encode(Player holder, bool watching)
    {
        GameBoyState s = GameBoy.Of(holder);
        byte flags = 0;
        if (GameBoy.Holding(holder)) flags |= FlagEquipped;
        if (s.Active) flags |= FlagActive;
        if (watching) flags |= FlagWatching;
        if (watching && s.Active) flags |= FlagBroadcast;
        byte[] cart = Cut(s.Cart, MaxCartBytes), name = Cut(holder.NetName ?? "", MaxNameBytes);
        byte[] message = new byte[4 + 2 + cart.Length + 2 + name.Length];
        message[0] = Version;
        message[1] = flags;
        message[2] = s.Buttons1;
        message[3] = s.Buttons2;
        BinaryPrimitives.WriteUInt16LittleEndian(message.AsSpan(4), (ushort)cart.Length);
        cart.CopyTo(message, 6);
        BinaryPrimitives.WriteUInt16LittleEndian(message.AsSpan(6 + cart.Length), (ushort)name.Length);
        name.CopyTo(message, 8 + cart.Length);
        return message;
    }

    /// <summary>UTF-8, cut between characters.</summary>
    private static byte[] Cut(string text, int most)
    {
        while (Encoding.UTF8.GetByteCount(text) > most) text = text[..^(char.IsLowSurrogate(text[^1]) && text.Length > 1 ? 2 : 1)];
        return Encoding.UTF8.GetBytes(text);
    }

    private static bool TryReadText(ReadOnlySpan<byte> from, int most, out string text)
    {
        text = "";
        if (from.Length < 2) return false;
        int length = BinaryPrimitives.ReadUInt16LittleEndian(from);
        if (length > most || from.Length < 2 + length) return false;
        // Other players see this name.
        text = new string([.. Encoding.UTF8.GetString(from.Slice(2, length)).Where(static ch => !char.IsControl(ch))]);
        return true;
    }

    // ---- commands -----------------------------------------------------------------------------------------------------

    /// <summary>One of <see cref="Commands"/>. Returns whether it was one.</summary>
    public bool Command(Player player, string name, bool intermission = false)
    {
        switch (name)
        {
            case "gameboy":
                if (intermission) return true;
                if (player.IsObserver)
                {
                    if (GameBoy.Of(player).Active) GameBoy.ForceLower(player);
                    else
                    {
                        GameBoy.Raise(player);
                        MapMover.Centerprint(player, "Game Boy opened (spectator mode)");
                    }
                    return true;
                }
                if (!Qc.IsAlive(player)) return true;
                if (!QuakeWeaponRegistry.Has(player, QuakeWeaponId.Gameboy)) QuakeWeaponRegistry.Give(player, QuakeWeaponId.Gameboy);
                QuakeWeaponRegistry.Select(player, QuakeWeaponId.Gameboy, true);
                return true;
            case "gameboy_lower":
                GameBoy.ForceLower(player);
                return true;
            case "gameboy_spec_next":
                if (!player.IsObserver) return true;
                Player[] playing = [.. players().Where(p => p != player && !p.IsObserver)];
                if (playing.Length == 0) return true;
                Player next = playing[(Array.IndexOf(playing, player.Spectatee) + 1) % playing.Length];
                player.Spectatee = next;
                player.SpectateeStatus = next.PlayerId;
                MapMover.Centerprint(player, "Spectating " + next.NetName);
                return true;
            case "gameboy_spec_free":
                if (!player.IsObserver) return true;
                player.Spectatee = null;
                player.SpectateeStatus = 0;
                MapMover.Centerprint(player, "Free-fly observer");
                return true;
            default:
                return false;
        }
    }

    /// <summary>A new life or a player who left: nothing stays raised.</summary>
    public static void PlayerReset(Player player, bool gone = false)
    {
        GameBoy.ForceLower(player);
        if (gone) GameBoy.Forget(player);
    }
}
