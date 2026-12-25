namespace SMBMod.Shared.Catalogs;

/// <summary>Permanent upgrades sold by the shopkeeper. The bits are the QuakeC <c>PASSIVES</c> stat.</summary>
[Flags]
public enum QuakePassive
{
    None = 0,
    PulseRifle = 1 << 0,
    Fireball = 1 << 1,
    AmmoPouch = 1 << 2,
    Adrenalin = 1 << 3,
    Boomer = 1 << 4,
    Looter = 1 << 5,
    Aura = 1 << 6,
    Electrifying = 1 << 7,
    BunnyBoots = 1 << 8,
    Arcana = 1 << 9,
    Sponge = 1 << 10,
    HermesBoots = 1 << 11,
}

/// <param name="Name">What <c>shop &lt;name&gt;</c> takes.</param>
/// <param name="Message">Shown in the centre of the screen after the purchase.</param>
public sealed record QuakePassiveDef(QuakePassive Id, string Name, string DisplayName, string Description, string Message);

/// <summary>What the shop sells and what it costs. The currency is the player's score.</summary>
public static class QuakeShop
{
    public const int CostWeapon = 50, CostHeal = 100, CostArmor = 100, CostAmmo = 100, CostPassive = 50;

    /// <summary>How many weapons and passives are on offer per round.</summary>
    public const int WeaponCount = 3, PassiveCount = 3;

    private static readonly QuakePassiveDef[] Entries =
    [
        new(QuakePassive.PulseRifle, "rifle", "Pulse Rifle Sidearm", "Fire automatic lasers at enemies", "Pulse Rifle Sidearm activated"),
        new(QuakePassive.Fireball, "fireball", "Fireball Launcher", "Shoot automatic fireballs at enemies", "Fireball Launcher activated"),
        new(QuakePassive.AmmoPouch, "ammopouch", "Ammo Pouch", "Double ammo capacity", "Ammo capacity increased"),
        new(QuakePassive.Adrenalin, "adrenalin", "Adrenalin", "20% quicker shooting speed", "Fire rate increased"),
        new(QuakePassive.Boomer, "boomer", "Boomer", "Enemies explode when killed", "Slain foes will explode"),
        new(QuakePassive.Looter, "looter", "Looter", "Enemies drop 20% more loot", "Bonus loot drops more often"),
        new(QuakePassive.Aura, "aura", "Aura of Pain", "Deal constant damage around you", "Your aura damages nearby enemies"),
        new(QuakePassive.Electrifying, "electrifying", "Electrifying", "Enemies zap others when killed", "Slain foes will let out a shockwave"),
        new(QuakePassive.BunnyBoots, "bunnyboots", "Bunny Boots", "Automatic jumps", "Bunny Boots let you auto jump"),
        new(QuakePassive.Arcana, "arcana", "Arcane efficiency", "Double mana capacity", "Spell efficiency increased"),
        new(QuakePassive.Sponge, "sponge", "Damage Sponge", "Incoming damage capped at 50", "Damage taken capped at 50"),
        new(QuakePassive.HermesBoots, "hermesboots", "Hermes Boots", "50% quicker movement speed", "Movement speed increased"),
    ];

    public static ReadOnlySpan<QuakePassiveDef> Passives => Entries;

    public static QuakePassiveDef? FindPassive(string name)
        => Array.Find(Entries, p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
}
