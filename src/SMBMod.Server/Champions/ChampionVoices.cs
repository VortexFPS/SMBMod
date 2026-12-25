using System.Collections.Frozen;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;

namespace SMBMod.Server.Champions;

/// <summary>What a champion says when a player becomes them, and the sound of their jump.</summary>
public static class ChampionVoices
{
    private static readonly FrozenDictionary<QuakeChampionId, string[]> Starts = new Dictionary<QuakeChampionId, string[]>
    {
        [QuakeChampionId.Banjo] = ["player_banjo/start.wav"],
        [QuakeChampionId.Bean] = Many("player_bean/start", 4),
        [QuakeChampionId.Chief] = ["player_chief/start.wav"],
        [QuakeChampionId.Clippy] = ["player_clippy/start.wav"],
        [QuakeChampionId.Corrupted] = Numbered("player_corrupted/start", 3),
        [QuakeChampionId.CrazyDave] = Numbered("player_crazydave/start", 7),
        [QuakeChampionId.Demon] = ["demon/sight2.wav"],
        [QuakeChampionId.Dingus] = ["player_dingus/start.wav"],
        [QuakeChampionId.Doom] = ["player_doom/start.wav"],
        [QuakeChampionId.Dryad] = Numbered("player_dryad/start", 3),
        [QuakeChampionId.Duck] = ["player_duck/start.wav"],
        [QuakeChampionId.Duke] = ["player_duke/letsrk.wav", "player_duke/hail.wav", "player_duke/groovy.wav", "player_duke/kickmyass.wav"],
        [QuakeChampionId.Dusk] = ["player_dusk/sicklestart.wav"],
        [QuakeChampionId.Enyo] = ["player_enyo/taunts/justgettingstarted.wav", "player_enyo/taunts/dogethis.wav"],
        [QuakeChampionId.Erebus] = Many("player_erebus/start", 4),
        [QuakeChampionId.Floyd] = ["floyd/sight.wav"],
        [QuakeChampionId.Galena] = Numbered("player_galena/abl", 3),
        [QuakeChampionId.Gordon] = Numbered("player_gordon/start", 3),
        [QuakeChampionId.Grinch] = Many("player_grinch/start", 4),
        [QuakeChampionId.Jester] = Numbered("player_jester/start", 4),
        [QuakeChampionId.Keen] = ["player_keen/start.wav"],
        [QuakeChampionId.Keyleth] = Many("player_keyleth/start", 5),
        [QuakeChampionId.Kirby] = Many("player_kirby/start", 4),
        [QuakeChampionId.Kiwi] = ["kiwi/kiwi.wav"],
        [QuakeChampionId.Mario] = ["player_mario/start.wav"],
        [QuakeChampionId.MasterShake] = Numbered("player_mshake/start", 7),
        [QuakeChampionId.Mermaid] = ["shantae/mermaid_start.wav"],
        [QuakeChampionId.Mime] = ["player_mime/start.wav"],
        [QuakeChampionId.Monkey] = ["shantae/monkey_start.wav"],
        [QuakeChampionId.Papyrus] = ["player_papyrus/start.wav"],
        [QuakeChampionId.Pepsiman] = ["player_pepsiman/start.wav"],
        [QuakeChampionId.PoopHead] = ["player_poop/start.wav"],
        [QuakeChampionId.Shantae] = Numbered("player_shantae/start", 7),
        [QuakeChampionId.Sorlag] = ["player_sorlag/start.wav"],
        [QuakeChampionId.Squire] = Numbered("player_squire/start", 4),
        [QuakeChampionId.Steve] = ["player_steve/start.wav"],
        [QuakeChampionId.V1] = Many("player_v1/start", 4),
        [QuakeChampionId.Valkyrie] = ["player_enyo/taunts/flymydarlings.wav", "player_enyo/taunts/looksosmall.wav"],
    }.ToFrozenDictionary();

    public static void Start(ChampionPlayer c)
    {
        if (Starts.TryGetValue(c.Id, out string[]? lines)) c.Voice(lines[Qc.RandomInt(lines.Length)]);
    }

    private static string[] Numbered(string name, int count) => [.. Enumerable.Range(1, count).Select(i => $"{name}{i}.wav")];

    /// <summary>The first file has no number.</summary>
    private static string[] Many(string name, int count) => [$"{name}.wav", .. Enumerable.Range(2, count - 1).Select(i => $"{name}{i}.wav")];
}
