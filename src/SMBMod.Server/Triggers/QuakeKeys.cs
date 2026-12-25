using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;

namespace SMBMod.Server.Triggers;

/// <summary>The silver, gold and platinum keys of doors, buttons and key triggers.</summary>
public static class QuakeKeys
{
    public const int GoldFlag = 8;
    public const int SilverFlag = 16;
    public const int PlatinumFlag = 16384;

    /// <summary>The key that a door's or button's spawnflags ask for.</summary>
    public static QuakeItems FromDoorFlags(int spawnFlags, bool alternateTargets)
    {
        if ((spawnFlags & GoldFlag) != 0)
            return QuakeItems.KeyGold;
        if ((spawnFlags & SilverFlag) != 0)
            return QuakeItems.KeySilver;
        // The platinum key shares its bit with the alternate targets.
        return (spawnFlags & PlatinumFlag) != 0 && !alternateTargets ? QuakeItems.KeyPlatinum : QuakeItems.None;
    }

    public static string Prompt(QuakeItems key, QuakeWorldType world)
    {
        string metal = key.HasFlag(QuakeItems.KeySilver) ? "silver" : key.HasFlag(QuakeItems.KeyGold) ? "gold" : "platinum";
        string kind = world switch
        {
            QuakeWorldType.Base => "keycard",
            QuakeWorldType.Metal => "runekey",
            _ => "key",
        };
        return $"You need the {metal} {kind}";
    }

    public static string MissingSound(QuakeWorldType world) => $"doors/{Theme(world)}try.wav";

    public static string UseSound(QuakeWorldType world) => $"doors/{Theme(world)}use.wav";

    public static bool Holds(QuakeGame game, Entity player, QuakeItems keys)
        => game.Players.Find(player) is { } state && (state.Items & keys) == keys;

    private static string Theme(QuakeWorldType world) => world switch
    {
        QuakeWorldType.Metal => "rune",
        QuakeWorldType.Base => "base",
        _ => "med",
    };
}
