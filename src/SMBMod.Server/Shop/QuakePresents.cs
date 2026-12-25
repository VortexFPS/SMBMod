using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Items;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;
using Catalog = SMBMod.Shared.Catalogs;

namespace SMBMod.Server.Shop;

/// <summary>
/// Christmas (xmas.qc): nearly half of the ammunition boxes in a map are presents instead, or a tree. A present holds health,
/// a magic weapon, ammunition, or an angry elf.
/// </summary>
public static class QuakePresents
{
    public const string PresentClass = "xmas_present", TreeClass = "xmas_tree", ElfClass = "monster_elf";
    private const float ReplaceChance = 0.45f, TreeChance = 0.15f;
    private const int Wrappings = 10;

    /// <summary>Puts a monster of this class into the world. Whoever brings the Quake monsters fills it in; without it a present never holds an elf.</summary>
    public static Func<string, Vector3, Entity?>? SpawnMonster { get; set; }

    /// <summary>Boxes that stay ammunition unless the map turns out to be a Christmas map: its name is not known yet while it is read.</summary>
    private static readonly List<(Entity Box, Vector3 Origin)> s_boxes = [];

    internal static void Install(IServerModContext context)
    {
        s_boxes.Clear();
        context.AddHook(GameHooks.MapEntitySpawn, (ref GameHooks.MapEntitySpawnArgs args) =>
        {
            if (args.Handled || args.SpawnedEntity is not { } e || Catalog.QuakeItems.Find(args.ClassName)?.Kind != QuakeItemKind.Ammo) return false;
            if (QuakeSeasons.Now != QuakeSeason.Christmas)
            {
                s_boxes.Add((e, args.Origin));
                return false;
            }
            return args.Handled = Replace(e, args.Origin);
        }, HookOrder.First);
    }

    internal static void MapStarted()
    {
        if (QuakeSeasons.Now == QuakeSeason.Christmas)
            foreach ((Entity box, Vector3 origin) in s_boxes)
            {
                if (box.IsFreed) continue;
                Entity e = Qc.Spawn(PresentClass, origin);
                (e.Target, e.Target2, e.TargetName, e.Message, e.Angles) = (box.Target, box.Target2, box.TargetName, box.Message, box.Angles);
                if (Replace(e, origin)) Qc.Remove(box);
                else Qc.Remove(e);
            }
        s_boxes.Clear();
    }

    private static bool Replace(Entity e, Vector3 origin)
    {
        if (Qc.Random() >= ReplaceChance) return false;
        // The map may wait for this box to be taken, and nobody can take a tree.
        if (e.Target.Length == 0 && Qc.Random() < TreeChance) PlaceTree(e, origin);
        else PlacePresent(e, origin);
        return true;
    }

    /// <summary>Turns an entity into a present. What the map wanted to happen on pickup still happens.</summary>
    public static Entity PlacePresent(Entity e, Vector3 origin)
    {
        e.ClassName = PresentClass;
        Dress(e, "progs/kebby_xjgift.mdl", Solid.Trigger, new Vector3(16f, 16f, 56f), origin);
        e.Frame = Qc.RandomInt(Wrappings);
        e.Skin = Qc.RandomInt(Wrappings);
        e.Touch = static (self, other) =>
        {
            if (!Qc.IsPlayer(other) || !Qc.IsAlive(other) || other.Smb() is not { Cannon: null, BodyDouble: null }) return;
            Open(self, other, Qc.Random());
        };
        return e;
    }

    public static Entity PlaceTree(Entity e, Vector3 origin)
    {
        e.ClassName = TreeClass;
        Dress(e, "progs/balxj_tree_a.mdl", Solid.Not, new Vector3(16f, 16f, 16f), origin);
        e.ModelScale = 0.45f;
        Entity baubles = Qc.Spawn("xmas_decoration", origin);
        Api.Entities.SetModel(baubles, "progs/balxj_tree_baubles.mdl");
        baubles.ModelScale = e.ModelScale;
        baubles.Solid = Solid.Not;
        baubles.MoveType = MoveType.Follow;
        baubles.Aiment = e;
        return e;
    }

    private static void Dress(Entity e, string model, Solid solid, Vector3 maxs, Vector3 origin)
    {
        Api.Entities.SetModel(e, model);
        Api.Entities.SetSize(e, new Vector3(-16f, -16f, 0f), maxs);
        e.Solid = solid;
        e.MoveType = MoveType.Toss;
        e.TakeDamage = DamageMode.No;
        e.Smb().CanDrag = true;
        Api.Entities.SetOrigin(e, origin);
    }

    /// <summary>Gives what is inside; <paramref name="luck"/> from 0 to 1 decides what that is.</summary>
    internal static void Open(Entity present, Entity player, float luck)
    {
        if (luck < 0.25f)
        {
            Qc.Heal(player, 50f, ignoreMax: true);
            Qc.Sound(player, SoundChannel.TriggerAuto, "items/health1.wav");
        }
        else if (luck < 0.5f && !QuakeChallenges.Active(QuakeChallenge.Bonk)) GiveMagicWeapon(player);
        else if (luck < 0.75f || SpawnMonster?.Invoke(ElfClass, present.Origin + new Vector3(0f, 0f, 24f)) is null)
        {
            foreach ((Catalog.QuakeAmmo kind, float amount) in QuakeShopkeeper.Restock) Qc.GiveAmmo(player, kind, amount);
            Qc.Sound(player, SoundChannel.TriggerAuto, "weapons/lock4.wav");
        }
        present.Touch = null;
        present.Solid = Solid.Not;
        MapMover.UseTargets(present, player, null);
        Qc.Remove(present);
    }

    private static void GiveMagicWeapon(Entity player)
    {
        List<QuakeWeaponId> magic = [];
        foreach (QuakeWeaponDef def in QuakeWeapons.All)
            if (def.Has(QuakeWeaponFlags.Mana) && !def.Has(QuakeWeaponFlags.Champion) && !def.Has(QuakeWeaponFlags.NoSteal)) magic.Add(def.Id);
        QuakeWeaponId gift = magic[Qc.RandomInt(magic.Count)];
        bool isNew = !QuakeWeaponRegistry.Has(player, gift);
        QuakeWeaponRegistry.Give(player, gift, allowPair: SmbRules.Coop || SmbRules.Deathmatch == 2);
        Qc.Sound(player, SoundChannel.TriggerAuto, "weapons/pkup.wav");
        if (!isNew) return;
        QuakeItemManager.Notify(player, QuakeNotificationId.CenterItemWeaponGot, [QuakeWeapons.Get(gift).DisplayName]);
        QuakeItemManager.SwitchTo(player, gift);
    }
}
