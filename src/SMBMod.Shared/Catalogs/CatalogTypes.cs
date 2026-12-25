namespace SMBMod.Shared.Catalogs;

/// <summary>The ammunition a weapon draws from. <see cref="None"/> covers melee weapons and the ones that spend mana.</summary>
public enum QuakeAmmo : byte { None, Shells, Nails, Rockets, Cells, LavaNails, Plasma, MultiRockets, Drills }

/// <summary><c>WEP_FLAG_*</c>, with the modpack's own bit numbers.</summary>
[Flags]
public enum QuakeWeaponFlags
{
    None = 0,
    /// <summary>Always fires at the same rate, even when one is held in each hand.</summary>
    NoAlternate = 1 << 0,
    /// <summary>Spends mana instead of ammunition.</summary>
    Mana = 1 << 1,
    DualWield = 1 << 2,
    NoDual = 1 << 3,
    /// <summary>Shown in the weapon bar when nothing else sits in its slot.</summary>
    HudFallback = 1 << 4,
    TwoHanded = 1 << 5,
    /// <summary>Using it does not wake nearby monsters.</summary>
    NoAggro = 1 << 6,
    /// <summary>Hurts the undead, who shrug off everything else.</summary>
    HitUndead = 1 << 7,
    Melee = 1 << 9,
    /// <summary>Gremlins cannot steal it.</summary>
    NoSteal = 1 << 10,
    Hipnotic = 1 << 11,
    Rogue = 1 << 12,
    Impel = 1 << 13,
    Music = 1 << 14,
    /// <summary>A champion's own weapon: never dropped and never picked at random.</summary>
    Champion = 1 << 15,
    Swab = 1 << 16,
    NoHud = 1 << 17,
}

/// <summary>What the modpack's weapon header declares.</summary>
/// <param name="File">The QuakeC file name without extension.</param>
/// <param name="NetName">The name used by commands and by <c>give</c>.</param>
/// <param name="PickupAmmo">Ammunition that comes with the pickup.</param>
/// <param name="ModelName">The part shared by the <c>v_</c> and <c>g_</c> models.</param>
/// <param name="Icon">The weapon bar picture.</param>
/// <param name="ClassNames">The map entities that place it.</param>
public sealed record QuakeWeaponDef(
    QuakeWeaponId Id, string File, string NetName, string DisplayName, QuakeAmmo Ammo, int Impulse, QuakeWeaponFlags Flags,
    int PickupAmmo, string ModelName, string Icon, string Crosshair, float CrosshairSize, float ColorR, float ColorG, float ColorB,
    string[] ClassNames)
{
    /// <summary>The model seen in the player's hands.</summary>
    public string ViewModel { get; } = "progs/v_" + ModelName + ".mdl";
    /// <summary>The model lying in the map.</summary>
    public string WorldModel { get; } = "progs/g_" + ModelName + ".mdl";
    public bool Has(QuakeWeaponFlags flag) => (Flags & flag) != 0;
}

public static partial class QuakeWeapons
{
    /// <summary>Every weapon, without the empty entry.</summary>
    public static ReadOnlySpan<QuakeWeaponDef> All => Entries.AsSpan(1);

    public static QuakeWeaponDef Get(QuakeWeaponId id) => (uint)id < (uint)Entries.Length ? Entries[(int)id] : Entries[0];

    /// <summary>Finds a weapon by its command name; null when there is none.</summary>
    public static QuakeWeaponDef? Find(string netName)
    {
        foreach (QuakeWeaponDef def in All)
            if (string.Equals(def.NetName, netName, StringComparison.OrdinalIgnoreCase)) return def;
        return null;
    }
}

/// <summary>A projectile's look and its built-in numbers. Entries with no numbers get them from the weapon that fires them.</summary>
public sealed record QuakeProjectileDef(QuakeProjectileId Id, QuakeModelId Model)
{
    public float HalfSize { get; init; }
    public float Speed { get; init; }
    public float Damage { get; init; }
    public float Radius { get; init; }
    public float Lifetime { get; init; } = 10f;
    /// <summary>Bounces before it explodes; -1 = no limit.</summary>
    public int Bounces { get; init; }
    /// <summary>Targets it passes through before it explodes; -1 = no limit.</summary>
    public int Pierces { get; init; }
    public float BounceFactor { get; init; }
    public float BounceStop { get; init; }
    public float Gravity { get; init; }
    public float Spread { get; init; }
    public QuakeEffectId ExplodeEffect { get; init; }
    public QuakeEffectId ImpactEffect { get; init; }
    public QuakeEffectId PierceEffect { get; init; }
    public QuakeEffectId BounceEffect { get; init; }
    public QuakeEffectId Trail { get; init; }
}

public static partial class QuakeProjectiles
{
    public static ReadOnlySpan<QuakeProjectileDef> All => Entries.AsSpan(1);
    public static QuakeProjectileDef Get(QuakeProjectileId id) => (uint)id < (uint)Entries.Length ? Entries[(int)id] : Entries[0];
}

public enum QuakeNotificationKind : byte
{
    /// <summary>A line in the message feed.</summary>
    Info,
    /// <summary>A line in the middle of the screen.</summary>
    Center,
    /// <summary>One of each, sent together.</summary>
    Multi,
}

/// <param name="Strings">How many text arguments the sender supplies.</param>
/// <param name="Numbers">How many number arguments the sender supplies.</param>
/// <param name="Arguments">The order the arguments are inserted in, for example "s1 s2".</param>
/// <param name="Slot">For centre messages: a new message replaces the one in the same slot.</param>
/// <param name="Text">The message, with <c>%s</c> placeholders and colour codes. A few messages are chosen at run time and have none.</param>
/// <param name="Gentle">The wording for players who turned violence off; empty = the same.</param>
public sealed record QuakeNotification(
    QuakeNotificationId Id, QuakeNotificationKind Kind, bool Enabled, int Strings, int Numbers, string Arguments, string Icon,
    string Slot, string Text, string Gentle)
{
    public QuakeNotificationId Info { get; init; }
    public QuakeNotificationId Center { get; init; }

    /// <summary>Inserts <paramref name="args"/> into the <c>%s</c> placeholders, left to right.</summary>
    public string Format(params ReadOnlySpan<string> args)
    {
        if (!Text.Contains("%s", StringComparison.Ordinal)) return Text;
        System.Text.StringBuilder text = new();
        int from = 0, arg = 0;
        for (int at; (at = Text.IndexOf("%s", from, StringComparison.Ordinal)) >= 0; from = at + 2)
        {
            text.Append(Text, from, at - from);
            if (arg < args.Length) text.Append(args[arg++]);
        }
        return text.Append(Text, from, Text.Length - from).ToString();
    }
}
