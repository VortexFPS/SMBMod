using SMBMod.Server.Core;
using VortexArena.Common.Modding;

namespace SMBMod.Server.Champions;

/// <summary>The server settings of the champions.</summary>
public static class ChampionCvars
{
    public static readonly QuakeCvar Enabled = new("g_quake_champions", "1", "Let players choose a champion");
    public static readonly QuakeCvar Models = new("g_quake_champion_models", "1", "Champions use their own player models");
    public static readonly QuakeCvar Unlocks = new("g_quake_champion_unlocks", "0", "Champions other than Ranger and Katria have to be bought from the shopkeeper first");
    public static readonly QuakeCvar DingusTime = new("sv_quake_dingus_time", "0.5", "Seconds between two hits of Dingus on the same target");
    public static readonly QuakeCvar PoopCount = new("sv_quake_poop_count", "4", "How many extra spits follow the first one of Poop Head and Sorlag");
    public static readonly QuakeCvar BlockLimit = new("sv_quake_steve_blocklimit", "8", "How many blocks one Steve can have in the world");
    public static readonly QuakeCvar Dinguses = new("sv_allow_customplayermodels_dingus", "", "Names of the players who may be Dingus, separated by spaces");
    public static readonly QuakeCvar Goats = new("sv_allow_customplayermodels_goatlist", "", "Names of the players who may be Goat, separated by spaces");
    public static readonly QuakeCvar Mimes = new("sv_allow_customplayermodels_mime", "", "Names of the players who may be Mime, separated by spaces");
    public static readonly QuakeCvar Specials = new("sv_allow_customplayermodels_speciallist", "", "Names of the players who may be Mario, separated by spaces");

    public static IReadOnlyList<QuakeCvar> All { get; } =
        [Enabled, Models, Unlocks, DingusTime, PoopCount, BlockLimit, Dinguses, Goats, Mimes, Specials];

    internal static void Register(IServerModContext context)
    {
        foreach (QuakeCvar cvar in All) context.RegisterCvar(cvar.Name, cvar.Default, cvar.Help);
    }
}
