using SMBMod.Client.Logic;
using SMBMod.Shared;
using Vortex.Modding;

namespace SMBMod.Client;

/// <summary>
/// Picture and sound ids, looked up once in <c>mod_init</c>. An id is 0 when the player does not have the file:
/// the Quake pictures are not part of this repository, so everything drawn from them has a drawn stand-in.
/// </summary>
internal static class Art
{
    /// <summary>0 to 9, then the minus sign.</summary>
    public static readonly int[] Numbers = new int[11];
    public static readonly int[] Faces = new int[5], HurtFaces = new int[5], SpecialFaces = new int[4];
    public static readonly int[] Armor = new int[7], Ammo = new int[9], Keys = new int[3], Runes = new int[4];
    public static readonly int[] Weapons = new int[HudSnapshotMessage.WeaponSlots];
    public static readonly int[] Effects = new int[(int)StatusEffect.Count];
    public static int StatusBar, ScoreBar, Inventory, Disc, Ranking, GameBoyIcon, BossBar, BossBarBack;
    public static int Blip, PowerOn;

    public static readonly string[] WeaponLabels = ["AXE", "SG", "SSG", "NG", "SNG", "GL", "RL", "LG", "9", "0"];
    private static readonly string[] s_weaponFiles = ["axe", "shot", "shot2", "nail", "nail2", "rock", "srock", "light", "plasma", "hammer"];
    private static readonly string[] s_armorFiles = ["", "sb_armor1", "sb_armor2", "sb_armor3", "sb_armor_mage", "sb_armor_tech", "sb_armor_heavy"];
    private static readonly string[] s_ammoFiles = ["", "sb_shells", "sb_nails", "sb_rocket", "sb_cells", "r_ammolava", "r_ammomulti", "r_ammoplasma", "sb_drills"];

    // What the shop and the wheel may name as an icon. The interface wants pictures looked up at start-up, so a name
    // that is not here is shown as a lettered tile.
    private static readonly string[] s_named =
    [
        "inv_axe", "inv_shot", "inv_shot2", "inv_nail", "inv_nail2", "inv_rock", "inv_srock", "inv_light", "inv_plasma", "inv_hammer",
        "inv_gameboy", "inv_lava", "inv_multi", "inv_prox", "inv_pistol", "inv_rifle", "inv_smg", "inv_sword", "inv_katana", "inv_chainsaw",
        "inv_staff", "inv_magic", "inv_crossbow", "inv_portal", "inv_gravgun", "inv_wrench",
        "sb_armor1", "sb_armor2", "sb_armor3", "sb_shells", "sb_nails", "sb_rocket", "sb_cells", "sb_quad", "sb_invuln", "sb_invis", "sb_suit",
    ];
    private static readonly int[] s_namedIds = new int[s_named.Length];

    public static void Load()
    {
        for (int i = 0; i < 10; i++) Numbers[i] = Quake("num_" + i);
        Numbers[10] = Quake("num_minus");
        for (int i = 0; i < 5; i++)
        {
            // face1 is the healthy one; Logic.Face counts the other way.
            Faces[i] = Quake("face" + (5 - i));
            HurtFaces[i] = Quake("face_p" + (5 - i));
        }
        SpecialFaces[0] = Quake("face_quad");
        SpecialFaces[1] = Quake("face_invis");
        SpecialFaces[2] = Quake("face_invul2");
        SpecialFaces[3] = Quake("face_inv2");
        for (int i = 1; i < Armor.Length; i++) Armor[i] = Quake(s_armorFiles[i]);
        for (int i = 1; i < Ammo.Length; i++) Ammo[i] = Quake(s_ammoFiles[i]);
        for (int i = 0; i < Weapons.Length; i++) Weapons[i] = Quake("inv_" + s_weaponFiles[i]);
        for (int i = 0; i < Runes.Length; i++) Runes[i] = Quake("sb_sigil" + (i + 1));
        Keys[0] = Quake("sb_key1");
        Keys[1] = Quake("sb_key2");
        Keys[2] = Quake("sba3_key1");
        for (int i = 1; i < Effects.Length; i++)
            if (EffectInfo.Of((StatusEffect)i).Icon is { Length: > 0 } icon) Effects[i] = Quake(icon);
        for (int i = 0; i < s_named.Length; i++) s_namedIds[i] = Quake(s_named[i]);
        StatusBar = Quake("sbar");
        ScoreBar = Quake("scorebar");
        Inventory = Quake("ibar");
        Disc = Quake("disc");
        Ranking = Quake("ranking");
        GameBoyIcon = Quake("inv_gameboy");
        BossBar = Quake("bossbar");
        BossBarBack = Quake("bossbar_bg");
        Blip = Mod.Asset(AssetKind.Sound, "sound/weapons/gameboy_blip.wav");
        PowerOn = Mod.Asset(AssetKind.Sound, "sound/weapons/gameboy_poweron.wav");
    }

    private static int Quake(string name) => Mod.Asset(AssetKind.Picture, "gfx/quake/" + name);

    /// <summary>The picture for an icon name from the server, with or without its folder; 0 = unknown.</summary>
    public static int Named(ReadOnlySpan<char> name)
    {
        const string folder = "gfx/quake/";
        if (name.StartsWith(folder)) name = name[folder.Length..];
        for (int i = 0; i < s_named.Length; i++)
            if (name.SequenceEqual(s_named[i])) return s_namedIds[i];
        return 0;
    }
}
