using SMBMod.Shared.GameBoy;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;

namespace SMBMod.Server.Weapons;

/// <summary>
/// The server half of the Game Boy (sv_pico8.qc): console commands, and passing the holder's cartridge name, buttons and
/// screen on to whoever spectates them. The game itself runs on the holder's machine; the server validates chunks and caches a picture for new viewers.
/// </summary>
public sealed class GameBoyServerSync(IServerModChannel channel, Func<Player, int> peerOf, Func<IEnumerable<Player>> players)
{
    /// <summary>At most 15 frames a second for each holder, whatever their client sends.</summary>
    public const float FrameInterval = 1f / 15f;
    /// <summary>Button changes go out at once but no faster than this.</summary>
    public const float StateInterval = 0.05f;

    /// <summary>The commands of sv_pico8.qc.</summary>
    public static readonly string[] Commands = ["gameboy", "gameboy_lower", "gameboy_spec_next", "gameboy_spec_free"];

    // ---- from clients -------------------------------------------------------------------------------------------------

    /// <summary>One message from a client. Returns whether it was a Game Boy message.</summary>
    public bool HandlePacket(Player sender, ReadOnlySpan<byte> payload)
    {
        if (payload.IsEmpty) return false;
        GameBoyState s = GameBoy.Of(sender);
        switch (payload[0])
        {
            case SmbNetEvents.C2S_GameBoyActive:
                if (!GameBoyProtocol.TryReadActive(payload, out var status)) return true;
                if (status.Mode == GameBoyMode.Closed) GameBoy.ForceLower(sender);
                else if (CanPlay(sender) && !s.Active && Qc.Time >= s.RaiseCooldown) GameBoy.Raise(sender);
                if (!s.Active && status.Mode != GameBoyMode.Closed) { s.Changed = true; return true; }
                if (s.Session != status.Session || s.Cart != status.Cart) s.Relay = null;
                s.Session = status.Session;
                s.Cart = status.Cart;
                s.Menu = status.Mode == GameBoyMode.Menu;
                s.Muted = (status.Flags & GameBoyFlags.Muted) != 0;
                s.Changed = true;
                return true;
            case SmbNetEvents.C2S_GameBoyLaunchCart:
                if (s.Active || sender.IsObserver || !GameBoy.Holding(sender) || !Qc.IsAlive(sender)
                    || !GameBoyProtocol.TryReadLaunchCart(payload, out byte shot, out string cart)
                    || s.LastShot == shot) return true;
                s.LastShot = shot;
                s.Changed |= cart != s.Cart;
                s.Cart = cart;
                // The host attack button drives the projectile and enforces the refire timer.
                // Replaying a packet must never fire a second shot.
                return true;
            case SmbNetEvents.C2S_GameBoyButtonSync:
                Span<GameBoyAudioCue> cues = stackalloc GameBoyAudioCue[GameBoyProtocol.MaxCues];
                if (!s.Active || !GameBoyProtocol.TryReadButtonSync(payload, out var buttons, cues, out int count)) return true;
                s.Changed |= s.Buttons1 != buttons.Player1 || s.Buttons2 != buttons.Player2;
                (s.Buttons1, s.Buttons2) = (buttons.Player1, buttons.Player2);
                if (count > 0)
                {
                    Span<byte> hint = stackalloc byte[1 + GameBoyProtocol.MaxCues * GameBoyAudioCue.Size];
                    int length = GameBoyProtocol.WriteAudioHint(hint, (byte)sender.PlayerId, cues[..count]);
                    Relay(sender, SmbNetEvents.GameBoyAudioHint, hint[..length]);
                }
                return true;
            case SmbNetEvents.C2S_GameBoyScreenFrame:
                if (!s.Active || payload.Length > GameBoyProtocol.MaxToServer || Qc.Time < s.NextFrame
                    || !GameBoyProtocol.TryReadScreenFrame(payload, out var chunk) || chunk[0] != s.Session) return true;
                if (!(s.Relay ??= new()).Accept(chunk)) return true;
                s.NextFrame = Qc.Time + FrameInterval;
                Span<byte> frame = stackalloc byte[payload.Length];
                GameBoyProtocol.WriteScreenDelta(frame, (byte)sender.PlayerId, chunk);
                Relay(sender, SmbNetEvents.GameBoyScreenDelta, frame);
                return true;
            default:
                return false;
        }
    }

    private static bool CanPlay(Player player) => player.IsObserver || Qc.IsAlive(player) && GameBoy.Holding(player);

    private void Relay(Player holder, int id, ReadOnlySpan<byte> message)
    {
        foreach (Player viewer in players())
            if (WatchedBy(viewer) == holder) channel.SendToClient(peerOf(viewer), id, message);
    }

    private static Player? WatchedBy(Player viewer) => viewer.IsObserver && viewer.Spectatee is { IsFreed: false } target && target != viewer ? target : null;

    private readonly HashSet<Player> _targets = [];

    public void Tick(bool intermission = false)
    {
        Player[] all = [.. players()];
        _targets.Clear();
        foreach (Player viewer in all)
            if (WatchedBy(viewer) is { } target) _targets.Add(target);
        foreach (Player holder in all)
        {
            GameBoyState s = GameBoy.Of(holder);
            if (s.Active && (intermission || !CanPlay(holder))) GameBoy.ForceLower(holder);
            bool watched = _targets.Contains(holder);
            s.Changed |= s.Watched != watched;
            s.Watched = watched;
            if (!s.Changed || Qc.Time < s.NextState) continue;
            s.NextState = Qc.Time + StateInterval;
            s.Changed = false;
            channel.SendToClient(peerOf(holder), SmbNetEvents.GameBoyState, Encode(holder, false));
            if (!watched) continue;
            foreach (Player viewer in all)
                if (WatchedBy(viewer) == holder && GameBoy.Of(viewer).Watching == holder)
                    channel.SendToClient(peerOf(viewer), SmbNetEvents.GameBoyState, Encode(holder, true));
        }
        foreach (Player viewer in all)
        {
            GameBoyState s = GameBoy.Of(viewer);
            Player? target = WatchedBy(viewer);
            if (s.Watching == target) continue;
            s.Watching = target;
            if (target is null)
            {
                channel.SendToClient(peerOf(viewer), SmbNetEvents.GameBoyState, Encode(viewer, false));
                continue;
            }
            channel.SendToClient(peerOf(viewer), SmbNetEvents.GameBoyState, Encode(target, true));
            if (GameBoy.Of(target).Relay is { } relay)
                foreach (var chunk in relay.Snapshot((byte)target.PlayerId))
                    channel.SendToClient(peerOf(viewer), SmbNetEvents.GameBoyScreenDelta, chunk);
        }
    }

    public static byte[] Encode(Player holder, bool watching)
    {
        GameBoyState s = GameBoy.Of(holder);
        GameBoyFlags flags = watching ? GameBoyFlags.Watching : GameBoyFlags.None;
        if (s.Muted) flags |= GameBoyFlags.Muted;
        if (holder.IsObserver) flags |= GameBoyFlags.Spectator;
        if (WatchedBy(holder) != null) flags |= GameBoyFlags.HasTarget;
        if (GameBoy.Holding(holder) || holder.IsObserver && s.Active) flags |= GameBoyFlags.Equipped;
        if (!s.Active) flags |= GameBoyFlags.PutAway;
        if (s.Active && s.Watched && !watching) flags |= GameBoyFlags.Watched;
        var mode = !s.Active ? GameBoyMode.Closed : s.Menu ? GameBoyMode.Menu : GameBoyMode.Playing;
        Span<byte> buffer = stackalloc byte[7 + GameBoyProtocol.MaxCartName];
        int length = GameBoyProtocol.WriteState(buffer, (byte)holder.PlayerId, new(mode, s.Session, flags, s.Cart), new(s.Buttons1, s.Buttons2));
        return buffer[..length].ToArray();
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
