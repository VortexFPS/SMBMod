using System.Numerics;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;

namespace SMBMod.Server.Items;

/// <summary>What players and monsters leave behind when they die (<c>DropBackpack</c>).</summary>
public static class Backpack
{
    /// <summary>Seconds until an abandoned backpack or thrown weapon disappears.</summary>
    public const float Life = 360f;

    private const int EfFullbright = 512;

    private static readonly QuakeAmmo[] Kinds =
        [QuakeAmmo.Shells, QuakeAmmo.Nails, QuakeAmmo.Rockets, QuakeAmmo.Cells, QuakeAmmo.LavaNails, QuakeAmmo.MultiRockets, QuakeAmmo.Plasma, QuakeAmmo.Drills];

    /// <summary>
    /// Leaves a backpack with everything the owner carried: all their weapons except a champion's own, and their ammunition,
    /// with at least a few shots for the weapon that was in hand. Call it before the owner's inventory is cleared. Null when
    /// there is nothing to leave, or the mode has no backpacks.
    /// </summary>
    public static Entity? Drop(Entity owner)
    {
        SmbState s = owner.Smb();
        if (SmbRules.Slide || SmbRules.Horde || SmbRules.Dodgeball || s.Charmer is not null) return null;
        List<QuakeWeaponId> weapons = [.. s.Owned.Where(Leaves).Order()];
        if (weapons.Count == 0 && !Kinds.Any(kind => Qc.Ammo(owner, kind) > 0f)) return null;

        bool player = Qc.IsPlayer(owner);
        // A monster with a single weapon drops that weapon, not a bag.
        QuakeWeaponId only = !player && weapons.Where(id => !QuakeWeapons.Get(id).Has(QuakeWeaponFlags.Rogue) && id != QuakeWeaponId.Ball).ToArray() is [var single]
            ? single : QuakeWeaponId.None;
        QuakeWeaponId held = Leaves(s.Selected) ? s.Selected : Leaves(s.LastSelected) ? s.LastSelected : only;
        if (held != QuakeWeaponId.None && !weapons.Contains(held)) held = only;

        QuakeItem item = QuakeItemManager.PlaceBackpack(owner, owner.Origin - new Vector3(0f, 0f, 24f), pack =>
        {
            pack.Weapon = held;
            pack.Weapons.UnionWith(weapons);
            foreach (QuakeAmmo kind in Kinds)
                if (Qc.Ammo(owner, kind) is > 0f and var amount) pack.Ammo[kind] = amount;
            if (held == QuakeWeaponId.None) return;
            QuakeWeaponDef def = QuakeWeapons.Get(held);
            float least = def.Ammo switch
            {
                QuakeAmmo.None => 0f,
                QuakeAmmo.Shells or QuakeAmmo.Rockets => 5f,
                QuakeAmmo.Nails => 20f,
                QuakeAmmo.Cells => 15f,
                _ => def.PickupAmmo,
            };
            if (least > 0f) pack.Ammo[def.Ammo] = MathF.Max(least, pack.Ammo.GetValueOrDefault(def.Ammo));
        }, only == QuakeWeaponId.None ? "" : QuakeWeapons.Get(only).WorldModel);

        Entity e = item.Edict;
        if (SmbRules.InstanceBackpacks && SmbRules.Deathmatch == 0 && player) item.ReservedFor = owner;
        e.Velocity = new Vector3(Qc.Crandom() * 100f, Qc.Crandom() * 100f, 300f);
        e.Effects |= EfFullbright;
        Qc.RemoveAfter(e, Life);
        return e;
    }

    /// <summary>Champions keep their signature weapon, and the fists belong to the Berserk powerup.</summary>
    private static bool Leaves(QuakeWeaponId id)
        => id is not (QuakeWeaponId.None or QuakeWeaponId.BerserkerFists) && !QuakeWeapons.Get(id).Has(QuakeWeaponFlags.Champion);
}
