using System.Numerics;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;

namespace SMBMod.Server.Items;

/// <summary>
/// The items of a Quake map (<c>server/items.qc</c>): places them, hands them out and brings them back. What each kind of
/// item does when touched is in <c>QuakeItemManager.Pickups.cs</c>.
/// </summary>
public static partial class QuakeItemManager
{
    /// <summary>Spawnflags shared by every item: hangs in the air, is not moved to the floor.</summary>
    public const int FlagSuspended = 4;
    /// <summary>Spawnflags of <c>item_health</c>, and of ammunition boxes.</summary>
    public const int FlagRotten = 1, FlagMega = 2, FlagBig = 1;

    /// <summary>Whether this player switches to weapons they pick up. The host's client setting decides where it is known.</summary>
    public static Func<Entity, bool> AutoSwitch { get; set; } = static player => ItemPickupRules.AutoswitchProvider?.Invoke(player) ?? true;

    /// <summary>Sends a player a catalog message with its text filled in. Replace it to send messages another way.</summary>
    public static Action<Entity, QuakeNotificationId, string[]> Notify { get; set; } = static (player, id, args) =>
        MapMover.Centerprint(player, QuakeNotifications.Get(id).Format(args));

    /// <summary>Brings every dead player back (the Revival item of the wave mode).</summary>
    public static Action? ReviveAll { get; set; }

    /// <summary>Raised after an item was picked up, with the player who took it.</summary>
    public static event Action<QuakeItem, Entity>? PickedUp;

    /// <summary>Every map class name this class can place, weapons included.</summary>
    public static IEnumerable<string> ClassNames
    {
        get
        {
            HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
            foreach (QuakeItemDef def in QuakeItems.All.ToArray())
            {
                if (seen.Add(def.ClassName)) yield return def.ClassName;
                foreach (string alias in def.Aliases)
                    if (seen.Add(alias)) yield return alias;
            }
            foreach (QuakeWeaponDef def in QuakeWeapons.All.ToArray())
                foreach (string name in def.ClassNames)
                    if (seen.Add(name)) yield return name;
        }
    }

    // ---- placing ------------------------------------------------------------------------------------------------------

    /// <summary>Places an item by its map class name; null when the name is unknown or the rules leave it out.</summary>
    public static Entity? Spawn(string className, Vector3 origin, ItemOptions? options = null)
    {
        Entity e = Qc.Spawn(className, origin);
        if (Setup(e, className, options ?? ItemOptions.Default) is not null) return e;
        Qc.Remove(e);
        return null;
    }

    /// <summary>
    /// The map spawner for every name in <see cref="ClassNames"/>. The host has already copied the common keys (target,
    /// targetname, message, delay and so on) to the entity.
    /// </summary>
    public static bool SpawnFromMap(MapEntitySpawnContext map)
    {
        if (QuakeItems.Find(map.ClassName) is null && WeaponFor(map.ClassName) == QuakeWeaponId.None) return false;
        Entity e = map.Entity ??= Qc.Spawn(map.ClassName, map.Origin);
        SmbStates.Forget(e);
        ItemOptions options = new()
        {
            Flags = map.GetInt("spawnflags"), Wait = map.GetFloat("wait"), ServerFlags = map.GetInt("svflags"),
            Sound = map.GetString("noise"), Model = map.GetString("model"), HammerSkin = map.GetInt("hammer_skin"),
            Duration = map.GetFloat(DurationKey(map.ClassName)),
            WorldType = map.GetString("worldtype").Length != 0 ? map.GetInt("worldtype") : null,
            Ammo = MapAmmo(map),
        };
        if (Setup(e, map.ClassName, options) is null) map.Entity = null;
        return true;
    }

    private static string DurationKey(string className) => QuakeItems.Find(className)?.Id switch
    {
        QuakeItemId.Invulnerability => "invincible_finished",
        QuakeItemId.Invisibility => "invisible_finished",
        QuakeItemId.Quad => "super_damage_finished",
        QuakeItemId.Vampirism => "vamp_finished",
        _ => "",
    };

    private static Dictionary<QuakeAmmo, float>? MapAmmo(MapEntitySpawnContext map)
    {
        Dictionary<QuakeAmmo, float>? ammo = null;
        foreach ((string key, QuakeAmmo kind) in AmmoKeys)
            if (map.GetFloat(key) is not 0f and var amount) (ammo ??= [])[kind] = amount;
        return ammo;
    }

    internal static readonly (string Key, QuakeAmmo Kind)[] AmmoKeys =
        [("ammo_shells", QuakeAmmo.Shells), ("ammo_nails", QuakeAmmo.Nails), ("ammo_rockets", QuakeAmmo.Rockets), ("ammo_cells", QuakeAmmo.Cells)];

    /// <summary>Turns an existing entity into an item. Null when nothing should stand there.</summary>
    public static QuakeItem? Setup(Entity e, string className, ItemOptions options)
    {
        QuakeItem? item = QuakeItems.Find(className) is { } def ? Describe(e, def, className, options)
            : WeaponFor(className) is not QuakeWeaponId.None and var weapon ? DescribeWeapon(e, weapon, options) : null;
        if (item is null) return null;
        e.ClassName = className;
        item.Wait = options.Wait;
        item.Flags = item.Def?.Kind == QuakeItemKind.Sigil ? item.Flags : options.Flags;
        if (options.Sound.Length != 0 && item.Def?.Kind == QuakeItemKind.Sigil) item.Sound = options.Sound;
        Place(item);
        return item;
    }

    private static QuakeItem? Describe(Entity e, QuakeItemDef def, string className, ItemOptions options)
    {
        QuakeItem item = new(e, def);
        switch (def.Kind)
        {
            case QuakeItemKind.Health when def.Id == QuakeItemId.Health:
                if ((options.Flags & FlagRotten) != 0) def = QuakeItems.Get(QuakeItemId.HealthRotten);
                else if ((options.Flags & FlagMega) != 0) def = QuakeItems.Get(QuakeItemId.MegaHealth);
                break;
            case QuakeItemKind.Armor when SmbRules.Horde || SmbRules.Skill >= 3 && SmbRules.Deathmatch == 0:
                QuakeArmor random = (QuakeArmor)(1 + Qc.RandomInt((int)QuakeArmor.Heavy));
                foreach (QuakeItemDef candidate in QuakeItems.All)
                    if (candidate.Kind == QuakeItemKind.Armor && candidate.Armor == random) def = candidate;
                break;
            case QuakeItemKind.Random when def.Id == QuakeItemId.Trifecta:
                float r = Qc.Random();
                def = QuakeItems.Get(r > 0.66f ? QuakeItemId.Quad : r > 0.33f ? QuakeItemId.Invulnerability : QuakeItemId.SharpShooter);
                break;
            case QuakeItemKind.Random:
                if (SmbRules.Deathmatch == 0) return null;
                item.Rerolls = true;
                def = RandomPowerup();
                break;
            case QuakeItemKind.Powerup when def.Id == QuakeItemId.JumpBoots && SmbRules.MapName.StartsWith("ffj_", StringComparison.OrdinalIgnoreCase):
                def = QuakeItems.Get(QuakeItemId.DoubleJumpBoots);
                break;
            case QuakeItemKind.Bonus when !SmbRules.Slide:
                return null;
        }
        Become(item, def);
        item.Duration = options.Duration;
        bool big = (options.Flags & FlagBig) != 0;
        switch (def.Kind)
        {
            case QuakeItemKind.Ammo when def.Id == QuakeItemId.LegacyAmmo:
                LegacyAmmo(item, options.Flags);
                break;
            case QuakeItemKind.Ammo:
                item.Ammo[def.Ammo] = big ? def.BigAmount : def.Amount;
                if (big && def.BigModel.Length != 0) item.Model = def.BigModel;
                break;
            case QuakeItemKind.Key:
                DressKey(item, options.WorldType ?? SmbRules.WorldType);
                break;
            case QuakeItemKind.Sigil:
                DressSigil(item, options);
                break;
            case QuakeItemKind.Backpack:
                FillBackpack(item, className, options);
                break;
        }
        return item;
    }

    private static void Become(QuakeItem item, QuakeItemDef def)
    {
        item.Def = def;
        item.Name = def.Name;
        item.Model = def.Model;
        item.Sound = def.Sound;
        item.Amount = def.Amount;
        item.Armor = def.Armor;
        item.Mins = new Vector3(def.MinX, def.MinY, def.MinZ);
        item.Maxs = new Vector3(def.MaxX, def.MaxY, def.MaxZ);
        item.Edict.Skin = def.Skin;
    }

    private static QuakeItemDef RandomPowerup() => QuakeItems.Get(Qc.RandomInt(5) switch
    {
        0 => QuakeItemId.PowerShield,
        1 => QuakeItemId.AntigravBelt,
        2 => QuakeItemId.Invulnerability,
        3 => QuakeItemId.Invisibility,
        _ => QuakeItemId.Quad,
    });

    /// <summary><c>item_weapon</c>, the ammunition box of Quake's test versions. Its nails really are given as rockets.</summary>
    private static void LegacyAmmo(QuakeItem item, int flags)
    {
        const int shells = 1, rockets = 2, spikes = 4, large = 8;
        bool big = (flags & large) != 0;
        if ((flags & shells) != 0) Fill(QuakeItemId.Shells, QuakeAmmo.Shells, big ? 40f : 20f);
        if ((flags & spikes) != 0) Fill(QuakeItemId.Nails, QuakeAmmo.Rockets, big ? 40f : 20f);
        if ((flags & rockets) != 0) Fill(QuakeItemId.Rockets, QuakeAmmo.Rockets, big ? 10f : 5f);

        void Fill(QuakeItemId look, QuakeAmmo kind, float amount)
        {
            QuakeItemDef box = QuakeItems.Get(look);
            item.Model = big ? box.BigModel : box.Model;
            item.Name = box.Name;
            item.Ammo[kind] = amount;
        }
    }

    private static void Place(QuakeItem item)
    {
        Entity e = item.Edict;
        e.Smb().Item = item;
        e.Smb().Weapon = item.Weapon;
        bool key = item.Def?.Kind == QuakeItemKind.Key, sigil = item.Def?.Kind == QuakeItemKind.Sigil;
        if (!key) e.Flags |= EntFlags.Item;
        e.TakeDamage = DamageMode.No;
        e.MoveType = item.Def?.Kind == QuakeItemKind.Bonus ? MoveType.Fly
            : (item.Flags & FlagSuspended) != 0 && !sigil && item.Def?.Kind != QuakeItemKind.Backpack ? MoveType.None : MoveType.Toss;
        e.Velocity = Vector3.Zero;
        if (item.Def?.Kind == QuakeItemKind.Bonus) Spin(e);
        Api.Entities.SetOrigin(e, e.Origin + new Vector3(0f, 0f, 6f));
        e.Touch = static (self, other) => Touched(self, other);
        e.Use = Used;
        e.Smb().CanDrag = !key && !sigil && e.TargetName.Length == 0;
        Show(item);
        // Whether something in the map triggers this item is only known once every entity exists.
        if (e.TargetName.Length != 0) Qc.ThinkIn(e, 0.25f, HideIfTriggered);
    }

    private static void Spin(Entity e) => e.AVelocity = new Vector3(Qc.Crandom(), Qc.Crandom(), Qc.Crandom()) * 360f;

    private static void Show(QuakeItem item)
    {
        Entity e = item.Edict;
        Api.Entities.SetModel(e, item.Model);
        Api.Entities.SetSize(e, item.Mins, item.Maxs);
        e.Solid = Solid.Trigger;
    }

    internal static void Hide(QuakeItem item)
    {
        Entity e = item.Edict;
        e.Solid = Solid.Not;
        e.Model = "";
        e.ModelIndex = 0;
    }

    private static void HideIfTriggered(Entity e)
    {
        if (e.Smb().Item is not { } item || !item.Available) return;
        string name = e.TargetName;
        foreach (Entity it in Api.Entities.All ?? [])
        {
            if (it.IsFreed || it == e || it.Target != name && it.Target2 != name && it.Target3 != name && it.Target4 != name) continue;
            // These use their targets for something else than making an item appear.
            if (it.ClassName is "light" or "trap_shooter" or "trap_spikeshooter" or "target_fade" or MapItems.DropClass || it.KillTarget == name) continue;
            Hide(item);
            return;
        }
    }

    /// <summary>Triggering a hidden item makes it appear. Triggering one that was due to return cancels its return.</summary>
    private static void Used(Entity e, Entity activator)
    {
        if (e.Smb().Item is not { } item || item.Available) return;
        if (item.Returning)
        {
            item.Wait = 0f;
            e.Think = static self => Qc.Remove(self);
            return;
        }
        e.Alpha = 1f;
        Show(item);
    }

    // ---- coming back --------------------------------------------------------------------------------------------------

    /// <summary>Hides a taken item and brings it back later; <paramref name="delay"/> 0 removes it for good.</summary>
    private static void Take(QuakeItem item, float delay)
    {
        if (delay <= 0f)
        {
            Hide(item);
            // A map can trigger a named item again to make it reappear.
            if (!item.Dropped && item.Edict.TargetName.Length != 0) return;
            // Not freed inside its own touch: the pickup still has targets to fire.
            Qc.RemoveAfter(item.Edict, 0.05f);
            return;
        }
        Hide(item);
        item.Returning = true;
        Qc.ThinkIn(item.Edict, delay, Return);
    }

    private static void Return(Entity e)
    {
        if (e.Smb().Item is not { } item) return;
        item.Returning = false;
        if (item.Rerolls) Become(item, RandomPowerup());
        Show(item);
        if (item.Def?.Kind == QuakeItemKind.Bonus) Spin(e);
        Qc.Sound(e, SoundChannel.VoiceAuto, "items/itembk2.wav");
    }

    /// <summary>The usual rule: a fixed time in deathmatch (never in mode 2), else what the map asks for.</summary>
    private static float RespawnTime(QuakeItem item, float deathmatch)
        => SmbRules.Deathmatch is not 0 and not 2 ? deathmatch : item.Wait;

    // ---- touching -----------------------------------------------------------------------------------------------------

    /// <summary>Lets a player try to pick an item up. True when they took something.</summary>
    public static bool Touched(Entity e, Entity player)
    {
        if (e.Smb().Item is not { } item || !item.Available || !Qc.IsPlayer(player) || !Qc.IsAlive(player)) return false;
        if (item.ReservedFor is { } reserved && reserved != player) return false;
        if (item.DroppedBy == player && Qc.Time < item.DropperWaitsUntil) return false;
        // Keys, runes and backpacks have a touch of their own that works even for players who cannot pick things up.
        QuakeItemKind? kind = item.Def?.Kind;
        if (kind is not (QuakeItemKind.Key or QuakeItemKind.Sigil or QuakeItemKind.Backpack or QuakeItemKind.Bonus)
            && Qc.HasEffect(player, QuakeStatusEffectId.NoPickups)) return false;
        bool taken = kind switch
        {
            null => TouchWeapon(item, player),
            QuakeItemKind.Health => TouchHealth(item, player),
            QuakeItemKind.Armor => TouchArmor(item, player),
            QuakeItemKind.Ammo => TouchAmmo(item, player),
            QuakeItemKind.Key => TouchKey(item, player),
            QuakeItemKind.Sigil => TouchSigil(item, player),
            QuakeItemKind.Powerup => TouchPowerup(item, player),
            QuakeItemKind.Passive => TouchPassive(item, player),
            QuakeItemKind.Backpack => TouchBackpack(item, player),
            QuakeItemKind.Bonus => TouchBonus(item, player),
            _ => false,
        };
        if (taken) PickedUp?.Invoke(item, player);
        return taken;
    }

    internal static void FireTargets(QuakeItem item, Entity player) => MapMover.UseTargets(item.Edict, player, null);

    private static void PickupSound(Entity player, string sample, float attenuation = 1f)
    {
        if (sample.Length != 0) Qc.Sound(player, SoundChannel.TriggerAuto, sample, 1f, attenuation);
    }

    internal static void NotifyOthers(Entity player, QuakeNotificationId id, params string[] args)
    {
        foreach (Entity it in Qc.Players())
            if (it != player && !it.IsFreed) Notify(it, id, args);
    }

    // ---- shared by everything that gives things to players ------------------------------------------------------------

    /// <summary>
    /// Mission pack ammunition turns the matching weapons into their upgraded versions (<c>EnableComboWeapons</c>).
    /// </summary>
    public static void EnableComboWeapons(Entity player)
    {
        Combine(QuakeAmmo.LavaNails, QuakeWeaponId.Nailgun, QuakeWeaponId.LavaNailgun);
        Combine(QuakeAmmo.LavaNails, QuakeWeaponId.SuperNailgun, QuakeWeaponId.LavaSuperNailgun);
        Combine(QuakeAmmo.MultiRockets, QuakeWeaponId.GrenadeLauncher, QuakeWeaponId.MultiGrenade);
        Combine(QuakeAmmo.MultiRockets, QuakeWeaponId.RocketLauncher, QuakeWeaponId.MultiRocket);
        Combine(QuakeAmmo.Plasma, QuakeWeaponId.Lightning, QuakeWeaponId.PlasmaGun);
        Combine(QuakeAmmo.Drills, QuakeWeaponId.RocketLauncher, QuakeWeaponId.Driller);

        void Combine(QuakeAmmo ammo, QuakeWeaponId have, QuakeWeaponId gives)
        {
            if (Qc.Ammo(player, ammo) > 0f && QuakeWeaponRegistry.Has(player, have) && !QuakeWeaponRegistry.Has(player, gives))
                QuakeWeaponRegistry.Give(player, gives, ammo: false);
        }
    }

    /// <summary>Raises a weapon the player just got: always outside deathmatch, there only when it is their best.</summary>
    internal static void SwitchTo(Entity player, QuakeWeaponId weapon)
    {
        if (!AutoSwitch(player)) return;
        if (SmbRules.Deathmatch == 0 || QuakeWeaponRegistry.Best(player) == weapon) QuakeWeaponRegistry.Select(player, weapon);
    }

    /// <summary>One tick of a living player's health above the maximum: a point a second is lost.</summary>
    public static void RotHealth(Entity player)
    {
        SmbState s = player.Smb();
        if (Qc.Time < s.HealthRotCheck || SmbRules.Dodgeball) return;
        float max = (player.MaxHealth > 0f ? player.MaxHealth : 100f) * (Qc.HasEffect(player, QuakeStatusEffectId.TacoPower) ? 2f : 1f);
        float health = Qc.Health(player);
        if (health > max)
        {
            player.SetResourceExplicit(ResourceType.Health, health - 1f);
            s.HealthRotCheck = Qc.Time + 1f;
        }
        else s.HealthRotCheck = 0f;
    }

    /// <summary>One tick of mana coming back.</summary>
    public static void RegenerateMana(Entity player)
    {
        SmbState s = player.Smb();
        float max = Qc.HasPassive(player, QuakePassive.Arcana) ? 200f : 100f;
        if (s.ManaRegenTime >= Qc.Time || s.Mana >= max || Qc.Time <= s.ManaRegenPause) return;
        s.Mana = MathF.Min(max, s.Mana + 3f);
        s.ManaRegenTime = Qc.Time + (Qc.MageArmor(player) ? 0.5f : 1f) * 0.03333f;
    }
}
