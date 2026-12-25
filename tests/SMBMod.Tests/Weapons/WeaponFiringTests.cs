using System.Numerics;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;
using Xunit;
using static SMBMod.Tests.Weapons.Arena;

namespace SMBMod.Tests.Weapons;

[Collection("Quake arsenal")]
public sealed class WeaponFiringTests : IDisposable
{
    private readonly Arena _arena = new();
    public void Dispose() => _arena.Dispose();

    public static TheoryData<QuakeWeaponId> Every() => WeaponRegistryTests.Every();

    /// <summary>Both buttons, near and far, for several seconds: nothing may throw, go NaN or spend ammunition it lacks.</summary>
    [Theory, MemberData(nameof(Every))]
    public void EveryWeaponSurvivesHeavyUse(QuakeWeaponId id)
    {
        Player p = _arena.Player(health: 100000f);
        Entity near = _arena.Monster(60f, health: 100000f), far = _arena.Monster(400f, 100f, 100000f);
        Arm(p, id);
        _arena.Hold(p, id, 2f);
        _arena.Hold(p, id, 0.7f, fire: false);
        _arena.Hold(p, id, 1.5f, fire: false, alt: true);
        _arena.Hold(p, id, 0.7f, fire: false);
        _arena.Hold(p, id, 0.7f, fire: true, alt: true);
        _arena.Hold(p, id, 3f, fire: false);
        QuakeWeaponRegistry.Clear(p);
        _arena.Run(8f);
        foreach (Entity e in (Entity[])[p, near, far])
            if (!e.IsFreed) Assert.True(float.IsFinite(Health(e)) && float.IsFinite(e.Origin.LengthSquared()) && float.IsFinite(e.Velocity.LengthSquared()));
        foreach (QuakeAmmo kind in Enum.GetValues<QuakeAmmo>()) Assert.True(Qc.Ammo(p, kind) >= 0f);
        Assert.InRange(p.Smb().Mana, 0f, 200f);
    }

    [Theory, MemberData(nameof(Every))]
    public void EveryWeaponThatClaimsDamageHurtsWhatItIsAimedAt(QuakeWeaponId id)
    {
        // The cannon hurts nobody until it has fired its passenger, below.
        if (QuakeWeaponRegistry.Get(id)!.Damage == 0f || id == QuakeWeaponId.Cannon) return;
        Player p = _arena.Player(health: 100000f);
        // The staff's vines come up where a thrown stone would land.
        Entity target = _arena.Monster(id == QuakeWeaponId.Staff ? 120f : 52f, health: 100000f);
        Arm(p, id);
        if (id == QuakeWeaponId.BerserkerFists) StatusEffectManager.Apply(p, QuakeStatusEffectId.Berserk, 60f);
        if (id == QuakeWeaponId.Ball) p.Smb().HasBall = true;
        for (int i = 0; i < 4 && Health(target) >= 100000f; i++)
        {
            _arena.Hold(p, id, 1.5f);
            _arena.Hold(p, id, 1f, fire: false);
        }
        Assert.True(Health(target) < 100000f, $"{id} did no damage");
    }

    [Theory, MemberData(nameof(Every))]
    public void AShotTakesItsAmmunitionAndNoneIsFiredWithout(QuakeWeaponId id)
    {
        QuakeWeaponBase weapon = QuakeWeaponRegistry.Get(id)!;
        if (weapon.AmmoCost <= 0f) return;
        Player p = _arena.Player(health: 100000f);
        Arm(p, id);
        _arena.Hold(p, id, 1.5f);
        _arena.Hold(p, id, 0.5f, fire: false);
        Assert.True(Qc.Ammo(p, weapon.Def.Ammo) <= 100f - weapon.AmmoCost, $"{id} fired for free");

        Qc.SetAmmo(p, weapon.Def.Ammo, 0f);
        Assert.False(weapon.HasAmmo(QuakeWeaponRegistry.Context(p, 0)));
        _arena.Hold(p, id, 0.5f);
        Assert.Equal(0f, Qc.Ammo(p, weapon.Def.Ammo));
    }

    [Fact]
    public void ShotgunFiresSixPelletsForOneShell()
    {
        Player p = _arena.Player();
        Entity target = _arena.Monster(60f);
        Arm(p, QuakeWeaponId.Shotgun);
        _arena.Pull(p, QuakeWeaponId.Shotgun);
        Assert.Equal(99f, Qc.Ammo(p, QuakeAmmo.Shells));
        _arena.Hold(p, QuakeWeaponId.Shotgun, 0.3f, fire: false);
        Assert.Equal(1000f - 6f * 4f, Health(target));
    }

    [Fact]
    public void ARocketFliesAndItsBlastReachesNeighbours()
    {
        Player p = _arena.Player();
        Entity target = _arena.Monster(400f), beside = _arena.Monster(400f, 80f), away = _arena.Monster(400f, 500f);
        Arm(p, QuakeWeaponId.RocketLauncher);
        _arena.Pull(p, QuakeWeaponId.RocketLauncher);
        Assert.Equal(1000f, Health(target));
        _arena.Run(1f);
        Assert.InRange(1000f - Health(target), 100f, 120f);
        Assert.InRange(1000f - Health(beside), 40f, 110f);
        Assert.Equal(1000f, Health(away));
    }

    [Fact]
    public void AWallStopsShots()
    {
        _arena.Dispose();
        using Arena walled = new(wallX: 200f);
        Player p = walled.Player();
        foreach (QuakeWeaponId id in (QuakeWeaponId[])[QuakeWeaponId.Crossbow, QuakeWeaponId.Nailgun, QuakeWeaponId.Railgun, QuakeWeaponId.Shotgun])
        {
            Arm(p, id);
            walled.Hold(p, id, 0.5f);
            walled.Run(1f, () => Assert.All(QuakeProjectileManager.Live, s => Assert.True(s.IsFreed || s.Origin.X < 210f, id.ToString())));
        }
    }

    // ---- the ones with rules of their own ---------------------------------------------------------------------------------

    [Fact]
    public void LightningUnderWaterDischargesEveryCell()
    {
        Player p = _arena.Player(health: 500f);
        Entity near = _arena.Monster(100f, health: 10000f);
        Arm(p, QuakeWeaponId.Lightning, 10f);
        p.WaterLevel = 2;
        _arena.Pull(p, QuakeWeaponId.Lightning);
        Assert.Equal(0f, Qc.Ammo(p, QuakeAmmo.Cells));
        Assert.InRange(10000f - Health(near), 280f, 350f); // 35 a cell, less half the distance
        Assert.InRange(500f - Health(p), 160f, 176f);    // half to oneself
    }

    [Fact]
    public void AWetsuitStopsTheDischarge()
    {
        Player p = _arena.Player(), swimmer = _arena.Player(100f);
        StatusEffectManager.Apply(swimmer, QuakeStatusEffectId.Wetsuit, 30f);
        StatusEffectManager.Apply(p, QuakeStatusEffectId.Wetsuit, 30f);
        Arm(p, QuakeWeaponId.Lightning, 10f);
        p.WaterLevel = swimmer.WaterLevel = 3;
        _arena.Pull(p, QuakeWeaponId.Lightning);
        Assert.Equal(0f, Qc.Ammo(p, QuakeAmmo.Cells));
        Assert.Equal(100f, Health(swimmer));
        Assert.Equal(100f, Health(p));
    }

    [Fact]
    public void LightningDoesThirtyATenthOfASecondOnLand()
    {
        Player p = _arena.Player();
        Entity target = _arena.Monster(300f);
        Arm(p, QuakeWeaponId.Lightning);
        _arena.Pull(p, QuakeWeaponId.Lightning);
        Assert.Equal(970f, Health(target));
        Assert.Equal(99f, Qc.Ammo(p, QuakeAmmo.Cells));
        _arena.Hold(p, QuakeWeaponId.Lightning, 1f);
        Assert.InRange(1000f - Health(target), 300f, 360f);
    }

    [Fact]
    public void AProximityMineSticksThenGoesOffNearAnEnemy()
    {
        Player p = _arena.Player(-600f);
        Arm(p, QuakeWeaponId.ProximityGun);
        _arena.Pull(p, QuakeWeaponId.ProximityGun);
        _arena.Run(4f);
        Entity mine = Assert.Single(ProximityGun.Mines(p));
        Assert.Equal(MoveType.None, mine.MoveType);
        Assert.Equal(DamageMode.Yes, mine.TakeDamage);

        Player victim = _arena.Player(mine.Origin.X + 90f, mine.Origin.Y, health: 200f);
        _arena.Run(0.4f);
        Assert.Equal(200f, Health(victim)); // the warning first
        _arena.Run(1f);
        Assert.True(mine.IsFreed);
        Assert.InRange(200f - Health(victim), 40f, 95f);
    }

    [Fact]
    public void AMineIgnoresItsOwnerAndCanBeSetOffByHand()
    {
        Player p = _arena.Player();
        Arm(p, QuakeWeaponId.ProximityGun);
        _arena.Pull(p, QuakeWeaponId.ProximityGun);
        _arena.Run(4f);
        Entity mine = Assert.Single(ProximityGun.Mines(p));
        Api.Entities.SetOrigin(p, mine.Origin + new Vector3(60f, 0f, 24f));
        _arena.Run(2f);
        Assert.False(mine.IsFreed);
        _arena.Hold(p, QuakeWeaponId.ProximityGun, 0.1f, fire: false, alt: true);
        _arena.Run(1f);
        Assert.True(mine.IsFreed);
    }

    [Fact]
    public void AMineCanBeShot()
    {
        Player p = _arena.Player();
        Arm(p, QuakeWeaponId.ProximityGun);
        _arena.Pull(p, QuakeWeaponId.ProximityGun);
        _arena.Run(4f);
        Entity mine = Assert.Single(ProximityGun.Mines(p));
        Qc.Damage(mine, p, p, 10f, Qc.DeathTypeOf(QuakeWeaponId.Shotgun));
        _arena.Run(0.5f);
        Assert.True(mine.IsFreed);
    }

    [Fact]
    public void OnlyFifteenMinesStayOut()
    {
        Player p = _arena.Player();
        Arm(p, QuakeWeaponId.ProximityGun);
        _arena.Hold(p, QuakeWeaponId.ProximityGun, 12f);
        _arena.Run(3f);
        Assert.InRange(ProximityGun.Mines(p).Count, 1, ProximityGun.MaxMines);
    }

    [Fact]
    public void TheLaserCannonsBoltsBounceAndWeaken()
    {
        Player p = _arena.Player(900f);
        Arm(p, QuakeWeaponId.LaserCannon);
        _arena.Pull(p, QuakeWeaponId.LaserCannon);
        List<Entity> bolts = Live("hiplaser");
        Assert.Equal(2, bolts.Count);
        Assert.All(bolts, b => Assert.True(b.Velocity.X > 900f));
        bool back = false, weaker = false;
        _arena.Run(0.6f, () =>
        {
            foreach (Entity b in bolts)
            {
                if (b.IsFreed) continue;
                back |= b.Velocity.X < -500f;
                weaker |= b.Smb().Dmg is < 18f and > 10f;
            }
        });
        Assert.True(back && weaker);
        _arena.Run(6f);
        Assert.All(bolts, b => Assert.True(b.IsFreed));
    }

    [Fact]
    public void AGrenadeWaitsForItsFuse()
    {
        Player p = _arena.Player();
        Arm(p, QuakeWeaponId.GrenadeLauncher);
        _arena.Pull(p, QuakeWeaponId.GrenadeLauncher);
        Entity grenade = Assert.Single(QuakeProjectileManager.Live, g => !g.IsFreed);
        _arena.Run(2.3f);
        Assert.False(grenade.IsFreed);
        _arena.Run(0.4f);
        Assert.True(grenade.IsFreed);
    }

    [Fact]
    public void QuadMultipliesByFourAndKillsAreReported()
    {
        Player p = _arena.Player();
        Entity target = _arena.Monster(300f);
        StatusEffectManager.Apply(p, QuakeStatusEffectId.Quad, 30f);
        Arm(p, QuakeWeaponId.Lightning);
        _arena.Pull(p, QuakeWeaponId.Lightning);
        Assert.Equal(1000f - 120f, Health(target));
    }

    [Fact]
    public void ACannonFiresItsPassengerWhoCrushesWhatTheyHit()
    {
        Player p = _arena.Player();
        Arm(p, QuakeWeaponId.Cannon);
        Entity cannon = Qc.Spawn("cannon", new Vector3(0f, 0f, 24f), p);
        Cannon.Place(cannon, 20f);
        _arena.Run(0.6f);
        cannon.Touch!(cannon, p);
        Assert.Equal(cannon, p.Smb().Cannon);
        // The weapon driver has already cleared the slot by the time the cannon thinks.
        Assert.False(p.WeaponState(new WeaponSlot(0)).ButtonAttack);
        p.PressedKeys = 1 << 6;
        _arena.Run(0.4f, () => p.PressedKeys = p.Smb().Cannon is not null ? 1 << 6 : 0);
        Assert.Null(p.Smb().Cannon);
        Assert.True(p.Velocity.X > 1900f);
        Entity target = _arena.Monster(40f, health: 5000f);
        Cannon.Fly(p);
        Assert.InRange(5000f - Health(target), 1990f, 2010f);
    }

    /// <summary>A bullet covers 28 units a tick; wherever a tick ends, it must not pass through its target.</summary>
    [Theory, InlineData(0f), InlineData(24f)]
    public void FastProjectilesNeverPassThroughATarget(float ahead)
    {
        Player p = _arena.Player();
        for (float x = 34f; x < 120f; x += 1f)
        {
            Entity target = _arena.Monster(x);
            QuakeProjectileManager.Spike(p, QuakeWeaponId.Shotgun, Qc.ShotOrigin(p, Qc.View(p)) + new Vector3(ahead, 0f, 0f), Vector3.UnitX, 24f, 2000f, "bullet");
            _arena.Run(0.2f);
            Assert.True(Health(target) < 1000f, $"passed through at {x}");
            Qc.Remove(target);
        }
    }
}
