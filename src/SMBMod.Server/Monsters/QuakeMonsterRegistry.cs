using System.Collections.Frozen;
using System.Numerics;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Shared.Catalogs.QuakeMonsterId;

namespace SMBMod.Server.Monsters;

/// <summary>What part a monster plays in a wave of the Horde.</summary>
public enum QuakeHordeTier : byte
{
    /// <summary>Never part of a wave.</summary>
    None,
    Fodder,
    Elite,
    Boss,
}

/// <summary>Which of the map's spawn points a wave uses for a monster.</summary>
public enum QuakeHordeSpot : byte
{
    /// <summary><c>info_monster_start</c></summary>
    Ground,
    /// <summary><c>info_monster_start_ranged</c></summary>
    Ranged,
    /// <summary><c>info_monster_start_flying</c></summary>
    Flying,
    /// <summary><c>info_monster_start_boss</c></summary>
    Boss,
}

/// <summary>
/// Every monster of the mod: look one up by any of its names, pick those for an ally or a wave, and bring one into the
/// running map.
/// </summary>
public static class QuakeMonsterRegistry
{
    /// <summary>The health limits of monsters in a wave, for the first waves and up to wave nine after that.</summary>
    public const float WaveHealthEarly = 1750f, WaveHealthLate = 3000f;

    /// <summary>What the monsters of the waves have in common, so that their shots pass each other.</summary>
    private const string ClipgroupHorde = "horde";

    // The squads of the modpack's own horde.qc.
    private static readonly FrozenSet<QuakeMonsterId>
        FodderSquads = Set(AxeGrunt, BulletKin, CheddarGoblin, Enforcer, Gremlin, Grunt, Jim, KamikazeGrunt, Knight, Rottweiler, Scrag, Zombie),
        EliteSquads = Set(Arachnofloyd, Bambler, Bender, Biter, Blister, Boil, Cacodemon, Centroid, Cook, Dalek, DarkKnight, DemonEye, Drole,
            Edie, Elf, Floyd, FuryKnight, Gargoyle, Gaunt, Grenling, HammerOgre, HellKnight, Justice, Kangaroo, LightningEnforcer, MaceOgre,
            Mancubus, Mutant, Norb, Octa, Ogre, PhantomSwordsman, Raindeer, Santa, Skaarj, SkullWizard, Wrath),
        BossSquads = Set(Amalgam, Armagon, Blud, BogLord, Cthulhu, Destroyer, Eidolon, EyeOfCthulhu, Fiend, Goroth, Guardian, Gug, IceGolem,
            IceQueen, Ithagnal, Judicator, Juggernaut, JungleGolem, KingSlime, Legond, Minotaur, MourningWood, Overlord, Plantera, Pumpking,
            QueenBee, Sam, Shambler, Skeletron, SkeletronPrime, SuperChicken, Thomas, Tortoise, Volkerh, Vore, Zerstorer),
        RangedSquads = Set(Arachnofloyd, Bender, BulletKin, Centroid, Cook, Dalek, Edie, Enforcer, Floyd, LightningEnforcer, Mancubus, Norb,
            Ogre, Skaarj),
        FlyingSquads = Set(Amalgam, Cacodemon, DemonEye, Destroyer, EyeOfCthulhu, Gargoyle, Gaunt, Grenling, IceQueen, Jim, Octa, Plantera,
            Pumpking, QueenBee, Scrag, Skeletron, SkeletronPrime, Volkerh),
        BossSpotSquads = Set(Armagon, Bambler, Blud, BogLord, Cthulhu, Drole, Eidolon, Goroth, Guardian, Gug, HellKnight, IceGolem, Ithagnal,
            Judicator, Juggernaut, JungleGolem, Justice, KingSlime, Legond, Minotaur, MourningWood, Mutant, Overlord, Shambler, SuperChicken,
            Thomas, Vore, Wrath, Zerstorer),
        ArmySquads = Set(Arachnofloyd, AxeGrunt, Bender, Blister, Boil, BulletKin, Centroid, CheddarGoblin, Cook, Dalek, Edie, Elf, Enforcer,
            Floyd, Gremlin, Grunt, HammerOgre, Jim, KamikazeGrunt, LightningEnforcer, MaceOgre, Mancubus, Norb, Ogre, PhantomSwordsman,
            Raindeer, Rottweiler, Santa, Skaarj);

    private static readonly QuakeMonsterDef[] Defs = QuakeMonsters.All.ToArray();
    private static readonly FrozenDictionary<string, QuakeMonsterDef> Classes = Defs
        .SelectMany(static def => def.Aliases.Prepend(def.MapClassname).Select(name => (name, def)))
        .Where(static pair => pair.name.Length > 0)
        .ToFrozenDictionary(static pair => pair.name, static pair => pair.def, StringComparer.OrdinalIgnoreCase);
    private static readonly FrozenDictionary<string, QuakeMonsterDef> NetNames = Defs
        .DistinctBy(static def => def.NetName, StringComparer.OrdinalIgnoreCase)
        .ToFrozenDictionary(static def => def.NetName, StringComparer.OrdinalIgnoreCase);

    private static FrozenSet<QuakeMonsterId> Set(params QuakeMonsterId[] ids) => ids.ToFrozenSet();

    // ---- looking up -------------------------------------------------------------------------------------------------------

    /// <summary>All of them, in the order of the modpack.</summary>
    public static IReadOnlyList<QuakeMonsterDef> All => Defs;

    /// <summary>Those that can be called to fight for a player.</summary>
    public static IReadOnlyList<QuakeMonsterDef> Summonable { get; } = [.. Defs.Where(static def => def.Has(QuakeMonsterFlags.Summonable))];

    /// <summary>The map entities that place a monster, with the variants.</summary>
    public static IReadOnlyCollection<string> Classnames => Classes.Keys;

    public static QuakeMonsterDef? ById(QuakeMonsterId id) => id != None && (int)id <= Defs.Length ? QuakeMonsters.Get(id) : null;

    /// <summary>By the short name wave lists use, such as <c>demon</c>.</summary>
    public static QuakeMonsterDef? ByNetName(string? name) => name is not null && NetNames.TryGetValue(name, out QuakeMonsterDef? def) ? def : null;

    /// <summary>By the name of a map entity, such as <c>monster_demon1</c>.</summary>
    public static QuakeMonsterDef? ByClassname(string? name) => name is not null && Classes.TryGetValue(name, out QuakeMonsterDef? def) ? def : null;

    /// <summary>By any name: map entity, short name, or the short name with <c>monster_</c> in front.</summary>
    public static QuakeMonsterDef? Find(string? name)
        => ByClassname(name) ?? ByNetName(name)
            ?? (name is not null && name.StartsWith("monster_", StringComparison.OrdinalIgnoreCase) ? ByNetName(name["monster_".Length..]) : null);

    /// <summary>What kind of monster an entity is, or null when it is none of the mod's.</summary>
    public static QuakeMonsterDef? Of(Entity? entity) => entity is null || Ent.Of(entity).Monsterdef.Id is var id && id == None ? null : QuakeMonsters.Get(id);

    /// <summary>What a monster is doing now; <see cref="QuakeMonsterState.Idle"/> for anything that is no monster.</summary>
    public static QuakeMonsterState StateOf(Entity? entity) => Of(entity) is null ? QuakeMonsterState.Idle : Ent.Of(entity!).MonsterState;

    // ---- waves ------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// The part a monster plays in the Horde. The modpack's waves name 85 monsters; the others follow from how tough they
    /// are, and those that cannot stand in a wave have none.
    /// </summary>
    public static QuakeHordeTier HordeTier(QuakeMonsterDef def)
    {
        ArgumentNullException.ThrowIfNull(def);
        if (FodderSquads.Contains(def.Id)) return QuakeHordeTier.Fodder;
        if (EliteSquads.Contains(def.Id)) return QuakeHordeTier.Elite;
        if (BossSquads.Contains(def.Id)) return QuakeHordeTier.Boss;
        const QuakeMonsterFlags Unfit = QuakeMonsterFlags.Hidden | QuakeMonsterFlags.Part | QuakeMonsterFlags.Decoy | QuakeMonsterFlags.Controller
            | QuakeMonsterFlags.Swim;
        if (def.Id == None || (def.Flags & Unfit) != 0) return QuakeHordeTier.None;
        return def.Has(QuakeMonsterFlags.Boss) ? QuakeHordeTier.Boss
            : def.Has(QuakeMonsterFlags.Miniboss) || def.Health >= 300f ? QuakeHordeTier.Elite : QuakeHordeTier.Fodder;
    }

    /// <summary>One of the squads the modpack ships, rather than one placed by <see cref="HordeTier"/>.</summary>
    public static bool IsDefaultSquad(QuakeMonsterId id) => FodderSquads.Contains(id) || EliteSquads.Contains(id) || BossSquads.Contains(id);

    /// <summary>Comes in the waves that are made of soldiers and ogres only.</summary>
    public static bool IsArmy(QuakeMonsterId id) => ArmySquads.Contains(id);

    /// <summary>Which spawn points a wave uses for a monster.</summary>
    public static QuakeHordeSpot HordeSpot(QuakeMonsterDef def)
    {
        ArgumentNullException.ThrowIfNull(def);
        if (FlyingSquads.Contains(def.Id)) return QuakeHordeSpot.Flying;
        if (RangedSquads.Contains(def.Id)) return QuakeHordeSpot.Ranged;
        if (BossSpotSquads.Contains(def.Id)) return QuakeHordeSpot.Boss;
        if (IsDefaultSquad(def.Id)) return QuakeHordeSpot.Ground;
        return def.Has(QuakeMonsterFlags.Fly) ? QuakeHordeSpot.Flying
            : HordeTier(def) == QuakeHordeTier.Boss ? QuakeHordeSpot.Boss
            : def.AttackRange > 0f && def.MeleeRange == 0f ? QuakeHordeSpot.Ranged : QuakeHordeSpot.Ground;
    }

    /// <summary>The monsters of one tier.</summary>
    /// <param name="tier">The part they play.</param>
    /// <param name="defaultSquads">Only those of the modpack's own waves.</param>
    /// <param name="army">Only those of an army wave.</param>
    public static IEnumerable<QuakeMonsterDef> OfTier(QuakeHordeTier tier, bool defaultSquads = false, bool army = false)
        => Defs.Where(def => HordeTier(def) == tier && (!defaultSquads || IsDefaultSquad(def.Id)) && (!army || IsArmy(def.Id)));

    /// <summary>What the waves count from: harder skills start further on.</summary>
    public static int EffectiveWave(int wave, int skill) => Math.Max(1, wave) + (skill >= 3 ? 6 : skill >= 2 ? 3 : 0);

    /// <summary>Every third wave is made of soldiers and ogres only.</summary>
    public static bool IsArmyWave(int wave, int skill) => (EffectiveWave(wave, skill) + 2) % 3 == 0;

    /// <summary>Every monster that can come in a wave: the elite from the second effective wave on, bosses in every third.</summary>
    public static IEnumerable<QuakeMonsterDef> ForWave(int wave, int skill, bool defaultSquads = true)
    {
        int effective = EffectiveWave(wave, skill);
        bool army = IsArmyWave(wave, skill);
        IEnumerable<QuakeMonsterDef> squads = OfTier(QuakeHordeTier.Fodder, defaultSquads, army);
        if (effective > 1) squads = squads.Concat(OfTier(QuakeHordeTier.Elite, defaultSquads, army));
        if (wave % 9 == 0 || effective % 3 == 0) squads = squads.Concat(OfTier(QuakeHordeTier.Boss, defaultSquads));
        return squads;
    }

    // ---- bringing one into the map ----------------------------------------------------------------------------------------

    /// <summary>
    /// Places a monster in the running map with its feet at <paramref name="origin"/>. Null when it cannot be there.
    /// </summary>
    /// <param name="enemy">Whom it attacks at once; without one it stands until it notices somebody.</param>
    public static Entity? Spawn(QuakeMonsterId id, Vector3 origin, Vector3 angles = default, Entity? enemy = null)
    {
        Ent monster = SpawnEntity("monster");
        monster.Enemy = Ent.Of(enemy);
        return Finish(monster, origin, angles, id);
    }

    /// <summary>
    /// Places a monster of a wave: it goes straight for <paramref name="enemy"/>, does not get in the way of the others of the
    /// wave, and has no more than <paramref name="maxHealth"/> (0 for no limit). Dummies are refused.
    /// </summary>
    /// <param name="manager">What runs the waves; becomes the owner.</param>
    public static Entity? SpawnForWave(QuakeMonsterId id, Vector3 origin, Vector3 angles, Entity? enemy, float maxHealth = 0f, Entity? manager = null)
    {
        if (ById(id) is not { } def || def.Has(QuakeMonsterFlags.Decoy)) return null;
        Ent monster = SpawnEntity("monster");
        monster.Enemy = Ent.Of(enemy);
        monster.Clipgroup = ClipgroupHorde;
        monster.Category = QuakeMonsterAi.CategoryMonster;
        if (Finish(monster, origin, angles, id) is not { } host) return null;
        if (maxHealth > 0f && monster.Health > maxHealth) monster.Health = monster.MaxHealth = maxHealth;
        if (manager is not null) monster.Owner = Ent.Of(manager);
        SpawnTdeath(monster.Origin, monster);
        return host;
    }

    /// <summary>
    /// Brings a friend of <paramref name="owner"/>: green, on the owner's side in every fight, and at their heels when nobody
    /// is around to attack. Friends are no part of the map's count.
    /// </summary>
    /// <param name="id">What to bring; <see cref="QuakeMonsterId.None"/> for a random one that suits the place.</param>
    public static Entity? SpawnAlly(QuakeMonsterId id, Vector3 origin, Entity owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        Ent actor = Ent.Of(owner), monster = SpawnEntity("monster");
        monster.Flags |= QuakeMonsterAi.FlClone;
        monster.Host.Team = owner.Team;
        QuakeMonsterAi.MonsterCharm(monster, actor, true);
        if (Finish(monster, origin, actor.Angles with { X = 0f, Z = 0f }, id) is not { } host) return null;
        monster.Owner = actor;
        monster.Charmer = actor;
        return host;
    }

    private static Entity? Finish(Ent monster, Vector3 origin, Vector3 angles, QuakeMonsterId id)
    {
        QuakeMonsterScript? kind = id == None ? null : Monsters.ById(id);
        Ent spawned = QuakeMonsterAi.Spawnmonster(monster, origin, angles, kind);
        return spawned.HostOrNull;
    }
}
