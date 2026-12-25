using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;

namespace SMBMod.Server.Items;

/// <summary>
/// The shop between waves (server/shop.qc). It is paid with the player's score; the modpack's Quake game has no coins or
/// gold of its own. Purchases come from the <c>shop</c> command or from the shop window, whose rows are
/// <see cref="Offers"/>.
/// </summary>
public static class QuakeShopkeeper
{
    public const string Usage = "Usage: shop itemname\nitemname may be heal to buy health, armor or ammo to buy ammunition or a weapon name (for example, nailgun)";

    /// <summary>Row numbers in <c>C2S_ShopPurchase</c>: fixed goods, then weapons and passives by catalog number.</summary>
    private const int IdHeal = 1, IdArmor = 2, IdAmmo = 3, IdWeapon = 100, IdPassive = 300;
    /// <summary>Numbers from here on are free for <see cref="MoreOffers"/>.</summary>
    public const int IdMore = 400;
    /// <summary>The window's tabs, as the client numbers them.</summary>
    private const byte TabWeapons = 0, TabAmmo = 1, TabArmor = 2, TabPowerups = 3, TabUpgrades = 4;

    public readonly record struct Offer(int Id, string Name, byte Tab, int Cost, string DisplayName, string Description, string Icon,
        bool Owned = false, bool Unavailable = false);

    private static readonly List<QuakeWeaponId> s_weapons = [];

    /// <summary>Until when the shop sells (<c>shop_opentime</c>).</summary>
    public static float OpenUntil { get; set; }
    public static bool IsOpen => OpenUntil >= Qc.Time;
    public static IReadOnlyList<QuakeWeaponId> Weapons => s_weapons;
    public static QuakePassive Passives { get; private set; }

    /// <summary>The score that pays for everything.</summary>
    public static Func<Entity, int> Points { get; set; } = static e => e is Player p ? (int)p.ScoreFrags : (int)e.Frags;
    public static Action<Entity, int> AddPoints { get; set; } = static (e, amount) =>
    {
        if (e is Player p) p.ScoreFrags += amount;
        e.Frags += amount;
    };

    /// <summary>Goods other parts of the mod sell to a player, and how to buy them by name (null: not theirs).</summary>
    public static Func<Entity, IEnumerable<Offer>>? MoreOffers { get; set; }
    public static Func<Entity, string, Action<string>, bool?>? BuyMore { get; set; }
    /// <summary>The shop module keeps the clients' windows up to date.</summary>
    public static bool SyncedByModule { get; set; }

    /// <summary>Closes the shop and empties it.</summary>
    public static void Reset()
    {
        OpenUntil = 0f;
        s_weapons.Clear();
        Passives = QuakePassive.None;
    }

    /// <summary>Puts new random goods on the shelves and opens for this long.</summary>
    public static void Open(float seconds)
    {
        s_weapons.Clear();
        List<QuakeWeaponId> weapons = [];
        foreach (QuakeWeaponDef def in QuakeWeapons.All)
            if (ForSale(def)) weapons.Add(def.Id);
        while (s_weapons.Count < QuakeShop.WeaponCount && weapons.Count > 0)
        {
            int at = Qc.RandomInt(weapons.Count);
            s_weapons.Add(weapons[at]);
            weapons.RemoveAt(at);
        }
        Passives = QuakePassive.None;
        List<QuakePassive> passives = [];
        foreach (QuakePassiveDef def in QuakeShop.Passives) passives.Add(def.Id);
        for (int i = 0; i < QuakeShop.PassiveCount; i++)
        {
            int at = Qc.RandomInt(passives.Count);
            Passives |= passives[at];
            passives.RemoveAt(at);
        }
        OpenUntil = Qc.Time + seconds;
    }

    private static bool ForSale(QuakeWeaponDef def) => !def.Has(QuakeWeaponFlags.NoSteal) && !def.Has(QuakeWeaponFlags.Champion);

    /// <summary>Everything on the shelves right now.</summary>
    public static List<Offer> Offers(Entity? player = null)
    {
        List<Offer> offers =
        [
            new(IdHeal, "heal", TabPowerups, QuakeShop.CostHeal, "Health", "Restores 100 health, even above the maximum", ""),
            new(IdArmor, "armor", TabArmor, QuakeShop.CostArmor, "Armor", "The next better armor", ""),
            new(IdAmmo, "ammo", TabAmmo, QuakeShop.CostAmmo, "Ammunition", "Some of every kind", ""),
        ];
        foreach (QuakeWeaponId id in s_weapons)
        {
            QuakeWeaponDef def = QuakeWeapons.Get(id);
            offers.Add(new(IdWeapon + (int)id, def.NetName, TabWeapons, QuakeShop.CostWeapon, def.DisplayName, "", def.Icon));
        }
        ReadOnlySpan<QuakePassiveDef> passives = QuakeShop.Passives;
        for (int i = 0; i < passives.Length; i++)
            if ((Passives & passives[i].Id) != 0)
                offers.Add(new(IdPassive + i, passives[i].Name, TabUpgrades, QuakeShop.CostPassive, passives[i].DisplayName, passives[i].Description, ""));
        if (player is not null && MoreOffers is { } more) offers.AddRange(more(player));
        return offers;
    }

    /// <summary>The <c>C2S_ShopPurchase</c> message.</summary>
    public static bool HandlePurchase(Entity player, int offerId, Action<string> reply)
    {
        foreach (Offer offer in Offers(player))
            if (offer.Id == offerId && !offer.Owned) return Buy(player, offer.Name, reply);
        return Refuse(reply, "Invalid item");
    }

    /// <summary>Buys something by name. True when the player paid; <paramref name="reply"/> gets the shopkeeper's answer.</summary>
    public static bool Buy(Entity player, string name, Action<string> reply)
    {
        if (!Qc.IsPlayer(player) || !Qc.IsAlive(player)) return false;
        if (!IsOpen) return Refuse(reply, "You can only buy items after a boss wave");
        SmbState s = player.Smb();
        switch (name.ToLowerInvariant())
        {
            case "heal":
                if (!CanPay(player, QuakeShop.CostHeal, reply)) return false;
                if (!Qc.Heal(player, 100f, ignoreMax: true)) return Refuse(reply, "Already at maximum health");
                return Sold(player, QuakeShop.CostHeal, "items/r_item2.wav", reply, "Health restored");
            case "armor":
                if (!CanPay(player, QuakeShop.CostArmor, reply)) return false;
                if (s.Armor == QuakeArmor.Tech) return Refuse(reply, "Tech armor does not need upgrading");
                QuakeArmor next = s.Armor switch
                {
                    QuakeArmor.Green => QuakeArmor.Yellow,
                    QuakeArmor.Yellow => QuakeArmor.Red,
                    QuakeArmor.Mage => QuakeArmor.Mage,
                    QuakeArmor.Red or QuakeArmor.Heavy => QuakeArmor.Heavy,
                    _ => QuakeArmor.Green,
                };
                float value = QuakeItems.ArmorValue(next), have = player.GetResource(ResourceType.Armor);
                if (next is QuakeArmor.Mage or QuakeArmor.Heavy
                    ? have >= value
                    : QuakeItems.ArmorStrength(s.Armor) * have >= QuakeItems.ArmorStrength(next) * value) return Refuse(reply, "Already at maximum armor");
                QuakeItemManager.SetArmor(player, next, value);
                return Sold(player, QuakeShop.CostArmor, "items/armor1.wav", reply, "Armor upgraded");
            case "ammo":
                if (!CanPay(player, QuakeShop.CostAmmo, reply)) return false;
                foreach ((QuakeAmmo kind, float amount) in Restock) Qc.GiveAmmo(player, kind, amount);
                return Sold(player, QuakeShop.CostAmmo, "weapons/lock4.wav", reply, "Ammunition restocked");
        }
        if (BuyMore?.Invoke(player, name, reply) is { } bought) return bought;
        if (QuakeShop.FindPassive(name) is { } passive) return BuyPassive(player, passive, reply);

        if (QuakeWeaponRegistry.Find(name) is not { } weapon || !ForSale(weapon.Def) || !s_weapons.Contains(weapon.Id)) return Refuse(reply, "Invalid weapon");
        if (QuakeWeaponRegistry.Has(player, weapon.Id)) return Refuse(reply, "You already have that weapon");
        if (!CanPay(player, QuakeShop.CostWeapon, reply)) return false;
        QuakeWeaponRegistry.Give(player, weapon.Id);
        QuakeItemManager.Notify(player, QuakeNotificationId.CenterItemWeaponGot, [weapon.Def.DisplayName]);
        Sold(player, QuakeShop.CostWeapon, "weapons/pkup.wav", reply, "");
        if (QuakeItemManager.AutoSwitch(player) && QuakeWeaponRegistry.Best(player) == weapon.Id) QuakeWeaponRegistry.Select(player, weapon.Id);
        return true;
    }

    internal static readonly (QuakeAmmo Kind, float Amount)[] Restock =
    [
        (QuakeAmmo.Shells, 30f), (QuakeAmmo.Nails, 60f), (QuakeAmmo.Rockets, 20f), (QuakeAmmo.Cells, 30f),
        (QuakeAmmo.LavaNails, 60f), (QuakeAmmo.MultiRockets, 20f), (QuakeAmmo.Plasma, 40f), (QuakeAmmo.Drills, 20f),
    ];

    private static bool BuyPassive(Entity player, QuakePassiveDef passive, Action<string> reply)
    {
        if ((Passives & passive.Id) == 0) return Refuse(reply, "Invalid item");
        if (!CanPay(player, QuakeShop.CostPassive, reply)) return false;
        if (Qc.HasPassive(player, passive.Id)) return Refuse(reply, "You already have this item");
        player.Smb().Passives |= passive.Id;
        MapMover.Centerprint(player, passive.Message);
        return Sold(player, QuakeShop.CostPassive, "weapons/pulse/install.wav", reply, "");
    }

    internal static bool CanPay(Entity player, int cost, Action<string> reply)
        => Points(player) >= cost || Refuse(reply, "You do not have enough points to buy this item, keep fragging!");

    internal static bool Refuse(Action<string> reply, string why)
    {
        reply(why);
        return false;
    }

    internal static bool Sold(Entity player, int cost, string sound, Action<string> reply, string message)
    {
        AddPoints(player, -cost);
        Qc.Sound(player, SoundChannel.TriggerAuto, sound);
        if (message.Length != 0) reply(message);
        return true;
    }

    /// <summary>
    /// The <c>ShopState</c> message for one player: version 1, flags (1 = open the window, 2 = may open it, 4 = has rows),
    /// score, row count, first row, then the rows and a zero. Little-endian; texts have a 16-bit byte count. A long list takes
    /// more than one message.
    /// </summary>
    public static List<byte[]> Encode(Entity player, bool show)
    {
        List<Offer> offers = Offers(player);
        Shared.ShopStateMessage shop = new()
        {
            Open = show && IsOpen, MayOpen = IsOpen, Gold = Points(player), Total = Math.Min(offers.Count, Shared.ShopStateMessage.MaxItems),
        };
        for (int i = 0; i < shop.Total; i++)
        {
            Offer offer = offers[i];
            bool owned = offer.Owned || (offer.Tab, offer.Id) is (TabUpgrades, >= IdPassive and < IdMore) && Qc.HasPassive(player, QuakeShop.Passives[offer.Id - IdPassive].Id)
                || offer.Tab == TabWeapons && QuakeWeaponRegistry.Has(player, (QuakeWeaponId)(offer.Id - IdWeapon));
            var row = shop.Items[i];
            row.Id = offer.Id;
            row.Category = (Shared.ShopCategory)offer.Tab;
            row.Cost = offer.Cost;
            row.Flags = (owned ? Shared.ShopItemFlags.Owned : 0) | (IsOpen && !offer.Unavailable ? 0 : Shared.ShopItemFlags.Unavailable);
            row.Name.Set(offer.DisplayName);
            row.Description.Set(offer.Description);
            row.Icon.Set(offer.Icon);
        }
        List<byte[]> messages = [];
        byte[] buffer = new byte[Shared.SmbPackets.MaxServerPayload];
        int first = 0;
        do
        {
            Shared.PacketWriter writer = new(buffer);
            int written = shop.Write(ref writer, first);
            messages.Add(writer.Written.ToArray());
            if (written == 0) break;
            first += written;
        }
        while (first < shop.Total);
        return messages;
    }
}
