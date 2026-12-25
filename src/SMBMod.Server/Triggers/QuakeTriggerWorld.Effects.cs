using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary>What several entities do to the world: lightning, earthquakes, teleports, new monsters.</summary>
public sealed partial class QuakeTriggerWorld
{
    private const float QuakeKick = 150f;

    /// <summary>Quake's monsters and the host's that come closest.</summary>
    private static readonly Dictionary<string, string> HostMonsters = new(StringComparer.OrdinalIgnoreCase)
    {
        ["monster_zombie"] = "zombie",
        ["monster_dog"] = "spider",
        ["monster_ogre"] = "golem",
        ["monster_shambler"] = "golem",
        ["monster_demon1"] = "wyvern",
        ["monster_wizard"] = "mage",
        ["monster_shalrath"] = "mage",
        ["monster_army"] = "zombie",
        ["monster_enforcer"] = "mage",
        ["monster_knight"] = "zombie",
        ["monster_hell_knight"] = "golem",
        ["monster_tarbaby"] = "spider",
    };

    private readonly List<Entity> _box = [];
    private float _shakeUntil;
    private float _shakeStrength;
    private string _shakeSound = "";
    private float _nextRumble;

    /// <summary>Pieces that break off and vanish.</summary>
    public Debris Debris { get; } = new();

    /// <summary>What traps have shot and is still flying.</summary>
    public TrapProjectiles Projectiles { get; } = new(game);

    /// <summary>The runes that the players have brought together.</summary>
    public QuakeRunes RunesFound
        => Game.Players.All.Aggregate(CarriedRunes, static (runes, state) => runes | state.Runes);

    /// <summary>Runes from earlier levels, which open gates although nobody holds them now.</summary>
    public QuakeRunes CarriedRunes { get; set; }

    /// <summary>The second mission pack and maps made for it use some spawnflags in another way.</summary>
    public bool IsRogueMap
        => Game.MapName.StartsWith("r1", StringComparison.OrdinalIgnoreCase)
        || Game.MapName.StartsWith("r2", StringComparison.OrdinalIgnoreCase)
        || Game.MapName.StartsWith("banjo", StringComparison.OrdinalIgnoreCase)
        || Game.MapName.Equals("e2m8", StringComparison.OrdinalIgnoreCase);

    /// <summary>The first entity with one of these names that is not locked.</summary>
    public Entity? FirstUnlocked(IReadOnlyList<string> names)
        => names.SelectMany(Named).FirstOrDefault(edict => !edict.IsFreed && Of(edict) is not { Locked: true });

    public Entity? ClosestPlayer(Vector3 origin)
        => Game.ActivePlayers.Where(QuakeGame.IsAlive).MinBy(player => Vector3.DistanceSquared(player.Origin, origin));

    /// <summary>Everybody in reach and in sight of a point, the closest first.</summary>
    public IEnumerable<Entity> Near(Vector3 origin, float radius, Func<Entity, bool> filter, Entity viewer)
        => Api.Entities.FindInRadius(origin, radius)
            .Where(body => body != viewer && !body.IsFreed && filter(body) && !IsHidden(body) && Sees(origin, body, viewer))
            .OrderBy(body => Vector3.DistanceSquared(body.Origin, origin))
            .ToArray();

    public Entity? Closest(Vector3 origin, float radius, Func<Entity, bool> filter, Entity viewer)
        => Near(origin, radius, body => QuakeGame.IsAlive(body) && filter(body), viewer).FirstOrDefault();

    private static bool Sees(Vector3 origin, Entity body, Entity viewer)
        => Api.Trace.Trace(origin, Vector3.Zero, Vector3.Zero, body.Origin, MoveFilter.NoMonsters, viewer) is var trace
            && (trace.Fraction >= 1f || trace.Ent == body);

    /// <summary>Every entity on the server, also those of the host.</summary>
    internal static Entity[] Everything => [.. Api.Entities.All ?? []];

    public bool IsBossAlive() => Everything.Any(static body => QuakeGame.IsMonster(body) && QuakeGame.IsAlive(body)
        && body.ClassName is "monster_boss" or "monster_oldone" or "monster_armagon" or "monster_dragon" or "monster_shambler_boss");

    /// <summary>Who is on the sheltered side of a <c>trigger_shelter_portal</c>.</summary>
    internal HashSet<Entity> Sheltered { get; } = [];

    /// <summary>The fog trigger that each player went through last.</summary>
    internal Dictionary<Entity, FogTrigger> FogOf { get; } = [];

    internal bool IsStruckByCoil(Entity body) => OfType<TeslaCoil>().Any(coil => coil.Strikes(body));

    /// <summary>
    /// A bolt that shows for <paramref name="seconds"/> and hurts whoever it goes through, each once.
    /// </summary>
    public void Lightning(Vector3 from, Vector3 to, Entity source, float damage, QuakeDeathType cause, float seconds = 0.1f,
        bool pierces = false, Entity? attacker = null, Entity? ignore = null)
    {
        Game.Beam(SmbParticleKind.Lightning, from, to, duration: seconds);
        if (damage <= 0f)
            return;
        Vector3 way = to - from;
        Vector3 side = Vector3.Normalize(new Vector3(-way.Y, way.X, 0f) is var flat && flat != Vector3.Zero ? flat : Vector3.UnitX) * 16f;
        HashSet<Entity> hit = ignore is null ? [source] : [source, ignore];
        // A bolt is about as thick as an arm: three traces side by side.
        foreach (Vector3 offset in (ReadOnlySpan<Vector3>)[Vector3.Zero, side, -side])
        {
            Vector3 start = from + offset;
            Entity skip = source;
            for (int depth = 0; depth < (pierces ? 8 : 1); depth++)
            {
                TraceResult trace = Api.Trace.Trace(start, Vector3.Zero, Vector3.Zero, to + offset, MoveFilter.Normal, skip);
                if (trace.Fraction >= 1f || trace.Ent is not { } body || body.TakeDamage == DamageMode.No)
                    break;
                if (hit.Add(body))
                {
                    Game.Particles(SmbParticleKind.Electrify, trace.EndPos);
                    QuakeGame.Hurt(body, source, attacker ?? source, damage, cause);
                }
                start = trace.EndPos;
                skip = body;
            }
        }
    }

    // ----- earthquakes -----

    public bool IsShaking => QuakeGame.Now < _shakeUntil;

    /// <summary>Shakes the whole map; players on the ground are thrown up a little.</summary>
    public void Shake(float seconds, float strength = QuakeKick, string sound = "misc/quake.wav")
    {
        _shakeUntil = MathF.Max(_shakeUntil, QuakeGame.Now + seconds);
        _shakeStrength = strength;
        _shakeSound = sound;
        _nextRumble = 0f;
        ChangeScreen(null, new ScreenChange(Vector3.Zero, 0f, seconds, Shake: strength / QuakeKick));
    }

    public void StopShaking()
    {
        if (!IsShaking)
            return;
        _shakeUntil = 0f;
        ChangeScreen(null, default);
    }

    private void ShakeGround(float now)
    {
        if (now >= _shakeUntil)
            return;
        bool rumble = now >= _nextRumble;
        if (rumble)
            _nextRumble = now + 1f;
        foreach (Entity player in Game.ActivePlayers.ToArray())
        {
            if (rumble)
                QuakeGame.Sound(player, _shakeSound, 1f, SoundLevels.AttenNone, SoundChannel.Auto);
            if (QuakeGame.IsAlive(player) && QuakeGame.OnGround(player))
                player.Velocity += new Vector3(0f, 0f, QuakeGame.Random() * _shakeStrength);
        }
    }

    // ----- teleports -----

    /// <summary>The flash and sound of a teleport.</summary>
    public void TeleportFog(Vector3 origin)
    {
        Game.Particles(SmbParticleKind.TeleportFog, origin);
        Api.Sound.PlayAt(origin, SoundChannel.Auto, $"misc/r_tele{Prandom.RangeInt(1, 6)}.wav", 1f, SoundLevels.AttenNorm);
    }

    /// <summary>
    /// Moves somebody to another place. Whoever stands there dies; a non-player who arrives at a player with the
    /// Pentagram dies itself.
    /// </summary>
    /// <param name="velocity">The speed after the teleport.</param>
    public void Teleport(Entity traveler, Vector3 destination, Vector3 angles, Vector3 velocity, bool telefrags = true)
    {
        if (telefrags)
            ClearPlace(traveler, destination);
        bool isPlayer = QuakeGame.IsPlayer(traveler);
        Api.Entities.SetOrigin(traveler, destination);
        traveler.OldOrigin = destination;
        traveler.Velocity = velocity;
        traveler.Angles = angles;
        QuakeGame.ClearOnGround(traveler);
        traveler.Effects ^= EffectFlags.Teleport;
        if (!isPlayer)
            return;
        traveler.ViewAngles = angles;
        traveler.FixAngle = true;
        traveler.FixAngleAngles = angles;
        traveler.LastTeleportTime = QuakeGame.Now;
        traveler.AntilagNeedsClear = true;
        Teleporters.OnPlayerFixAngle?.Invoke(traveler);
        Game.Players.Find(traveler)?.Antilag.Clear();
    }

    private void ClearPlace(Entity traveler, Vector3 destination)
    {
        _box.Clear();
        Api.Entities.FindInBox(destination + traveler.Mins - Vector3.One, destination + traveler.Maxs + Vector3.One, _box);
        foreach (Entity body in _box.ToArray())
        {
            if (body == traveler || body.IsFreed || body.TakeDamage == DamageMode.No || body.Health <= 0f
                || !(QuakeGame.IsPlayer(body) || QuakeGame.IsMonster(body)) || body.Solid is Solid.Not or Solid.Trigger)
                continue;
            if (!QuakeGame.IsPlayer(traveler)
                && Game.Players.Find(body)?.HasPowerup(QuakePowerups.Invulnerability, QuakeGame.Now) == true)
            {
                QuakeCombatSystem.Telefrag(traveler, body);
                return;
            }
            QuakeCombatSystem.Telefrag(body, traveler);
        }
    }

    // ----- new entities -----

    /// <summary>
    /// Creates any kind of entity while the map runs: one of this mod, one that another part of the mod or
    /// another mod knows, one of the host, or the host's closest monster.
    /// </summary>
    public Entity? SpawnEntity(string className, Vector3 origin, Vector3 angles, IReadOnlyDictionary<string, string> fields, Entity? follow = null)
    {
        Entity edict = Api.Entities.Spawn();
        edict.ClassName = className;
        edict.Origin = origin;
        edict.Angles = angles;
        Api.Entities.SetOrigin(edict, origin);
        Entity? spawned = edict;
        bool outer = IsSpawning;
        IsSpawning = true;
        bool taken;
        try
        {
            taken = GameHooks.FireMapEntitySpawn(className, origin, angles, fields, ref spawned);
        }
        finally
        {
            IsSpawning = outer;
        }
        if (taken)
        {
            if (spawned != edict && !edict.IsFreed)
                Api.Entities.Remove(edict);
            return spawned;
        }
        if (SpawnFuncs.TrySpawn(className, edict))
            return edict.IsFreed ? null : edict;
        if (HostMonsters.TryGetValue(className, out string? monster))
        {
            Entity? body = MonsterAI.SpawnMonster(edict, monster, null, follow, follow, origin, respawn: false, removeIfInvalid: true, moveFlags: 1);
            if (body is { IsFreed: false })
                return body;
        }
        if (!edict.IsFreed)
            Api.Entities.Remove(edict);
        Warn($"Nothing here knows how to create a {className}.");
        return null;
    }
}
