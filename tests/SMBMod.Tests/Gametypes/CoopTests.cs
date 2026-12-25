using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Gametypes;
using SMBMod.Server.Items;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using SMBMod.Tests.Core;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using Xunit;
using QuakeAmmo = SMBMod.Shared.Catalogs.QuakeAmmo;
using QuakeArmor = SMBMod.Shared.Catalogs.QuakeArmor;

namespace SMBMod.Tests.Gametypes;

[Collection("GlobalState")]
public sealed class CoopTests : IDisposable
{
    public CoopTests() => QuakeInventoryCarryover.Discard();
    public void Dispose() => QuakeInventoryCarryover.Discard();

    private const int Silver = (int)Shared.QuakeItems.KeySilver;

    private static QuakeTestMap Start(QuakeGametypesModule m, string name, bool coop = true, Action<QuakeTestMap>? more = null) => ModeFixture.Start(m, map =>
    {
        map.MapName = name;
        map.Cvars["deathmatch"] = "0";
        map.Cvars["coop"] = coop ? "1" : "0";
        more?.Invoke(map);
    });

    private static void Equip(Player player)
    {
        QuakeWeaponRegistry.Give(player, QuakeWeaponId.RocketLauncher, ammo: false);
        QuakeWeaponRegistry.Give(player, QuakeWeaponId.Lightning, ammo: false);
        Qc.SetAmmo(player, QuakeAmmo.Rockets, 17f);
        Qc.SetAmmo(player, QuakeAmmo.Cells, 33f);
        player.Smb().Armor = QuakeArmor.Red;
        player.SetResourceExplicit(ResourceType.Armor, 120f);
        player.Smb().Keys = Silver;
    }

    [Fact]
    public void Weapons_ammunition_and_armour_come_along_and_keys_stay()
    {
        QuakeGametypesModule first = new();
        using (QuakeTestMap map = Start(first, "e1m1"))
        {
            Player player = map.Join().Player;
            Assert.Equal(QuakeGametypeId.Coop, first.Gametype);
            map.Run(0.2f);
            Equip(player);
            player.SetResourceExplicit(ResourceType.Health, 40f);
            map.Game.RequestLevel("e1m2");
        }
        QuakeGametypesModule second = new();
        using QuakeTestMap next = Start(second, "e1m2");
        Player again = next.Join().Player, late = next.Join("luigi").Player;
        Assert.Superset(new HashSet<QuakeWeaponId> { QuakeWeaponId.RocketLauncher, QuakeWeaponId.Lightning }, again.Smb().Owned.ToHashSet());
        Assert.Equal((17f, 33f), (Qc.Ammo(again, QuakeAmmo.Rockets), Qc.Ammo(again, QuakeAmmo.Cells)));
        Assert.Equal((QuakeArmor.Red, 120f), (again.Smb().Armor, again.GetResource(ResourceType.Armor)));
        Assert.Equal(100f, again.Health);
        Assert.Equal(0, again.Smb().Keys);
        Assert.DoesNotContain(QuakeWeaponId.RocketLauncher, late.Smb().Owned);
    }

    [Fact]
    public void Death_in_coop_gives_back_what_the_map_began_with()
    {
        QuakeGametypesModule first = new();
        using (QuakeTestMap map = Start(first, "e1m1"))
        {
            Player player = map.Join().Player;
            Equip(player);
            map.Game.RequestLevel("e1m2");
        }
        QuakeGametypesModule second = new();
        using QuakeTestMap next = Start(second, "e1m2");
        Player again = next.Join().Player;
        Qc.SetAmmo(again, QuakeAmmo.Rockets, 1f);
        QuakeWeaponRegistry.Give(again, QuakeWeaponId.Railgun, ammo: false);
        ModeFixture.Kill(again, again);
        Assert.True(again.IsDead);
        next.Run(0.2f);
        PlayerRespawn.ReviveAll();
        next.Run(0.2f);
        Assert.False(again.IsDead);
        Assert.Equal(17f, Qc.Ammo(again, QuakeAmmo.Rockets));
        Assert.DoesNotContain(QuakeWeaponId.Railgun, again.Smb().Owned);
        Assert.Contains(QuakeWeaponId.RocketLauncher, again.Smb().Owned);
    }

    [Theory]
    [InlineData("start", "start", true, "1")] // an episode begins
    [InlineData("e1m2", "e1m3", true, "1")] // packed for another map
    [InlineData("e1m2", "e1m2", true, "0")] // switched off
    [InlineData("e1m2", "e1m2", false, "1")] // died before the exit
    public void Some_arrive_with_nothing(string leftFor, string arrivedAt, bool alive, string carry)
    {
        QuakeGametypesModule first = new();
        using (QuakeTestMap map = Start(first, "e1m1"))
        {
            Player player = map.Join().Player;
            Equip(player);
            if (!alive) ModeFixture.Kill(player, player);
            map.Game.RequestLevel(leftFor);
        }
        QuakeGametypesModule second = new();
        using QuakeTestMap next = Start(second, arrivedAt, more: x => x.Cvars["sv_quake_carry_inventory"] = carry);
        Assert.DoesNotContain(QuakeWeaponId.RocketLauncher, next.Join().Player.Smb().Owned);
    }

    [Fact]
    public void The_inventory_survives_in_a_file()
    {
        string folder = Directory.CreateTempSubdirectory("smb-carry").FullName;
        try
        {
            QuakeGametypesModule m = new();
            using QuakeTestMap map = Start(m, "e1m1");
            Player player = map.Join().Player;
            Equip(player);
            new QuakeInventoryCarryover().Save(folder, "e1m2", [player]);
            QuakeInventoryCarryover.Discard(); // the mod is loaded anew
            QuakeWeaponRegistry.Clear(player);
            QuakeInventoryCarryover loaded = new();
            loaded.Load(folder, "e1m2", allowed: true);
            Assert.True(loaded.Equip(player));
            Assert.Contains(QuakeWeaponId.RocketLauncher, player.Smb().Owned);
            Assert.Equal(17f, Qc.Ammo(player, QuakeAmmo.Rockets));
            Assert.Empty(Directory.GetFiles(folder));

            File.WriteAllText(Path.Combine(folder, "smb-quake-inventory.json"), "{ broken");
            QuakeInventoryCarryover damaged = new();
            damaged.Load(folder, "e1m2", allowed: true);
            Assert.False(damaged.Equip(player));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void Runes_belong_to_the_team_on_the_next_map_too()
    {
        // The runes themselves are the core's; the module must not lose them.
        QuakeGametypesModule first = new();
        using (QuakeTestMap map = Start(first, "e1m7"))
        {
            QuakePlayerState state = map.Join().State;
            state.Runes = QuakeRunes.Episode1;
            map.Run(0.1f);
            Assert.Equal(QuakeRunes.Episode1, state.Runes);
            map.Game.RequestLevel("start");
        }
        QuakeGametypesModule second = new();
        using QuakeTestMap next = Start(second, "start");
        QuakePlayerState after = next.Join().State;
        next.Run(0.1f);
        Assert.Equal(next.World.CarriedRunes, after.Runes);
    }

    [Theory]
    [InlineData("1", true)]
    [InlineData("0", false)]
    public void Keys_belong_to_everybody_unless_switched_off(string setting, bool shared)
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m, "e1m2", more: x => x.Cvars["sv_quake_globalkeys"] = setting);
        Player a = map.Join().Player;
        map.Place(a, new Vector3(-300f, 0f, 32f));
        Player b = map.Join("luigi").Player;
        map.Place(b, new Vector3(300f, 0f, 32f));
        map.Run(0.2f);
        a.Smb().Keys |= Silver;
        map.Run(0.2f);
        Assert.Equal(shared, (b.Smb().Keys & Silver) != 0);
        Assert.Equal(shared, m.Keys.Enabled);
        if (!shared) return;
        Assert.Equal(1, m.Keys.Count(Silver));
        m.Keys.Give(Silver);
        b.Smb().Keys &= ~Silver; // spent at a door
        map.Run(0.2f);
        Assert.Equal(1, m.Keys.Count(Silver));
        Assert.True((a.Smb().Keys & b.Smb().Keys & Silver) != 0);
        a.Smb().Keys &= ~Silver;
        map.Run(0.2f);
        Assert.Equal(0, (a.Smb().Keys | b.Smb().Keys) & Silver);
    }

    [Fact]
    public void A_second_key_like_the_first_can_be_taken()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m, "e1m2", more: x => x.Add("item_key1", new Vector3(600f, 0f, 30f)).Add("item_key1", new Vector3(900f, 0f, 30f)));
        Player player = map.Join().Player;
        map.Run(1f);
        map.Place(player, new Vector3(600f, 0f, 32f));
        map.Run(0.3f);
        Assert.Equal(1, m.Keys.Count(Silver));
        map.Place(player, new Vector3(900f, 0f, 32f));
        map.Run(0.3f);
        Assert.Equal(2, m.Keys.Count(Silver));
    }

    [Fact]
    public void Alone_a_death_starts_the_map_over()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m, "e1m3", coop: false);
        Player player = map.Join().Player;
        List<string> levels = [];
        map.Game.LevelChangeRequested += levels.Add;
        Assert.Equal(QuakeGametypeId.SinglePlayer, m.Gametype);
        ModeFixture.Kill(player, player);
        map.Run(3f);
        Assert.True(player.IsDead);
        Assert.Empty(levels);
        map.Inputs[player].ButtonAttack1 = true;
        map.Run(0.2f);
        Assert.Equal(["e1m3"], levels);
    }

    [Fact]
    public void Leaving_a_map_sums_it_up()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = Start(m, "e1m1");
        map.Join();
        List<string> said = [];
        map.Game.Announced += said.Add;
        map.Game.SecretsTotal = 3;
        map.Game.SecretsFound = 2;
        map.Game.RequestLevel("e1m2");
        Assert.Contains(said, static s => s.Contains("secrets 2/3", StringComparison.Ordinal));
    }

    [Fact]
    public void Instagib_is_deathmatch_on_the_hardest_skill()
    {
        QuakeGametypesModule m = new();
        using QuakeTestMap map = ModeFixture.Start(m, x =>
        {
            x.Cvars["deathmatch"] = "1";
            x.Cvars["g_quake_skill"] = "3";
        });
        Player player = map.Join().Player;
        Assert.Equal(QuakeGametypeId.Instagib, m.Gametype);
        Assert.Equal(QuakeWeaponId.Railgun, player.Smb().Selected);
        Assert.Equal(100f, Qc.Ammo(player, QuakeAmmo.Cells));
    }
}
