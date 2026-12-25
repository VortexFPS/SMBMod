using SMBMod.Server.Core;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;

namespace SMBMod.Server.Monsters;

/// <summary>Marks a script variable that starts over on every map.</summary>
[AttributeUsage(AttributeTargets.Field)]
internal sealed class MapStateAttribute : Attribute;

/// <summary>What hurt somebody: the monsters' own causes (<c>Monsters.Table.cs</c>) and those of the rest of the game.</summary>
internal static partial class DeathType
{
    internal static readonly string Checkpoint = QuakeDeath.HostName(QuakeDeathType.Checkpoint);
    internal static readonly string Crush = QuakeDeath.HostName(QuakeDeathType.Crush);
    internal static readonly string Discharge = QuakeDeath.HostName(QuakeDeathType.Discharge);
    internal static readonly string Drown = QuakeDeath.HostName(QuakeDeathType.Drown);
    internal static readonly string Fireball = QuakeDeath.HostName(QuakeDeathType.Fireball);
    internal static readonly string Generic = QuakeDeath.HostName(QuakeDeathType.Generic);
    internal static readonly string GoatBonk = QuakeDeath.HostName(QuakeDeathType.GoatBonk);
    internal static readonly string Hurttrigger = QuakeDeath.HostName(QuakeDeathType.HurtTrigger);
    internal static readonly string Kill = QuakeDeath.HostName(QuakeDeathType.Kill);
    internal static readonly string Lava = QuakeDeath.HostName(QuakeDeathType.Lava);
    internal static readonly string Mimeball = QuakeDeath.HostName(QuakeDeathType.MimeBall);
    internal static readonly string SlimeLiquid = QuakeDeath.HostName(QuakeDeathType.Slime);
    internal static readonly string Swallow = QuakeDeath.HostName(QuakeDeathType.Swallow);
    internal static readonly string Telefrag = QuakeDeath.HostName(QuakeDeathType.Telefrag);
    internal static readonly string Trap = QuakeDeath.HostName(QuakeDeathType.Trap);
    internal static readonly string Void = QuakeDeath.HostName(QuakeDeathType.Void);

    internal static string Of(QuakeWeaponId weapon) => Qc.DeathTypeOf(weapon);

    /// <summary>The same cause, dealt by magic.</summary>
    internal static string Magic(string cause) => $"{cause}|{QuakeDeath.MagicHit}";
}

/// <summary>The QuakeC weapon flags the monster scripts ask about.</summary>
internal static class WeaponBit
{
    internal const int Hitundead = 1 << 7, Melee = 1 << 9, Nosteal = 1 << 10, Music = 1 << 14;
}

/// <summary>A list of entities that forgets the removed ones.</summary>
internal sealed class EntList
{
    private readonly List<Ent> _all = [];

    internal void Push(Ent e)
    {
        if (e && !_all.Contains(e)) _all.Add(e);
    }

    internal void Remove(Ent e) => _all.Remove(e);
    internal bool Contains(Ent e) => _all.Contains(e);
    internal void Clear() => _all.Clear();

    internal List<Ent> Living()
    {
        _all.RemoveAll(static e => !e);
        return [.. _all];
    }
}

internal static class Lists
{
    internal static readonly EntList Bossbars = new(), Brainparts = new(), Damagedbycontents = new(), Monsters = new(),
        Moveables = new(), Planteraparts = new(), Primeparts = new(), Projectiles = new();

    internal static void Clear()
    {
        foreach (EntList list in (ReadOnlySpan<EntList>)[Bossbars, Brainparts, Damagedbycontents, Monsters, Moveables, Planteraparts, Primeparts, Projectiles])
            list.Clear();
    }
}

/// <summary>Limbs that several scripts handle with the same code.</summary>
internal static class Slot
{
    internal static readonly EntitySlot None = new(static _ => Ent.World, static (_, _) => { });
    internal static readonly EntitySlot GolemFistl = new(static e => e.GolemFistl, static (e, v) => e.GolemFistl = v);
    internal static readonly EntitySlot GolemFistr = new(static e => e.GolemFistr, static (e, v) => e.GolemFistr = v);
    internal static readonly EntitySlot PumpkingHead = new(static e => e.PumpkingHead, static (e, v) => e.PumpkingHead = v);
    internal static readonly EntitySlot PumpkingSwordl = new(static e => e.PumpkingSwordl, static (e, v) => e.PumpkingSwordl = v);
    internal static readonly EntitySlot PumpkingSwordr = new(static e => e.PumpkingSwordr, static (e, v) => e.PumpkingSwordr = v);
    internal static readonly EntitySlot PumpkingVinel1 = new(static e => e.PumpkingVinel1, static (e, v) => e.PumpkingVinel1 = v);
    internal static readonly EntitySlot PumpkingVinel2 = new(static e => e.PumpkingVinel2, static (e, v) => e.PumpkingVinel2 = v);
    internal static readonly EntitySlot PumpkingViner1 = new(static e => e.PumpkingViner1, static (e, v) => e.PumpkingViner1 = v);
    internal static readonly EntitySlot PumpkingViner2 = new(static e => e.PumpkingViner2, static (e, v) => e.PumpkingViner2 = v);
    internal static readonly EntitySlot SkeletronElbowl = new(static e => e.SkeletronElbowl, static (e, v) => e.SkeletronElbowl = v);
    internal static readonly EntitySlot SkeletronElbowr = new(static e => e.SkeletronElbowr, static (e, v) => e.SkeletronElbowr = v);
    internal static readonly EntitySlot SkeletronForearml = new(static e => e.SkeletronForearml, static (e, v) => e.SkeletronForearml = v);
    internal static readonly EntitySlot SkeletronForearmr = new(static e => e.SkeletronForearmr, static (e, v) => e.SkeletronForearmr = v);
    internal static readonly EntitySlot SkeletronHandl = new(static e => e.SkeletronHandl, static (e, v) => e.SkeletronHandl = v);
    internal static readonly EntitySlot SkeletronHandr = new(static e => e.SkeletronHandr, static (e, v) => e.SkeletronHandr = v);
    internal static readonly EntitySlot Sprite = new(static e => e.Sprite, static (e, v) => e.Sprite = v);

    /// <summary>The hand that holds the weapon.</summary>
    internal static readonly EntitySlot Weapon = new(static e => e.WeaponHand, static (_, _) => { });
}

/// <summary>The settings of the monsters.</summary>
internal static class Cvars
{
    private static readonly List<QuakeCvar> Registered = [];

    private static readonly QuakeCvar
        CvarCorpseRemoval = Add("sv_quake_corpse_removal", "0", "Bodies of monsters disappear after 30 to 60 seconds"),
        CvarBossbars = Add("sv_quake_bossbars", "2", "Health bars of bosses: 0 none, 2 on the screen of everybody near"),
        CvarChiefRange = Add("sv_quake_chief_range", "750", "Distance within which monsters notice a player who is the Chief"),
        CvarCthulhuZoidberg = Add("sv_quake_cthulhu_zoidberg", "0", "Cthulhu always is Zoidberg"),
        CvarEyeBrake = Add("sv_quake_demon_eye_speed_brake", "1.5", "How fast a demon eye slows down after a miss"),
        CvarEyeChase = Add("sv_quake_demon_eye_speed_chase", "300", "Speed of a demon eye that chases somebody"),
        CvarEyeIdle = Add("sv_quake_demon_eye_speed_idle", "200", "Speed of a demon eye that wanders"),
        CvarEyeTurnrate = Add("sv_quake_demon_eye_turnrate", "0.04", "How sharply a demon eye turns"),
        CvarDevourerFaderate = Add("sv_quake_devourer_faderate", "15", "How fast the Devourer fades in and out"),
        CvarEmpressEnraged = Add("sv_quake_empress_enraged", "0", "The Empress of Light always is enraged"),
        CvarEyeSpeed = Add("sv_quake_eye_speed", "0.3", "Turn speed of the watching eyes"),
        CvarFriendlyfireVirtual = Add("g_quake_friendlyfire_virtual", "0", "Friendly fire only is shown, not dealt"),
        CvarGremlinNew = Add("sv_quake_gremlin_new", "0", "Gremlins use the look and attacks of their remake"),
        CvarNonightmare = Add("sv_quake_nonightmare", "bored2_fw eod7 zigisp1 markiesm1 r2m1 hip2m4 r1m2 mcj_higo hcmsp1", "Maps whose monsters keep their hard skill attack rate on nightmare"),
        CvarNameplates = Add("sv_quake_nameplates", "1", "Send the name and health of the monsters a player sees"),
        CvarSeason = Add("sv_quake_season", "-1", "What the monsters wear: 0 nothing special, 1 Christmas, 2 Halloween, -1 by the date"),
        CvarPetsTeleport = Add("sv_quake_pets_teleport", "1", "Charmed monsters teleport back to their owner when they are left behind"),
        CvarFlockForce = Add("sv_quake_twins_flock_force", "15", "How strongly the minions of the Twins stay together"),
        CvarFlockRadius = Add("sv_quake_twins_flock_radius", "1200", "Distance within which the minions of the Twins notice each other"),
        CvarFlockSeparation = Add("sv_quake_twins_flock_separation_force", "25", "How strongly the minions of the Twins keep apart"),
        CvarFlockStandoff = Add("sv_quake_twins_flock_standoff", "600", "Distance at which the minions of the Twins keep apart");

    internal static float Bossbars => CvarBossbars.Value;
    internal static float ChiefRange => CvarChiefRange.Value;
    internal static bool CorpseRemoval => CvarCorpseRemoval.Bool;
    internal static bool CthulhuZoidberg => CvarCthulhuZoidberg.Bool;
    internal static float DemonEyeSpeedBrake => CvarEyeBrake.Value;
    internal static float DemonEyeSpeedChase => CvarEyeChase.Value;
    internal static float DemonEyeSpeedIdle => CvarEyeIdle.Value;
    internal static float DemonEyeTurnrate => CvarEyeTurnrate.Value;
    internal static float DevourerFaderate => CvarDevourerFaderate.Value;
    internal static bool EmpressEnraged => CvarEmpressEnraged.Bool;
    internal static float EyeSpeed => CvarEyeSpeed.Value;
    internal static bool GFriendlyfireVirtual => CvarFriendlyfireVirtual.Bool;
    internal static bool GremlinNew => CvarGremlinNew.Bool;
    internal static string Nonightmare => CvarNonightmare.Text;
    internal static bool Nameplates => CvarNameplates.Bool;
    /// <summary>One of the <c>Season*</c> numbers, or below 0 to go by the date.</summary>
    internal static float Season => CvarSeason.Value;
    internal static bool PetsTeleport => CvarPetsTeleport.Bool;
    internal static float Recoil => SmbRules.Recoil;
    /// <summary>How far monsters lead their shots; not a setting here.</summary>
    internal const float SvAim = 2f;
    internal static float SvGravity => QuakeCvars.Gravity.Value;
    internal static float SvStepheight => QuakeCvars.StepHeight.Value;
    internal static float TwinsFlockForce => CvarFlockForce.Value;
    internal static float TwinsFlockRadius => CvarFlockRadius.Value;
    internal static float TwinsFlockSeparationForce => CvarFlockSeparation.Value;
    internal static float TwinsFlockStandoff => CvarFlockStandoff.Value;

    internal static IReadOnlyList<QuakeCvar> All => Registered;

    private static QuakeCvar Add(string name, string value, string help)
    {
        var cvar = new QuakeCvar(name, value, help);
        Registered.Add(cvar);
        return cvar;
    }
}
