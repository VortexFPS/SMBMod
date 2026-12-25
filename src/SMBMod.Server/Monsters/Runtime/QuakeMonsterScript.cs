using System.Numerics;
using SMBMod.Shared.Catalogs;

namespace SMBMod.Server.Monsters;

/// <summary>Sets up an entity as a monster of one kind. False when the monster cannot be there and the entity goes.</summary>
internal delegate bool MonsterSetup(QuakeMonsterScript? mon, Ent self);

/// <summary>Whether the monster makes its own noise when it notices somebody; true for the usual sight sound.</summary>
internal delegate bool MonsterSight(QuakeMonsterScript? mon, Ent self);

/// <summary>The attack a player gets who holds the Star after eating one of these.</summary>
internal delegate void MonsterStarFire(QuakeMonsterScript? mon, Ent actor, EntitySlot hand);

/// <summary>A catalog entry together with the code that runs it (a QuakeC <c>Monster</c> object).</summary>
internal sealed class QuakeMonsterScript(QuakeMonsterDef def, MonsterSetup? setup, MonsterSight? sight, MonsterStarFire? starFire)
{
    /// <summary>What everything that is no monster has.</summary>
    internal static readonly QuakeMonsterScript None = new(QuakeMonsters.Get(QuakeMonsterId.None), null, null, null);

    internal QuakeMonsterDef Def { get; } = def;
    internal QuakeMonsterId Id => Def.Id;
    internal string Netname => Def.NetName;
    internal string Name => Def.DisplayName;
    internal string Description => Def.Description;
    internal Vector3 Mins => Def.Mins;
    internal Vector3 Maxs => Def.Maxs;
    internal Vector3 Color => Def.Color;
    internal Vector3 ViewOfs => Def.ViewOffset;
    internal string Model => Def.Model;
    internal string Forcefog => Def.Fog;
    internal float WaypointDistance => Def.BarDistance;

    /// <summary>The QuakeC flag bits (<see cref="MonsterBit"/>).</summary>
    internal int Spawnflags => (int)Def.Flags;

    internal MonsterSetup? Setup { get; } = setup;
    internal MonsterSight? Sight { get; } = sight;
    internal MonsterStarFire? StarFire { get; } = starFire;

    /// <summary>The Star can borrow its attack.</summary>
    internal bool StarValid => Def.StarViewModel is not null;

    private static bool IsNone(QuakeMonsterScript? script) => script is null || ReferenceEquals(script, None);
    public static bool operator ==(QuakeMonsterScript? a, QuakeMonsterScript? b) => ReferenceEquals(a, b) || IsNone(a) && IsNone(b);
    public static bool operator !=(QuakeMonsterScript? a, QuakeMonsterScript? b) => !(a == b);
    public override bool Equals(object? obj) => obj is QuakeMonsterScript other && this == other;
    public override int GetHashCode() => (int)Id;
    public override string ToString() => Def.DisplayName;
}

internal static partial class Monsters
{
    private static class Table
    {
        internal static readonly List<QuakeMonsterScript> All = [];
        internal static readonly Dictionary<QuakeMonsterId, QuakeMonsterScript> ById = [];
    }

    internal static IReadOnlyList<QuakeMonsterScript> All => Table.All;

    internal static QuakeMonsterScript ById(QuakeMonsterId id) => Table.ById.GetValueOrDefault(id, QuakeMonsterScript.None);

    private static QuakeMonsterScript Add(QuakeMonsterId id, MonsterSetup? setup = null, MonsterSight? sight = null, MonsterStarFire? starFire = null)
    {
        var script = new QuakeMonsterScript(QuakeMonsters.Get(id), setup, sight, starFire);
        Table.All.Add(script);
        Table.ById.Add(id, script);
        return script;
    }
}
