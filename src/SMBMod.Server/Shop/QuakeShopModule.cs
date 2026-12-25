using System.Numerics;
using SMBMod.Server.Champions;
using SMBMod.Server.Core;
using SMBMod.Server.Items;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;
using VortexArena.Common.Modding;
using Catalog = SMBMod.Shared.Catalogs;
using Offer = SMBMod.Server.Items.QuakeShopkeeper.Offer;

namespace SMBMod.Server.Shop;

/// <summary>
/// The shop as players meet it (server/shop.qc): the shopkeeper in the map, the window on the client, and what this mod sells on
/// top of the Quake game's goods: powerups, champions, champion upgrades and bringing back fallen teammates. The shelves and
/// prices of the original goods are in <see cref="QuakeShopkeeper"/>. Everything is paid with the player's score.
/// </summary>
public sealed class QuakeShopModule(QuakeChampionsModule? champions = null) : ISmbServerModule
{
    public const string KeeperClass = "func_shopkeeper";
    public const int MaxUpgrades = 3;
    private const int IdRevive = QuakeShopkeeper.IdMore, IdHealthUpgrade = IdRevive + 1, IdAbilityUpgrade = IdRevive + 2,
        IdPowerup = 500, IdChampion = 600;
    private const byte Powerups = (byte)ShopCategory.Powerups, Upgrades = (byte)ShopCategory.Upgrades, Champions = (byte)ShopCategory.Champions;
    private const float SyncInterval = 0.25f, KeeperReach = 80f, PowerupTime = 30f;

    private static readonly QuakeCvar CostPowerup = new("g_quake_shop_cost_powerup", "150", "Points the shop asks for a powerup"),
        CostChampion = new("g_quake_shop_cost_champion", "150", "Points the shop asks for a champion, when champions have to be unlocked"),
        CostUpgrade = new("g_quake_shop_cost_upgrade", "150", "Points the shop asks for more champion health or a faster ability"),
        CostRevive = new("g_quake_shop_cost_revive", "100", "Points the shop asks to bring back a fallen teammate"),
        AlwaysOpen = new("g_quake_shop_always_open", "0", "The shop is open all the time instead of only after a boss wave"),
        Restock = new("g_quake_shop_restock", "120", "Seconds between new goods while the shop is always open");

    /// <summary>The powerups on sale, by the item that holds each one.</summary>
    public static IReadOnlyList<QuakeItemId> PowerupsForSale { get; } =
    [
        QuakeItemId.Quad, QuakeItemId.Invulnerability, QuakeItemId.Invisibility, QuakeItemId.Biosuit, QuakeItemId.EmpathyShields,
        QuakeItemId.PowerShield, QuakeItemId.AntigravBelt, QuakeItemId.JumpBoots, QuakeItemId.SharpShooter, QuakeItemId.Vampirism, QuakeItemId.Berserk,
    ];

    private readonly Dictionary<Player, (int Key, float Time)> _sent = [];
    private readonly HashSet<Player> _open = [];
    private readonly Dictionary<Player, (int Health, int Ability)> _upgrades = [];
    private readonly List<Entity> _keepers = [];
    private IServerModContext? _context;
    private SmbQuakeMod _mod = null!;

    public IReadOnlyList<Entity> Keepers => _keepers;

    public void OnLoad(SmbQuakeMod mod, IServerModContext context)
    {
        (_mod, _context) = (mod, context);
        champions ??= mod.Modules.OfType<QuakeChampionsModule>().Single();
        foreach (QuakeCvar cvar in (QuakeCvar[])[CostPowerup, CostChampion, CostUpgrade, CostRevive, AlwaysOpen, Restock])
            context.RegisterCvar(cvar.Name, cvar.Default, cvar.Help);
        foreach (string name in (string[])[KeeperClass, "info_horde_shop"])
            context.RegisterMapEntitySpawner(name, map =>
            {
                SpawnKeeper(map.Origin, map.GetFloat("angle"), ((int)map.GetFloat("spawnflags") & 1) != 0, map.Entity);
                return true;
            });
        mod.RegisterMessage(SmbNetEvents.C2S_ShopPurchase, (player, payload) =>
        {
            if (!SmbClientMessages.TryReadShopPurchase(payload, out int id)) return;
            _open.Add(player);
            QuakeShopkeeper.HandlePurchase(player, id, text => mod.Game.CenterPrint(player, text));
            Send(player);
        });
        mod.RegisterMessage(SmbNetEvents.C2S_ShopClose, (player, _) =>
        {
            if (_open.Remove(player)) Send(player);
        });
        context.AddHook(GameHooks.ClientDisconnected, OnDisconnected);
        context.AddHook(GameHooks.PlayerSpawn, OnSpawn, HookOrder.First);
        QuakeShopkeeper.MoreOffers = MoreOffers;
        QuakeShopkeeper.BuyMore = Buy;
        QuakeShopkeeper.SyncedByModule = true;
    }

    public void OnMapStart(string mapName)
    {
        // Map entities are spawned before this call, so only what an earlier map left behind goes.
        _keepers.RemoveAll(static e => e.IsFreed);
        _sent.Clear();
        _open.Clear();
        _upgrades.Clear();
        QuakeShopkeeper.OpenUntil = 0f;
    }

    public void OnTick(float dt)
    {
        if (AlwaysOpen.Bool && !QuakeShopkeeper.IsOpen) QuakeShopkeeper.Open(MathF.Max(5f, Restock.Value));
        foreach (Player player in _mod.Game.ActivePlayers)
        {
            if (player.IsBot) continue;
            Meet(player);
            _sent.TryGetValue(player, out (int Key, float Time) last);
            if (Qc.Time >= last.Time && Qc.Time < last.Time + SyncInterval) continue;
            if (!QuakeShopkeeper.IsOpen) _open.Remove(player);
            int key = KeyOf(player);
            if (key != last.Key) Send(player);
            else _sent[player] = (key, Qc.Time);
        }
        foreach (Entity keeper in _keepers)
            if (!keeper.IsFreed) keeper.Frame = QuakeShopkeeper.IsOpen ? 1f : 0f;
    }

    public void OnUnload()
    {
        QuakeShopkeeper.MoreOffers = null;
        QuakeShopkeeper.BuyMore = null;
        QuakeShopkeeper.SyncedByModule = false;
        foreach (Entity keeper in _keepers) Qc.Remove(keeper);
        _keepers.Clear();
        _sent.Clear();
        _open.Clear();
        _upgrades.Clear();
        _context = null;
    }

    private bool OnDisconnected(ref GameHooks.ClientArgs args)
    {
        _sent.Remove(args.Player);
        _open.Remove(args.Player);
        _upgrades.Remove(args.Player);
        return false;
    }

    private bool OnSpawn(ref GameHooks.PlayerSpawnArgs args)
    {
        // The champions module makes its player state anew for a new player; upgrades last for the whole map.
        ApplyUpgrades(args.Player);
        return false;
    }

    // ---- the shopkeeper ------------------------------------------------------------------------------------------------------

    /// <summary>Puts a shopkeeper on the floor. <paramref name="damion"/> picks the Halloween one.</summary>
    public Entity SpawnKeeper(Vector3 origin, float yaw = 0f, bool damion = false, Entity? edict = null)
    {
        Entity e = edict ?? Qc.Spawn(KeeperClass, origin);
        e.ClassName = KeeperClass;
        damion |= QuakeSeasons.Now == QuakeSeason.Halloween;
        Api.Entities.SetModel(e, damion ? "progs/damion.mdl" : "progs/grem.mdl");
        (Vector3 mins, Vector3 maxs) = damion ? (new Vector3(-16f, -16f, -1f), new Vector3(16f, 16f, 24f)) : (new Vector3(-16f, -16f, -24f), new Vector3(16f, 16f, 32f));
        Api.Entities.SetSize(e, mins, maxs);
        e.Solid = Solid.Not;
        e.MoveType = MoveType.None;
        e.Angles = new Vector3(0f, yaw, 0f);
        TraceResult down = Api.Trace.Trace(origin + new Vector3(0f, 0f, 1f), mins, maxs, origin - new Vector3(0f, 0f, 256f), MoveFilter.WorldOnly, e);
        Api.Entities.SetOrigin(e, down.StartSolid || down.Fraction >= 1f ? origin : down.EndPos);
        _keepers.Add(e);
        return e;
    }

    private readonly HashSet<Player> _near = [];

    /// <summary>Walking up to an open shopkeeper opens the window, once per visit.</summary>
    private void Meet(Player player)
    {
        bool near = QuakeShopkeeper.IsOpen && Qc.IsAlive(player)
            && _keepers.Exists(k => !k.IsFreed && (k.Origin - player.Origin).Length() < KeeperReach);
        if (!near) { _near.Remove(player); return; }
        if (!_near.Add(player)) return;
        _open.Add(player);
        Send(player);
    }

    // ---- the window ----------------------------------------------------------------------------------------------------------

    private int KeyOf(Player player)
    {
        HashCode key = new();
        key.Add(QuakeShopkeeper.IsOpen);
        key.Add(_open.Contains(player));
        key.Add(QuakeShopkeeper.Points(player));
        if (QuakeShopkeeper.IsOpen)
        {
            foreach (Offer offer in QuakeShopkeeper.Offers(player)) key.Add(offer);
            key.Add(player.Smb().Passives);
            foreach (QuakeWeaponId gun in QuakeShopkeeper.Weapons) key.Add(QuakeWeaponRegistry.Has(player, gun));
        }
        return key.ToHashCode();
    }

    private void Send(Player player)
    {
        if (player.IsBot || _context is not { } context) return;
        _sent[player] = (KeyOf(player), Qc.Time);
        int peer = context.PeerIdOf(player);
        if (peer < 0) return;
        foreach (byte[] message in QuakeShopkeeper.Encode(player, _open.Contains(player))) context.Channel.SendToClient(peer, SmbNetEvents.ShopState, message);
    }

    // ---- goods ---------------------------------------------------------------------------------------------------------------

    private IEnumerable<Offer> MoreOffers(Entity buyer)
    {
        if (buyer is not Player player) yield break;
        foreach (QuakeItemId id in PowerupsForSale)
        {
            QuakeItemDef def = Catalog.QuakeItems.Get(id);
            yield return new Offer(IdPowerup + (int)id, "powerup_" + id.ToString().ToLowerInvariant(), Powerups, CostPowerup.Int, def.Name,
                $"Lasts {Seconds(def):0} seconds", "");
        }
        yield return new Offer(IdRevive, "revive", Powerups, CostRevive.Int, "Revive", "Brings back the teammate who fell first", "", Unavailable: Fallen(player) is null);
        if (champions is null || !champions.Allowed()) yield break;

        (int health, int ability) = _upgrades.GetValueOrDefault(player);
        yield return new Offer(IdHealthUpgrade, "upgrade_health", Upgrades, CostUpgrade.Int, $"Champion Health {Math.Min(health + 1, MaxUpgrades)}/{MaxUpgrades}",
            "25 more health for this map", "", Owned: health >= MaxUpgrades);
        yield return new Offer(IdAbilityUpgrade, "upgrade_ability", Upgrades, CostUpgrade.Int, $"Champion Ability {Math.Min(ability + 1, MaxUpgrades)}/{MaxUpgrades}",
            "The ability is ready 20% sooner, for this map", "", Owned: ability >= MaxUpgrades);
        foreach (QuakeChampionDef def in QuakeChampions.All)
        {
            if (def.Id == QuakeChampionId.None || def.Has(QuakeChampionFlags.NotSelectable) || def.Has(QuakeChampionFlags.Hidden)) continue;
            bool owned = champions.IsUnlocked(player, def.Id);
            // A click on an owned champion chooses it, so its row carries the champion's own number.
            yield return new Offer(owned ? (int)def.Id : IdChampion + (int)def.Id, "champion_" + def.NetName, Champions, CostChampion.Int, def.DisplayName,
                def.ActiveAbilityName, "", Owned: owned);
        }
    }

    private static float Seconds(QuakeItemDef def) => QuakeItemManager.PowerupSeconds(def.Id, MathF.Min(PowerupTime, def.Amount));

    /// <summary>Whoever has been dead longest.</summary>
    private Player? Fallen(Player buyer)
        => _mod.Game.Deathmatch ? null : Qc.Players().OfType<Player>()
            .Where(p => p != buyer && !p.IsFreed && p.IsDead && !p.IsObserver).OrderBy(static p => p.DeathTime).FirstOrDefault();

    /// <summary>Null when the name is not one of this module's goods.</summary>
    private bool? Buy(Entity buyer, string name, Action<string> reply)
    {
        if (buyer is not Player player) return null;
        Offer? found = MoreOffers(player).Cast<Offer?>().FirstOrDefault(o => o!.Value.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (found is not { } offer) return null;
        if (offer.Owned) return QuakeShopkeeper.Refuse(reply, "You already have this item");
        if (!QuakeShopkeeper.CanPay(player, offer.Cost, reply)) return false;
        switch (offer.Id)
        {
            case IdRevive:
                if (Fallen(player) is not { } fallen) return QuakeShopkeeper.Refuse(reply, "Nobody needs reviving");
                Revive(fallen);
                _mod.Game.CenterPrint(fallen, $"{player.NetName} bought you back to life");
                return QuakeShopkeeper.Sold(player, offer.Cost, "items/revival.wav", reply, $"{fallen.NetName} is back");
            case IdHealthUpgrade or IdAbilityUpgrade:
                (int health, int ability) = _upgrades.GetValueOrDefault(player);
                _upgrades[player] = offer.Id == IdHealthUpgrade ? (health + 1, ability) : (health, ability + 1);
                ApplyUpgrades(player);
                if (offer.Id == IdHealthUpgrade)
                {
                    player.MaxHealth += 25f;
                    Qc.Heal(player, 25f, ignoreMax: false);
                }
                return QuakeShopkeeper.Sold(player, offer.Cost, "weapons/pulse/install.wav", reply, $"{offer.DisplayName} installed");
            case >= IdChampion:
                champions!.Unlock(player, (QuakeChampionId)(offer.Id - IdChampion));
                return QuakeShopkeeper.Sold(player, offer.Cost, "weapons/pkup.wav", reply, $"{offer.DisplayName} unlocked");
            default:
                QuakeItemDef def = Catalog.QuakeItems.Get((QuakeItemId)(offer.Id - IdPowerup));
                StatusEffectManager.Extend(player, def.Effect, Seconds(def));
                return QuakeShopkeeper.Sold(player, offer.Cost, def.Sound, reply, $"You got the {def.Name}");
        }
    }

    private void ApplyUpgrades(Player player)
    {
        if (champions is null) return;
        (int health, int ability) = _upgrades.GetValueOrDefault(player);
        ChampionPlayer c = champions.Of(player);
        (c.HealthUpgrades, c.CooldownUpgrades) = (health, ability);
    }

    /// <summary>The server brings a dead player back as soon as their respawn time has passed.</summary>
    public static void Revive(Player player)
    {
        player.RespawnTime = player.RespawnTimeMax = Qc.Time;
        player.RespawnFlags |= RespawnFlag.Force;
    }
}
