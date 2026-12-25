using SMBMod.Server.Weapons;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;

namespace SMBMod.Server.Gametypes;

/// <summary>Decides when dead players come back, on top of the host's own respawn rules.</summary>
internal static class PlayerRespawn
{
    public static bool IsDead(Entity player) => player is Player { IsDead: true, IsFreed: false, IsObserver: false };

    /// <summary>Playing, alive or dead; spectators are left out.</summary>
    public static IEnumerable<Player> Playing() => Qc.Players().OfType<Player>().Where(static p => !p.IsFreed && !p.IsObserver);

    public static IEnumerable<Player> Living() => Playing().Where(static p => Qc.IsAlive(p));

    /// <summary>A dead player cannot come back until <see cref="At"/> is called. Has to be repeated: the host resets it.</summary>
    public static void Hold(Player player)
    {
        if (IsDead(player)) player.RespawnFlags = (player.RespawnFlags | RespawnFlag.Deny) & ~RespawnFlag.Force;
    }

    /// <summary>
    /// A dead player cannot come back, and the result says whether fire or jump was pressed since the death. The host reads
    /// a dead player's buttons only to work out the respawn, so that has to go on, with a time that never comes.
    /// </summary>
    public static bool HoldUntilPressed(Player player)
    {
        if (!IsDead(player)) return false;
        player.RespawnFlags = (player.RespawnFlags | RespawnFlag.Silent) & ~(RespawnFlag.Force | RespawnFlag.Deny);
        player.RespawnTime = player.RespawnTimeMax = Qc.Time + 1000f;
        return player.DeadState is DeadFlag.Respawnable or DeadFlag.Respawning;
    }

    /// <summary>A dead player comes back at this time, without pressing a key.</summary>
    public static void At(Player player, float time)
    {
        if (!IsDead(player)) return;
        player.RespawnFlags = (player.RespawnFlags | RespawnFlag.Force) & ~RespawnFlag.Deny;
        // The host only works out a time of its own while there is none.
        player.RespawnTime = player.RespawnTimeMax = MathF.Max(0.01f, time);
    }

    public static void ReviveAll()
    {
        foreach (Player player in Playing()) At(player, Qc.Time);
    }
}
