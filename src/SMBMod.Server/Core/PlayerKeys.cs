using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;

namespace SMBMod.Server.Core;

/// <summary>
/// The buttons a player held in the last server frame. The host only fills a weapon slot's button fields while that weapon
/// runs, so code outside weapons has to ask here.
/// </summary>
internal static class PlayerKeys
{
    private const int ForwardBit = 1 << 0, BackBit = 1 << 1, LeftBit = 1 << 2, RightBit = 1 << 3, JumpBit = 1 << 4, CrouchBit = 1 << 5, AttackBit = 1 << 6, Attack2Bit = 1 << 7;

    public static bool Attack(Entity player) => Has(player, AttackBit);
    public static bool Attack2(Entity player) => Has(player, Attack2Bit) || player is Player { ButtonAttack2: true };
    public static bool Jump(Entity player) => Has(player, JumpBit);
    public static bool Crouch(Entity player) => player is Player { ButtonCrouch: true } || Has(player, CrouchBit);
    /// <summary>-1 back, 1 forward.</summary>
    public static float Forward(Entity player) => (Has(player, ForwardBit) ? 1f : 0f) - (Has(player, BackBit) ? 1f : 0f);
    /// <summary>-1 left, 1 right.</summary>
    public static float Side(Entity player) => (Has(player, RightBit) ? 1f : 0f) - (Has(player, LeftBit) ? 1f : 0f);

    private static bool Has(Entity player, int bit) => player is Player p && (p.PressedKeys & bit) != 0;
}
