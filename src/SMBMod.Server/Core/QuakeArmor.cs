using SMBMod.Shared;
using VortexArena.Common.Gameplay.Damage;

namespace SMBMod.Server.Core;

/// <summary>How a hit is divided between health and armor.</summary>
public readonly record struct QuakeArmorSplit(float Take, float Save, bool ArmorGone);

/// <summary>Quake's armor: each color takes a fixed share of the damage until its points are used up.</summary>
public static class QuakeArmor
{
    private const float MagicFactor = 1.5f;
    private const float PierceFactor = 0.5f;

    public static float Strength(QuakeArmorType type) => type switch
    {
        QuakeArmorType.Green => QuakeCvars.ArmorGreen.Value,
        QuakeArmorType.Yellow => QuakeCvars.ArmorYellow.Value,
        QuakeArmorType.Red => QuakeCvars.ArmorRed.Value,
        QuakeArmorType.Mage => QuakeCvars.ArmorMage.Value,
        QuakeArmorType.Tech => QuakeCvars.ArmorTech.Value,
        QuakeArmorType.Heavy => QuakeCvars.ArmorHeavy.Value,
        _ => 0f,
    };

    /// <summary>Armor points a fresh suit has.</summary>
    public static float Points(QuakeArmorType type) => type switch
    {
        QuakeArmorType.Green => 100f,
        QuakeArmorType.Yellow or QuakeArmorType.Mage => 150f,
        QuakeArmorType.Red or QuakeArmorType.Tech or QuakeArmorType.Heavy => 200f,
        _ => 0f,
    };

    /// <summary>
    /// The kind of armor behind points that came from the host's own items, which know no colors.
    /// </summary>
    public static QuakeArmorType TypeForPoints(float points) => points switch
    {
        <= 0f => QuakeArmorType.None,
        <= 100f => QuakeArmorType.Green,
        <= 150f => QuakeArmorType.Yellow,
        _ => QuakeArmorType.Red,
    };

    /// <summary>Drowning, poison and fire on the body do not care about armor.</summary>
    public static bool Ignores(string deathType)
        => DeathTypes.BaseOf(deathType) == DeathTypes.Drown
            || QuakeDeath.FromHostName(deathType) is QuakeDeathType.Poisoned or QuakeDeathType.Burning;

    public static QuakeArmorSplit Split(QuakeArmorType type, float points, float damage, string deathType)
    {
        if (damage <= 0f)
            return new QuakeArmorSplit(0f, 0f, false);

        float strength = Ignores(deathType) ? 0f : Strength(type);
        if (type == QuakeArmorType.Mage && DeathTypes.HasHitType(deathType, QuakeDeath.MagicHit))
            strength *= MagicFactor;
        if (DeathTypes.HasHitType(deathType, DeathTypes.ArmorPierce))
            strength *= PierceFactor;

        float save = MathF.Ceiling(MathF.Min(strength, 1f) * damage - 0.0001f);
        bool gone = false;
        if (save > 0f && save >= points)
        {
            save = MathF.Max(0f, points);
            // Tech armor charges up again even from nothing.
            gone = type != QuakeArmorType.Tech;
        }
        return new QuakeArmorSplit(MathF.Ceiling(damage - save - 0.0001f), save, gone);
    }
}
