using SMBMod.Server.Core;
using SMBMod.Server.Weapons;
using VortexArena.Common.Modding;

namespace SMBMod.Server.Shop;

public enum QuakeSeason { None, Halloween, Christmas }

/// <summary>The holidays that change the game (the QuakeC <c>season</c>).</summary>
public static class QuakeSeasons
{
    public static readonly QuakeCvar Holidays = new("sv_quake_season", "auto", "Holiday decorations: auto (by date), none, halloween or christmas");

    public static Func<DateTime> Clock { get; set; } = static () => DateTime.Now;

    public static QuakeSeason Now => ChristmasMap(SmbRules.MapName) ? QuakeSeason.Christmas : Holidays.Text.Trim().ToLowerInvariant() switch
    {
        "halloween" => QuakeSeason.Halloween,
        "christmas" or "xmas" => QuakeSeason.Christmas,
        "" or "auto" => ByDate(Clock()),
        _ => QuakeSeason.None,
    };

    /// <summary>It is always Christmas on the Christmas maps, whatever the setting says.</summary>
    internal static bool ChristmasMap(string map)
        => map.Equals("xm01", StringComparison.OrdinalIgnoreCase) || map.StartsWith("bored2_", StringComparison.OrdinalIgnoreCase);

    public static QuakeSeason ByDate(DateTime day) => day.Month switch
    {
        10 => QuakeSeason.Halloween,
        12 => QuakeSeason.Christmas,
        _ => QuakeSeason.None,
    };

    internal static void Register(IServerModContext context) => context.RegisterCvar(Holidays.Name, Holidays.Default, Holidays.Help);
}
