using System.Globalization;
using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary>
/// All Quake map entities of the running map: creates them, passes on who fires whom, and keeps their timers.
/// </summary>
public sealed partial class QuakeTriggerWorld(QuakeGame game)
{
    internal const string TalkSound = "misc/quake_talk.wav";

    /// <summary>A chain of targets longer than this is a loop in the map.</summary>
    private const int LongestChain = 64;

    private readonly Dictionary<Entity, QuakeTriggerEntity> _byEdict = [];
    private readonly List<QuakeTriggerEntity> _entities = [];
    private readonly List<Definition> _definitions = [];
    private readonly PriorityQueue<Action, (float Time, long Order)> _timers = new();
    private long _timerOrder;
    private int _chain;
    private bool _started;
    private bool _startAgain;
    private readonly List<(MapEntitySpawnContext Context, Entity Edict)> _waiting = [];

    /// <summary>An entity as the map describes it, to build it again when the match restarts.</summary>
    private readonly record struct Definition(string ClassName, Vector3 Origin, Vector3 Angles, IReadOnlyDictionary<string, string> Fields);

    public QuakeGame Game { get; } = game;

    /// <summary>The entity whose targets are being fired right now.</summary>
    public QuakeTriggerEntity? Source { get; private set; }

    public IReadOnlyList<QuakeTriggerEntity> Entities => _entities;

    /// <summary>Players that no trigger notices, for the abilities that hide them.</summary>
    public Func<Entity, bool> IsHidden { get; set; } = static _ => false;

    /// <summary>Whether something is a copy of a player that draws monsters away. A champion's ability makes those.</summary>
    public Func<Entity, bool> IsDecoy { get; set; } = static body => body.ClassName == "decoy";

    /// <summary>Problems in the map, for the server log.</summary>
    public Action<string> Warn { get; set; } = static _ => { };

    /// <summary>Runs a line on the server console; the mod connects it for trigger_command and info_command.</summary>
    public Action<string> ServerCommand { get; set; } = static _ => { };

    /// <summary>Changes the music of a player (null for everybody): target_music and trigger_music.</summary>
    public event Action<Entity?, MusicChange>? MusicChanged;

    /// <summary>Tints or fades the screen of a player: trigger_fade, fog and earthquakes.</summary>
    public event Action<Entity?, ScreenChange>? ScreenChanged;

    /// <summary>A <c>target_transform</c> turns a player into a champion, or back.</summary>
    public event Action<Entity, ChampionRequest>? ChampionRequested;

    // ----- creating -----

    /// <summary>An entity is being created while the map runs, not by the map itself.</summary>
    internal bool IsSpawning { get; private set; }

    /// <summary>
    /// Whether the entity's spawnflags leave it out at the current skill, in cooperative play or in deathmatch.
    /// </summary>
    public bool IsLeftOut(int spawnFlags)
    {
        var flags = (QuakeSpawnFlags)spawnFlags;
        if (Game.Deathmatch)
            return flags.HasFlag(QuakeSpawnFlags.NotDeathmatch);
        if (Game.Coop ? flags.HasFlag(QuakeSpawnFlags.NotInCoop) : flags.HasFlag(QuakeSpawnFlags.CoopOnly))
            return true;
        return Game.Skill switch
        {
            QuakeSkill.Easy => flags.HasFlag(QuakeSpawnFlags.NotEasy),
            QuakeSkill.Normal => flags.HasFlag(QuakeSpawnFlags.NotMedium),
            _ => flags.HasFlag(QuakeSpawnFlags.NotHard),
        };
    }

    /// <summary>
    /// Takes an entity of the map over. It is built in <see cref="Start"/>: the host does not know the name of the
    /// map before, and some entities behave differently on certain maps.
    /// </summary>
    public void SpawnFromMap(MapEntitySpawnContext context)
    {
        if (IsSpawning)
        {
            context.Entity = context.Entity is { } body ? Build(context, body)?.Edict : null;
            return;
        }
        if (_started)
        {
            // The host creates the whole map again, for an editor or a test.
            Clear();
            _startAgain = true;
        }
        _definitions.Add(new Definition(context.ClassName, context.Origin, context.Angles, context.Fields));
        if (context.Entity is not { } edict)
            return;
        if (IsLeftOut(context.GetInt("spawnflags")))
            context.Entity = null;
        else
            _waiting.Add((context, edict));
    }

    /// <summary>Creates an entity while the map runs.</summary>
    public QuakeTriggerEntity? Create(string className, Vector3 origin, params (string Key, string Value)[] keys)
        => Create(new Definition(className, origin, Vector3.Zero, keys.ToDictionary(static pair => pair.Key, static pair => pair.Value)));

    private QuakeTriggerEntity? Create(Definition definition)
    {
        Entity edict = Api.Entities.Spawn();
        edict.ClassName = definition.ClassName;
        edict.Origin = definition.Origin;
        edict.Angles = definition.Angles;
        var context = new MapEntitySpawnContext(definition.ClassName, definition.Origin, definition.Angles, definition.Fields, edict);
        return BuildOrRemove(context, edict);
    }

    /// <summary>Builds an entity; one that fails is left out instead of taking the rest of the map down.</summary>
    private QuakeTriggerEntity? BuildOrRemove(MapEntitySpawnContext context, Entity edict)
    {
        QuakeTriggerEntity? entity = null;
        try
        {
            entity = Build(context, edict);
        }
        catch (Exception e)
        {
            Warn($"The {context.ClassName} at {context.Origin} is left out: {e}");
            Of(edict)?.Remove();
        }
        if (entity is null && !edict.IsFreed)
            MapMover.RemoveEntity(edict);
        return entity;
    }

    private QuakeTriggerEntity? Build(MapEntitySpawnContext context, Entity edict)
    {
        if (QuakeTriggerRegistry.Create(context, Game.MapName) is not { } entity)
            return null;
        // The host fills the angles from "angle" as well as "angles".
        _byEdict[edict] = entity;
        _entities.Add(entity);
        entity.Attach(this, context, edict);
        entity.Spawn();
        if (_started && !entity.IsRemoved)
            entity.MapStarted();
        return entity.IsRemoved ? null : entity;
    }

    /// <summary>Builds the entities of the map, then lets each of them look for the others.</summary>
    public void Start()
    {
        _startAgain = false;
        foreach ((MapEntitySpawnContext context, Entity edict) in _waiting)
        {
            if (!edict.IsFreed)
                BuildOrRemove(context, edict);
        }
        _waiting.Clear();
        _started = true;
        foreach (QuakeTriggerEntity entity in _entities.ToArray())
        {
            if (!entity.IsRemoved)
                entity.MapStarted();
        }
    }

    /// <summary>Puts every entity back to how the map starts.</summary>
    public void Reset()
    {
        foreach (QuakeTriggerEntity entity in _entities.ToArray())
            entity.Remove();
        ClearLoose();
        Game.SecretsFound = 0;
        Game.SecretsTotal = 0;
        foreach (Definition definition in _definitions)
        {
            if (!IsLeftOut(FlagsOf(definition.Fields)))
                Create(definition);
        }
        Start();
    }

    public void Clear()
    {
        foreach (QuakeTriggerEntity entity in _entities.ToArray())
            entity.Remove();
        _definitions.Clear();
        _waiting.Clear();
        ClearLoose();
        Game.SecretsFound = 0;
        Game.SecretsTotal = 0;
    }

    /// <summary>Drops what flies around and what was planned.</summary>
    private void ClearLoose()
    {
        Debris.Clear();
        Projectiles.Clear();
        Sheltered.Clear();
        FogOf.Clear();
        _timers.Clear();
        _shakeUntil = 0f;
        _started = false;
    }

    internal void Forget(QuakeTriggerEntity entity)
    {
        _entities.Remove(entity);
        _byEdict.Remove(entity.Edict);
        if (!entity.Edict.IsFreed)
            MapMover.RemoveEntity(entity.Edict);
    }

    internal static int FlagsOf(IReadOnlyDictionary<string, string> fields)
        => fields.TryGetValue("spawnflags", out string? text) && float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value)
            ? (int)value
            : 0;

    /// <summary>
    /// The number a counter needs. -4 in the map stands for as many as there are players in cooperative play,
    /// growing slower for large groups.
    /// </summary>
    public int CountFor(int count)
    {
        if (count != -4)
            return count;
        return Game.Coop
            ? Game.ActivePlayers.Count() switch
            {
                <= 1 => 1,
                <= 4 and var few => few,
                < 6 => 4,
                < 8 => 5,
                < 10 => 6,
                < 12 => 7,
                < 16 => 8,
                < 20 => 9,
                _ => 10,
            }
            : 1;
    }

    // ----- looking up -----

    public QuakeTriggerEntity? Of(Entity? edict) => edict is not null && _byEdict.TryGetValue(edict, out QuakeTriggerEntity? entity) ? entity : null;

    /// <summary>Everything with this targetname, including the entities of the host and of other mods.</summary>
    public static Entity[] Named(string name) => name.Length == 0 ? [] : [.. MapMover.FindByTargetName(name)];

    public static Entity? FirstNamed(string name) => name.Length == 0 ? null : MapMover.FindFirstByTargetName(name);

    public IEnumerable<T> OfType<T>() where T : QuakeTriggerEntity => _entities.OfType<T>();

    /// <summary>The entities that fire the given name.</summary>
    public IEnumerable<QuakeTriggerEntity> Targeting(string name)
        => name.Length == 0 ? [] : _entities.Where(entity => Array.IndexOf(entity.Targets, name) >= 0);

    // ----- firing -----

    /// <summary>Quake's SUB_UseTargets.</summary>
    public void Fire(QuakeTriggerEntity source, Entity? activator, bool silent, TargetSlots slots)
    {
        string message = silent ? "" : source.Message;
        string noise = silent ? "" : source.Edict.Noise;
        string killTarget = source.KillTarget;
        string[] targets = [.. source.Targets.Where((name, slot) => name.Length > 0 && slots.HasFlag((TargetSlots)(1 << slot)))];
        if (source.Delay > 0f)
            After(source.Delay, () => FireNow(source, activator, message, noise, killTarget, targets));
        else
            FireNow(source, activator, message, noise, killTarget, targets);
    }

    private void FireNow(QuakeTriggerEntity source, Entity? activator, string message, string noise, string killTarget, string[] targets)
    {
        if (_chain >= LongestChain)
        {
            Warn($"The targets of a {source.ClassName} at {source.Edict.Origin} fire each other in a circle; the chain was cut.");
            return;
        }

        if (message.Length > 0)
            ShowMessage(source, activator, message, quiet: noise.Length > 0);

        QuakeTriggerEntity? previous = Source;
        Source = source;
        _chain++;
        try
        {
            foreach (Entity victim in Named(killTarget))
                RemoveEntity(victim);
            foreach (string target in targets)
                UseNamed(target, activator, source);
        }
        finally
        {
            _chain--;
            Source = previous;
        }
    }

    private static void UseNamed(string name, Entity? activator, QuakeTriggerEntity source)
    {
        Entity[] found = [.. Named(name).Where(entity => entity != source.Edict && entity.Use is not null)];
        if (source.FireRandomTarget && found.Length > 1)
            found = [found[Prandom.RangeInt(0, found.Length)]];
        foreach (Entity entity in found)
        {
            // An earlier one may have removed it.
            if (!entity.IsFreed)
                entity.Use?.Invoke(entity, activator ?? source.Edict);
        }
    }

    /// <summary>Prints a trigger's message to whoever set it off and to the players close to them.</summary>
    private void ShowMessage(QuakeTriggerEntity source, Entity? activator, string message, bool quiet)
    {
        if (!QuakeGame.IsPlayer(activator))
            return;
        float range = source.Wait is > 0f and < 999f ? QuakeCvars.MessageRangeRetrigger.Value : QuakeCvars.MessageRange.Value;
        foreach (Entity player in Game.ActivePlayers.ToArray())
        {
            if (player != activator && Vector3.DistanceSquared(player.Origin, activator!.Origin) > range * range)
                continue;
            Game.CenterPrint(player, message);
            if (!quiet)
                QuakeGame.Sound(player, TalkSound, channel: SoundChannel.VoiceAuto);
        }
    }

    /// <summary>Prints a message with the usual sound to one player.</summary>
    public void Tell(Entity player, string message, string sound = TalkSound)
    {
        if (message.Length == 0)
            return;
        Game.CenterPrint(player, message);
        QuakeGame.Sound(player, sound, channel: SoundChannel.VoiceAuto);
    }

    /// <summary>Removes an entity of this world or of the host.</summary>
    public void RemoveEntity(Entity edict)
    {
        if (QuakeGame.IsPlayer(edict))
            return;
        if (Of(edict) is { } entity)
            entity.Remove();
        else if (!edict.IsFreed)
            MapMover.RemoveEntity(edict);
    }

    internal void ChangeMusic(Entity? player, in MusicChange change) => MusicChanged?.Invoke(player, change);

    internal void RequestChampion(Entity player, in ChampionRequest request) => ChampionRequested?.Invoke(player, request);

    internal void ChangeScreen(Entity? player, in ScreenChange change) => ScreenChanged?.Invoke(player, change);

    // ----- time -----

    public void After(float seconds, Action action) => _timers.Enqueue(action, (QuakeGame.Now + seconds, _timerOrder++));

    /// <summary>Runs what is due. Call once per server frame.</summary>
    public void Update()
    {
        if (_startAgain)
            Start();
        float now = QuakeGame.Now;
        while (_timers.TryPeek(out Action? action, out (float Time, long Order) due) && due.Time <= now)
        {
            _timers.Dequeue();
            action();
        }
        ShakeGround(now);

        // The host may have removed an entity on its own.
        for (int i = _entities.Count - 1; i >= 0; i--)
        {
            if (i < _entities.Count && _entities[i].Edict.IsFreed)
                _entities[i].Remove();
        }
    }
}

/// <summary>What a music trigger asks for; an empty track stops the music.</summary>
public readonly record struct MusicChange(string Track, float Volume, float FadeIn, float FadeOut);

/// <summary>What a map wants to turn a player into.</summary>
/// <param name="Name">The champion; empty to turn the player back.</param>
/// <param name="Toggles">A player who already is a champion turns back.</param>
/// <param name="Seconds">How long it lasts; 0 for no limit.</param>
/// <param name="Health">The health of the champion; 0 for the usual.</param>
public readonly record struct ChampionRequest(string Name, bool Toggles, float Seconds, float Health);

/// <summary>A colour over a player's screen, or a shake of their view.</summary>
/// <param name="Color">Red, green and blue from 0 to 1.</param>
/// <param name="Alpha">How much the colour covers in the end.</param>
/// <param name="Seconds">Time until the colour is at full strength; 0 for at once.</param>
/// <param name="FogDensity">Density of fog instead of a flat colour, when above 0.</param>
/// <param name="Shake">Strength of a shaking view.</param>
public readonly record struct ScreenChange(Vector3 Color, float Alpha, float Seconds, float FogDensity = 0f, float Shake = 0f);
