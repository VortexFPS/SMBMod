namespace SMBMod.Shared.Catalogs;

/// <summary>
/// Every status effect of the modpack. The numbers are the ones <c>SmbNetEvents.StatusEffectsSync</c> carries,
/// so an entry is never renumbered; new ones go at the end.
/// </summary>
public enum QuakeStatusEffectId : byte
{
    None = 0,
    Quad = 1, Invulnerability = 2, Invisibility = 3, Biosuit = 4, Wetsuit = 5, EmpathyShields = 6, PowerShield = 7, Antigrav = 8,
    SharpShooter = 9, Vampirism = 10, Berserk = 11,
    Burning = 12, Poisoned = 13, Corrosion = 14, Slowness = 15, Weakness = 16, Withering = 17, Levitation = 18, Confused = 19,
    Inked = 20, Golden = 21, Darkness = 22,
    FieldGen = 23, JumpBoots = 24, DoubleJumpBoots = 25, JesterBuff = 26, JesterDebuff = 27, NoRepairs = 28, NoPickups = 29,
    TacoPower = 30, JesterSpeed = 31, JesterJumpBoost = 32,
}

public enum QuakeStatusKind : byte
{
    /// <summary>Picked up; warns the player when it is about to run out.</summary>
    Powerup,
    /// <summary>Harmful; the Angelic Staff can cleanse it.</summary>
    Debuff,
    /// <summary>Neither.</summary>
    Other,
}

/// <param name="NetName">The name used by commands.</param>
/// <param name="Icon">The status bar picture; empty = none.</param>
/// <param name="Hidden">Not shown in the powerup list.</param>
/// <param name="Lifetime">The duration the status bar treats as full, in seconds.</param>
/// <param name="FadeSound">Powerups: played with three seconds left.</param>
/// <param name="FadeMessage">Powerups: shown with three seconds left.</param>
public sealed record QuakeStatusEffectDef(
    QuakeStatusEffectId Id, string NetName, string DisplayName, QuakeStatusKind Kind, string Icon, float ColorR, float ColorG, float ColorB,
    bool Hidden, float Lifetime = 30f, string FadeSound = "", QuakeNotificationId FadeMessage = QuakeNotificationId.None);

public static class QuakeStatusEffects
{
    public const int Count = 32;

    private const QuakeStatusKind P = QuakeStatusKind.Powerup, D = QuakeStatusKind.Debuff, O = QuakeStatusKind.Other;

    private static readonly QuakeStatusEffectDef[] Entries =
    [
        new(QuakeStatusEffectId.None, "", "", O, "", 1f, 1f, 1f, true),
        new(QuakeStatusEffectId.Quad, "quad", "Quad Damage", P, "sb_quad", 0.5f, 0.5f, 1f, false, 30f, "items/damage2.wav", QuakeNotificationId.CenterPowerdownQuadDamage),
        new(QuakeStatusEffectId.Invulnerability, "invulnerability", "Pentagram of Protection", P, "sb_invuln", 0.5f, 0.5f, 1f, false, 30f, "items/protect2.wav", QuakeNotificationId.CenterPowerdownProtection),
        new(QuakeStatusEffectId.Invisibility, "invisibility", "Ring of Shadows", P, "sb_invis", 0.5f, 0.5f, 1f, false, 30f, "items/inv2.wav", QuakeNotificationId.CenterPowerdownInvisible),
        new(QuakeStatusEffectId.Biosuit, "biosuit", "Biosuit", P, "sb_suit", 0.5f, 0.5f, 1f, false, 30f, "items/suit2.wav", QuakeNotificationId.CenterPowerdownBiosuit),
        new(QuakeStatusEffectId.Wetsuit, "wetsuit", "Wetsuit", P, "sb_wsuit", 0.5f, 0.5f, 1f, false, 30f, "items/suit2.wav", QuakeNotificationId.CenterPowerdownWetsuit),
        new(QuakeStatusEffectId.EmpathyShields, "empathyshields", "Empathy Shields", P, "sb_eshld", 0.5f, 0.5f, 1f, false, 30f, "items/suit2.wav", QuakeNotificationId.CenterPowerdownEmpathy),
        new(QuakeStatusEffectId.PowerShield, "shield", "Power Shield", P, "r_shield1", 0.5f, 0.5f, 1f, false, 30f, "shield/fadeout.wav", QuakeNotificationId.CenterPowerdownShield),
        new(QuakeStatusEffectId.Antigrav, "antigrav", "Anti-Grav Belt", P, "r_agrav1", 0.5f, 0.5f, 1f, false, 30f, "belt/fadeout.wav", QuakeNotificationId.CenterPowerdownAntigrav),
        new(QuakeStatusEffectId.SharpShooter, "sharpshooter", "Sharp Shooter", P, "sb_sharp", 0.5f, 0.5f, 1f, false, 30f, "items/sharp2.wav", QuakeNotificationId.CenterPowerdownSharpshooter),
        new(QuakeStatusEffectId.Vampirism, "vampirism", "Vampirism", P, "sb_vamp", 0.95f, 0.2f, 0f, false, 30f, "items/vampfade.wav", QuakeNotificationId.CenterPowerdownVampirism),
        new(QuakeStatusEffectId.Berserk, "berserk", "Berserk", P, "sb_berserk", 1f, 0.5f, 0f, false, 30f, "items/berserk_fade.wav", QuakeNotificationId.CenterPowerdownBerserk),
        new(QuakeStatusEffectId.Burning, "burning", "Burning", D, "buff_inferno", 1f, 0.62f, 0f, true, 10f),
        new(QuakeStatusEffectId.Poisoned, "poisoned", "Poisoned", D, "buff_inferno", 0.32f, 1f, 0.31f, true, 10f),
        new(QuakeStatusEffectId.Corrosion, "corrosion", "Corrosion", D, "buff_inferno", 0.56f, 1f, 0.04f, true, 10f),
        new(QuakeStatusEffectId.Slowness, "slowness", "Slowness", D, "buff_disability", 0.67f, 0.84f, 1f, true, 10f),
        new(QuakeStatusEffectId.Weakness, "weakness", "Weakness", D, "buff_disability", 1f, 0.7f, 0.7f, true, 10f),
        new(QuakeStatusEffectId.Withering, "withering", "Withering", D, "", 0.32f, 1f, 0.31f, true, 10f),
        new(QuakeStatusEffectId.Levitation, "levitation", "Levitation", D, "", 1f, 0.99f, 0.81f, true, 10f),
        new(QuakeStatusEffectId.Confused, "confused", "Confused", D, "", 0.67f, 0.1f, 0.46f, true, 10f),
        new(QuakeStatusEffectId.Inked, "inked", "Inked", D, "", 0.1f, 0.1f, 0.1f, true, 10f),
        new(QuakeStatusEffectId.Golden, "golden", "Golden", O, "", 1f, 0.86f, 0.84f, true),
        new(QuakeStatusEffectId.Darkness, "darkness", "Darkness", O, "", 0.25f, 0.1f, 0.25f, true, 10f),
        new(QuakeStatusEffectId.FieldGen, "fieldgen", "Force Field Generator", P, "", 0.5f, 0.5f, 1f, true, 30f, "", QuakeNotificationId.None),
        new(QuakeStatusEffectId.JumpBoots, "jumpboots", "Jump Boots", P, "", 0.5f, 0.5f, 1f, true, 30f, "items/jboots_timed.wav", QuakeNotificationId.CenterPowerdownJumpboots),
        new(QuakeStatusEffectId.DoubleJumpBoots, "doublejumpboots", "Double Jump Boots", P, "", 0.5f, 1f, 0.5f, true),
        new(QuakeStatusEffectId.JesterBuff, "jester_buff", "Buffed!", P, "", 1f, 0.75f, 0.75f, true),
        new(QuakeStatusEffectId.JesterDebuff, "jester_debuff", "Debuffed!", P, "", 1f, 0.33f, 0.1f, true),
        new(QuakeStatusEffectId.NoRepairs, "no_repairs", "Unable To Repair", D, "buff_disability", 0.75f, 0.25f, 0.1f, true, 10f),
        new(QuakeStatusEffectId.NoPickups, "no_pickups", "Unable To Pick Up", D, "buff_disability", 0.1f, 0.25f, 0.75f, true, 10f),
        new(QuakeStatusEffectId.TacoPower, "taco_power", "Taco Power", O, "", 0.02f, 0.88f, 0.7f, true, 10f),
        new(QuakeStatusEffectId.JesterSpeed, "jester_speed", "Sped up!", O, "", 0f, 0.75f, 0.75f, true),
        new(QuakeStatusEffectId.JesterJumpBoost, "jester_jumpboost", "Jump Boost", P, "", 0.75f, 0.2f, 1f, true),
    ];

    public static ReadOnlySpan<QuakeStatusEffectDef> All => Entries.AsSpan(1);
    public static QuakeStatusEffectDef Get(QuakeStatusEffectId id) => (uint)id < (uint)Entries.Length ? Entries[(int)id] : Entries[0];

    public static QuakeStatusEffectDef? Find(string netName)
    {
        foreach (QuakeStatusEffectDef def in All)
            if (string.Equals(def.NetName, netName, StringComparison.OrdinalIgnoreCase)) return def;
        return null;
    }
}
