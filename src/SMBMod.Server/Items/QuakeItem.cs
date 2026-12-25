using System.Numerics;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;

namespace SMBMod.Server.Items;

/// <summary>What a map (or the game) asks of an item besides its class name.</summary>
public sealed record ItemOptions
{
    public int Flags { get; init; }
    /// <summary>Seconds until it comes back outside deathmatch; 0 = never.</summary>
    public float Wait { get; init; }
    /// <summary>Overrides the seconds a powerup lasts (<c>invincible_finished</c> and friends); 0 = the usual time.</summary>
    public float Duration { get; init; }
    /// <summary>Rune bits, when the map sets them with <c>svflags</c>.</summary>
    public int ServerFlags { get; init; }
    /// <summary>The <c>noise</c> and <c>model</c> keys; empty = the item's own.</summary>
    public string Sound { get; init; } = "";
    public string Model { get; init; } = "";
    public int HammerSkin { get; init; }
    /// <summary>Overrides the map's look of keys: 0 medieval, 1 metal, 2 base.</summary>
    public int? WorldType { get; init; }
    public Dictionary<QuakeAmmo, float>? Ammo { get; init; }
    public static readonly ItemOptions Default = new();
}

/// <summary>An item in the world: which one it is, what is in it and how it comes back.</summary>
public sealed class QuakeItem(Entity edict, QuakeItemDef? def)
{
    public Entity Edict { get; } = edict;
    /// <summary>The catalog entry; null for weapon pickups. Random items change theirs.</summary>
    public QuakeItemDef? Def { get; internal set; } = def;
    /// <summary>The weapon a pickup gives, or the one its former owner held when they dropped this backpack.</summary>
    public QuakeWeaponId Weapon { get; internal set; }
    public int Flags { get; internal set; }
    public float Wait { get; internal set; }
    public float Duration { get; internal set; }
    public QuakeArmor Armor { get; internal set; }
    /// <summary>Health, armor value, rune bits or key bit.</summary>
    public float Amount { get; internal set; }
    public Dictionary<QuakeAmmo, float> Ammo { get; } = [];
    public HashSet<QuakeWeaponId> Weapons { get; } = [];
    public string Name { get; internal set; } = "";
    public string Model { get; internal set; } = "";
    public string Sound { get; internal set; } = "";
    public Vector3 Mins { get; internal set; }
    public Vector3 Maxs { get; internal set; }
    public int HammerSkin { get; internal set; }
    /// <summary>Only this player may take it.</summary>
    public Entity? ReservedFor { get; internal set; }
    /// <summary>Tossed by a player or monster; never comes back.</summary>
    public bool Dropped { get; internal set; }
    /// <summary>Who threw it away, and until when they walk over it without picking it up again.</summary>
    public Entity? DroppedBy { get; internal set; }
    public float DropperWaitsUntil { get; internal set; }
    /// <summary>A random powerup picks a new kind every time it returns.</summary>
    public bool Rerolls { get; internal set; }
    /// <summary>How many players took the shared box since it was last refilled.</summary>
    public int Taken { get; internal set; }

    /// <summary>Taken, and due to come back.</summary>
    public bool Returning { get; internal set; }

    /// <summary>Lying there, ready to be picked up.</summary>
    public bool Available => !Edict.IsFreed && Edict.Solid == Solid.Trigger;
}
