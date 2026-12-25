using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Items;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Gameplay.Waypoints;
using VortexArena.Common.Math;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;
using Catalog = SMBMod.Shared.Catalogs;

namespace SMBMod.Server.Shop;

/// <summary>
/// The impulse numbers of server/impulse.qc and common/impulses beyond the weapon keys 1 to 13 and 17, which the weapon
/// module answers: weapon switching by group, strength and number, the spellbook's other summons, waypoints, and cheats.
/// </summary>
public sealed class QuakeImpulses(QuakeGame game)
{
    public const int GroupZero = 14, PreviousByPriority = 16, NextByPriority = 15, NextByGroup = 18, PreviousByGroup = 19, Reload = 20,
        PriorityPrevious = 50, PriorityBest = 60, PriorityNext = 70, AllWeapons = 99, DualWeapons = 100, Quad = 101, SharpShooter = 102,
        FirstWeapon = 105, LastWeapon = 200;
    private const float CheatTime = 666f;

    /// <summary>Handles an impulse; false when the number means nothing here.</summary>
    public bool Handle(Player player, int impulse)
    {
        if (player.IsObserver) return false;
        if (impulse is >= 30 and <= 48) return Waypoint(player, impulse);
        if (impulse is >= AllWeapons and <= SharpShooter) return Cheat(player, impulse);
        if (!Qc.IsAlive(player) || player.Smb().Owned.Count == 0) return false;
        switch (impulse)
        {
            case GroupZero: QuakeWeaponRegistry.SelectImpulse(player, 0); return true;
            case NextByGroup: QuakeWeaponRegistry.Cycle(player, 1); return true;
            case PreviousByGroup: QuakeWeaponRegistry.Cycle(player, -1); return true;
            // The ten priority lists live in client settings a server mod cannot see, so all of them go by strength.
            case NextByPriority or >= PriorityNext and < PriorityNext + 10: QuakeWeaponRegistry.CycleByStrength(player, 1); return true;
            case PreviousByPriority or >= PriorityPrevious and < PriorityPrevious + 10: QuakeWeaponRegistry.CycleByStrength(player, -1); return true;
            case >= PriorityBest and < PriorityBest + 10: QuakeWeaponRegistry.SwitchToBest(player); return true;
            case Reload when player.Smb().Selected == QuakeWeaponId.Spellbook:
                player.Smb().SpellAlternate = !player.Smb().SpellAlternate;
                return true;
            case >= FirstWeapon and <= LastWeapon: return QuakeWeaponRegistry.Select(player, (QuakeWeaponId)(impulse - FirstWeapon + 1));
            default: return false;
        }
    }

    // ---- cheats -------------------------------------------------------------------------------------------------------

    private static bool Cheat(Player player, int impulse)
    {
        if (Api.Cvars.GetFloat("sv_cheats") == 0f || !Qc.IsAlive(player)) return false;
        SmbState s = player.Smb();
        string sound = "weapons/pkup.wav";
        switch (impulse)
        {
            case AllWeapons:
                if (SmbRules.Dodgeball) return false;
                foreach (QuakeWeaponBase weapon in QuakeWeaponRegistry.All)
                    if (!weapon.Def.Has(QuakeWeaponFlags.Champion) && weapon.Id is not (QuakeWeaponId.Ball or QuakeWeaponId.BerserkerFists))
                        QuakeWeaponRegistry.Give(player, weapon.Id, ammo: false);
                foreach ((Catalog.QuakeAmmo kind, float amount) in ((Catalog.QuakeAmmo, float)[])
                    [(Catalog.QuakeAmmo.Rockets, 100f), (Catalog.QuakeAmmo.Nails, 200f), (Catalog.QuakeAmmo.Shells, 100f), (Catalog.QuakeAmmo.Cells, 200f),
                     (Catalog.QuakeAmmo.LavaNails, 200f), (Catalog.QuakeAmmo.MultiRockets, 100f), (Catalog.QuakeAmmo.Plasma, 100f), (Catalog.QuakeAmmo.Drills, 100f)])
                    Qc.GiveAmmo(player, kind, amount);
                QuakeItemManager.SetArmor(player, Catalog.QuakeArmor.Red, 200f);
                QuakeWeaponRegistry.SwitchToBest(player);
                break;
            case DualWeapons:
                foreach (QuakeWeaponBase weapon in QuakeWeaponRegistry.All)
                    if (!weapon.Def.Has(QuakeWeaponFlags.NoDual)) s.Dual.Add(weapon.Id);
                break;
            case Quad:
                StatusEffectManager.Apply(player, QuakeStatusEffectId.Quad, CheatTime);
                sound = "items/damage.wav";
                break;
            default:
                StatusEffectManager.Apply(player, QuakeStatusEffectId.SharpShooter, CheatTime);
                sound = "items/sharp.wav";
                break;
        }
        Qc.Sound(player, SoundChannel.WeaponAuto, sound);
        return true;
    }

    // ---- waypoints ----------------------------------------------------------------------------------------------------

    private bool Waypoint(Player player, int impulse)
    {
        switch (impulse)
        {
            case 30: return Place(player, "Waypoint", player.Origin, "personal waypoint spawned at location");
            case 31: return Place(player, "Waypoint", Crosshair(player, false), "personal waypoint spawned at crosshair");
            case 32: return Place(player, "Waypoint", player.DeathOrigin, "personal waypoint spawned at death location");
            case 33:
                if (!game.Coop || !Qc.IsAlive(player)) return true;
                WaypointDef help = WaypointRegistry.Get("Helpme");
                WaypointSprites.Ping(WaypointSprites.Attach("Helpme", player, true, 0, help.Color, help.RadarIcon));
                game.CenterPrint(player, "HELP ME attached");
                return true;
            case 34: return Place(player, "Here", player.Origin, "HERE spawned at location");
            case 35: return Place(player, "Here", Crosshair(player, true), "HERE spawned at crosshair");
            case 36: return Place(player, "Here", player.DeathOrigin, "HERE spawned at death location");
            case 37: return Place(player, "Danger", player.Origin, "DANGER spawned at location");
            case 38: return Place(player, "Danger", Crosshair(player, false), "DANGER spawned at crosshair");
            case 39: return Place(player, "Danger", player.DeathOrigin, "DANGER spawned at death location");
            case 47:
                WaypointSprites.ClearPersonal(player);
                game.CenterPrint(player, "personal waypoint cleared");
                return true;
            case 48:
                WaypointSprites.ClearOwned(player);
                game.CenterPrint(player, "all waypoints cleared");
                return true;
            default: return false;
        }
    }

    private bool Place(Player player, string sprite, Vector3 where, string message)
    {
        // Nobody died there yet.
        if (where == Vector3.Zero) return true;
        WaypointDef def = WaypointRegistry.Get(sprite);
        WaypointSprites.Ping(sprite == "Waypoint"
            ? WaypointSprites.DeployPersonal(sprite, player, where, def.RadarIcon)
            : WaypointSprites.DeployFixed(sprite, false, player, where, 0, def.Color, def.RadarIcon));
        game.CenterPrint(player, message);
        return true;
    }

    private static Vector3 Crosshair(Player player, bool items)
    {
        QMath.AngleVectors(player.ViewAngles, out Vector3 forward, out _, out _);
        Vector3 eyes = player.Origin + player.ViewOfs;
        return Qc.Trace(eyes, eyes + forward * 65535f, player, items ? MoveFilter.NormalWithVisibleTriggers : MoveFilter.Normal).EndPos;
    }
}
