using System.Numerics;
using SMBMod.Server.Champions;
using SMBMod.Server.Items;
using SMBMod.Server.Shop;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using SMBMod.Tests.Core;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using Xunit;

namespace SMBMod.Tests.Shop;

/// <summary>A running server with a shop, and one player who is rich.</summary>
public sealed class ShopFixture : IDisposable
{
    public const int Peer = 7;

    public ShopFixture(Action<QuakeTestMap>? prepare = null)
    {
        Champions = new QuakeChampionsModule();
        Module = new QuakeShopModule(Champions);
        Map = new QuakeTestMap(m =>
        {
            m.Mod.Modules.Add(Champions);
            m.Mod.Modules.Add(Module);
            m.Cvars["sv_quake_season"] = "none";
            prepare?.Invoke(m);
        }, registerContent: true);
        (Player, _, _) = Map.Join();
        Map.Host.PeerIdProvider = p => p == Player ? Peer : -1;
        Map.Transport.Peers.Add(Peer);
        Map.Run(0.1f);
        Player.ScoreFrags = 1000;
    }

    public QuakeTestMap Map { get; }
    public QuakeChampionsModule Champions { get; }
    public QuakeShopModule Module { get; }
    public Player Player { get; }

    /// <summary>What the client's shop window shows after everything sent so far.</summary>
    public ShopStateMessage Window()
    {
        ShopStateMessage shop = new();
        foreach ((_, int id, byte[] payload) in Map.Transport.Sent)
            if (id == SmbNetEvents.ShopState) Assert.True(shop.TryRead(payload));
        return shop;
    }

    /// <summary>Clicks a row, the way the client does.</summary>
    public void Click(int offer)
    {
        PacketWriter w = new(new byte[16]);
        SmbClientMessages.ShopPurchase(ref w, offer);
        Map.Transport.Receive(Peer, w.Written.ToArray());
        Map.Run(0.05f);
    }

    public QuakeShopkeeper.Offer Offer(string name) => QuakeShopkeeper.Offers(Player).Single(o => o.Name == name);

    public (bool Sold, string Answer) Buy(string name)
    {
        string answer = "";
        return (QuakeShopkeeper.Buy(Player, name, text => answer = text), answer);
    }

    public void Dispose() => Map.Dispose();
}

[Collection("GlobalState")]
public sealed class ShopTests
{
    [Fact]
    public void A_closed_shop_sells_nothing()
    {
        using ShopFixture f = new();
        Assert.Equal((false, "You can only buy items after a boss wave"), f.Buy("heal"));
        Assert.Equal(1000, f.Player.ScoreFrags);
    }

    [Fact]
    public void Walking_up_to_the_shopkeeper_opens_the_window_once()
    {
        using ShopFixture f = new(m => m.Add("func_shopkeeper", new Vector3(300f, 0f, 40f), ("angle", "90")));
        Entity keeper = Assert.Single(f.Module.Keepers);
        Assert.Equal("progs/grem.mdl", keeper.Model);
        Assert.InRange(keeper.Origin.Z, 23f, 26f); // dropped to the floor
        QuakeShopkeeper.Open(60f);
        f.Map.Run(0.5f);
        Assert.True(f.Window().MayOpen);
        Assert.False(f.Window().Open);

        f.Map.Place(f.Player, new Vector3(260f, 0f, 30f));
        f.Map.Run(0.5f);
        Assert.True(f.Window().Open);
        Assert.Equal(1f, keeper.Frame);

        f.Map.Transport.Receive(ShopFixture.Peer, SmbNetEvents.C2S_ShopClose);
        f.Map.Run(0.5f);
        Assert.False(f.Window().Open);
    }

    [Fact]
    public void The_whole_catalogue_reaches_the_client()
    {
        using ShopFixture f = new(m => m.Cvars["g_quake_champion_unlocks"] = "1");
        QuakeShopkeeper.Open(60f);
        f.Map.Run(0.5f);
        ShopStateMessage window = f.Window();
        List<QuakeShopkeeper.Offer> offers = QuakeShopkeeper.Offers(f.Player);
        Assert.Equal(1000, window.Gold);
        Assert.Equal(offers.Count, window.Total);
        Assert.Equal(offers.Count, offers.Select(o => (o.Owned, o.Id)).Distinct().Count()); // an owned champion has its champion number
        for (int i = 0; i < offers.Count; i++)
        {
            Assert.Equal(offers[i].Id, window.Items[i].Id);
            Assert.Equal(offers[i].Cost, window.Items[i].Cost);
            Assert.Equal(offers[i].DisplayName, window.Items[i].Name.ToString());
        }
        foreach (ShopCategory tab in Enum.GetValues<ShopCategory>()) Assert.Contains(offers, o => o.Tab == (byte)tab);
    }

    [Fact]
    public void A_click_buys_and_the_window_shows_the_new_score()
    {
        using ShopFixture f = new();
        QuakeShopkeeper.Open(60f);
        QuakeWeaponId gun = QuakeShopkeeper.Weapons[0];
        f.Click(f.Offer(QuakeWeapons.Get(gun).NetName).Id);
        f.Map.Run(0.3f);
        Assert.True(QuakeWeaponRegistry.Has(f.Player, gun));
        Assert.Equal(1000 - QuakeShop.CostWeapon, f.Player.ScoreFrags);
        Assert.Equal(1000 - QuakeShop.CostWeapon, f.Window().Gold);
        Assert.True(f.Window().Items.First(i => i.Id == 100 + (int)gun).Flags.HasFlag(ShopItemFlags.Owned));
        f.Click(100 + (int)gun);
        Assert.Equal(1000 - QuakeShop.CostWeapon, f.Player.ScoreFrags); // not twice
    }

    [Fact]
    public void Too_few_points_buy_nothing()
    {
        using ShopFixture f = new(m => m.Cvars["g_quake_champion_unlocks"] = "1");
        QuakeShopkeeper.Open(60f);
        f.Player.ScoreFrags = 10;
        f.Player.SetResourceExplicit(ResourceType.Health, 20f);
        foreach (QuakeShopkeeper.Offer offer in QuakeShopkeeper.Offers(f.Player).Where(o => !o.Owned))
        {
            (bool sold, string answer) = f.Buy(offer.Name);
            Assert.False(sold, offer.Name);
            Assert.Contains("enough points", answer);
        }
        Assert.Equal(10, f.Player.ScoreFrags);
        Assert.Equal(20f, Qc.Health(f.Player));
    }

    public static TheoryData<QuakeItemId> Powerups => [.. QuakeShopModule.PowerupsForSale];

    [Theory, MemberData(nameof(Powerups))]
    public void Powerups_are_delivered(QuakeItemId id)
    {
        using ShopFixture f = new();
        QuakeShopkeeper.Open(60f);
        QuakeShopkeeper.Offer offer = f.Offer("powerup_" + id.ToString().ToLowerInvariant());
        Assert.True(f.Buy(offer.Name).Sold);
        Assert.True(StatusEffectManager.IsActive(f.Player, SMBMod.Shared.Catalogs.QuakeItems.Get(id).Effect));
        Assert.Equal(1000 - offer.Cost, f.Player.ScoreFrags);
    }

    [Fact]
    public void All_twelve_passives_can_be_bought()
    {
        using ShopFixture f = new();
        Assert.Equal(12, QuakeShop.Passives.Length);
        f.Player.ScoreFrags = 10000;
        for (int i = 0; i < 400; i++)
        {
            QuakeShopkeeper.Open(60f);
            foreach (QuakePassiveDef def in QuakeShop.Passives.ToArray())
                if ((QuakeShopkeeper.Passives & def.Id) != 0 && !Qc.HasPassive(f.Player, def.Id)) Assert.True(f.Buy(def.Name).Sold);
        }
        foreach (QuakePassiveDef def in QuakeShop.Passives.ToArray()) Assert.True(Qc.HasPassive(f.Player, def.Id), def.Name);
        Assert.Equal(10000 - 12 * QuakeShop.CostPassive, f.Player.ScoreFrags);
    }

    [Fact]
    public void Champions_are_unlocked_and_upgraded()
    {
        using ShopFixture f = new(m => m.Cvars["g_quake_champion_unlocks"] = "1");
        QuakeShopkeeper.Open(60f);
        Assert.False(f.Champions.Select(f.Player, QuakeChampionId.Kirby));
        string kirby = "champion_" + QuakeChampions.Get(QuakeChampionId.Kirby).NetName;
        f.Click(f.Offer(kirby).Id);
        Assert.True(f.Champions.IsUnlocked(f.Player, QuakeChampionId.Kirby));
        Assert.Equal((int)QuakeChampionId.Kirby, f.Offer(kirby).Id);
        Assert.True(f.Champions.Select(f.Player, QuakeChampionId.Kirby));
        Assert.Equal((false, "You already have this item"), f.Buy(kirby));

        f.Player.ScoreFrags = 1000;
        for (int i = 0; i < QuakeShopModule.MaxUpgrades; i++) Assert.True(f.Buy("upgrade_ability").Sold);
        Assert.False(f.Buy("upgrade_ability").Sold);
        Assert.Equal(QuakeShopModule.MaxUpgrades, f.Champions.Of(f.Player).CooldownUpgrades);
        float health = f.Player.MaxHealth;
        Assert.True(f.Buy("upgrade_health").Sold);
        Assert.Equal(health + 25f, f.Player.MaxHealth);
    }

    [Fact]
    public void A_fallen_teammate_can_be_bought_back()
    {
        using ShopFixture f = new(m => { m.Cvars["deathmatch"] = "0"; m.Cvars["coop"] = "1"; m.Cvars["g_respawn_delay_small"] = m.Cvars["g_respawn_delay_large"] = "60"; });
        QuakeShopkeeper.Open(120f);
        Assert.Equal((false, "Nobody needs reviving"), f.Buy("revive"));
        (Player friend, _, _) = f.Map.Join("luigi");
        f.Map.Run(0.2f);
        Qc.Damage(friend, null, null, 5000f, "generic");
        f.Map.Run(0.2f);
        Assert.True(friend.IsDead);
        Assert.True(f.Buy("revive").Sold);
        f.Map.Run(0.5f);
        Assert.False(friend.IsDead);
    }
}
