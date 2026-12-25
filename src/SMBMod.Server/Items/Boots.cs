using System.Numerics;
using SMBMod.Server.Weapons;
using VortexArena.Common.Framework;
using VortexArena.Common.Services;

namespace SMBMod.Server.Items;

/// <summary>The jump boots' stomp (<c>player_touch</c>): landing on someone crushes them and bounces the wearer.</summary>
public static class Boots
{
    public const float Damage = 200f, Bounce = 300f;

    /// <summary>Run after each move of a player who wears them. Returns who was stomped on.</summary>
    public static Entity? Stomp(Entity player)
    {
        if (player.OnGround && !Stands(player.GroundEntity) || player.Velocity.Z > 0f) return null;
        Entity? under = Stands(player.GroundEntity) ? player.GroundEntity
            : Api.Trace.Trace(player.Origin, player.Mins, player.Maxs, player.Origin - new Vector3(0f, 0f, 5f), MoveFilter.Normal, player).Ent;
        if (!Stands(under)) return null;
        Api.Entities.SetOrigin(player, player.Origin + new Vector3(0f, 0f, 2f));
        bool held = (player.Flags & EntFlags.JumpReleased) == 0;
        player.Velocity = player.Velocity with { Z = Bounce * (held ? 1.5f : 1f) };
        Qc.LeaveGround(player);
        Qc.Sound(player, SoundChannel.Body, "items/goomba.wav");
        Qc.Damage(under!, player, player, Damage, "crush");
        return under;
    }

    private static bool Stands(Entity? e) => e is { IsFreed: false } && (Qc.IsPlayer(e) || Qc.IsMonster(e)) && Qc.IsAlive(e);
}
