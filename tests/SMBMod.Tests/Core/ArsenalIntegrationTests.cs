using SMBMod.Server.Core;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using VortexArena.Common.Gameplay;
using Xunit;
using Catalog = SMBMod.Shared.Catalogs;
using Effect = SMBMod.Shared.Catalogs.QuakeStatusEffectId;

namespace SMBMod.Tests.Core;

[Collection("GlobalState")]
public sealed class ArsenalIntegrationTests
{
    [Fact]
    public void InventoryAndEffectsHaveOneOwnerAcrossTheServerAndHud()
    {
        using var map = new QuakeTestMap(m => m.Entities[0].Fields["message"] = "Castle");
        var (player, state, _) = map.Join();
        Assert.True(state.HasWeapon(QuakeWeapon.Shotgun));
        Assert.Equal(25, state.GetAmmo(QuakeAmmo.Shells));
        state.SetAmmo(QuakeAmmo.Plasma, 9);
        Assert.Equal(9, Qc.Ammo(player, Catalog.QuakeAmmo.Plasma));
        Qc.SetAmmo(player, Catalog.QuakeAmmo.MultiRockets, 18);
        player.Smb().Mana = 55;
        player.Smb().Armor = Catalog.QuakeArmor.Yellow;
        player.ArmorValue = 125;
        player.Smb().Keys = (int)QuakeItems.KeyGold;
        state.GiveWeapon(QuakeWeapon.GameBoy);
        Assert.True(QuakeWeaponRegistry.Select(player, Catalog.QuakeWeaponId.Gameboy, true));
        state.GivePowerup(QuakePowerups.Quad, QuakeTestMap.Now, 15);
        Assert.True(StatusEffectManager.IsActive(player, Effect.Quad));
        StatusEffectManager.Apply(player, Effect.Antigrav, 20);
        StatusEffectManager.Apply(player, Effect.JesterSpeed, 20);
        StatusEffectManager.Apply(player, Effect.Slowness, 20);
        StatusEffectManager.Apply(player, Effect.JesterJumpBoost, 20);
        Assert.True(state.HasStatus("slowness", QuakeTestMap.Now));
        var modifiers = GameHooks.FirePlayerPhysicsModify(player, 0.016f, false);
        Assert.Equal(0.375f, modifiers.MaxSpeedMultiplier);
        Assert.Equal(0.25f, modifiers.GravityMultiplier);
        StatusEffectsMessage effects = new();
        Assert.True(effects.TryRead(StatusEffectManager.Serialize(player)));
        Assert.True(effects.TimeLeft[(int)StatusEffect.JesterJumpBoost] > 0);
        Assert.True(effects.TimeLeft[(int)StatusEffect.JesterSpeed] > 0);

        var snapshot = QuakeHud.Build(map.Game, state, QuakeTestMap.Now);
        byte[] buffer = new byte[SmbHudSnapshot.MaxSize];
        HudSnapshotMessage hud = new();
        Assert.True(hud.TryRead(buffer[..snapshot.Write(buffer)]));
        Assert.Equal("Castle", hud.MapTitle.ToString());
        Assert.Equal((125, ArmorKind.Yellow, 55, 2), (hud.ArmorValue, hud.Armor, hud.Mana, hud.Keys));
        Assert.Equal((9, 18), (hud.Core.Plasma, hud.Core.MultiRockets));
        Assert.Equal((byte)QuakeWeapon.GameBoy, hud.Core.ActiveWeapon);
        Assert.Equal(QuakePowerups.Quad | QuakePowerups.AntiGrav, hud.Core.Powerups);
    }
}
