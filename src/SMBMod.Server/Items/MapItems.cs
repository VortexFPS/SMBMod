using System.Numerics;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;

namespace SMBMod.Server.Items;

/// <summary>The invisible map entities of server/items.qc that give, take, test and drop items.</summary>
public static class MapItems
{
    public const string DropClass = "target_drop";

    public static readonly string[] ClassNames = ["target_items", "target_give", DropClass, "trigger_inventory", "misc_rune_indicator"];

    private const int Take = 1, Override = 2, Test = 8, Minimum = 16;
    private const int ItemInvisibility = 524288, ItemInvulnerability = 1048576, ItemSuit = 2097152, ItemQuad = 4194304;

    private static readonly (int Bit, QuakeWeaponId Weapon)[] ClassicWeapons =
    [
        (1, QuakeWeaponId.Shotgun), (2, QuakeWeaponId.SuperShotgun), (4, QuakeWeaponId.Nailgun), (8, QuakeWeaponId.SuperNailgun),
        (16, QuakeWeaponId.GrenadeLauncher), (32, QuakeWeaponId.RocketLauncher), (64, QuakeWeaponId.Lightning), (4096, QuakeWeaponId.Axe),
    ];

    private static readonly (int Bit, QuakeStatusEffectId Effect)[] ItemEffects =
    [
        (ItemInvisibility, QuakeStatusEffectId.Invisibility), (ItemInvulnerability, QuakeStatusEffectId.Invulnerability),
        (ItemSuit, QuakeStatusEffectId.Biosuit), (ItemQuad, QuakeStatusEffectId.Quad),
    ];

    /// <summary>An inventory change a map asks for. Zero means "leave alone" and -1 means "none".</summary>
    private sealed class Order
    {
        public int Flags, Items, ServerFlags;
        public float Health, Armor, Seconds;
        public QuakeArmor ArmorType;
        public QuakeWeaponId Weapon;
        public (QuakeAmmo Kind, float Amount)[] Ammo = [];
        public string Sound = "";
        public bool Has(int flag) => (Flags & flag) != 0;
        public int Keys => Number(Items) & ~(ItemInvisibility | ItemInvulnerability | ItemSuit | ItemQuad);
    }

    private static int Number(int value) => Math.Max(0, value);
    private static float Number(float value) => MathF.Max(0f, value);

    public static bool SpawnFromMap(MapEntitySpawnContext map)
    {
        Entity e = map.Entity ??= Qc.Spawn(map.ClassName, map.Origin);
        SmbStates.Forget(e);
        switch (map.ClassName.ToLowerInvariant())
        {
            case "target_items" or "target_give":
                Order order = Read(map, map.GetInt("spawnflags"));
                e.Use = (self, actor) => Run(self, actor, order);
                return true;
            case DropClass:
                e.Use = static (self, _) =>
                {
                    foreach (string name in (string[])[self.Target, self.Target2, self.Target3, self.Target4])
                        if (name.Length != 0) DropAll(name);
                };
                return true;
            case "trigger_inventory":
                // Its own flag 1 means "do not take what was tested for".
                int flags = map.GetInt("spawnflags");
                Inventory(e, Read(map, Test | ((flags & 1) == 0 ? Take : 0)), map.GetFloat("wait"));
                return true;
            case "misc_rune_indicator":
                RuneIndicator(e, map.GetInt("spawnflags"));
                return true;
            default:
                return false;
        }
    }

    private static Order Read(MapEntitySpawnContext map, int flags)
    {
        Order order = new()
        {
            Flags = flags, Health = map.GetFloat("health"), Armor = map.GetFloat("armorvalue"), Sound = map.GetString("noise"),
            ServerFlags = map.GetInt("svflags"), Seconds = map.GetFloat("length") is > 0f and var seconds ? seconds : 30f,
            ArmorType = map.GetFloat("armortype") switch
            {
                >= 0.7f => QuakeArmor.Red, >= 0.5f => QuakeArmor.Yellow, >= 0.3f => QuakeArmor.Green, _ => QuakeArmor.None,
            },
            Ammo = [.. QuakeItemManager.AmmoKeys.Select(k => (k.Kind, map.GetFloat(k.Key))).Where(a => a.Item2 != 0f)],
        };
        int weapon = map.GetInt("weapon"), items = map.GetInt("items");
        order.Weapon = ClassicWeapons.FirstOrDefault(w => w.Bit == weapon).Weapon;
        if (order.Weapon == QuakeWeaponId.None && weapon > 0 && weapon <= QuakeWeapons.Count) order.Weapon = (QuakeWeaponId)weapon;
        if (items > 0)
        {
            foreach ((int bit, QuakeWeaponId id) in ClassicWeapons)
                if ((items & bit) != 0)
                {
                    order.Weapon = id;
                    items &= ~bit;
                }
            const int gameKey1 = 131072, gameKey2 = 262144, ammoBits = 256 | 512 | 1024 | 2048;
            bool silver = (items & gameKey1) != 0, gold = (items & gameKey2) != 0;
            items &= ~(ammoBits | gameKey1 | gameKey2);
            if (silver) items |= (int)QuakeItems.Get(QuakeItemId.SilverKey).Amount;
            if (gold) items |= (int)QuakeItems.Get(QuakeItemId.GoldKey).Amount;
        }
        order.Items = items;
        return order;
    }

    // ---- target_items -------------------------------------------------------------------------------------------------

    private static void Run(Entity self, Entity? player, Order order)
    {
        if (player is null || !Qc.IsPlayer(player) || !Qc.IsAlive(player)) return;
        if (order.Has(Override)) Set(player, self, order);
        else if (order.Has(Test) || order.Has(Take))
        {
            bool ok = order.Has(Test) ? Matches(player, order) != order.Has(Take) : Remove(player, self, order);
            if (!ok)
            {
                if (self.Message.Length != 0) MapMover.Centerprint(player, self.Message);
                return;
            }
            // The message is only for the player who lacks something.
            string message = self.Message;
            self.Message = "";
            MapMover.UseTargets(self, player, null);
            self.Message = message;
        }
        else Give(player, order);
        if (order.Sound.Length != 0) Qc.Sound(player, SoundChannel.TriggerAuto, order.Sound);
    }

    private static void Give(Entity player, Order order)
    {
        bool least = order.Has(Minimum);
        float health = Qc.Health(player);
        if (order.Health > 0f && (!least || order.Health > health)) Qc.Heal(player, least ? order.Health - health : order.Health, ignoreMax: true);
        if (Number(order.Armor) > player.GetResource(ResourceType.Armor))
            QuakeItemManager.SetArmor(player, order.ArmorType == QuakeArmor.None ? QuakeArmor.Green : order.ArmorType, order.Armor);
        foreach ((QuakeAmmo kind, float amount) in order.Ammo)
            Qc.GiveAmmo(player, kind, least ? Number(amount) - Qc.Ammo(player, kind) : Number(amount));
        SmbRules.ServerFlags |= Number(order.ServerFlags);
        foreach ((int bit, QuakeStatusEffectId effect) in ItemEffects)
            if ((Number(order.Items) & bit) != 0) StatusEffectManager.Apply(player, effect, order.Seconds);
        player.Smb().Keys |= order.Keys;
        if (order.Weapon == QuakeWeaponId.None) return;
        QuakeWeaponRegistry.Give(player, order.Weapon, ammo: false, allowPair: true);
        QuakeItemManager.SwitchTo(player, order.Weapon);
    }

    private static bool Matches(Entity player, Order order)
    {
        SmbState s = player.Smb();
        if (order.Health > 0f && order.Health > Qc.Health(player) || order.Armor > player.GetResource(ResourceType.Armor)) return false;
        if (QuakeItems.ArmorStrength(order.ArmorType) > QuakeItems.ArmorStrength(s.Armor)) return false;
        int runes = Number(order.ServerFlags);
        if ((SmbRules.ServerFlags & runes) != runes || (s.Keys & order.Keys) != order.Keys) return false;
        foreach ((QuakeAmmo kind, float amount) in order.Ammo)
            if (amount > Qc.Ammo(player, kind)) return false;
        foreach ((int bit, QuakeStatusEffectId effect) in ItemEffects)
            if ((Number(order.Items) & bit) != 0 && !Qc.HasEffect(player, effect)) return false;
        return order.Weapon == QuakeWeaponId.None || QuakeWeaponRegistry.Has(player, order.Weapon);
    }

    private static bool Remove(Entity player, Entity self, Order order)
    {
        if (!order.Has(Minimum) && !Matches(player, order)) return false;
        SmbState s = player.Smb();
        if (order.Armor > 0f) QuakeItemManager.SetArmor(player, s.Armor, player.GetResource(ResourceType.Armor) - order.Armor);
        if (order.Health > 0f)
        {
            Qc.Damage(player, self, player, MathF.Min(Qc.Health(player), order.Health), "hurttrigger");
            if (!Qc.IsAlive(player)) return false;
        }
        SmbRules.ServerFlags &= ~Number(order.ServerFlags);
        foreach ((QuakeAmmo kind, float amount) in order.Ammo) Qc.SetAmmo(player, kind, Qc.Ammo(player, kind) - Number(amount));
        foreach ((int bit, QuakeStatusEffectId effect) in ItemEffects)
            if ((Number(order.Items) & bit) != 0) StatusEffectManager.Remove(player, effect, EffectRemoval.Clear);
        s.Keys &= ~order.Keys;
        if (order.Weapon == QuakeWeaponId.None) return true;
        if (!s.Dual.Remove(order.Weapon)) QuakeWeaponRegistry.Take(player, order.Weapon);
        s.Collected.Remove(order.Weapon);
        return true;
    }

    private static void Set(Entity player, Entity self, Order order)
    {
        SmbState s = player.Smb();
        if (order.Health > 0f) player.SetResourceExplicit(ResourceType.Health, order.Health);
        if (order.Armor != 0f)
            QuakeItemManager.SetArmor(player, order.ArmorType != QuakeArmor.None ? order.ArmorType
                : order.Armor > 150f ? QuakeArmor.Red : order.Armor > 100f ? QuakeArmor.Yellow : QuakeArmor.Green, order.Armor);
        else if (order.ArmorType != QuakeArmor.None && player.GetResource(ResourceType.Armor) > 0f) s.Armor = order.ArmorType;
        if (order.ServerFlags != 0) SmbRules.ServerFlags = Number(order.ServerFlags);
        foreach ((QuakeAmmo kind, float amount) in order.Ammo)
            Qc.SetAmmo(player, kind, MathF.Min(Number(amount), QuakeItems.AmmoLimit(kind, Qc.HasPassive(player, QuakePassive.AmmoPouch))));
        if (order.Items != 0)
        {
            foreach ((int bit, QuakeStatusEffectId effect) in ItemEffects)
                if ((Number(order.Items) & bit) != 0) StatusEffectManager.Apply(player, effect, order.Seconds);
                else StatusEffectManager.Remove(player, effect, EffectRemoval.Clear);
            s.Keys = order.Keys;
        }
        if (order.Health < 0f) Qc.Damage(player, self, player, Qc.Health(player), "hurttrigger");
    }

    // ---- the others ---------------------------------------------------------------------------------------------------

    private static void DropAll(string targetName)
    {
        foreach (Entity it in (Api.Entities.All ?? []).ToArray())
        {
            if (it.IsFreed || it.TargetName != targetName || it.Smb().Item is not { } item || (item.Flags & QuakeItemManager.FlagSuspended) == 0) continue;
            item.Flags &= ~QuakeItemManager.FlagSuspended;
            it.Solid = Solid.Trigger;
            it.MoveType = MoveType.Toss;
            Qc.LeaveGround(it);
            it.Velocity = Vector3.UnitZ;
        }
    }

    /// <summary>
    /// <c>trigger_inventory</c>, an old name for a trigger that every player can set off for themselves with a
    /// <c>target_items</c> test behind it. Both are one entity here.
    /// </summary>
    private static void Inventory(Entity e, Order order, float wait)
    {
        MapMover.InitTrigger(e);
        Dictionary<Entity, float> next = [];
        float pause = wait == 0f ? 0.2f : wait;
        e.Use = (self, actor) => Run(self, actor, order);
        e.Touch = (self, other) =>
        {
            if (!Qc.IsPlayer(other) || !Qc.IsAlive(other) || next.TryGetValue(other, out float at) && Qc.Time < at) return;
            next[other] = pause < 0f ? float.PositiveInfinity : Qc.Time + pause;
            Run(self, other, order);
        };
    }

    /// <summary>A picture of a rune that is faint until the players own that rune, and then fires its targets.</summary>
    private static void RuneIndicator(Entity e, int flags)
    {
        const int active = 64, all = 63;
        int runes = (flags & all) == 0 ? 1 : flags & all, rune = BitOperations.TrailingZeroCount(runes), bit = 1 << rune;
        Api.Entities.SetModel(e, $"progs/mg1_rune{rune + 1}.mdl");
        e.Use = static (self, actor) =>
        {
            self.Alpha = 1f;
            MapMover.UseTargets(self, actor, null);
        };
        if ((flags & active) != 0 || (SmbRules.ServerFlags & bit) != 0) Qc.ThinkIn(e, 0.2f, static self => MapMover.UseTargets(self, null, null));
        else e.Alpha = 0.2f;
    }
}
