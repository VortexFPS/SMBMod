using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Items;
using SMBMod.Server.Triggers;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;
using QuakeAmmo = SMBMod.Shared.Catalogs.QuakeAmmo;
using QuakeItems = SMBMod.Shared.Catalogs.QuakeItems;

namespace SMBMod.Server.Gametypes;

public enum HordePhase : byte
{
    /// <summary>The map has just started.</summary>
    Waiting,
    /// <summary>The shop is open after a boss wave.</summary>
    Shop,
    Countdown,
    /// <summary>Monsters are still arriving.</summary>
    Spawning,
    /// <summary>All have arrived.</summary>
    Fighting,
    Lost,
}

/// <summary>
/// Horde (server/horde.qc): wave after wave of monsters, every third with bosses, a key and a visit to the shop. Dead
/// players stay dead until the wave is beaten.
/// </summary>
public sealed class Horde(SmbQuakeMod mod, WaveSpawner spawner, SharedKeys keys, WaveRecords records, WaveBroadcast broadcast)
{
    internal static readonly object MonsterGroup = new();

    internal const float StartDelay = 15f, ShopTime = 20f, DefeatTime = 10f;
    private const float SpawnResetTime = 5f, AmmoRespawn = 20f, PowerupChance = 0.025f, PowerupLife = 10f, CheckEvery = 10f;
    private const int StartOff = 1, SkipBlockCheck = 2, QonquerMonster = 8, LastWaveOfCycle = 9;

    private static readonly Vector3[] SquadOffsets =
        [new(44f, 0f, 0f), new(0f, -44f, 0f), new(0f, 44f, 0f), new(-44f, 0f, 0f), new(44f, 44f, 0f), new(44f, -44f, 0f), new(-44f, 44f, 0f), new(-44f, -44f, 0f)];

    private static readonly (QuakeItemId Id, float Weight)[] AmmoChoices =
    [
        (QuakeItemId.Shells, 0.4f), (QuakeItemId.Nails, 0.3f), (QuakeItemId.Rockets, 0.2f), (QuakeItemId.Cells, 0.1f), (QuakeItemId.LavaNails, 0.3f),
        (QuakeItemId.PlasmaCells, 0.1f), (QuakeItemId.MultiRockets, 0.2f), (QuakeItemId.Drills, 0.2f),
    ];

    private sealed class SpawnPoint(Entity edict, HordeSpawnKind kind, int flags)
    {
        public Entity Edict { get; } = edict;
        public HordeSpawnKind Kind { get; } = kind;
        public int Flags = flags;
        public float WaitUntil;
        public Vector3 Half = kind is HordeSpawnKind.Normal or HordeSpawnKind.Flying ? new Vector3(80f, 80f, 128f) : new Vector3(44f, 44f, 128f);
    }

    private sealed class SupplyPoint(Entity edict, bool ammo)
    {
        public Entity Edict { get; } = edict;
        public bool Ammo { get; } = ammo;
        /// <summary>What lies there now.</summary>
        public Entity? Item;
        /// <summary>When something appears or, for untouched ammunition, is exchanged.</summary>
        public float NextAt = float.PositiveInfinity;
    }

    private sealed record Fighter(Entity Edict, WaveMonster Kind, bool FromBossSquad);

    private readonly List<SpawnPoint> _points = [];
    private readonly List<SupplyPoint> _supplies = [];
    /// <summary>Dead players on their way back, whom the wave no longer holds.</summary>
    private readonly HashSet<Player> _revived = new(ReferenceEqualityComparer.Instance);
    private readonly List<(Vector3 Origin, int Flags)> _keyPoints = [];
    private readonly List<HordeSquad> _squads = [];
    private readonly List<Fighter> _fighters = [];
    private readonly List<(string Start, string End)> _doorWaves = [];
    /// <summary>Dropped powerups, by when they fade.</summary>
    private readonly Dictionary<Entity, float> _powerups = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<Entity> _looted = new(ReferenceEqualityComparer.Instance);

    private string _target = "horde_event";
    private int _finalBosses = 1, _countdown, _fodder, _elites, _bosses, _expected;
    private bool _army, _keyAppeared, _hasShop;
    private float _nextAt = float.PositiveInfinity, _lostAt = float.PositiveInfinity, _dropChance = PowerupChance;

    /// <summary>A <c>horde_manager</c> is on the map.</summary>
    public bool HasManager { get; private set; }
    /// <summary>The map is an ordinary deathmatch map turned into Horde by <c>info_qonquer</c>.</summary>
    public bool IsQonquer { get; private set; }
    public HordePhase Phase { get; private set; } = HordePhase.Waiting;
    public int Wave { get; private set; }
    /// <summary>Between the start of a wave and the shop; the dead cannot come back now.</summary>
    public bool Active { get; private set; }
    public bool IsBossWave => Wave > 0 && Wave % 3 == 0;
    /// <summary>Only soldiers and machines come.</summary>
    public bool IsArmyWave => _army;
    /// <summary>Squads that have yet to arrive.</summary>
    public (int Fodder, int Elites, int Bosses) SquadsLeft => (_fodder, _elites, _bosses);
    public IReadOnlyList<HordeSquad> Squads => _squads;
    public IEnumerable<Entity> Monsters => _fighters.Where(static f => WaveSpawner.IsAlive(f.Edict)).Select(static f => f.Edict);
    /// <summary>The living monsters that have to die; the undead never stay down and do not count.</summary>
    public int MonstersAlive => _fighters.Count(static f => WaveSpawner.IsAlive(f.Edict) && !f.Kind.Has(WaveMonsterFlags.Undead));
    public int MonstersKilled { get; private set; }
    public float TimeLeft => float.IsPositiveInfinity(_nextAt) ? 0f : MathF.Max(0f, _nextAt - Qc.Time);

    private static int Skill => SmbRules.Skill;

    /// <summary><c>temp_wave</c>: harder skills begin further on.</summary>
    internal static int HardnessOf(int wave, int skill) => skill >= 3 ? wave + 6 : skill == 2 ? wave + 3 : wave;

    /// <summary><c>HordeGetDifficulty</c>.</summary>
    internal static float DifficultyOf(int wave, int skill) => 0.5f + skill * (0.9f / (10f / MathF.Max(1f, HardnessOf(wave, skill))));

    /// <summary>How many squads of each rank a wave has (<c>SpawnWavePrep</c>).</summary>
    internal static (int Fodder, int Elites, int Bosses) Compose(int wave, int skill, int players, int finalBosses)
    {
        int hardness = HardnessOf(wave, skill);
        float scale = players switch { >= 4 => 2f, 3 => 1.5f, 2 => 1.25f, _ => 1f };
        int bosses = skill != 3 && wave % LastWaveOfCycle == 0 ? finalBosses
            : hardness % 3 == 0 ? (hardness + 1) / 4
            : skill > 1 && !IsArmy(hardness) && hardness > 9 ? (hardness + 1) / 8 : 0;
        int elites = (int)MathF.Floor((MathF.Ceiling((hardness - 1) / 3f) - bosses / 2) * scale);
        int fodder = (int)MathF.Floor((hardness + 2 - (bosses * 2 + elites)) * scale);
        return (Math.Max(0, fodder), Math.Max(0, elites), bosses);
    }

    internal static bool IsArmy(int hardness) => (hardness + 2) % 3 == 0;

    // ----- map entities -----

    internal bool SpawnManager(MapEntitySpawnContext map, bool qonquer)
    {
        if (HasManager)
        {
            mod.World.Warn("The map has more than one horde_manager; only the first counts.");
            return true;
        }
        HasManager = true;
        IsQonquer = qonquer;
        if (map.GetString("target") is { Length: > 0 } target) _target = target;
        _finalBosses = map.GetInt("count") is not 0 and var count ? count : 1;
        Entity e = map.Entity ??= Qc.Spawn(map.ClassName, map.Origin);
        e.Solid = Solid.Not;
        e.TargetName = "horde_manager";
        e.Use = (_, _) => CheckWave();
        if (qonquer) _keyPoints.Add((map.Origin, 0));
        return true;
    }

    internal bool SpawnMonsterPoint(MapEntitySpawnContext map, HordeSpawnKind kind)
    {
        AddPoint(map.Entity ??= Qc.Spawn(map.ClassName, map.Origin), kind, map.GetInt("spawnflags"));
        return true;
    }

    private void AddPoint(Entity e, HordeSpawnKind kind, int flags)
    {
        e.Solid = Solid.Not;
        SpawnPoint point = new(e, kind, flags);
        _points.Add(point);
        e.Use = (_, _) => point.Flags ^= StartOff;
    }

    internal bool SpawnSupply(MapEntitySpawnContext map, bool ammo)
    {
        AddSupply(map.Entity ??= Qc.Spawn(map.ClassName, map.Origin), ammo);
        return true;
    }

    private void AddSupply(Entity e, bool ammo)
    {
        e.Solid = Solid.Not;
        SupplyPoint point = new(e, ammo);
        if (ammo) point.NextAt = Qc.Time + StartDelay + Qc.Random() * 3f;
        _supplies.Add(point);
    }

    internal bool SpawnKeyPoint(MapEntitySpawnContext map)
    {
        _keyPoints.Add((map.Origin, map.GetInt("spawnflags")));
        return true;
    }

    internal bool SpawnShop(MapEntitySpawnContext map)
    {
        PlaceShopkeeper(map.Entity ??= Qc.Spawn(map.ClassName, map.Origin));
        return true;
    }

    internal bool SpawnSquad(MapEntitySpawnContext map, HordeSpawnKind kind)
    {
        string monsters = map.GetString("netname");
        if (monsters.Length == 0)
        {
            mod.World.Warn($"{map.ClassName} at {map.Origin} names no monsters.");
            return true;
        }
        HordeSquadFlags flags = (HordeSquadFlags)map.GetInt("spawnflags");
        if ((flags & HordeSquadFlags.FinalBoss) != 0) flags |= HordeSquadFlags.Boss;
        _squads.Add(new HordeSquad(monsters, kind, flags));
        return true;
    }

    internal bool SpawnDoorWave(MapEntitySpawnContext map)
    {
        if (map.GetString("targetstart") is { Length: > 0 } start) _doorWaves.Add((start, map.GetString("targetend")));
        return true;
    }

    /// <summary>
    /// On an <c>info_qonquer</c> map, monsters marked for it and all ammunition and items become places where Horde's own
    /// appear. True: nothing else stands there.
    /// </summary>
    internal bool Replace(string className, Vector3 origin, int spawnflags)
    {
        if (!IsQonquer) return false;
        if (className.StartsWith("monster_", StringComparison.OrdinalIgnoreCase))
        {
            if ((spawnflags & QonquerMonster) == 0) return false;
            AddPoint(Qc.Spawn("info_monster_start", origin), className.ToLowerInvariant() switch
            {
                "monster_demon1" or "monster_shalrath" or "monster_shambler" => HordeSpawnKind.Boss,
                "monster_ogre" or "monster_enforcer" => HordeSpawnKind.Ranged,
                "monster_wizard" => HordeSpawnKind.Flying,
                _ => HordeSpawnKind.Normal,
            }, 0);
            return true;
        }
        if (QuakeItems.Find(className) is not { } def || def.Kind is not (QuakeItemKind.Ammo or QuakeItemKind.Health or QuakeItemKind.Armor)) return false;
        AddSupply(Qc.Spawn(def.Kind == QuakeItemKind.Ammo ? "info_horde_ammo" : "info_horde_item", origin), def.Kind == QuakeItemKind.Ammo);
        return true;
    }

    /// <summary>New names for the doors that <c>info_qonquer_wave</c> opens with the waves or locks with a key.</summary>
    internal (string? TargetName, bool NeedsKey) DoorRule(string targetName)
    {
        if (!IsQonquer || targetName.Length == 0) return (null, false);
        foreach ((string start, string end) in _doorWaves)
        {
            if (start.Equals(targetName, StringComparison.OrdinalIgnoreCase)) return ("horde_event", false);
            if (end.Equals(targetName, StringComparison.OrdinalIgnoreCase)) return ("", true);
        }
        return (null, false);
    }

    /// <summary>All map entities stand: the first countdown starts after a while.</summary>
    internal void StartMap()
    {
        if (!HasManager) return;
        AddDefaultSquads();
        if (!_hasShop && _keyPoints.Count > 0)
        {
            Vector3 from = _keyPoints[0].Origin + new Vector3(0f, 0f, 16f);
            float angle = Qc.Random() * MathF.Tau;
            Vector3 to = from + new Vector3(MathF.Cos(angle), MathF.Sin(angle), 0f) * 100f;
            TraceResult t = Api.Trace.Trace(from, new Vector3(-16f), new Vector3(16f), to, MoveFilter.NoMonsters, null);
            Entity shop = Qc.Spawn("info_horde_shop", t.EndPos);
            shop.Angles = new Vector3(0f, MathF.Round(Qc.Crandom() * 360f), 0f);
            PlaceShopkeeper(shop);
        }
        _nextAt = Qc.Time + StartDelay + 1f;
        Report(force: true);
    }

    private void PlaceShopkeeper(Entity e)
    {
        _hasShop = true;
        e.ClassName = "info_horde_shop";
        e.Solid = Solid.Not;
        e.MoveType = MoveType.Toss;
        Api.Entities.SetModel(e, "progs/gremmy.mdl");
        Api.Entities.SetSize(e, new Vector3(-16f, -16f, -24f), new Vector3(16f, 16f, 32f));
    }

    private void AddDefaultSquads()
    {
        string test = QuakeGametypesModule.HordeTest.Text;
        if (test.Length > 0)
        {
            _squads.Add(new HordeSquad(test, HordeSpawnKind.Normal, HordeSquadFlags.Army | HordeSquadFlags.Fodder | HordeSquadFlags.Elite));
            _squads.Add(new HordeSquad(test, HordeSpawnKind.Normal, HordeSquadFlags.Fodder));
        }
        // A map that brings squads of one sort replaces only the default ones of that sort.
        HashSet<string> own = [.. _squads.SelectMany(SortsOf)];
        IEnumerable<HordeSquad> defaults = DateTime.Now.Month == 12 ? HordeSquads.Defaults.Concat(HordeSquads.Christmas) : HordeSquads.Defaults;
        foreach (HordeSquad squad in defaults)
        {
            if (SortsOf(squad).Any(own.Contains)) continue;
            _squads.Add((squad.Flags & HordeSquadFlags.FinalBoss) != 0 ? squad with { Flags = squad.Flags | HordeSquadFlags.Boss } : squad);
        }

        static IEnumerable<string> SortsOf(HordeSquad squad)
        {
            string army = (squad.Flags & HordeSquadFlags.Army) != 0 ? "army " : "";
            if ((squad.Flags & HordeSquadFlags.Fodder) != 0) yield return army + "fodder";
            if ((squad.Flags & HordeSquadFlags.Elite) != 0) yield return army + "elite";
            if ((squad.Flags & HordeSquadFlags.FinalBoss) != 0) yield return "final boss";
            else if ((squad.Flags & HordeSquadFlags.Boss) != 0) yield return "boss";
        }
    }

    // ----- waves -----

    internal void Update()
    {
        if (!HasManager || Phase == HordePhase.Lost) return;
        CountDead();
        Supply();
        FadePowerups();
        if (Active)
            foreach (Player player in PlayerRespawn.Playing())
            {
                if (!PlayerRespawn.IsDead(player)) _revived.Remove(player);
                else if (!_revived.Contains(player)) PlayerRespawn.Hold(player);
            }
        if (CheckDefeat()) return;
        if (Qc.Time >= _nextAt)
            switch (Phase)
            {
                case HordePhase.Waiting or HordePhase.Shop: PrepareWave(); break;
                case HordePhase.Countdown: CountDown(); break;
                case HordePhase.Spawning: SpawnNextSquad(); break;
                case HordePhase.Fighting: CheckWave(); break;
            }
        Report();
    }

    /// <summary>The dead come back now, even in the middle of a wave.</summary>
    internal void ReviveAll()
    {
        foreach (Player player in PlayerRespawn.Playing())
            if (PlayerRespawn.IsDead(player)) _revived.Add(player);
        PlayerRespawn.ReviveAll();
    }

    private void PrepareWave()
    {
        int living = PlayerRespawn.Living().Count();
        if (living < 1)
        {
            _nextAt = Qc.Time + 4f;
            return;
        }
        _keyAppeared = false;
        foreach (SupplyPoint point in _supplies)
            if (!point.Ammo && point.Item is null) point.NextAt = Qc.Time + Qc.Random() * 2f;
        Wave++;
        _army = IsArmy(HardnessOf(Wave, Skill));
        (_fodder, _elites, _bosses) = Compose(Wave, Skill, living, _finalBosses);
        _expected = 0;
        foreach (Entity e in QuakeTriggerWorld.Named(_target)) e.Use?.Invoke(e, e);
        _countdown = 3;
        Phase = HordePhase.Countdown;
        CountDown();
    }

    private void CountDown()
    {
        Play("misc/talk.wav");
        if (_countdown > 0)
        {
            Tell(QuakeNotificationId.CenterCountdownRoundstart, $"{Wave}", $"{_countdown}");
            _countdown--;
            _nextAt = Qc.Time + 1f;
            return;
        }
        Tell(IsBossWave ? QuakeNotificationId.CenterCountdownBeginBosswave : QuakeNotificationId.CenterCountdownBegin);
        Active = true;
        QuakeShopkeeper.OpenUntil = 0f;
        Phase = HordePhase.Spawning;
        SpawnNextSquad();
        Report(force: true);
    }

    private void SpawnNextSquad()
    {
        HordeSquadFlags rank = _fodder > 0 ? HordeSquadFlags.Fodder : _elites > 0 ? HordeSquadFlags.Elite : HordeSquadFlags.Boss;
        if (_fodder + _elites + _bosses <= 0)
        {
            Arrived();
            return;
        }
        if (PickSquad(rank) is not { } squad || FindPoint(squad.Kind) is not { } point)
        {
            _nextAt = Qc.Time + 1f;
            return;
        }
        point.WaitUntil = Qc.Time + Qc.Random() * SpawnResetTime;
        MapMover.UseTargets(point.Edict, point.Edict, null);
        SpawnSquad(squad, point.Edict.Origin, point.Edict.Angles.Y, rank == HordeSquadFlags.Boss);
        if (rank == HordeSquadFlags.Fodder) _fodder--;
        else if (rank == HordeSquadFlags.Elite) _elites--;
        else _bosses--;
        if (_fodder + _elites + _bosses <= 0) Arrived();
        else _nextAt = Qc.Time + 2f + Qc.Random();
    }

    private void Arrived()
    {
        Phase = HordePhase.Fighting;
        _nextAt = Qc.Time + 30f / (DifficultyOf(Wave, Skill) * 0.5f);
    }

    /// <summary><c>Horde_GetSquadEntity</c>; late waves on nightmare draw from everything.</summary>
    private HordeSquad? PickSquad(HordeSquadFlags rank)
    {
        float difficulty = DifficultyOf(Wave, Skill);
        int cycle = difficulty > 4f ? 3 : LastWaveOfCycle;
        List<(HordeSquad, float)> choices = [];
        foreach (HordeSquad squad in _squads)
        {
            bool final = (squad.Flags & HordeSquadFlags.FinalBoss) != 0;
            if (difficulty <= 5f && !Allowed(squad, rank, cycle)) continue;
            choices.Add((squad, final && Wave % cycle == 0 ? 1000f : 1f));
        }
        // The source's priority 2 always wins over priority 1.
        return choices.Count == 0 ? null : Waves.Weighted(choices.Exists(static c => c.Item2 > 1f) ? choices.FindAll(static c => c.Item2 > 1f) : choices);
    }

    private bool Allowed(HordeSquad squad, HordeSquadFlags rank, int cycle)
        => (squad.Flags & rank) != 0
        && (Skill >= 3 || (squad.Flags & HordeSquadFlags.Hard) == 0)
        && (Skill <= 1 || (squad.Flags & HordeSquadFlags.Easy) == 0)
        && ((squad.Flags & HordeSquadFlags.FinalBoss) == 0 || Wave % cycle == 0)
        && (squad.Flags & HordeSquadFlags.Army) != 0 == _army;

    /// <summary><c>HordeFindSpawnpoint</c>: a free point of this kind, or else a normal one. A map without normal ones uses what it has.</summary>
    private SpawnPoint? FindPoint(HordeSpawnKind kind)
    {
        SpawnPoint[] open = [.. _points.Where(p => p.Kind == kind && IsOpen(p))];
        if (open.Length == 0 && kind != HordeSpawnKind.Normal) open = [.. _points.Where(p => p.Kind == HordeSpawnKind.Normal && IsOpen(p))];
        if (open.Length == 0 && !_points.Exists(static p => p.Kind == HordeSpawnKind.Normal)) open = [.. _points.Where(IsOpen)];
        return open.Length == 0 ? null : open[Qc.RandomInt(open.Length)];
    }

    private static bool IsOpen(SpawnPoint point)
    {
        if (Qc.Time < point.WaitUntil || (point.Flags & StartOff) != 0 || point.Edict.IsFreed) return false;
        if ((point.Flags & SkipBlockCheck) != 0) return true;
        Vector3 low = point.Edict.Origin - point.Half with { Z = 0f }, high = point.Edict.Origin + point.Half;
        return !PlayerRespawn.Living().Any(p => Waves.Overlaps(p.Origin + p.Mins, p.Origin + p.Maxs, low, high));
    }

    private void SpawnSquad(HordeSquad squad, Vector3 origin, float yaw, bool boss)
    {
        string[] words = squad.Monsters.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        float most = DifficultyOf(Wave, Skill) <= 4f ? 1750f : Wave <= LastWaveOfCycle ? 3000f : float.PositiveInfinity;
        int place = 0;
        for (int i = 0; i + 1 < words.Length; i += 2)
        {
            if (!int.TryParse(words[i], out int count) || WaveMonsters.Find(words[i + 1]) is not { } kind)
            {
                mod.World.Warn($"Horde squad \"{squad.Monsters}\" names an unknown monster.");
                continue;
            }
            if (kind.Has(WaveMonsterFlags.Decoy)) continue;
            for (int n = 0; n < count; n++)
            {
                Vector3 offset = place < SquadOffsets.Length ? SquadOffsets[place] : Vector3.Zero;
                place++;
                if (spawner.Spawn(kind, origin + offset + new Vector3(0f, 0f, 25f), yaw, MonsterGroup) is not { } monster) continue;
                if (monster.Health > most) monster.Health = monster.MaxHealth = most;
                if (PlayerRespawn.Living().ToArray() is { Length: > 0 } players) monster.Enemy = players[Qc.RandomInt(players.Length)];
                _fighters.Add(new Fighter(monster, kind, boss));
                if (!kind.Has(WaveMonsterFlags.Undead)) _expected++;
            }
        }
        mod.World.TeleportFog(origin);
    }

    /// <summary><c>Wavecheck</c>: is the wave beaten?</summary>
    internal void CheckWave()
    {
        if (Phase != HordePhase.Fighting) return;
        _nextAt = Qc.Time + CheckEvery;
        // The last few may stay for the next wave, unless the shop opens.
        int mayLive = Wave % 3 == 0 || Wave < 3 ? 0 : DifficultyOf(Wave, Skill) > 4f ? 15 : 5;
        if (MonstersAlive > mayLive) return;

        ReviveAll();
        AddScore(10);
        if (!IsBossWave)
        {
            Phase = HordePhase.Countdown;
            PrepareWave();
            return;
        }
        if (!_keyAppeared) DropKey();
        _lostAt = float.PositiveInfinity;
        _nextAt = Qc.Time + ShopTime;
        Active = false;
        Phase = HordePhase.Shop;
        QuakeShopkeeper.Open(ShopTime + 4f);
        Tell(DateTime.Now.Month == 10 ? QuakeNotificationId.CenterShopOpenDamion : QuakeNotificationId.CenterShopOpenGremmy);
        Report(force: true);
    }

    /// <summary>Everybody dead for ten seconds: on to another Horde map.</summary>
    private bool CheckDefeat()
    {
        if (!Active) return false;
        Player[] players = [.. PlayerRespawn.Playing()];
        if (players.Length == 0 || players.Any(static p => Qc.IsAlive(p)))
        {
            _lostAt = float.PositiveInfinity;
            return false;
        }
        if (float.IsPositiveInfinity(_lostAt)) _lostAt = Qc.Time + DefeatTime;
        if (Qc.Time < _lostAt) return false;
        Active = false;
        Phase = HordePhase.Lost;
        mod.Game.Announce($"The horde won in wave {Wave}. Monsters killed: {MonstersKilled}");
        Report(force: true);
        ReviveAll();
        mod.Game.RequestLevel(NextMap(mod.Game.MapName, QuakeGametypesModule.HordeHub.Text));
        return true;
    }

    /// <summary><c>HordeRandomMap</c>.</summary>
    internal static string NextMap(string current, string hub)
    {
        if (hub.Length > 0) return hub;
        string[] maps = [.. Enumerable.Range(1, 7).Select(static i => $"horde{i}").Where(m => !m.Equals(current, StringComparison.OrdinalIgnoreCase))];
        return maps[Qc.RandomInt(maps.Length)];
    }

    // ----- monsters and score -----

    internal void NoteKill(Entity victim, Entity? killer)
    {
        // Looters find more; the death itself is noticed in CountDead, whatever caused it.
        if (killer is not null && Qc.IsPlayer(killer) && Qc.HasPassive(killer, QuakePassive.Looter)) _looted.Add(victim);
    }

    private void CountDead()
    {
        bool any = false;
        foreach (Fighter dead in _fighters.Where(static f => !WaveSpawner.IsAlive(f.Edict)).ToArray())
        {
            _fighters.Remove(dead);
            any = true;
            MonstersKilled++;
            AddScore(1);
            records.Submit($"horde/{mod.Game.MapName}/{Skill}", MonstersKilled, string.Join(", ", PlayerRespawn.Playing().Select(static p => p.NetName)));
            DropPowerup(dead.Edict.Origin, _looted.Remove(dead.Edict));
        }
        if (any) CheckWave();
    }

    private void AddScore(int points)
    {
        foreach (Player player in PlayerRespawn.Playing()) mod.Game.AddFrags(player, points);
    }

    private void DropPowerup(Vector3 origin, bool looter)
    {
        if (Qc.Random() >= _dropChance)
        {
            _dropChance += PowerupChance * (looter ? 2f : 1f);
            return;
        }
        _dropChance = PowerupChance;
        if (Qc.Random() <= 0.15f && TankItem(origin) is { } tank)
        {
            Toss(tank);
            return;
        }
        int dead = PlayerRespawn.Playing().Count(PlayerRespawn.IsDead);
        DropPowerup(Waves.Weighted<QuakeItemId>(
        [
            (QuakeItemId.Invulnerability, 1f), (QuakeItemId.Quad, 1f), (QuakeItemId.VengeanceSphere, 0.5f), (QuakeItemId.HornOfConjuring, 0.5f),
            (QuakeItemId.FieldGenerator, 0.5f), (QuakeItemId.PowerShield, 0.5f), (QuakeItemId.EmpathyShields, 0.5f), (QuakeItemId.JumpBoots, 0.5f),
            (QuakeItemId.SharpShooter, 0.5f), (QuakeItemId.Vampirism, 0.5f), (QuakeItemId.Berserk, 0.5f), (QuakeItemId.Revival, 2f * dead),
        ]), origin);
    }

    internal Entity? DropPowerup(QuakeItemId id, Vector3 origin)
    {
        float seconds = id is QuakeItemId.JumpBoots or QuakeItemId.Vampirism ? 30f : 0f;
        if (QuakeItemManager.Spawn(QuakeItems.Get(id).ClassName, origin, new ItemOptions { Duration = seconds }) is not { } e) return null;
        e.Smb().Item!.Dropped = true;
        Api.Entities.SetSize(e, new Vector3(-12f), new Vector3(12f));
        Toss(e);
        return e;
    }

    private void Toss(Entity e)
    {
        e.MoveType = MoveType.Bounce;
        e.Velocity = new Vector3(0f, 0f, 300f);
        _powerups[e] = Qc.Time + PowerupLife;
    }

    private Entity? TankItem(Vector3 origin)
    {
        Action<string> warn = mod.World.Warn;
        // Without the vehicles there is no tank, which is no mistake of the map.
        mod.World.Warn = static _ => { };
        try
        {
            return mod.World.SpawnEntity("item_tank", origin, Vector3.Zero, new Dictionary<string, string> { ["classname"] = "item_tank" });
        }
        finally
        {
            mod.World.Warn = warn;
        }
    }

    private void FadePowerups()
    {
        foreach ((Entity e, float until) in _powerups.ToArray())
        {
            if (!e.IsFreed && Qc.Time < until) continue;
            // It fades for four seconds, and can still be taken meanwhile.
            if (!e.IsFreed && Qc.Time < until + 4f && e.Solid == Solid.Trigger)
            {
                e.Alpha = MathF.Max(0.01f, 1f - (Qc.Time - until) * 0.25f);
                continue;
            }
            _powerups.Remove(e);
            if (!e.IsFreed) Qc.Remove(e);
        }
    }

    internal void PickedUp(QuakeItem item, Entity player)
    {
        if (_powerups.Remove(item.Edict) && item.Def?.Id == QuakeItemId.FieldGenerator) player.Smb().FieldGeneratorHealth = 100f;
        if (_supplies.Find(p => p.Item == item.Edict) is { } point) point.Item = null;
    }

    // ----- supplies and keys -----

    private void Supply()
    {
        foreach (SupplyPoint point in _supplies)
        {
            if (Qc.Time < point.NextAt) continue;
            point.NextAt = float.PositiveInfinity;
            if (point.Item is { IsFreed: false } old) Qc.Remove(old);
            if (point.Ammo) PlaceAmmo(point);
            else PlaceItem(point);
            mod.World.TeleportFog(point.Edict.Origin + new Vector3(0f, 0f, 8f));
        }
    }

    private void PlaceAmmo(SupplyPoint point)
    {
        QuakeItemDef def = QuakeItems.Get(Waves.Weighted(AmmoChoices));
        bool big = Qc.Random() * 4f <= 1f;
        float amount = def.Ammo switch
        {
            QuakeAmmo.Shells => 20f, QuakeAmmo.Nails or QuakeAmmo.LavaNails => 25f, QuakeAmmo.Cells or QuakeAmmo.Plasma => 6f, _ => 5f,
        } * (big ? 2f : 1f);
        float corner = big ? 16f : 12f;
        Entity e = Qc.Spawn(def.ClassName, point.Edict.Origin + new Vector3(-corner, -corner, 1f));
        Api.Entities.SetModel(e, big && def.BigModel.Length != 0 ? def.BigModel : def.Model);
        Api.Entities.SetSize(e, Vector3.Zero, new Vector3(32f, 32f, 56f));
        e.MoveType = MoveType.Toss;
        e.Solid = Solid.Trigger;
        e.Flags |= EntFlags.Item;
        point.Item = e;
        point.NextAt = Qc.Time + AmmoRespawn;
        e.Touch = (box, player) =>
        {
            if (box.Solid != Solid.Trigger || !Qc.IsPlayer(player) || !Qc.IsAlive(player) || Qc.HasEffect(player, QuakeStatusEffectId.NoPickups)
                || !Qc.GiveAmmo(player, def.Ammo, amount)) return;
            Qc.Sound(player, SoundChannel.TriggerAuto, "weapons/lock4.wav");
            // One box is for everybody.
            foreach (Player other in PlayerRespawn.Living())
            {
                if (other != player) Qc.GiveAmmo(other, def.Ammo, amount);
                QuakeItemManager.EnableComboWeapons(other);
            }
            box.Solid = Solid.Not;
            Qc.RemoveAfter(box, 0.05f);
            point.Item = null;
            point.NextAt = Qc.Time + AmmoRespawn;
        };
    }

    private static void PlaceItem(SupplyPoint point)
    {
        bool health = Qc.Random() * 6f < 5f;
        point.Item = QuakeItemManager.Spawn(health ? "item_health" : "item_armor1", point.Edict.Origin);
        if (point.Item?.Smb().Item is not { } item) return;
        item.Dropped = true;
        if (health) return;
        // Armour is a random one in Horde elsewhere, but always the green one here.
        QuakeItemDef green = QuakeItems.Get(QuakeItemId.ArmorGreen);
        item.Def = green;
        item.Name = green.Name;
        item.Armor = green.Armor;
        item.Amount = 100f;
        item.Edict.Skin = green.Skin;
        item.Model = green.Model;
        Api.Entities.SetModel(item.Edict, green.Model);
        Api.Entities.SetSize(item.Edict, item.Mins, item.Maxs);
    }

    /// <summary><c>GetKey</c> and <c>SpawnKey</c>.</summary>
    private void DropKey()
    {
        if (_keyPoints.Count == 0) return;
        _keyAppeared = true;
        int turn = Wave <= 3 ? 1 : Wave <= 6 ? 2 : Wave <= 9 ? 4 : 8;
        int at = _keyPoints.FindIndex(p => (p.Flags & turn) != 0);
        bool gold = at >= 0 ? turn == 4 : Wave == 9;
        Vector3 origin = (at >= 0 ? _keyPoints[at] : _keyPoints[^1]).Origin + new Vector3(0f, 0f, 32f);
        if (QuakeItemManager.Spawn(gold ? "item_key2" : "item_key1", origin) is not { } key) return;
        keys.Wrap(key);
        key.Velocity = new Vector3(0f, 0f, 255f);
        Api.Entities.SetSize(key, new Vector3(-16f, -16f, -25f), new Vector3(16f, 16f, 32f));
        mod.World.TeleportFog(origin);
        string name = key.Smb().Item!.Name;
        mod.Game.CenterPrintAll($"{char.ToUpperInvariant(name[0])}{name[1..]} appears!");
    }

    // ----- telling the players -----

    private static void Tell(QuakeNotificationId id, params string[] args)
    {
        foreach (Entity player in Qc.Players()) QuakeItemManager.Notify(player, id, args);
    }

    private static void Play(string sample)
    {
        foreach (Entity player in Qc.Players()) Qc.Sound(player, SoundChannel.Auto, sample);
    }

    private void Report(bool force = false)
    {
        HordeWaveMessage m = broadcast.Message;
        Fighter? boss = _fighters.Where(static f => (f.FromBossSquad || f.Kind.Has(WaveMonsterFlags.Boss)) && WaveSpawner.IsAlive(f.Edict)).MaxBy(static f => f.Edict.MaxHealth);
        m.Flags = (Phase is HordePhase.Waiting or HordePhase.Lost ? 0 : WaveFlags.Active) | (boss is not null || IsBossWave ? WaveFlags.Boss : 0)
            | (boss is not null && Freeze.IsFrozen(boss.Edict) ? WaveFlags.BossFrozen : 0);
        m.Phase = Phase switch
        {
            HordePhase.Shop or HordePhase.Countdown => WavePhase.Build, HordePhase.Spawning or HordePhase.Fighting => WavePhase.Combat, _ => WavePhase.Loading,
        };
        m.Wave = Wave;
        m.WaveCount = 0;
        m.MonstersTotal = _expected;
        m.MonstersRemaining = MonstersAlive;
        m.Lives = PlayerRespawn.Living().Count();
        m.PhaseTimeLeft = Phase is HordePhase.Waiting or HordePhase.Shop or HordePhase.Countdown ? TimeLeft : 0f;
        broadcast.Boss(boss?.Edict, boss?.Kind.DisplayName ?? "");
        broadcast.Send(force);
    }

    internal void Clear()
    {
        _fighters.Clear();
        _powerups.Clear();
        _looted.Clear();
    }
}
