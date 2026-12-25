using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using Xunit;

namespace SMBMod.Tests.Weapons;

[Collection("Quake arsenal")]
public sealed class WeaponRegistryTests : IDisposable
{
    private readonly Arena _arena = new();
    public void Dispose() => _arena.Dispose();

    public static TheoryData<QuakeWeaponId> Every() => [.. Enum.GetValues<QuakeWeaponId>().Where(id => id != QuakeWeaponId.None)];

    [Fact]
    public void EveryWeaponOfTheCatalogHasOneImplementation()
    {
        Assert.Equal(95, QuakeWeapons.Count);
        Assert.Equal(QuakeWeapons.Count, QuakeWeaponRegistry.Count);
        Assert.Equal(QuakeWeaponRegistry.Count, QuakeWeaponRegistry.All.Select(w => w.NetName).Distinct().Count());
    }

    [Theory, MemberData(nameof(Every))]
    public void MetadataIsComplete(QuakeWeaponId id)
    {
        QuakeWeaponBase weapon = QuakeWeaponRegistry.Get(id)!;
        Assert.Equal(id, weapon.Id);
        Assert.NotEmpty(weapon.DisplayName);
        Assert.InRange(weapon.Impulse, 0, 9);
        Assert.StartsWith("progs/v_", weapon.Def.ViewModel);
        Assert.StartsWith("progs/g_", weapon.Def.WorldModel);
        Assert.True(weapon.Damage >= 0f && float.IsFinite(weapon.Damage));
        Assert.True(weapon.Refire > 0f);
        if (weapon.AmmoCost > 0f) Assert.NotEqual(QuakeAmmo.None, weapon.Def.Ammo);
        if (weapon.FireSound.Length != 0) Assert.EndsWith(".wav", weapon.FireSound);
        Assert.Equal(id, QuakeWeaponRegistry.FromHostName(QuakeWeaponRegistry.HostName(id)));
        Assert.Equal(id, QuakeWeaponRegistry.Find(weapon.Def.NetName)!.Id);
        Assert.Equal(id, Qc.WeaponOf(weapon.DeathType));
    }

    [Fact]
    public void WeaponsWithoutDamageAreOnlyTheKnownTools()
        => Assert.Equal(KnownHarmless.Order(), QuakeWeaponRegistry.All.Where(w => w.Damage == 0f).Select(w => w.Id).Order());

    internal static readonly QuakeWeaponId[] KnownHarmless =
    [
        QuakeWeaponId.Angelicstaff, QuakeWeaponId.GravityGun, QuakeWeaponId.Mushroom, QuakeWeaponId.Pogo,
        QuakeWeaponId.PortalGun, QuakeWeaponId.Shield, QuakeWeaponId.Squeaker, QuakeWeaponId.Taco,
    ];

    [Fact]
    public void TheHostStaysWithinItsSixtyFourWeapons()
    {
        Assert.True(GameRegistries.IsModAssemblyRegistered(typeof(QuakeWeaponRegistry).Assembly));
        Assert.True(Registry<Weapon>.Count <= GameRegistries.MaxWeapons, $"{Registry<Weapon>.Count} weapons");
        foreach (QuakeWeaponBase weapon in QuakeWeaponRegistry.All) Assert.NotNull(QuakeWeaponRegistry.HostWeapon(weapon.Id));
        Assert.DoesNotContain(QuakeWeaponRegistry.All, w => QuakeWeaponRegistry.IsPrimary(w.Id) && Registry<Weapon>.ByName(w.NetName) is null);
    }

    [Theory, MemberData(nameof(Every))]
    public void EveryWeaponCanBeGivenSelectedAndTaken(QuakeWeaponId id)
    {
        Player p = _arena.Player();
        QuakeWeaponRegistry.Give(p, QuakeWeaponId.Axe);
        QuakeWeaponRegistry.Select(p, QuakeWeaponId.Axe, true);
        QuakeWeaponRegistry.Give(p, id);
        Assert.True(QuakeWeaponRegistry.Has(p, id));
        Assert.True(p.OwnedWeaponSet.Has(QuakeWeaponRegistry.HostWeapon(id)!));
        QuakeWeaponRegistry.Select(p, id, true);
        Assert.Equal(id, p.Smb().Selected);
        QuakeWeaponRegistry.Take(p, id);
        Assert.False(QuakeWeaponRegistry.Has(p, id));
        Assert.Equal(id == QuakeWeaponId.Axe ? QuakeWeaponId.None : QuakeWeaponId.Axe, p.Smb().Selected);
    }

    [Theory, MemberData(nameof(Every))]
    public void EveryWeaponCanBeThrownAndPickedUpExceptSignatureWeapons(QuakeWeaponId id)
    {
        Player p = _arena.Player(), other = _arena.Player(500f);
        Arena.Arm(p, id);
        Entity? thrown = QuakeWeaponRegistry.Drop(p);
        if (id == QuakeWeaponId.BerserkerFists || QuakeWeapons.Get(id).Has(QuakeWeaponFlags.Champion))
        {
            Assert.Null(thrown);
            Assert.True(QuakeWeaponRegistry.Has(p, id));
            return;
        }
        Assert.NotNull(thrown);
        Assert.False(QuakeWeaponRegistry.Has(p, id));
        Assert.False(Server.Items.QuakeItemManager.Touched(thrown, p)); // not straight back into the same hands
        Assert.True(Server.Items.QuakeItemManager.Touched(thrown, other));
        Assert.True(QuakeWeaponRegistry.Has(other, id));
        if (QuakeWeapons.Get(id).Ammo is var kind and not QuakeAmmo.None) Assert.Equal(0f, Qc.Ammo(other, kind));
    }

    [Fact]
    public void NumberKeysCycleAndLastWeapon()
    {
        Player p = _arena.Player();
        foreach (QuakeWeaponId id in (QuakeWeaponId[])[QuakeWeaponId.Axe, QuakeWeaponId.Shotgun, QuakeWeaponId.RocketLauncher]) Arena.Arm(p, id);
        Assert.True(QuakeWeaponRegistry.SelectImpulse(p, QuakeWeapons.Get(QuakeWeaponId.Shotgun).Impulse));
        Assert.Equal(QuakeWeaponId.Shotgun, p.Smb().Selected);
        QuakeWeaponRegistry.SwitchToLast(p);
        Assert.Equal(QuakeWeaponId.RocketLauncher, p.Smb().Selected);
        HashSet<QuakeWeaponId> seen = [];
        for (int i = 0; i < 3; i++)
        {
            QuakeWeaponRegistry.Cycle(p, 1);
            seen.Add(p.Smb().Selected);
        }
        Assert.Equal(3, seen.Count);
    }

    [Fact]
    public void ASecondCopyBecomesAPairOnlyWhereAllowed()
    {
        Player p = _arena.Player();
        QuakeWeaponRegistry.Give(p, QuakeWeaponId.Nailgun);
        Assert.False(QuakeWeaponRegistry.Give(p, QuakeWeaponId.Nailgun));
        Assert.True(QuakeWeaponRegistry.Give(p, QuakeWeaponId.Nailgun, allowPair: true));
        QuakeWeaponRegistry.Select(p, QuakeWeaponId.Nailgun, true);
        Assert.True(QuakeWeaponRegistry.DualWielding(p));
        QuakeWeaponRegistry.Drop(p);
        Assert.False(QuakeWeaponRegistry.DualWielding(p));
        Assert.True(QuakeWeaponRegistry.Has(p, QuakeWeaponId.Nailgun));
    }
}
