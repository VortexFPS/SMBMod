using System.Numerics;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;

namespace SMBMod.Server.Items;

public static partial class QuakeItemManager
{
    /// <summary>How many runes there are, and all their bits.</summary>
    public const int RuneCount = 4, AllRunes = (1 << RuneCount) - 1;

    internal static int HammerSkinCount => HammerSkins.Length;

    private static readonly string[] HammerSkins =
    [
        "hammer_default", "hammer_default_bloody", "hammer_alkaline_axe", "hammer_baseball", "hammer_moving_past_it", "hammer_mailbox",
        "hammer_heavy_rocket", "hammer_brown_brick", "hammer_sblade", "hammer_burger", "hammer_buster_sword", "hammer_guitar",
        "hammer_pickaxe", "hammer_dwarven", "hammer_jester_mallet", "hammer_error", "hammer_sailor_sceptre", "hammer_floyd",
        "hammer_kebby_gears", "hammer_squeaky", "hammer_sentinel", "hammer_katana", "hammer_pirate_skull", "hammer_default_gold",
        "hammer_default_gold_bloody", "hammer_blocky_axe", "hammer_mace", "hammer_stop_sign", "hammer_copper_axe",
    ];

    private static bool QuakeBrutalistMap => SmbRules.MapName.StartsWith("qbj", StringComparison.OrdinalIgnoreCase);

    // ---- weapons ------------------------------------------------------------------------------------------------------

    /// <summary>The weapon a map class name stands for on this map; None when it is no weapon.</summary>
    public static QuakeWeaponId WeaponFor(string className)
    {
        QuakeWeaponId id = QuakeWeaponId.None;
        foreach (QuakeWeaponDef def in QuakeWeapons.All)
            if (Array.Exists(def.ClassNames, n => n.Equals(className, StringComparison.OrdinalIgnoreCase))) { id = def.Id; break; }
        return id switch
        {
            QuakeWeaponId.SuperShotgun when SmbRules.MapName.Equals("aop2m3", StringComparison.OrdinalIgnoreCase) => QuakeWeaponId.GrenadeLauncher,
            QuakeWeaponId.Lightning when SmbRules.MapName.Equals("aop2m2", StringComparison.OrdinalIgnoreCase) => QuakeWeaponId.Lightme,
            QuakeWeaponId.Lightning when QuakeBrutalistMap => QuakeWeaponId.Invoker,
            QuakeWeaponId.RocketLauncher when QuakeBrutalistMap => QuakeWeaponId.Mmml,
            QuakeWeaponId.SuperNailgun when QuakeBrutalistMap => QuakeWeaponId.RebarCannon,
            QuakeWeaponId.Shotgun when QuakeBrutalistMap => QuakeWeaponId.Pistol,
            _ => id,
        };
    }

    private static QuakeItem DescribeWeapon(Entity e, QuakeWeaponId weapon, ItemOptions options)
    {
        if (SmbRules.Deathmatch != 0 || SmbRules.Skill == 3 && !QuakeBrutalistMap) weapon = RandomWeapon(weapon);
        return DressWeapon(new QuakeItem(e, null), weapon, options.HammerSkin);
    }

    private static QuakeItem DressWeapon(QuakeItem item, QuakeWeaponId weapon, int hammerSkin)
    {
        QuakeWeaponDef def = QuakeWeapons.Get(weapon);
        item.Weapon = weapon;
        item.Name = def.DisplayName;
        item.Model = def.WorldModel;
        item.Sound = "weapons/pkup.wav";
        item.Mins = new Vector3(-16f, -16f, 0f);
        item.Maxs = new Vector3(16f, 16f, 56f);
        if (weapon == QuakeWeaponId.Hammer)
        {
            item.HammerSkin = hammerSkin >= 1 && hammerSkin <= HammerSkins.Length ? hammerSkin : 1 + Qc.RandomInt(HammerSkins.Length);
            item.Model = $"progs/g_{HammerSkins[item.HammerSkin - 1]}.mdl";
        }
        return item;
    }

    /// <summary>
    /// <c>W_RandomizeWeapon</c>: in deathmatch and on Nightmare a weapon lies where another one using the same ammunition was
    /// placed. Weapons that use none, or could use several, are dealt over the ammunition types by chance.
    /// </summary>
    public static QuakeWeaponId RandomWeapon(QuakeWeaponId original)
    {
        if (original is QuakeWeaponId.Axe or QuakeWeaponId.Shotgun || BrutalistWeapon(original)) return original;
        QuakeAmmo wanted = QuakeWeapons.Get(original).Ammo;
        List<QuakeWeaponId> fitting = [];
        foreach (QuakeWeaponDef def in QuakeWeapons.All)
        {
            if (def.Id is QuakeWeaponId.Axe or QuakeWeaponId.Shotgun or QuakeWeaponId.Ball || def.Has(QuakeWeaponFlags.Champion) || BrutalistWeapon(def.Id)) continue;
            if (SmbRules.Deathmatch != 0 && (def.Id == QuakeWeaponId.Nuke || def.Has(QuakeWeaponFlags.Music) || def.Has(QuakeWeaponFlags.Mana))) continue;
            if (DealtAmmo(def) == wanted) fitting.Add(def.Id);
        }
        return fitting.Count == 0 ? original : fitting[Qc.RandomInt(fitting.Count)];

        static bool BrutalistWeapon(QuakeWeaponId id)
            => id is QuakeWeaponId.Pistol or QuakeWeaponId.RebarCannon or QuakeWeaponId.Invoker or QuakeWeaponId.Mmml;
    }

    private static QuakeAmmo DealtAmmo(QuakeWeaponDef def)
    {
        (float threshold, QuakeAmmo other) = def.Id switch
        {
            QuakeWeaponId.Piano or QuakeWeaponId.Kazoo or QuakeWeaponId.LightDisc or QuakeWeaponId.Speaknspell or QuakeWeaponId.Bagpipes => (0.5f, QuakeAmmo.Nails),
            QuakeWeaponId.Doot or QuakeWeaponId.Violin => (0.5f, QuakeAmmo.Shells),
            QuakeWeaponId.Tuba or QuakeWeaponId.Mayo => (0.5f, QuakeAmmo.Rockets),
            QuakeWeaponId.Banjo or QuakeWeaponId.Bongos => (0.33f, QuakeAmmo.Shells),
            QuakeWeaponId.Cannon or QuakeWeaponId.Nuke or QuakeWeaponId.Chimes => (0.33f, QuakeAmmo.Rockets),
            QuakeWeaponId.Shadowbeam or QuakeWeaponId.Otamatone or QuakeWeaponId.Mic or QuakeWeaponId.Ocarina or QuakeWeaponId.Hammer
                or QuakeWeaponId.Wand or QuakeWeaponId.Meowmere or QuakeWeaponId.Squeaker or QuakeWeaponId.Angelicstaff or QuakeWeaponId.Sickle
                or QuakeWeaponId.Starfury or QuakeWeaponId.Tome or QuakeWeaponId.Solareruption or QuakeWeaponId.Theaxe
                or QuakeWeaponId.Gameboy => (0.5f, QuakeAmmo.Cells),
            _ => (2f, QuakeAmmo.None),
        };
        return Qc.Random() > threshold ? other : def.Ammo;
    }

    private static bool TouchWeapon(QuakeItem item, Entity player)
    {
        SmbState s = player.Smb();
        QuakeWeaponId id = item.Weapon;
        QuakeWeaponDef def = QuakeWeapons.Get(id);
        bool hammer = id == QuakeWeaponId.Hammer, owned = s.Owned.Contains(id);
        // With the BONK challenge only another hammer is worth picking up.
        bool bonk = Shop.QuakeChallenges.Active(Shop.QuakeChallenge.Bonk) && !(hammer && s.HammerSkin != item.HammerSkin - 1);
        bool stays = !item.Dropped && (SmbRules.Coop || SmbRules.Deathmatch is 2 or 3 or 5);
        if (bonk || stays && owned && (s.Dual.Contains(id) || def.Has(QuakeWeaponFlags.NoDual) || s.Collected.Contains(id))
            && !(hammer && s.HammerSkin != item.HammerSkin - 1))
        {
            // Nothing to gain, but the map may be waiting for someone to take it.
            if (item.Edict.Target.Length != 0)
            {
                PickupSound(player, item.Sound);
                FireTargets(item, player);
                item.Edict.Target = "";
            }
            return false;
        }

        // A thrown weapon comes without ammunition, or throwing it and taking it back would make some.
        bool pair = owned && !hammer && !QuakeBrutalistMap && (item.Dropped || SmbRules.Coop || SmbRules.Deathmatch == 2);
        QuakeWeaponRegistry.Give(player, id, ammo: !item.Dropped, allowPair: pair);
        if (hammer) s.HammerSkin = item.HammerSkin - 1;
        if (!owned) Notify(player, QuakeNotificationId.CenterItemWeaponGot, [def.DisplayName]);
        PickupSound(player, id == QuakeWeaponId.Theaxe && Qc.Random() < 0.5f ? "weapons/theaxe_pickup.wav" : item.Sound);
        EnableComboWeapons(player);
        SwitchTo(player, id);
        FireTargets(item, player);
        if (stays) item.Edict.Target = "";
        else Take(item, item.Dropped ? 0f : RespawnTime(item, 30f));
        return true;
    }

    /// <summary>
    /// Throws a weapon on the floor in front of its owner, without ammunition. The modpack itself has no such command: its
    /// <c>weapon_drop</c> key does nothing outside its tower defence mode.
    /// </summary>
    internal static Entity TossWeapon(Entity player, QuakeWeaponId weapon, int hammerSkin)
    {
        Axes v = Qc.View(player);
        Entity e = Qc.Spawn("weapon_dropped", player.Origin);
        QuakeItem item = DressWeapon(new QuakeItem(e, null), weapon, hammerSkin);
        item.Dropped = true;
        item.DroppedBy = player;
        item.DropperWaitsUntil = Qc.Time + 1.5f;
        Place(item);
        e.Smb().CanDrag = true;
        e.Velocity = v.F * 300f + new Vector3(0f, 0f, 200f);
        Qc.RemoveAfter(e, Backpack.Life);
        return e;
    }

    /// <summary><c>weapon_rifle</c>: the shoulder laser, a passive and not a weapon.</summary>
    private static bool TouchPassive(QuakeItem item, Entity player)
    {
        bool stays = SmbRules.Coop || SmbRules.Deathmatch is 2 or 3 or 5;
        if (stays && Qc.HasPassive(player, QuakePassive.PulseRifle)) return false;
        player.Smb().Passives |= QuakePassive.PulseRifle;
        Qc.GiveAmmo(player, QuakeAmmo.Cells, item.Amount);
        PickupSound(player, item.Sound);
        Qc.Sound(player, SoundChannel.VoiceAuto, "enviro/pinhead/pinfire.wav");
        MapMover.Centerprint(player, "[ ARMOR LASER SYSTEM ACTIVATED ]");
        FireTargets(item, player);
        if (stays) item.Edict.Target = "";
        else Take(item, RespawnTime(item, 30f));
        return true;
    }

    // ---- health, armour, ammunition -------------------------------------------------------------------------------------

    private static bool TouchHealth(QuakeItem item, Entity player)
    {
        bool mega = item.Def!.Id == QuakeItemId.MegaHealth;
        if (mega ? Qc.Health(player) >= 250f || !Qc.Heal(player, item.Amount, ignoreMax: true) : !Qc.Heal(player, item.Amount, ignoreMax: false))
            return false;
        if (mega) player.Smb().HealthRotCheck = Qc.Time + 5f;
        PickupSound(player, item.Sound);
        Take(item, RespawnTime(item, mega ? 120f : 20f));
        FireTargets(item, player);
        return true;
    }

    private static bool TouchArmor(QuakeItem item, Entity player)
    {
        SmbState s = player.Smb();
        float have = player.GetResource(ResourceType.Armor);
        QuakeArmor wearing = have > 0f ? s.Armor : QuakeArmor.None;
        if (wearing == QuakeArmor.Tech) return false;
        if (item.Armor is QuakeArmor.Tech or QuakeArmor.Mage or QuakeArmor.Heavy
            ? wearing == item.Armor
            : QuakeItems.ArmorStrength(wearing) * have >= QuakeItems.ArmorStrength(item.Armor) * item.Amount) return false;
        SetArmor(player, item.Armor, item.Amount);
        PickupSound(player, item.Sound);
        Take(item, RespawnTime(item, 20f));
        FireTargets(item, player);
        return true;
    }

    internal static void SetArmor(Entity player, QuakeArmor armor, float value)
    {
        value = MathF.Max(0f, value);
        player.Smb().Armor = value > 0f || armor == QuakeArmor.Tech ? armor : QuakeArmor.None;
        player.SetResourceExplicit(ResourceType.Armor, value);
    }

    private static bool TouchAmmo(QuakeItem item, Entity player)
    {
        bool any = false;
        foreach ((QuakeAmmo kind, float amount) in item.Ammo) any |= Qc.GiveAmmo(player, kind, amount);
        if (!any) return false;
        EnableComboWeapons(player);
        PickupSound(player, item.Sound.Length != 0 ? item.Sound : "weapons/lock4.wav");
        float delay = SmbRules.Deathmatch is 3 or 5 ? 15f : RespawnTime(item, 30f);
        if (SmbRules.Coop && item.Wait <= 0f)
        {
            // One helping for every player, then a long pause.
            item.Taken++;
            delay = item.Taken < SmbRules.PlayerCount ? 1f : 240f;
            if (delay > 1f) item.Taken = 0;
        }
        Take(item, delay);
        FireTargets(item, player);
        return true;
    }

    // ---- keys and runes -------------------------------------------------------------------------------------------------

    private static void DressKey(QuakeItem item, int worldType)
    {
        QuakeItemId id = item.Def!.Id;
        (string color, string letter) = id switch { QuakeItemId.SilverKey => ("silver", "s"), QuakeItemId.GoldKey => ("gold", "g"), _ => ("platinum", "p") };
        (string set, string noun, item.Sound) = worldType switch
        {
            1 => ("m", "runekey", "misc/runekey.wav"),
            2 => ("b", "keycard", "misc/basekey.wav"),
            _ => ("w", "key", "misc/medkey.wav"),
        };
        item.Model = $"progs/{set}_{letter}_key.mdl";
        item.Name = $"{color} {noun}";
    }

    private static bool TouchKey(QuakeItem item, Entity player)
    {
        int bit = (int)item.Amount;
        if ((player.Smb().Keys & bit) != 0) return false;
        NotifyOthers(player, QuakeNotificationId.CenterItemKeyGot, player is Player p ? p.NetName : "", item.Name);
        Notify(player, QuakeNotificationId.CenterItemKeyGotSelf, [item.Name]);
        PickupSound(player, item.Sound);
        player.Smb().Keys |= bit;
        if (!SmbRules.Coop) Hide(item);
        FireTargets(item, player);
        item.Edict.Target = "";
        return true;
    }

    private static void DressSigil(QuakeItem item, ItemOptions options)
    {
        int bits = (options.ServerFlags > 0 ? options.ServerFlags : options.Flags) & AllRunes;
        int rune = bits == 0 ? 0 : BitOperations.TrailingZeroCount(bits);
        item.Flags = 1 << rune;
        item.Amount = 1 << rune;
        item.Model = options.Model.Length != 0 ? options.Model : $"progs/end{rune + 1}.mdl";
    }

    private static bool TouchSigil(QuakeItem item, Entity player)
    {
        NotifyOthers(player, QuakeNotificationId.CenterItemRuneGot, player is Player p ? p.NetName : "");
        Notify(player, QuakeNotificationId.CenterItemRuneGotSelf, []);
        PickupSound(player, item.Sound, 0f);
        SmbRules.ServerFlags |= (int)item.Amount & AllRunes;
        Hide(item);
        FireTargets(item, player);
        return true;
    }

    // ---- powerups -------------------------------------------------------------------------------------------------------

    private static float PowerupSeconds(QuakeItem item) => PowerupSeconds(item.Def!.Id, item.Duration > 0f ? item.Duration : item.Amount);

    /// <summary>How long a powerup lasts; shorter in the wave mode, where there are many.</summary>
    internal static float PowerupSeconds(QuakeItemId id, float seconds)
    {
        if (SmbRules.Horde)
            switch (id)
            {
                case QuakeItemId.Invulnerability or QuakeItemId.Invisibility or QuakeItemId.Quad: return 5f;
                case QuakeItemId.FieldGenerator or QuakeItemId.EmpathyShields or QuakeItemId.PowerShield: return 15f;
                case QuakeItemId.SharpShooter or QuakeItemId.Berserk: return 10f;
            }
        return seconds;
    }

    private static bool TouchPowerup(QuakeItem item, Entity player)
    {
        QuakeItemDef def = item.Def!;
        Notify(player, QuakeNotificationId.CenterItemPowerupGot, [item.Name]);
        float delay = SmbRules.Deathmatch != 0
            ? item.Rerolls ? 30f : def.Id is QuakeItemId.Invulnerability or QuakeItemId.Invisibility ? 300f : 60f
            : item.Wait;
        // Maps can need these to go on, so in cooperative play the next player finds one too.
        bool needed = SmbRules.Coop && !SmbRules.Horde && def.Id is (QuakeItemId.Biosuit or QuakeItemId.Wetsuit or QuakeItemId.AntigravBelt
            or QuakeItemId.JumpBoots or QuakeItemId.DoubleJumpBoots);
        if (needed) delay = 2.5f;
        if (item.Sound.Length != 0) Qc.Sound(player, SoundChannel.VoiceAuto, item.Sound);
        bool aimed = item.Edict.Target.Length != 0;
        Vector3 place = item.Edict.Origin;
        Take(item, delay);
        FireTargets(item, player);
        if (needed) item.Edict.Target = "";

        if (def.Effect != QuakeStatusEffectId.None) StatusEffectManager.Apply(player, def.Effect, PowerupSeconds(item));
        switch (def.Id)
        {
            case QuakeItemId.FieldGenerator:
                player.Smb().FieldGeneratorHealth = 200f;
                break;
            case QuakeItemId.HornOfConjuring when !aimed:
                if (Qc.SummonAlly?.Invoke("", place, player) is { } ally) ally.Smb().Charmer = player;
                break;
            case QuakeItemId.VengeanceSphere:
                for (int i = 0; i < 3; i++) VengeanceSphere.Spawn(player, place);
                player.Smb().NextSphereStrike = Qc.Time + 0.5f;
                break;
            case QuakeItemId.Revival when SmbRules.Horde || SmbRules.Coop:
                ReviveAll?.Invoke();
                break;
        }
        return true;
    }

    private static bool TouchBonus(QuakeItem item, Entity player)
    {
        QuakeShopkeeper.AddPoints(player, (int)item.Amount);
        Notify(player, QuakeNotificationId.CenterSlideBonusPoint, []);
        PickupSound(player, item.Sound);
        player.Effects |= 2; // EF_MUZZLEFLASH
        Take(item, 20f);
        FireTargets(item, player);
        return true;
    }

    // ---- backpacks ------------------------------------------------------------------------------------------------------

    private static void FillBackpack(QuakeItem item, string className, ItemOptions options)
    {
        const int large = 1;
        if (className.Equals("doombackpack", StringComparison.OrdinalIgnoreCase))
        {
            float share = Qc.Random();
            item.Ammo[QuakeAmmo.Shells] = MathF.Floor(share * 20f);
            item.Ammo[QuakeAmmo.Nails] = MathF.Floor(share * 80f);
            item.Ammo[QuakeAmmo.Rockets] = MathF.Floor(share * 4f);
            return;
        }
        if (options.Ammo is { Count: > 0 } ammo && (options.Flags & large) == 0)
        {
            foreach ((QuakeAmmo kind, float amount) in ammo) item.Ammo[kind] = amount;
            return;
        }
        bool big = (options.Flags & large) != 0;
        float r = Qc.Random();
        item.Ammo[QuakeAmmo.Shells] = MathF.Floor(3f * r + 6f) * (big ? 2f : 1f);
        item.Ammo[QuakeAmmo.Nails] = MathF.Floor(5f * r + 12f) * (big ? 2f : 1f);
        if (big)
        {
            item.Ammo[QuakeAmmo.Rockets] = 2f;
            item.Ammo[QuakeAmmo.Cells] = 3f;
        }
        item.Edict.Skin = big ? 2f : 1f;
    }

    private static bool TouchBackpack(QuakeItem item, Entity player)
    {
        bool heldIsNew = item.Weapon != QuakeWeaponId.None && !QuakeWeaponRegistry.Has(player, item.Weapon);
        foreach ((QuakeAmmo kind, float amount) in item.Ammo) Qc.GiveAmmo(player, kind, amount);
        if (Shop.QuakeChallenges.Active(Shop.QuakeChallenge.Bonk)) heldIsNew = false;
        else foreach (QuakeWeaponId id in item.Weapons) QuakeWeaponRegistry.Give(player, id, ammo: false);
        if (heldIsNew) Notify(player, QuakeNotificationId.CenterItemWeaponGot, [QuakeWeapons.Get(item.Weapon).DisplayName]);
        PickupSound(player, "weapons/lock4.wav");
        EnableComboWeapons(player);
        if (heldIsNew && !(item.Weapon == QuakeWeaponId.Lightning && player.WaterLevel > 1)) SwitchTo(player, item.Weapon);
        FireTargets(item, player);
        Take(item, 0f);
        return true;
    }

    /// <summary>Places a filled backpack that a player or monster left behind; see <see cref="Backpack.Drop"/>.</summary>
    internal static QuakeItem PlaceBackpack(Entity owner, Vector3 origin, Action<QuakeItem> fill, string model)
    {
        Entity e = Qc.Spawn("item_backpack", origin);
        QuakeItemDef def = QuakeItems.Get(QuakeItemId.Backpack);
        QuakeItem item = new(e, def);
        Become(item, def);
        if (model.Length != 0) item.Model = model;
        item.Dropped = true;
        item.DroppedBy = owner;
        item.DropperWaitsUntil = Qc.Time + 0.5f;
        fill(item);
        Place(item);
        return item;
    }
}
