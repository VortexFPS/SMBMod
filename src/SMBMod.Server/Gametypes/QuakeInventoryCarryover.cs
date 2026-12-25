using System.Text.Json;
using SMBMod.Server.Core;
using SMBMod.Server.Items;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using QuakeAmmo = SMBMod.Shared.Catalogs.QuakeAmmo;
using QuakeArmor = SMBMod.Shared.Catalogs.QuakeArmor;

namespace SMBMod.Server.Gametypes;

/// <summary>What a player takes from one map to the next (Quake's <c>parm1</c> to <c>parm16</c>).</summary>
public sealed record QuakeInventory
{
    public List<QuakeWeaponId> Weapons { get; init; } = [];
    public Dictionary<QuakeAmmo, float> Ammo { get; init; } = [];
    public QuakeArmor Armor { get; init; }
    public float ArmorValue { get; init; }
    public float Health { get; init; } = 100f;
    public QuakeWeaponId Selected { get; init; }
    public QuakeWeaponId LastSelected { get; init; }

    /// <summary>What this player holds now (<c>SetChangeParms</c>). Keys and powerups stay behind.</summary>
    public static QuakeInventory Of(Player player)
    {
        SmbState s = player.Smb();
        QuakeInventory kept = new()
        {
            Weapons = [.. s.Owned.Order()], Armor = s.Armor, ArmorValue = s.Armor == QuakeArmor.None ? 0f : player.GetResource(ResourceType.Armor),
            Health = player.MaxHealth > 0f ? player.MaxHealth : 100f, Selected = s.Selected, LastSelected = s.LastSelected,
        };
        foreach (QuakeAmmo kind in Enum.GetValues<QuakeAmmo>())
            if (kind != QuakeAmmo.None) kept.Ammo[kind] = MathF.Max(kind == QuakeAmmo.Shells ? 25f : 0f, Qc.Ammo(player, kind));
        return kept;
    }

    public void GiveTo(Player player)
    {
        SmbState s = player.Smb();
        QuakeWeaponRegistry.Clear(player);
        foreach (QuakeWeaponId id in Weapons) QuakeWeaponRegistry.Give(player, id, ammo: false);
        // Handed out, not found: the map may still give the first one it places.
        s.Collected.Clear();
        foreach ((QuakeAmmo kind, float amount) in Ammo) Qc.SetAmmo(player, kind, amount);
        s.Armor = Armor;
        player.SetResourceExplicit(ResourceType.Armor, ArmorValue);
        player.SetResourceExplicit(ResourceType.Health, Health);
        QuakeWeaponRegistry.Select(player, Weapons.Contains(Selected) ? Selected : QuakeWeaponRegistry.Best(player), force: true);
        s.LastSelected = Weapons.Contains(LastSelected) ? LastSelected : QuakeWeaponId.None;
    }
}

/// <summary>
/// Keeps the players' inventories across a level change. The mod is loaded anew for every map, so they wait in memory and,
/// where the mod has a folder, in a file. The runes of the team are kept by <see cref="SmbQuakeMod"/> itself.
/// </summary>
public sealed class QuakeInventoryCarryover
{
    private const string FileName = "smb-quake-inventory.json";

    /// <summary>These maps begin an episode: everybody starts afresh.</summary>
    private static readonly HashSet<string> FreshMaps = new(StringComparer.OrdinalIgnoreCase)
        { "quake", "start", "aopstart", "hipstart", "hip1m1", "hip2m1", "hip3m1", "rstart", "r2m1", "aop2m1" };

    private sealed record Luggage(string Map, Dictionary<string, QuakeInventory> Players);

    private static Luggage? s_waiting;

    private readonly Dictionary<string, QuakeInventory> _atStart = new(StringComparer.Ordinal);
    private Dictionary<string, QuakeInventory> _arrived = new(StringComparer.Ordinal);

    /// <summary>What the player began this map with; they get it back when they die in cooperative play.</summary>
    public QuakeInventory? AtMapStart(Player player) => _atStart.GetValueOrDefault(KeyOf(player));

    public static bool StartsFresh(string mapName) => FreshMaps.Contains(mapName);

    /// <summary>Bots have no lasting identity but their name.</summary>
    private static string KeyOf(Player player) => player.PersistentId.Length != 0 ? player.PersistentId : "name:" + player.NetName;

    /// <summary>The players are leaving for this map.</summary>
    public void Save(string? directory, string nextMap, IEnumerable<Player> players)
    {
        Dictionary<string, QuakeInventory> kept = [];
        foreach (Player player in players)
            // Whoever is dead starts over.
            if (Qc.IsAlive(player)) kept[KeyOf(player)] = QuakeInventory.Of(player);
        s_waiting = new Luggage(nextMap, kept);
        if (directory is null) return;
        try
        {
            File.WriteAllText(Path.Combine(directory, FileName), JsonSerializer.Serialize(s_waiting));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Then only memory carries it over.
        }
    }

    /// <summary>Takes what was packed for this map; anything packed for another one is thrown away.</summary>
    public void Load(string? directory, string mapName, bool allowed)
    {
        Luggage? found = s_waiting;
        s_waiting = null;
        if (directory is not null && Path.Combine(directory, FileName) is var path)
        {
            try
            {
                if (File.Exists(path))
                {
                    found ??= JsonSerializer.Deserialize<Luggage>(File.ReadAllText(path));
                    File.Delete(path);
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
            {
                // A damaged file means a fresh start.
            }
        }
        if (allowed && found is { Players: { } players } && mapName.Equals(found.Map, StringComparison.OrdinalIgnoreCase) && !StartsFresh(mapName))
            _arrived = players;
    }

    /// <summary>Equips a player who just spawned. False: they keep the usual starting weapons.</summary>
    public bool Equip(Player player)
    {
        string key = KeyOf(player);
        if (_arrived.Remove(key, out QuakeInventory? brought)) _atStart[key] = brought;
        else if (!_atStart.TryGetValue(key, out brought)) return false;
        if (brought.Weapons.Count == 0 || brought.Weapons.Contains(QuakeWeaponId.Ball)) return false;
        brought.GiveTo(player);
        return true;
    }

    /// <summary>Everybody starts this map over with the usual weapons.</summary>
    public void Reset()
    {
        _atStart.Clear();
        _arrived.Clear();
    }

    /// <summary>Forgets what waits for the next map; tests share the process.</summary>
    internal static void Discard() => s_waiting = null;
}
