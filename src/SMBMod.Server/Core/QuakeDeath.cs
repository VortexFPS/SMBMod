using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay.Damage;

namespace SMBMod.Server.Core;

/// <summary>
/// Quake's causes of death: their names in the host's damage system and the lines players read about them.
/// </summary>
public static class QuakeDeath
{
    /// <summary>Marks damage by magic, which mage armor is best against.</summary>
    public const string MagicHit = "magic";

    private const string Prefix = "quake_";
    private const string DefaultTriggerText = "was in the wrong place";

    /// <summary>What players read: {0} is the victim and {1} the killer.</summary>
    private sealed record Lines(string? Accident, string? Murder, string? Center);

    private static readonly Dictionary<QuakeDeathType, Lines> Texts = new()
    {
        [QuakeDeathType.Generic] = new("{0} died", null, "You fragged yourself!"),
        [QuakeDeathType.Bonetrousle] = new("{0} hit a funny bone", "{0} was boned by {1}", "NYEH?!"),
        [QuakeDeathType.Burning] = new("{0} burned up", null, "You burned to death!"),
        [QuakeDeathType.Checkpoint] = new("{0} skipped a checkpoint", null, "Hit the checkpoints first"),
        [QuakeDeathType.Crush] = new("{0} was squashed", "{0} was pushed under something heavy by {1}", "You were crushed!"),
        [QuakeDeathType.Discharge] = new("{0} discharged into the liquid", "{0} had a taste of {1}'s discharge", "You submerged your electrical weapon!"),
        [QuakeDeathType.Drown] = new("{0} sleeps with the rotfishes", "{0} was drowned by {1}", "You couldn't catch your breath!"),
        [QuakeDeathType.Explode] = new("{0} was caught in an explosion", "{0} got caught in {1}'s explosion", "You exploded!"),
        [QuakeDeathType.Fall] = new("{0} fell to their death", "{0} was grounded by {1}", "You hit the ground with a crunch!"),
        [QuakeDeathType.Fire] = new("{0} burst into flames", "{0} was burnt up into a crisp by {1}", "You got a little bit too crispy!"),
        [QuakeDeathType.Fireball] = new("{0} got toasted by their own Fireball Launcher", "{0} was toasted by {1}'s Fireball Launcher", "Hot things bad!"),
        [QuakeDeathType.GoatBonk] = new(null, "{0} was bonked by {1}", null),
        [QuakeDeathType.Grape] = new("{0} ate their own grape", "{0} was force-fed {1}'s grapes", "You should've had some lemonade!"),
        [QuakeDeathType.Wrath] = new("{0} angered a powerful being", null, "You angered the Gods!"),
        [QuakeDeathType.HurtTrigger] = new(null, "{0} was thrown into a world of hurt by {1}", "Watch your step!"),
        [QuakeDeathType.Kill] = new("{0} suicides", null, "You committed suicide!"),
        [QuakeDeathType.Laser] = new("{0} looked into a laser with their remaining eye", "{0} was pointed at a laser by {1}", "You shouldn't have looked at the laser!"),
        [QuakeDeathType.LaserSkull] = new("{0} was lasered by Gaster Blaster", "{0} was lasered by {1}'s Gaster Blaster", "geeettttttt dunked on!!"),
        [QuakeDeathType.Lava] = new("{0} turned into hot slag", "{0} was cooked by {1}", "You couldn't stand the heat!"),
        [QuakeDeathType.MimeBall] = new("{0} mimed themselves", "{0} got dunked by {1}'s shadow ball", "Mr. Mime!"),
        [QuakeDeathType.MirrorDamage] = new("{0} helps the other team", null, "You were punished for attacking your team mates!"),
        [QuakeDeathType.NoExit] = new("{0} tried to leave", null, "There is no escape"),
        [QuakeDeathType.Poisoned] = new("{0} was poisoned", null, "You died to poison!"),
        [QuakeDeathType.PulseRifle] = new("{0} pointed their Armor Laser System in the wrong direction", null, "Watch where you aim that thing!"),
        [QuakeDeathType.Rot] = new("{0} lost too much blood", null, "You lost too much blood"),
        [QuakeDeathType.Shield] = new(null, "{0} smashed against {1}'s Power Shield", null),
        [QuakeDeathType.Slime] = new("{0} was slimed", "{0} was slimed by {1}", "You melted away in slime!"),
        [QuakeDeathType.Sphere] = new("{0} was blasted by a Spike Mine", "{0} was blasted by {1}'s Spike Mine", "You were blasted by a Spike Mine!"),
        [QuakeDeathType.Steam] = new("{0} was steamed alive", "{0} was steamed by {1}", "You were steamed alive!"),
        [QuakeDeathType.Swallow] = new("{0} was swallowed", "{0} was swallowed by {1}", "You were swallowed!"),
        [QuakeDeathType.Telefrag] = new(null, "{0} was telefragged by {1}", null),
        [QuakeDeathType.Trap] = new("{0} fell prey to a trap", "{0} was trapped by {1}", "You stepped on a trap!"),
        [QuakeDeathType.VampireBats] = new("{0} drained themselves", "{0} was drained by {1}'s vampire bats", "You somehow sucked yourself!"),
        [QuakeDeathType.Void] = new(null, "{0} was thrown into a world of hurt by {1}", "Watch your step!"),
        [QuakeDeathType.Withering] = new("{0} withered away", null, "You withered away!"),
    };

    private static readonly Dictionary<string, QuakeDeathType> ByHostName =
        Enum.GetValues<QuakeDeathType>().ToDictionary(HostName, static type => type, StringComparer.Ordinal);

    /// <summary>The name of the cause in the host's damage system, which has its own for the common ones.</summary>
    public static string HostName(QuakeDeathType type) => type switch
    {
        QuakeDeathType.Generic => DeathTypes.Generic,
        QuakeDeathType.Drown => DeathTypes.Drown,
        QuakeDeathType.Fall => DeathTypes.Fall,
        QuakeDeathType.Fire => DeathTypes.Fire,
        QuakeDeathType.Kill => DeathTypes.Kill,
        QuakeDeathType.Lava => DeathTypes.Lava,
        QuakeDeathType.MirrorDamage => DeathTypes.MirrorDamage,
        QuakeDeathType.Rot => DeathTypes.Rot,
        QuakeDeathType.Slime => DeathTypes.Slime,
        QuakeDeathType.Telefrag => DeathTypes.Telefrag,
        QuakeDeathType.Void => DeathTypes.Void,
        _ => Prefix + type.ToString().ToLowerInvariant(),
    };

    /// <summary>The cause with flags about the kind of hit.</summary>
    public static string HostName(QuakeDeathType type, QuakeHitFlags flags) => WithFlags(HostName(type), flags);

    public static string WithFlags(string name, QuakeHitFlags flags)
    {
        if (flags.HasFlag(QuakeHitFlags.Secondary))
            name = DeathTypes.WithHitType(name, DeathTypes.Secondary);
        if (flags.HasFlag(QuakeHitFlags.Splash))
            name = DeathTypes.WithHitType(name, DeathTypes.Splash);
        if (flags.HasFlag(QuakeHitFlags.ArmorPierce))
            name = DeathTypes.WithHitType(name, DeathTypes.ArmorPierce);
        if (flags.HasFlag(QuakeHitFlags.Sound))
            name = DeathTypes.WithHitType(name, DeathTypes.Sound);
        if (flags.HasFlag(QuakeHitFlags.Magic))
            name = DeathTypes.WithHitType(name, MagicHit);
        return name;
    }

    /// <summary>The cause behind a host name; every weapon of the host counts as <see cref="QuakeDeathType.Weapon"/>.</summary>
    public static QuakeDeathType FromHostName(string? name)
    {
        if (DeathTypes.IsWeapon(name))
            return QuakeDeathType.Weapon;
        return ByHostName.GetValueOrDefault(DeathTypes.BaseOf(name), QuakeDeathType.Generic);
    }

    /// <summary>
    /// The line for everybody, or null when this cause has none (a weapon of the host, which prints its own).
    /// </summary>
    /// <param name="triggerText">The message of the trigger that killed, as in "was in the wrong place".</param>
    public static string? Obituary(QuakeDeathType type, string victim, string? killer, string? triggerText = null)
    {
        if (!Texts.TryGetValue(type, out Lines? lines))
            return null;
        if (killer is not null && lines.Murder is not null)
            return string.Format(lines.Murder, victim, killer);
        if (type is QuakeDeathType.HurtTrigger or QuakeDeathType.Void)
            return $"{victim} {(string.IsNullOrEmpty(triggerText) ? DefaultTriggerText : triggerText)}";
        return lines.Accident is null ? $"{victim} died" : string.Format(lines.Accident, victim);
    }

    /// <summary>The line for the middle of the victim's screen after a death without a killer.</summary>
    public static string? CenterText(QuakeDeathType type) => Texts.GetValueOrDefault(type)?.Center;

    /// <summary>The name of a killer: a player's own, or what kind of monster it was.</summary>
    public static string NameOf(Entity entity)
    {
        if (entity.NetName.Length > 0)
            return entity.NetName;
        string name = entity.ClassName.StartsWith("monster_", StringComparison.Ordinal) ? entity.ClassName[8..] : entity.ClassName;
        return "a " + name.Replace('_', ' ');
    }
}
