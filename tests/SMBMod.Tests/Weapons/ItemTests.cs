using System.Numerics;
using SMBMod.Server.Items;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;
using Xunit;
using static SMBMod.Tests.Weapons.Arena;

namespace SMBMod.Tests.Weapons;

[Collection("Quake arsenal")]
public sealed class ItemTests : IDisposable
{
    private readonly Arena _arena = new();
    private readonly Player _p;
    public ItemTests() => _p = _arena.Player();
    public void Dispose() => _arena.Dispose();

    private static readonly Vector3 Place = new(500f, 0f, 32f);

    /// <summary>Puts an item in the world and lets it settle; items wait a moment before they can be taken.</summary>
    private Entity Item(string className, ItemOptions? options = null)
    {
        Entity e = QuakeItemManager.Spawn(className, Place, options)!;
        Assert.NotNull(e);
        _arena.Run(0.5f);
        return e;
    }

    private bool Take(string className, ItemOptions? options = null) => QuakeItemManager.Touched(Item(className, options), _p);

    public static TheoryData<string> ClassNames() => [.. QuakeItemManager.ClassNames.Distinct()];

    [Fact]
    public void EveryItemOfTheCatalogCanBePlaced()
    {
        Assert.Equal(44, QuakeItems.All.Length);
        HashSet<string> names = [.. QuakeItemManager.ClassNames];
        foreach (QuakeItemDef def in QuakeItems.All)
        {
            Assert.Contains(def.ClassName, names);
            Assert.All(def.Aliases, a => Assert.Contains(a, names));
        }
    }

    [Theory, MemberData(nameof(ClassNames))]
    public void EveryClassNameSpawnsSomethingAPlayerCanTake(string className)
    {
        if (className == "item_bonus") SmbRules.Slide = true;
        if (className == "item_random_powerup") SmbRules.Deathmatch = 1;
        _p.SetResourceExplicit(ResourceType.Health, 50f);
        Entity e = Item(className);
        Assert.True(e.Smb().Item!.Available, "not there");
        Assert.NotEmpty(e.Model);
        if (e.Smb().Item!.Def?.Id == QuakeItemId.LegacyAmmo) return; // needs spawnflags, below
        Assert.True(QuakeItemManager.Touched(e, _p), "not taken");
        Assert.False(QuakeItemManager.Touched(e, _p), "taken twice");
        _arena.Run(1f);
    }

    [Fact]
    public void WalkingIntoAnItemTakesIt()
    {
        Entity e = Item("item_artifact_super_damage");
        Api.Entities.SetOrigin(_p, e.Origin);
        _arena.Loop.ClientMove = static _ => { };
        _arena.Run(0.1f);
        Assert.True(Has(_p, QuakeStatusEffectId.Quad));
    }

    // ---- health ---------------------------------------------------------------------------------------------------------

    [Fact]
    public void HealthStopsAtTheMaximum()
    {
        Assert.False(Take("item_health"));
        _p.SetResourceExplicit(ResourceType.Health, 90f);
        Assert.True(Take("item_health"));
        Assert.Equal(100f, Health(_p));
    }

    [Fact]
    public void MegahealthGoesOverAndRotsAPointASecondAfterFive()
    {
        Assert.True(Take("item_health_mega"));
        Assert.Equal(200f, Health(_p));
        _arena.Run(4.5f, () => QuakeItemManager.RotHealth(_p));
        Assert.Equal(200f, Health(_p));
        _arena.Run(10f, () => QuakeItemManager.RotHealth(_p));
        Assert.InRange(Health(_p), 189f, 191f);
        _arena.Run(110f, () => QuakeItemManager.RotHealth(_p));
        Assert.Equal(100f, Health(_p));
    }

    [Fact]
    public void MegahealthIsRefusedAt250()
    {
        _p.SetResourceExplicit(ResourceType.Health, 250f);
        Assert.False(Take("item_health_mega"));
    }

    // ---- armour ---------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("item_armor1", QuakeArmor.Green, 100f)]
    [InlineData("item_armor2", QuakeArmor.Yellow, 150f)]
    [InlineData("item_armorInv", QuakeArmor.Red, 200f)]
    [InlineData("item_armor_mage", QuakeArmor.Mage, 200f)]
    [InlineData("item_armor_tech", QuakeArmor.Tech, 200f)]
    [InlineData("item_armor_heavy", QuakeArmor.Heavy, 250f)]
    public void ArmorTiers(string className, QuakeArmor armor, float value)
    {
        Assert.True(Take(className));
        Assert.Equal(armor, _p.Smb().Armor);
        Assert.Equal(value, Armor(_p));
        Assert.False(Take(className));
    }

    [Fact]
    public void ArmorIsReplacedOnlyByWhatProtectsMore()
    {
        Take("item_armorInv");
        Assert.False(Take("item_armor2"));
        QuakeItemManager_SetArmor(QuakeArmor.Red, 100f); // worth 80; a fresh yellow is worth 75, and none is taken
        Assert.False(Take("item_armor2"));
        QuakeItemManager_SetArmor(QuakeArmor.Red, 90f);  // worth 72
        Assert.True(Take("item_armor2"));
        Assert.Equal(QuakeArmor.Yellow, _p.Smb().Armor);
    }

    private void QuakeItemManager_SetArmor(QuakeArmor armor, float value)
    {
        _p.Smb().Armor = armor;
        _p.SetResourceExplicit(ResourceType.Armor, value);
    }

    [Fact]
    public void ArmorTakesItsShareOfTheDamage()
    {
        Take("item_armor2");
        Player attacker = _arena.Player(-300f);
        Qc.Damage(_p, attacker, attacker, 50f, Qc.DeathTypeOf(QuakeWeaponId.Shotgun));
        Assert.Equal(75f, Health(_p)); // yellow saves half
        Assert.Equal(125f, Armor(_p));
    }

    // ---- ammunition and weapons -------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("item_shells", QuakeAmmo.Shells)]
    [InlineData("item_spikes", QuakeAmmo.Nails)]
    [InlineData("item_rockets", QuakeAmmo.Rockets)]
    [InlineData("item_cells", QuakeAmmo.Cells)]
    [InlineData("item_lava_spikes", QuakeAmmo.LavaNails)]
    [InlineData("item_multi_rockets", QuakeAmmo.MultiRockets)]
    [InlineData("item_plasma", QuakeAmmo.Plasma)]
    [InlineData("item_drills", QuakeAmmo.Drills)]
    public void AmmoBoxesFillUpToTheLimit(string className, QuakeAmmo kind)
    {
        QuakeItemDef def = QuakeItems.Find(className)!;
        Assert.True(Take(className));
        Assert.Equal(def.Amount, Qc.Ammo(_p, kind));
        Assert.True(Take(className, new ItemOptions { Flags = QuakeItemManager.FlagBig }));
        Assert.Equal(def.Amount + def.BigAmount, Qc.Ammo(_p, kind));
        Qc.SetAmmo(_p, kind, QuakeItems.AmmoLimit(kind) - 1f);
        Assert.True(Take(className));
        Assert.Equal(QuakeItems.AmmoLimit(kind), Qc.Ammo(_p, kind));
        Assert.False(Take(className));
    }

    [Fact]
    public void AWeaponComesWithAmmunitionAndIsRaised()
    {
        Assert.True(Take("weapon_rocketlauncher"));
        Assert.True(QuakeWeaponRegistry.Has(_p, QuakeWeaponId.RocketLauncher));
        Assert.Equal(QuakeWeapons.Get(QuakeWeaponId.RocketLauncher).PickupAmmo, Qc.Ammo(_p, QuakeAmmo.Rockets));
        Assert.Equal(QuakeWeaponId.RocketLauncher, _p.Smb().Selected);
    }

    [Fact]
    public void LavaNailsUpgradeTheNailgun()
    {
        QuakeWeaponRegistry.Give(_p, QuakeWeaponId.Nailgun);
        Assert.True(Take("item_lava_spikes"));
        Assert.True(QuakeWeaponRegistry.Has(_p, QuakeWeaponId.LavaNailgun));
    }

    [Fact]
    public void WeaponsStayInCooperativePlay()
    {
        SmbRules.Coop = true;
        Entity e = Item("weapon_supershotgun");
        Assert.True(QuakeItemManager.Touched(e, _p));
        Assert.True(e.Smb().Item!.Available);
        Assert.True(QuakeItemManager.Touched(e, _arena.Player(-200f)));
    }

    [Fact]
    public void TakenItemsReturnInDeathmatchAndNotInSinglePlayer()
    {
        SmbRules.Deathmatch = 1;
        Entity e = Item("item_artifact_super_damage");
        Assert.True(QuakeItemManager.Touched(e, _p));
        _arena.Run(59f);
        Assert.False(e.Smb().Item!.Available);
        _arena.Run(2f);
        Assert.True(e.Smb().Item!.Available);

        SmbRules.Deathmatch = 0;
        Assert.True(QuakeItemManager.Touched(e, _p));
        _arena.Run(1f);
        Assert.True(e.IsFreed);
    }

    // ---- powerups, keys, runes --------------------------------------------------------------------------------------------

    public static TheoryData<QuakeItemId> Powerups()
        => [.. QuakeItems.All.ToArray().Where(d => d.Kind == QuakeItemKind.Powerup && d.Effect != QuakeStatusEffectId.None).Select(d => d.Id)];

    [Theory, MemberData(nameof(Powerups))]
    public void PowerupsGiveTheirEffectForTheirTime(QuakeItemId id)
    {
        QuakeItemDef def = QuakeItems.Get(id);
        Assert.True(Take(def.ClassName));
        Assert.Equal(def.Amount, StatusEffectManager.Remaining(_p, def.Effect), 0.05f);
    }

    [Fact]
    public void AMapCanSetAPowerupsDuration()
    {
        Take("item_artifact_super_damage", new ItemOptions { Duration = 7f });
        Assert.Equal(7f, StatusEffectManager.Remaining(_p, QuakeStatusEffectId.Quad), 0.05f);
    }

    [Fact]
    public void TheForceFieldHolds200()
    {
        Take("item_artifact_field_generator");
        Assert.Equal(200f, _p.Smb().FieldGeneratorHealth);
    }

    [Fact]
    public void ThreeVengeanceSpheresGuardTheirOwner()
    {
        Take("item_sphere");
        Assert.Equal(3, Api.Entities.FindByClass(VengeanceSphere.ClassName).Count());
        _arena.Run(VengeanceSphere.Life + 2f);
        Assert.Empty(Api.Entities.FindByClass(VengeanceSphere.ClassName));
    }

    [Fact]
    public void KeysAreKeptOnceAndStayInCooperativePlay()
    {
        SmbRules.Coop = true;
        Entity key = Item("item_key1");
        Assert.True(QuakeItemManager.Touched(key, _p));
        Assert.False(QuakeItemManager.Touched(key, _p));
        Assert.Equal(256, _p.Smb().Keys);
        Assert.True(key.Smb().Item!.Available);
    }

    [Fact]
    public void RunesAddUp()
    {
        for (int rune = 0; rune < QuakeItemManager.RuneCount; rune++) Assert.True(Take("item_sigil", new ItemOptions { Flags = 1 << rune }));
        Assert.Equal(QuakeItemManager.AllRunes, SmbRules.ServerFlags);
    }

    [Fact]
    public void OthersAreToldAboutAKey()
    {
        Player other = _arena.Player(-300f);
        List<Entity> told = [];
        var before = QuakeItemManager.Notify;
        QuakeItemManager.Notify = (who, id, _) => { if (id == QuakeNotificationId.CenterItemKeyGot) told.Add(who); };
        try { Take("item_key2"); }
        finally { QuakeItemManager.Notify = before; }
        Assert.Equal([other], told);
    }

    [Fact]
    public void NoPickupsBlocksItemsButNotKeys()
    {
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.NoPickups, 60f);
        Assert.False(Take("item_shells"));
        Assert.True(Take("item_key1"));
    }

    [Fact]
    public void TheDeadTakeNothing()
    {
        _p.DeadState = DeadFlag.Dead;
        Assert.False(Take("item_shells"));
    }

    [Fact]
    public void ManaComesBack()
    {
        _p.Smb().Mana = 0f;
        _arena.Run(0.5f, () => QuakeItemManager.RegenerateMana(_p));
        Assert.True(_p.Smb().Mana > 20f);
        _arena.Run(3f, () => QuakeItemManager.RegenerateMana(_p));
        Assert.Equal(100f, _p.Smb().Mana);
    }

    // ---- backpacks ------------------------------------------------------------------------------------------------------

    [Fact]
    public void ABackpackCarriesWeaponsAndAmmunitionToTheNextOwner()
    {
        Player dead = _arena.Player(300f);
        QuakeWeaponRegistry.Give(dead, QuakeWeaponId.Axe);
        Arm(dead, QuakeWeaponId.RocketLauncher, 0f);
        Qc.SetAmmo(dead, QuakeAmmo.Shells, 33f);
        Entity pack = Backpack.Drop(dead)!;
        Assert.NotNull(pack);
        _arena.Run(0.6f);
        Assert.True(QuakeItemManager.Touched(pack, _p));
        Assert.Equal(33f, Qc.Ammo(_p, QuakeAmmo.Shells));
        Assert.Equal(5f, Qc.Ammo(_p, QuakeAmmo.Rockets)); // never an empty launcher
        Assert.True(QuakeWeaponRegistry.Has(_p, QuakeWeaponId.RocketLauncher) && QuakeWeaponRegistry.Has(_p, QuakeWeaponId.Axe));
        Assert.Equal(QuakeWeaponId.RocketLauncher, _p.Smb().Selected);
        _arena.Run(0.2f);
        Assert.True(pack.IsFreed);
    }

    [Fact]
    public void AnAbandonedBackpackDisappearsAndAnEmptyOneNeverAppears()
    {
        Assert.Null(Backpack.Drop(_p));
        Qc.SetAmmo(_p, QuakeAmmo.Nails, 10f);
        Entity pack = Backpack.Drop(_p)!;
        _arena.Run(Backpack.Life + 1f);
        Assert.True(pack.IsFreed);
    }

    // ---- maps and the shop ------------------------------------------------------------------------------------------------

    private static MapEntitySpawnContext Map(string className, Dictionary<string, string> fields, Entity? edict = null)
        => new(className, Place, Vector3.Zero, fields, edict);

    [Fact]
    public void AMapEntityBecomesAnItem()
    {
        MapEntitySpawnContext map = Map("item_health", new() { ["spawnflags"] = "2" });
        Assert.True(QuakeItemManager.SpawnFromMap(map));
        Assert.Equal(QuakeItemId.MegaHealth, map.Entity!.Smb().Item!.Def!.Id);
        Assert.False(QuakeItemManager.SpawnFromMap(Map("item_nonsense", [])));
    }

    [Fact]
    public void ItemsWaitForTheTriggerThatTargetsThem()
    {
        Entity trigger = Api.Entities.Spawn();
        trigger.ClassName = "trigger_once";
        trigger.Target = "prize";
        Entity edict = Api.Entities.Spawn(); // the host fills in the common keys
        edict.TargetName = "prize";
        Api.Entities.SetOrigin(edict, Place);
        MapEntitySpawnContext map = Map("item_artifact_super_damage", [], edict);
        Assert.True(QuakeItemManager.SpawnFromMap(map));
        Entity e = map.Entity!;
        _arena.Run(1f);
        Assert.False(QuakeItemManager.Touched(e, _p));
        e.Use!(e, _p);
        Assert.True(QuakeItemManager.Touched(e, _p));
    }

    [Fact]
    public void TheShopSellsOnlyWhileOpenAndOnlyForPoints()
    {
        List<string> said = [];
        Assert.False(QuakeShopkeeper.Buy(_p, "heal", said.Add));
        QuakeShopkeeper.Open(60f);
        Assert.Equal(QuakeShop.WeaponCount, QuakeShopkeeper.Weapons.Count);
        Assert.False(QuakeShopkeeper.Buy(_p, "heal", said.Add));
        QuakeShopkeeper.AddPoints(_p, 1000);
        Assert.True(QuakeShopkeeper.Buy(_p, "heal", said.Add));
        Assert.Equal(200f, Health(_p));
        Assert.Equal(1000 - QuakeShop.CostHeal, QuakeShopkeeper.Points(_p));

        QuakeArmor[] tiers = [QuakeArmor.Green, QuakeArmor.Yellow, QuakeArmor.Red, QuakeArmor.Heavy];
        foreach (QuakeArmor tier in tiers)
        {
            Assert.True(QuakeShopkeeper.Buy(_p, "armor", said.Add));
            Assert.Equal(tier, _p.Smb().Armor);
        }
        Assert.False(QuakeShopkeeper.Buy(_p, "armor", said.Add));

        QuakeWeaponId id = QuakeShopkeeper.Weapons[0];
        Assert.True(QuakeShopkeeper.Buy(_p, QuakeWeapons.Get(id).NetName, said.Add));
        Assert.True(QuakeWeaponRegistry.Has(_p, id));
        Assert.False(QuakeShopkeeper.Buy(_p, QuakeWeapons.Get(id).NetName, said.Add));
        Assert.False(QuakeShopkeeper.HandlePurchase(_p, 65000, said.Add));
        _arena.Run(61f);
        Assert.False(QuakeShopkeeper.Buy(_p, "ammo", said.Add));
    }

    [Fact]
    public void ABonusIsAPoint()
    {
        Assert.Null(QuakeItemManager.Spawn("item_bonus", Place)); // slides only
        SmbRules.Slide = true;
        Assert.True(Take("item_bonus"));
        Assert.Equal(1, QuakeShopkeeper.Points(_p));
    }

    [Fact]
    public void HealthAndAmmunitionAboveTheHostsLimitsSurviveBeingUsed()
    {
        QuakeWeaponRegistry.Give(_p, QuakeWeaponId.Shotgun, ammo: false);
        _p.SetResourceExplicit(ResourceType.Health, 250f);
        Player attacker = _arena.Player(-300f);
        Qc.Damage(_p, attacker, attacker, 10f, Qc.DeathTypeOf(QuakeWeaponId.Shotgun));
        Assert.Equal(240f, Health(_p));
        Qc.SetAmmo(_p, QuakeAmmo.Shells, 100f);
        Qc.Damage(_p, attacker, attacker, 10f, Qc.DeathTypeOf(QuakeWeaponId.Shotgun));
        Assert.Equal(100f, Qc.Ammo(_p, QuakeAmmo.Shells));
    }
}
