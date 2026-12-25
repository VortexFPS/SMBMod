using SMBMod.Server.StatusEffects;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;

namespace SMBMod.Server.Weapons;

/// <summary>
/// Every weapon of the modpack, who owns what, and which one is in hand.
///
/// Vortex Arena's network format has room for 64 weapons including its own, and the modpack has 95. The everyday weapons
/// carry <c>[Weapon]</c> and are ordinary host weapons. All the others share one host weapon,
/// <see cref="ExtendedWeapon"/>, which stands for whichever of them the player selected. Code that uses this class never has
/// to know which kind a weapon is.
/// </summary>
public static class QuakeWeaponRegistry
{
    private const string Prefix = "quake_";

    private static readonly QuakeWeaponBase?[] ById = Build();

    public static IEnumerable<QuakeWeaponBase> All => ById.OfType<QuakeWeaponBase>();
    public static int Count => All.Count();

    public static QuakeWeaponBase? Get(QuakeWeaponId id) => (uint)id < (uint)ById.Length ? ById[(int)id] : null;

    /// <summary>The weapon's name in the host's registry. Prefixed, because both games have a shotgun.</summary>
    public static string HostName(QuakeWeaponId id) => Prefix + QuakeWeapons.Get(id).File;

    public static QuakeWeaponId FromHostName(string hostName)
    {
        if (!hostName.StartsWith(Prefix, StringComparison.Ordinal)) return QuakeWeaponId.None;
        ReadOnlySpan<char> file = hostName.AsSpan(Prefix.Length);
        foreach (QuakeWeaponDef def in QuakeWeapons.All)
            if (file.SequenceEqual(def.File)) return def.Id;
        return QuakeWeaponId.None;
    }

    /// <summary>Finds a weapon by its short name, source file name or map classname.</summary>
    public static QuakeWeaponBase? Find(string name)
    {
        foreach (QuakeWeaponDef def in QuakeWeapons.All)
            if (Same(def.NetName) || Same(def.File) || def.ClassNames.Any(Same)) return Get(def.Id);
        return null;
        bool Same(string candidate) => string.Equals(candidate, name, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Whether the weapon has a host weapon of its own rather than sharing the extra slot.</summary>
    public static bool IsPrimary(QuakeWeaponId id) => Get(id)?.GetType().IsDefined(typeof(WeaponAttribute), false) == true;

    /// <summary>The host weapon to raise for this one; null when the plugin's weapons are not registered with the host.</summary>
    public static Weapon? HostWeapon(QuakeWeaponId id)
        => Registry<Weapon>.ByName(HostName(id)) ?? Registry<Weapon>.ByName(ExtendedWeapon.HostName);

    // ---- owning -------------------------------------------------------------------------------------------------------

    public static bool Has(Entity player, QuakeWeaponId id) => player.Smb().Owned.Contains(id);

    /// <summary>
    /// Gives a weapon with its pickup ammunition. A second copy becomes a pair where the rules allow it. Returns whether the
    /// weapon or a pair is new.
    /// </summary>
    public static bool Give(Entity player, QuakeWeaponId id, bool ammo = true, bool allowPair = false)
    {
        if (Get(id) is not { } weapon) return false;
        SmbState s = player.Smb();
        if (ammo) Qc.GiveAmmo(player, weapon.Def.Ammo, weapon.Def.PickupAmmo);
        bool added = s.Owned.Add(id);
        s.Collected.Add(id);
        if (!added && allowPair && !weapon.Def.Has(QuakeWeaponFlags.NoDual)) added = s.Dual.Add(id);
        if (HostWeapon(id) is { } host) player.OwnedWeaponSet.Add(host);
        return added;
    }

    public static void Take(Entity player, QuakeWeaponId id)
    {
        SmbState s = player.Smb();
        if (!s.Owned.Remove(id)) return;
        s.Dual.Remove(id);
        if (HostWeapon(id) is { } host && (IsPrimary(id) || !s.Owned.Any(other => !IsPrimary(other)))) player.OwnedWeaponSet.Remove(host);
        if (s.Selected != id) return;
        SwitchToBest(player);
        if (s.Selected == id) s.Selected = QuakeWeaponId.None; // that was the last one
    }

    /// <summary>
    /// Throws a weapon on the floor for others to pick up; without a name, the one in hand. Of a pair only one is thrown.
    /// Null when the player does not own it, or it is one that cannot be given away: a champion's own weapon (unless
    /// <paramref name="allowChampion"/>) or the fists of the Berserk powerup.
    /// </summary>
    public static Entity? Drop(Entity player, QuakeWeaponId id = QuakeWeaponId.None, bool allowChampion = false)
    {
        SmbState s = player.Smb();
        if (id == QuakeWeaponId.None) id = s.Selected;
        if (id is QuakeWeaponId.None or QuakeWeaponId.BerserkerFists || !s.Owned.Contains(id)) return null;
        if (!allowChampion && QuakeWeapons.Get(id).Has(QuakeWeaponFlags.Champion)) return null;
        if (!s.Dual.Remove(id)) Take(player, id);
        s.Collected.Remove(id);
        return Items.QuakeItemManager.TossWeapon(player, id, s.HammerSkin + 1);
    }

    /// <summary>Removes every Quake weapon and forgets the hands.</summary>
    public static void Clear(Entity player)
    {
        Lower(player);
        SmbState s = player.Smb();
        foreach (QuakeWeaponId id in s.Owned)
            if (HostWeapon(id) is { } host) player.OwnedWeaponSet.Remove(host);
        s.Owned.Clear();
        s.Dual.Clear();
        s.Selected = s.LastSelected = s.Extended = QuakeWeaponId.None;
    }

    // ---- choosing -----------------------------------------------------------------------------------------------------

    /// <summary>Puts a weapon the player owns in their hand; <paramref name="force"/> skips the ammunition check.</summary>
    public static bool Select(Entity player, QuakeWeaponId id, bool force = false)
    {
        SmbState s = player.Smb();
        if (!s.Owned.Contains(id) || Get(id) is not { } weapon) return false;
        if (s.Selected == id) return true;
        if (!force && !weapon.Usable(player)) return false;
        if (!IsPrimary(id)) s.Extended = id;
        if (HostWeapon(id) is { } host)
        {
            Weapon? current = Inventory.CurrentWeapon(player);
            Inventory.SwitchWeapon(player, host);
            // The host raises a new weapon through WrSetup. Going from one shared-slot weapon to another is no change for
            // it, so that switch happens here.
            if (current == host || Inventory.CurrentWeapon(player) == host) Raise(player, id);
        }
        else Raise(player, id);
        return true;
    }

    /// <summary>The next owned and usable weapon with this number key, after the one in hand.</summary>
    public static bool SelectImpulse(Entity player, int impulse)
    {
        QuakeWeaponId[] group = [.. All.Where(w => w.Def.Impulse == impulse && Has(player, w.Id) && w.Usable(player)).Select(w => w.Id)];
        if (group.Length == 0) return false;
        return Select(player, group[(Array.IndexOf(group, player.Smb().Selected) + 1) % group.Length]);
    }

    /// <summary>Steps through the owned weapons in number key order.</summary>
    public static bool Cycle(Entity player, int step)
    {
        QuakeWeaponId[] owned = [.. All.Where(w => Has(player, w.Id) && (w.Usable(player) || w.Id == player.Smb().Selected))
            .OrderBy(w => w.Def.Impulse).ThenBy(w => w.Id).Select(w => w.Id)];
        if (owned.Length == 0) return false;
        int at = Array.IndexOf(owned, player.Smb().Selected);
        return Select(player, owned[((at < 0 ? 0 : at + step) % owned.Length + owned.Length) % owned.Length]);
    }

    /// <summary>
    /// The strongest weapon that can fire: Quake's order from the rocket launcher down, never one that would hurt its owner
    /// in water, with melee weapons last.
    /// </summary>
    public static QuakeWeaponId Best(Entity player)
    {
        QuakeWeaponId best = QuakeWeaponId.None;
        int bestScore = int.MinValue;
        foreach (QuakeWeaponId id in player.Smb().Owned)
        {
            if (Get(id) is not { } weapon || !weapon.Usable(player)) continue;
            int score = Score(player, weapon);
            if (score < bestScore || score == bestScore && id > best) continue;
            best = id;
            bestScore = score;
        }
        return best;
    }

    internal static int Score(Entity player, QuakeWeaponBase weapon)
    {
        if (weapon.Id is QuakeWeaponId.Lightning or QuakeWeaponId.PlasmaGun && player.WaterLevel > 1) return -10;
        int score = weapon.Def.Has(QuakeWeaponFlags.Melee) ? 0 : weapon.Def.Impulse * 10;
        return weapon.Def.Has(QuakeWeaponFlags.Mana) ? score / 2 : score;
    }

    /// <summary>Steps through the owned weapons from the strongest to the weakest.</summary>
    public static bool CycleByStrength(Entity player, int step)
    {
        QuakeWeaponId[] owned = [.. All.Where(w => Has(player, w.Id) && (w.Usable(player) || w.Id == player.Smb().Selected))
            .OrderByDescending(w => Score(player, w)).ThenBy(w => w.Id).Select(w => w.Id)];
        if (owned.Length == 0) return false;
        int at = Array.IndexOf(owned, player.Smb().Selected);
        return Select(player, owned[((at < 0 ? 0 : at + step) % owned.Length + owned.Length) % owned.Length]);
    }

    public static bool SwitchToBest(Entity player)
    {
        if (!Qc.IsPlayer(player)) return false;
        QuakeWeaponId best = Best(player);
        SmbState s = player.Smb();
        if (best != QuakeWeaponId.None) return best != s.Selected && Select(player, best);
        if (!s.Owned.Contains(s.Selected)) Lower(player);
        return false;
    }

    public static bool SwitchToLast(Entity player)
    {
        SmbState s = player.Smb();
        return s.LastSelected != QuakeWeaponId.None && Select(player, s.LastSelected) || SwitchToBest(player);
    }

    // ---- hands --------------------------------------------------------------------------------------------------------

    public static WeaponContext Context(Entity actor, int slot) => actor.Smb().Contexts[slot] ??= new WeaponContext(actor, slot);

    /// <summary>A pair of the weapon in hand.</summary>
    public static bool DualWielding(Entity actor)
    {
        SmbState s = actor.Smb();
        return s.Dual.Contains(s.Selected);
    }

    internal static void Raise(Entity actor, QuakeWeaponId id)
    {
        SmbState s = actor.Smb();
        if (s.Selected != id)
        {
            Lower(actor);
            s.LastSelected = s.Selected;
            s.Selected = id;
        }
        for (int slot = 0; slot < 2; slot++)
        {
            WeaponContext c = Context(actor, slot);
            c.Raise(id);
            if (slot == 0) Get(id)?.Raised(c);
        }
    }

    internal static void Lower(Entity actor)
    {
        SmbState s = actor.Smb();
        if (s.Contexts[0] is { } c && c.Weapon != QuakeWeaponId.None) Get(c.Weapon)?.Lowered(c);
        foreach (WeaponContext? hand in s.Contexts) hand?.Raise(QuakeWeaponId.None);
    }

    /// <summary>
    /// One tick of the weapon in hand (<c>W_WeaponFrame</c>). The host calls it through the weapon; monsters and other
    /// actors without a host weapon slot may call it directly.
    /// </summary>
    public static void Drive(QuakeWeaponBase weapon, Entity actor, bool fire, bool alt)
    {
        SmbState s = actor.Smb();
        WeaponContext main = Context(actor, 0);
        if (main.Weapon != weapon.Id) Raise(actor, weapon.Id);
        if (fire && Qc.HasEffect(actor, QuakeStatusEffectId.Quad) && Qc.Time >= s.QuadSoundTime && weapon.HasAmmo(main))
        {
            s.QuadSoundTime = Qc.Time + 1f;
            Qc.Sound(actor, VortexArena.Common.Services.SoundChannel.Body, "items/damage3.wav");
        }
        bool dual = DualWielding(actor);
        for (int slot = 0; slot < (dual ? 2 : 1); slot++)
        {
            WeaponContext c = Context(actor, slot);
            c.Side = dual ? slot == 0 ? 8f : -8f : 0f;
            c.RunSteps();
            if (c.Weapon != weapon.Id) return; // an attack step switched weapons
            weapon.Think(c, fire, alt);
            if (c.Weapon != weapon.Id) return;
            c.Held = fire;
            c.AltHeld = alt;
        }
    }

    private static QuakeWeaponBase?[] Build()
    {
        QuakeWeaponBase?[] all = new QuakeWeaponBase?[QuakeWeapons.Count + 1];
        foreach (Func<QuakeWeaponBase> create in Arsenal.Create)
        {
            QuakeWeaponBase weapon = create();
            if (all[(int)weapon.Id] is not null) throw new InvalidOperationException($"Two classes implement {weapon.Id}.");
            all[(int)weapon.Id] = weapon;
        }
        return all;
    }
}

/// <summary>The host weapon that stands for the selected weapon among those without a host weapon of their own.</summary>
[Weapon]
public sealed class ExtendedWeapon : Weapon
{
    public const string HostName = "quake_extended";

    public ExtendedWeapon()
    {
        NetName = HostName;
        DisplayName = "Special weapon";
        MenuRegistered = false;
        Impulse = 9;
    }

    private static QuakeWeaponBase? Current(Entity actor) => QuakeWeaponRegistry.Get(actor.Smb().Extended);

    public override float RefireFor(FireMode fire) => 0f;
    public override float AnimtimeFor(FireMode fire) => 0f;

    public override void WrThink(Entity actor, WeaponSlot slot, FireMode fire)
    {
        if (fire != FireMode.Primary || Current(actor) is not { } weapon) return;
        WeaponSlotState state = actor.WeaponState(slot);
        QuakeWeaponRegistry.Drive(weapon, actor, state.ButtonAttack, state.ButtonAttack2);
    }

    public override void WrSetup(Entity actor, WeaponSlot slot)
    {
        if (Current(actor) is { } weapon) QuakeWeaponRegistry.Raise(actor, weapon.Id);
    }

    public override void WrGoneThink(Entity actor, WeaponSlot slot) => QuakeWeaponRegistry.Lower(actor);
    public override void WrPlayerDeath(Entity actor, WeaponSlot slot) => QuakeWeaponRegistry.Lower(actor);
    public override bool WrCheckAmmo(Entity actor, WeaponSlot slot, bool secondary)
        => Current(actor) is { } weapon && weapon.HasAmmo(QuakeWeaponRegistry.Context(actor, 0));
}
