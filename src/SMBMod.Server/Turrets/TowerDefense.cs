using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Gametypes;
using SMBMod.Server.Items;
using SMBMod.Server.Monsters;
using SMBMod.Server.Triggers;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using QuakeAmmo = SMBMod.Shared.Catalogs.QuakeAmmo;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;

namespace SMBMod.Server.Turrets;

/// <summary><c>TD_PHASE_*</c>.</summary>
public enum TowerDefensePhase : byte { Init, Build, Combat, Lose, Win }

/// <summary>Which monsters a <c>td_spawnpoint</c> lets in.</summary>
public enum TowerSpawnKind : byte { Normal, Flying, Swimming, Boss }

/// <summary>One of the towers the monsters are after.</summary>
public sealed class DefenseTower(Entity edict)
{
    public Entity Edict { get; } = edict;
    /// <summary>Heard when the fight starts, and when it is hurt.</summary>
    public string StartSound { get; internal set; } = "";
    public string PainSound { get; internal set; } = "";
    public bool IsAlive => !Edict.IsFreed && Edict.Health > 0f;
    internal float NextPain;
}

/// <summary>What a player did for the defence.</summary>
public sealed class DefenderScore
{
    public int Kills, TurretKills, BossKills, Upgrades, Built;
    public float Repaired;
    /// <summary>What the most valuable player is chosen by.</summary>
    public int Total => Kills + TurretKills + (int)MathF.Round((Repaired + 1f) / 60f) + Upgrades;
}

/// <summary>
/// Tower Defense (common/td): build turrets with fuel between the waves, keep the towers standing during them.
/// </summary>
public sealed class TowerDefense(QuakeTurretSystem turrets, SmbQuakeMod mod, WaveSpawner spawner, WaveRecords records, WaveBroadcast broadcast)
{
    private const int NoBoss = 1, NoCheddar = 2, SingleUse = 1;
    private const float WaypointReach = 64f, NoticeTurret = 96f, NoticeTower = 192f;

    private sealed class SpawnPoint(Entity edict, TowerSpawnKind kind)
    {
        public Entity Edict { get; } = edict;
        public TowerSpawnKind Kind { get; } = kind;
        public int Wave;
        public string Target = "";
        public float NextAt;
        public readonly List<(QuakeMonsterDef Monster, int Left)> Queue = [];
    }

    private sealed class WaveList
    {
        public int Wave = 1, Flags, Skill = -1;
        public string Monsters = "", Target = "";
    }

    private sealed class Chest(Entity edict)
    {
        public Entity Edict { get; } = edict;
        public int Count = 40, Flags;
        public bool Opened;
        public float RemoveAt = float.PositiveInfinity;
    }

    private sealed class Attacker(Entity edict, QuakeMonsterDef kind, string goal, float speed)
    {
        public Entity Edict { get; } = edict;
        public QuakeMonsterDef Kind { get; } = kind;
        /// <summary>The map entity it walks to next; empty = straight to the nearest tower.</summary>
        public string Goal = goal;
        public float Speed = speed;
    }

    private readonly List<SpawnPoint> _points = [];
    private readonly List<WaveList> _waves = [];
    private readonly List<Chest> _chests = [];
    private readonly List<DefenseTower> _towers = [];
    private readonly List<Attacker> _attackers = [];
    private readonly Dictionary<Entity, DefenderScore> _scores = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<Entity> _ready = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<Entity> _loot = new(ReferenceEqualityComparer.Instance);
    private readonly List<(float At, Action Do)> _later = [];
    private int _flags, _startWave;
    private float _delay, _spawnEvery = 1f, _phaseEnds = float.PositiveInfinity, _nextAlarm, _startedAt;
    private int _countdown;
    private bool _toldFlying;
    private readonly string[] _sounds = ["td/buildphase.wav", "td/combatphase.wav", "td/finalwave.wav", "td/roundcomplete.wav"];

    /// <summary>A <c>td_manager</c> is on the map.</summary>
    public bool HasManager { get; private set; }
    public TowerDefensePhase Phase { get; private set; } = TowerDefensePhase.Init;
    public int Wave { get; private set; }
    /// <summary>The last wave; 0 = they never end.</summary>
    public int WaveCount { get; private set; }
    public int Skill { get; private set; }
    public float Scale { get; private set; } = 1f;
    public int MostUnits { get; private set; } = 40;
    public int Units => turrets.All.Sum(static t => t.Units);
    public int MonstersTotal { get; private set; }
    public int MonstersKilled { get; private set; }
    public bool IsBossWave { get; private set; }
    /// <summary>Seconds until the phase ends by itself; 0 = never.</summary>
    public float TimeLeft => float.IsPositiveInfinity(_phaseEnds) ? 0f : MathF.Max(0f, _phaseEnds - Qc.Time);
    public IReadOnlyList<DefenseTower> Towers => _towers;
    public IEnumerable<Entity> Monsters => _attackers.Select(static a => a.Edict);
    /// <summary>Raised with the new phase.</summary>
    public event Action<TowerDefensePhase>? PhaseChanged;

    public DefenderScore ScoreOf(Entity player)
    {
        if (!_scores.TryGetValue(player, out DefenderScore? score)) _scores[player] = score = new DefenderScore();
        return score;
    }

    // ----- map entities -----

    internal bool SpawnManager(MapEntitySpawnContext map)
    {
        if (HasManager)
        {
            mod.World.Warn("The map has more than one td_manager; only the first counts.");
            return true;
        }
        HasManager = SmbRules.TowerDefense = true;
        _flags = map.GetInt("spawnflags");
        Skill = Math.Clamp(map.Fields.ContainsKey("cnt") ? map.GetInt("cnt") : (int)mod.Game.Skill, 0, 3);
        _delay = map.Fields.ContainsKey("delay") ? map.GetFloat("delay") : QuakeTurretsModule.BuildTime.Value;
        int count = map.GetInt("count");
        WaveCount = count < 0 ? 0 : count > 0 ? count : QuakeTurretsModule.WaveLimit.Int;
        MostUnits = map.GetInt("currentammo") is > 0 and var units ? units : QuakeTurretsModule.UnitLimit.Int;
        Scale = map.GetFloat("scale") is > 0f and var scale ? scale : 1f;
        Wave = Math.Max(0, map.GetInt("wave") - 1);
        _startWave = Wave + 1;
        _spawnEvery = map.GetFloat("spawntime") is > 0f and var every ? every : 1f;
        for (int i = 0; i < 4; i++)
            if (map.GetString(i == 0 ? "noise1" : $"noise{i + 1}") is { Length: > 0 } sound) _sounds[i] = sound;
        Entity e = map.Entity ??= Qc.Spawn(map.ClassName, map.Origin);
        e.Solid = Solid.Not;
        return true;
    }

    internal bool SpawnWave(MapEntitySpawnContext map)
    {
        _waves.Add(new WaveList
        {
            Wave = Math.Max(1, map.GetInt("wave")), Flags = map.GetInt("spawnflags"), Monsters = map.GetString("netname"), Target = map.GetString("target"),
            Skill = map.GetInt("cnt"),
        });
        return true;
    }

    internal bool SpawnMonsterPoint(MapEntitySpawnContext map, TowerSpawnKind kind)
    {
        Entity e = map.Entity ??= Qc.Spawn(map.ClassName, map.Origin);
        e.ClassName = map.ClassName;
        e.Solid = Solid.Trigger;
        Vector3 half = kind == TowerSpawnKind.Boss ? new Vector3(150f) : new Vector3(32f, 32f, 32f);
        Api.Entities.SetSize(e, -half, half);
        Api.Entities.SetOrigin(e, map.Origin);
        _points.Add(new SpawnPoint(e, kind) { Wave = map.GetInt("wave"), Target = map.GetString("target") });
        return true;
    }

    internal bool SpawnTower(MapEntitySpawnContext map)
    {
        Entity e = map.Entity ??= Qc.Spawn(map.ClassName, map.Origin);
        SmbStates.Forget(e);
        e.ClassName = "td_tower";
        Ent.Of(e).MonsterAttack = true;
        e.Solid = Solid.BBox;
        e.MoveType = MoveType.None;
        if (map.GetString("model") is { Length: > 0 } model) Api.Entities.SetModel(e, model);
        Api.Entities.SetSize(e, new Vector3(-32f, -32f, -24f), new Vector3(32f, 32f, 64f));
        Api.Entities.SetOrigin(e, map.Origin);
        e.Health = map.GetFloat("health") is > 0f and var health ? health : 1500f;
        e.TakeDamage = DamageMode.Yes;
        (string start, string pain) = mod.Game.WorldType switch
        {
            QuakeWorldType.Medieval => ("enviro/security/onalarm2.wav", "misc/glass_impact.wav"),
            QuakeWorldType.Metal => ("floyd/sight.wav", "floyd/pain.wav"),
            _ => ("misc/basekey.wav", "break/metal_i3.wav"),
        };
        DefenseTower tower = new(e)
        {
            StartSound = map.GetString("noise1") is { Length: > 0 } a ? a : start,
            PainSound = map.GetString("noise2") is { Length: > 0 } b ? b : pain,
        };
        _towers.Add(tower);
        MapMover.InstallEventDamage(e, (_, _, attacker, _, damage, _, _) => TowerDamaged(tower, attacker, damage));
        return true;
    }

    internal bool SpawnChest(MapEntitySpawnContext map)
    {
        Entity e = map.Entity ??= Qc.Spawn(map.ClassName, map.Origin);
        e.Solid = Solid.BBox;
        e.MoveType = MoveType.None;
        if (map.GetString("model") is { Length: > 0 } model) Api.Entities.SetModel(e, model);
        Api.Entities.SetSize(e, new Vector3(-24f, -24f, 0f), new Vector3(24f, 24f, 32f));
        Api.Entities.SetOrigin(e, map.Origin);
        Chest chest = new(e) { Flags = map.GetInt("spawnflags") };
        if (map.GetInt("count") is > 0 and var count) chest.Count = count;
        _chests.Add(chest);
        e.Touch = (_, other) => { if (Qc.IsPlayer(other)) Open(chest); };
        e.Use = (_, _) => Open(chest);
        return true;
    }

    /// <summary>All map entities stand: the game begins two seconds later.</summary>
    internal void StartMap()
    {
        if (!HasManager) return;
        turrets.Defense = this;
        _startedAt = Qc.Time;
        _waves.RemoveAll(w => w.Skill > Skill);
        if (_waves.Count == 0)
            for (int wave = 1; wave <= Math.Clamp(WaveCount, 1, 8); wave++) _waves.Add(new WaveList { Wave = wave });
        foreach (WaveList wave in _waves)
            if (wave.Monsters.Length == 0) wave.Monsters = TowerDefenseWaves.For(Skill, wave.Wave);
        foreach (DefenseTower tower in _towers)
        {
            if (Skill > 0) tower.Edict.Health *= Skill;
            tower.Edict.MaxHealth = tower.Edict.Health;
        }
        After(2f, StartBuilding);
    }

    // ----- phases -----

    private void After(float seconds, Action action) => _later.Add((Qc.Time + seconds, action));

    private void Enter(TowerDefensePhase phase)
    {
        Phase = phase;
        PhaseChanged?.Invoke(phase);
        Report(force: true);
    }

    private static void Tell(QuakeNotificationId id, params string[] args)
    {
        foreach (Entity player in Qc.Players()) QuakeItemManager.Notify(player, id, args);
    }

    private static void Play(string sample, float volume = 1f)
    {
        foreach (Entity player in Qc.Players()) Qc.Sound(player, SoundChannel.Auto, sample, volume);
    }

    /// <summary><c>td_BuildPhase</c>.</summary>
    private void StartBuilding()
    {
        Wave++;
        bool last = WaveCount > 0 && Wave == WaveCount;
        IsBossWave = last || Wave > _startWave && Qc.Random() < 0.075f;
        string special = "";
        if (!IsBossWave && (_flags & NoCheddar) == 0 && Wave > _startWave && Qc.Random() < 0.075f)
            special = Qc.Random() < 0.5f ? "super_chicken" : "boglord";
        Tell(last ? QuakeNotificationId.CenterRoundFinalwave
            : IsBossWave ? QuakeNotificationId.CenterRoundBosswave
            : special == "boglord" ? QuakeNotificationId.CenterRoundCheddarphase
            : special.Length > 0 ? QuakeNotificationId.CenterRoundChickenphase
            : QuakeNotificationId.CenterRoundBuildphase);
        Play(last ? _sounds[2] : _sounds[0]);

        _waves.RemoveAll(w => (w.Flags & SingleUse) != 0 && w.Wave < Wave);
        foreach (Chest chest in _chests) chest.Opened = false;
        if (Skill <= 1)
            foreach (DefenseTower tower in _towers)
                if (tower.IsAlive) tower.Edict.Health = tower.Edict.MaxHealth;
        _ready.Clear();
        PlanWave(special);
        _phaseEnds = _delay <= 0f ? float.PositiveInfinity : Qc.Time + (Wave == _startWave ? _delay * 2f : _delay);
        _countdown = 11;
        Enter(TowerDefensePhase.Build);
        mod.Game.Announce($"Wave {Wave} monsters: {MonstersTotal}");
    }

    /// <summary>Decides who comes this wave, and by which way.</summary>
    private void PlanWave(string special)
    {
        MonstersTotal = MonstersKilled = 0;
        foreach (SpawnPoint point in _points) point.Queue.Clear();
        List<(QuakeMonsterDef Monster, int Count, string Target)> coming = [];
        int miniBosses = Qc.Random() < 0.75f ? 1 : 2;
        foreach (WaveList wave in _waves.Where(w => w.Wave <= Wave))
        {
            foreach ((QuakeMonsterDef monster, int listed) in TowerDefenseWaves.Parse(wave.Monsters))
            {
                int count = listed;
                if (wave.Wave != Wave) count += (int)MathF.Round((Wave - wave.Wave) * wave.Wave * 0.5f);
                if (!monster.Has(QuakeMonsterFlags.Boss)) count = Math.Max(1, (int)MathF.Round(count * Scale));
                coming.Add((monster, count, wave.Target));
            }
            if (special.Length > 0 && miniBosses > 0 && Qc.Random() < 0.33f)
            {
                coming.Add((WaveMonsters.Find(special)!, miniBosses, wave.Target));
                miniBosses = 0;
            }
        }
        if (IsBossWave && (_flags & NoBoss) == 0)
        {
            QuakeMonsterDef[] bosses = [.. WaveMonsters.All.Where(static m => m.Has(QuakeMonsterFlags.Boss)
                && !m.Has(QuakeMonsterFlags.Hidden) && !m.Has(QuakeMonsterFlags.Stationary) && !m.Has(QuakeMonsterFlags.Part))];
            coming.Add((bosses[Qc.RandomInt(bosses.Length)], 1, ""));
        }
        foreach ((QuakeMonsterDef monster, int count, string target) in coming)
        {
            List<SpawnPoint> ways = PointsFor(monster, target);
            if (ways.Count == 0) continue;
            int each = count / ways.Count, more = count % ways.Count;
            for (int i = 0; i < ways.Count; i++)
                if (each + (i < more ? 1 : 0) is > 0 and var share) ways[i].Queue.Add((monster, share));
            MonstersTotal += count;
        }
        if (!_toldFlying && coming.Exists(static c => c.Monster.Has(QuakeMonsterFlags.Fly)))
        {
            _toldFlying = true;
            Tell(QuakeNotificationId.CenterBewareSkies);
        }
    }

    private List<SpawnPoint> PointsFor(QuakeMonsterDef monster, string target)
    {
        List<SpawnPoint> open = _points.FindAll(p => p.Wave <= Wave);
        if (target.Length > 0 && open.FindAll(p => p.Edict.TargetName == target) is { Count: > 0 } named) return named;
        TowerSpawnKind kind = monster.Has(QuakeMonsterFlags.Boss) ? TowerSpawnKind.Boss : monster.Has(QuakeMonsterFlags.Fly) ? TowerSpawnKind.Flying
            : monster.Has(QuakeMonsterFlags.Swim) ? TowerSpawnKind.Swimming : TowerSpawnKind.Normal;
        List<SpawnPoint> fitting = open.FindAll(p => p.Kind == kind);
        // Maps without a way of their own for these let them in with the others.
        return fitting.Count > 0 || kind == TowerSpawnKind.Swimming ? fitting : open.FindAll(static p => p.Kind == TowerSpawnKind.Normal);
    }

    /// <summary><c>td_CombatPhase</c>.</summary>
    private void StartCombat()
    {
        _phaseEnds = float.PositiveInfinity;
        mod.Game.Announce("Combat phase!");
        Tell(QuakeNotificationId.CenterRoundCombatphase);
        Play(_sounds[1]);
        foreach (DefenseTower tower in _towers)
            if (tower.IsAlive) Qc.Sound(tower.Edict, SoundChannel.Voice, tower.StartSound);
        turrets.Fuel.RemoveLoose();
        RemoveLoot(0);
        _ready.Clear();
        foreach (SpawnPoint point in _points) point.NextAt = Qc.Time + 0.25f + Qc.Random() * _spawnEvery;
        Enter(TowerDefensePhase.Combat);
    }

    private void Won()
    {
        Tell(QuakeNotificationId.CenterRoundComplete);
        Play(_sounds[3]);
        if (WaveCount == 0 || Wave < WaveCount)
        {
            // Nothing may start a second countdown meanwhile.
            Phase = TowerDefensePhase.Init;
            Report(force: true);
            After(5f, StartBuilding);
            return;
        }
        Enter(TowerDefensePhase.Win);
        After(2f, () =>
        {
            foreach (DefenseTower tower in _towers) tower.Edict.TakeDamage = DamageMode.No;
            turrets.Fuel.RemoveLoose();
            foreach (QuakeTurret turret in turrets.All.ToArray())
            {
                mod.World.TeleportFog(turret.Edict.Origin);
                turrets.Remove(turret);
            }
            Rank();
            After(3f, () =>
            {
                foreach (DefenseTower tower in _towers)
                {
                    if (tower.Edict.IsFreed) continue;
                    Qc.Effect(QuakeEffectId.Cheer, Qc.Center(tower.Edict));
                    Qc.Sound(tower.Edict, SoundChannel.Voice, "misc/cheer.wav");
                }
                After(5f, () => mod.Game.RequestLevel("td"));
            });
        });
    }

    private void Rank()
    {
        string key = $"{mod.Game.MapName}/td{Skill}";
        (Entity Player, DefenderScore Score)[] order = [.. _scores.Where(static p => !p.Key.IsFreed).Select(static p => (p.Key, p.Value)).OrderByDescending(static p => p.Value.Total)];
        if (order.Length > 0)
        {
            string name = QuakeDeath.NameOf(order[0].Player);
            mod.Game.Announce($"Most valuable player: {name} with {order[0].Score.Total} points");
            if (records.Submit(key + "/score", order[0].Score.Total, name)) mod.Game.Announce("That is a new record!");
        }
        float time = Qc.Time - _startedAt;
        if (records.Submit(key + "/time", time, order.Length > 0 ? QuakeDeath.NameOf(order[0].Player) : "", lowerIsBetter: true))
            mod.Game.Announce($"Fastest victory on this map: {QuakeRunTimer.Format(time)}");
    }

    private void Lost(DefenseTower tower)
    {
        if (Phase is TowerDefensePhase.Lose or TowerDefensePhase.Win) return;
        mod.Game.Announce("Game over, the monsters win");
        _phaseEnds = float.PositiveInfinity;
        _later.Clear();
        Enter(TowerDefensePhase.Lose);
        After(2f, () =>
        {
            Qc.Effect(QuakeEffectId.ExplosionMedium, Qc.Center(tower.Edict));
            Qc.SoundAt(Qc.Center(tower.Edict), "weapons/r_exp3.wav");
            tower.Edict.Solid = Solid.Not;
            Api.Entities.SetModel(tower.Edict, "");
        });
        After(5f, () => mod.Game.RequestLevel("td"));
    }

    // ----- each frame -----

    internal void Update()
    {
        if (!HasManager) return;
        foreach ((float at, Action act) in _later.ToArray())
        {
            if (Qc.Time < at || !_later.Remove((at, act))) continue;
            act();
        }
        switch (Phase)
        {
            case TowerDefensePhase.Build:
                CountDown();
                if (Qc.Time >= _phaseEnds) StartCombat();
                break;
            case TowerDefensePhase.Combat:
                LetIn();
                Drive();
                if (MonstersKilled >= MonstersTotal && _attackers.Count == 0) Won();
                break;
            case TowerDefensePhase.Lose:
                Drive();
                break;
        }
        foreach (Chest chest in _chests.ToArray())
        {
            if (Qc.Time < chest.RemoveAt) continue;
            Qc.Remove(chest.Edict);
            _chests.Remove(chest);
        }
        if (Phase != TowerDefensePhase.Build)
        {
            turrets.Fuel.Limit(Math.Max(1, QuakeTurretsModule.MostFuel.Int));
            RemoveLoot(Math.Max(1, QuakeTurretsModule.MostLoot.Int));
        }
        Report();
    }

    private void CountDown()
    {
        if (float.IsPositiveInfinity(_phaseEnds)) return;
        int left = (int)MathF.Ceiling(_phaseEnds - Qc.Time);
        if (left >= _countdown || left <= 0) return;
        _countdown = left;
        Tell(QuakeNotificationId.CenterCountdownRoundstart, Wave.ToString(), left.ToString());
        Play("misc/talk.wav", 0.5f);
    }

    private void Report(bool force = false)
    {
        HordeWaveMessage m = broadcast.Message;
        Attacker? boss = _attackers.Find(static a => a.Kind.Has(QuakeMonsterFlags.Boss));
        m.Flags = WaveFlags.Active | WaveFlags.TowerDefence | (boss is not null || IsBossWave ? WaveFlags.Boss : 0);
        m.Phase = Phase switch
        {
            TowerDefensePhase.Build => WavePhase.Build, TowerDefensePhase.Combat => WavePhase.Combat, TowerDefensePhase.Win => WavePhase.Victory, _ => WavePhase.Loading,
        };
        m.Wave = Wave;
        m.WaveCount = WaveCount;
        m.MonstersTotal = MonstersTotal;
        m.MonstersRemaining = Math.Max(0, MonstersTotal - MonstersKilled);
        m.Lives = _towers.Count(static t => t.IsAlive);
        m.PhaseTimeLeft = TimeLeft;
        broadcast.Boss(boss?.Edict, boss?.Kind.DisplayName ?? "");
        broadcast.Send(force);
    }

    // ----- monsters -----

    private void LetIn()
    {
        foreach (SpawnPoint point in _points)
        {
            if (point.Queue.Count == 0 || Qc.Time < point.NextAt) continue;
            int pick = Qc.RandomInt(point.Queue.Count);
            (QuakeMonsterDef kind, int left) = point.Queue[pick];
            // The host traces against other monsters even when they share a damage group.
            // Leave the next one queued until its predecessor clears the spawn point.
            Vector3 at = point.Edict.Origin;
            if (_attackers.Exists(a => WaveSpawner.IsAlive(a.Edict) &&
                Waves.Overlaps(at + kind.Mins, at + kind.Maxs, a.Edict.AbsMin, a.Edict.AbsMax)))
            {
                point.NextAt = Qc.Time + 0.1f;
                continue;
            }
            point.NextAt = Qc.Time + 0.25f + _spawnEvery * Qc.Random();
            if (left <= 1) point.Queue.RemoveAt(pick);
            else point.Queue[pick] = (kind, left - 1);
            bool boss = kind.Has(QuakeMonsterFlags.Boss);
            float more = Scale * (Skill + 1) * Wave;
            Entity? body = spawner.Spawn(kind, point.Edict.Origin, point.Edict.Angles.Y, QuakeTurretSystem.MonsterGroup, boss ? 1f : 1f + 0.02f * more);
            if (body is null)
            {
                // One that could not come in must not hold up the wave.
                MonstersKilled++;
                continue;
            }
            float speed = boss ? 1f : Math.Clamp(1f + 0.04f * more, 1f, 5f);
            if (!kind.Has(QuakeMonsterFlags.Fly)) turrets.MakeInvincible(body, 2.2f);
            mod.World.TeleportFog(point.Edict.Origin);
            _attackers.Add(new Attacker(body, kind, point.Target, speed));
        }
    }

    /// <summary>Counts the dead and leads the living along their path to a tower.</summary>
    private void Drive()
    {
        foreach (Attacker a in _attackers.ToArray())
        {
            Entity e = a.Edict;
            if (!WaveSpawner.IsAlive(e))
            {
                _attackers.Remove(a);
                MonstersKilled++;
                if (e.IsFreed || Phase != TowerDefensePhase.Combat) continue;
                turrets.Fuel.Scatter(Qc.Center(e), (int)MathF.Round(MathF.Max(10f, e.MaxHealth * 0.25f)), null, chest: false);
                if (Qc.Random() < 0.15f) DropItem(Qc.Center(e));
                continue;
            }
            if (a.Kind.Has(QuakeMonsterFlags.Boss)) continue;
            Vector3 goal = NextGoal(a);
            if (goal == Vector3.Zero) continue;
            if (e.Enemy is not null && !e.Enemy.IsFreed && e.Enemy.Health > 0f) continue;
            Entity? prey = Qc.InRadius(e.Origin, NoticeTower).Find(it => IsTower(it) && it.Health > 0f)
                ?? Qc.InRadius(e.Origin, NoticeTurret).Find(it => turrets.Of(it) is { IsAlive: true } && it.Solid == Solid.BBox && (it.Flags & EntFlags.NoTarget) == 0);
            Ent monster = Ent.Of(e);
            if (prey is not null)
            {
                monster.Enemy = Ent.Of(prey);
                monster.Enemy.MonsterAttack = true;
                QuakeMonsterAi.FoundTarget(monster);
            }
            else
            {
                Vector3 way = goal - e.Origin;
                float yaw = MathF.Atan2(way.Y, way.X) * (180f / MathF.PI);
                // Some scripts encode movement only in animation frames, leaving catalog speed zero.
                float speed = a.Kind.Speed > 0f ? a.Kind.Speed : 100f;
                QuakeMonsterAi.TWalkmove(monster, yaw, speed * a.Speed * Qc.FrameTime);
            }
        }
    }

    private Vector3 NextGoal(Attacker a)
    {
        for (int step = 0; step < 8 && a.Goal.Length > 0; step++)
        {
            Entity[] next = QuakeTriggerWorld.Named(a.Goal);
            if (next.Length == 0) { a.Goal = ""; break; }
            Entity mark = next[0];
            if (IsTower(mark)) return mark.Health > 0f ? Qc.Center(mark) : Vector3.Zero;
            Vector3 way = mark.Origin - a.Edict.Origin;
            if (!a.Kind.Has(QuakeMonsterFlags.Fly)) way.Z = 0f;
            if (way.Length() > WaypointReach) return mark.Origin;
            a.Goal = mark.Target ?? "";
        }
        DefenseTower? nearest = _towers.Where(static t => t.IsAlive).MinBy(t => (t.Edict.Origin - a.Edict.Origin).LengthSquared());
        return nearest is null ? Vector3.Zero : Qc.Center(nearest.Edict);
    }

    /// <summary>Somebody killed one of the monsters of the wave.</summary>
    internal void CreditKill(Entity victim, Entity? killer, string deathType)
    {
        if (_attackers.Find(a => a.Edict == victim) is not { } dead || killer is null) return;
        Entity? player = Qc.IsPlayer(killer) ? killer : turrets.Of(killer)?.Builder;
        if (player is null) return;
        DefenderScore score = ScoreOf(player);
        if (player == killer) score.Kills++;
        else score.TurretKills++;
        if (dead.Kind.Has(QuakeMonsterFlags.Boss)) score.BossKills++;
    }

    // ----- towers -----

    public bool IsTower(Entity e) => _towers.Exists(t => t.Edict == e);

    /// <summary>Only the monsters of the wave hurt a tower; bosses would end the game at once.</summary>
    internal static bool MayHurt(Entity attacker, Func<Entity, bool> isBoss)
    {
        Entity by = Qc.IsMonster(attacker) ? attacker : attacker.Owner ?? attacker;
        return Qc.IsMonster(by) && !isBoss(by) && by.Smb().Charmer is null;
    }

    internal bool MayHurtTower(Entity attacker) => MayHurt(attacker, static e => (e.Smb().Traits & TargetTraits.Boss) != 0);

    private void TowerDamaged(DefenseTower tower, Entity? attacker, float damage)
    {
        if (!tower.IsAlive || damage <= 0f || attacker is null || !MayHurtTower(attacker) || Phase is TowerDefensePhase.Win or TowerDefensePhase.Lose) return;
        tower.Edict.Health -= damage;
        if (tower.Edict.Health <= 0f)
        {
            tower.Edict.Health = 0f;
            tower.Edict.TakeDamage = DamageMode.No;
            Lost(tower);
            return;
        }
        if (Qc.Time >= tower.NextPain)
        {
            tower.NextPain = Qc.Time + 0.1f;
            Qc.Sound(tower.Edict, SoundChannel.Voice, tower.PainSound);
        }
        if (Qc.Time < _nextAlarm) return;
        _nextAlarm = Qc.Time + 5f;
        Tell(QuakeNotificationId.CenterTowerUnderattack);
        Play(Qc.Random() < 0.15f ? "td/alarme.wav" : "td/alarm.wav");
    }

    // ----- chests and loot -----

    private void Open(Chest chest)
    {
        if (chest.Opened || Phase is not (TowerDefensePhase.Build or TowerDefensePhase.Combat)) return;
        chest.Opened = true;
        Vector3 top = chest.Edict.Origin + new Vector3(0f, 0f, 32f);
        turrets.Fuel.Scatter(top, chest.Count * _startWave * (Skill + 1), chest.Edict, chest: true, Axes.From(chest.Edict.Angles).F);
        for (int i = 1 + (int)(Qc.Random() * 4f); i > 0; i--) DropItem(top);
        Qc.Sound(chest.Edict, SoundChannel.Item, "td/chest_open.wav");
        if ((chest.Flags & SingleUse) != 0) chest.RemoveAt = Qc.Time + 2f;
    }

    /// <summary><c>td_DropItem</c>.</summary>
    public void DropItem(Vector3 origin)
    {
        string loot = TowerDefenseWaves.Loot(Wave);
        (QuakeAmmo ammo, float amount) = TowerDefenseWaves.Ammo(loot);
        Entity? item = ammo != QuakeAmmo.None
            ? QuakeItemManager.PlaceBackpack(turrets.All.Count > 0 ? turrets.All[0].Edict : _towers.Count > 0 ? _towers[0].Edict : Qc.Spawn("td_loot", origin),
                origin, pack => pack.Ammo[ammo] = amount, "").Edict
            : QuakeItemManager.Spawn(loot, origin, new ItemOptions { Flags = QuakeItemManager.FlagSuspended });
        if (item is null) return;
        item.MoveType = MoveType.Toss;
        item.Velocity = new Vector3(Qc.Crandom() * 100f, Qc.Crandom() * 100f, 300f);
        Qc.LeaveGround(item);
        Qc.RemoveAfter(item, Backpack.Life);
        _loot.Add(item);
    }

    /// <summary>Keeps no more than this many dropped items about.</summary>
    private void RemoveLoot(int most)
    {
        _loot.RemoveWhere(static e => e.IsFreed);
        foreach (Entity old in _loot.Take(Math.Max(0, _loot.Count - most)).ToArray())
        {
            Qc.Remove(old);
            _loot.Remove(old);
        }
    }

    // ----- players -----

    /// <summary>A player wants the fight to start; enough of them cut the wait short.</summary>
    public bool SetReady(Entity player)
    {
        if (Phase != TowerDefensePhase.Build || !_ready.Add(player)) return false;
        int players = Qc.Players().Count(static p => Qc.IsAlive(p));
        int needed = Math.Max(1, (int)MathF.Ceiling(players * Math.Clamp(QuakeTurretsModule.Majority.Value, 0.01f, 1f)));
        if (_ready.Count(static p => !p.IsFreed) < needed) return true;
        _phaseEnds = MathF.Min(_phaseEnds, Qc.Time + 5f);
        _countdown = 6;
        return true;
    }

    internal void PlayerDied(Entity player)
    {
        if (Phase == TowerDefensePhase.Combat) DropShare(player);
    }

    internal void PlayerLeft(Entity player)
    {
        if (Phase == TowerDefensePhase.Combat) DropShare(player);
        else turrets.Fuel.DropFrom(player, TurretFuel.Most);
        turrets.Fuel.Forget(player);
        _ready.Remove(player);
        _scores.Remove(player);
    }

    private void DropShare(Entity player) => turrets.Fuel.DropFrom(player, turrets.Fuel.Of(player) / 2);
}
