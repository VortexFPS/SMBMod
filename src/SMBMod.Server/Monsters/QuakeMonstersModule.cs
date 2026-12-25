using System.Numerics;
using System.Reflection;
using SMBMod.Server.Core;
using SMBMod.Server.Monsters.Scripts;
using SMBMod.Server.Triggers;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;
using VortexArena.Engine.Simulation;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters;

/// <summary>
/// The monsters of the mod: places those of the map, runs what the engine does not do for them, gives the weapons and items
/// their allies, and tells the clients about bosses.
/// </summary>
public sealed class QuakeMonstersModule : ISmbServerModule
{
    /// <summary>An ally from the Horn of Conjuring has at least this much health.</summary>
    private const float ConjuredHealth = 1000f;

    private const float LavaDamage = 30f, LavaDamageUndead = 120f, LavaDamageOther = 10f, SlimeDamage = 4f, AirTime = 12f;
    private const float WaterCheckInterval = 0.5f;

    /// <summary>Map entities that lead monsters around and those of the monsters that have no spawn function in the modpack.</summary>
    private static readonly Dictionary<string, Action<Ent>> OwnSpawners = new(StringComparer.Ordinal)
    {
        ["path_follow"] = SpawnPathFollow,
        ["path_follow2"] = SpawnPathFollow2,
        ["path_angry"] = SpawnPathAngry,
        ["target_switchpath"] = SpawnTargetSwitchpath,
        ["target_cancelpause"] = SpawnTargetCancelpause,
        ["trigger_change_path"] = SpawnTriggerChangePath,
        ["monster_spikemine"] = SpawnSpikemine,
    };

    /// <summary>An entity as the map describes it, to build it again when the match restarts.</summary>
    private readonly record struct Definition(string ClassName, Vector3 Origin, Vector3 Angles, IReadOnlyDictionary<string, string> Fields);

    private static readonly FieldInfo[] MapState =
    [
        .. typeof(QuakeMonstersModule).Assembly.GetTypes()
            .SelectMany(static type => type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            .Where(static field => field.IsDefined(typeof(MapStateAttribute), false)),
    ];

    private readonly List<Definition> _definitions = [];
    private readonly List<(Definition Definition, Entity Edict)> _waiting = [];
    private readonly List<Ent> _built = [];
    private readonly List<Entity> _touchable = [];
    private readonly List<(string Name, Action<WeaponContext, bool> Ability)> _abilities = [];
    private SmbQuakeMod _mod = null!;
    private IServerModContext _context = null!;
    private QuakeMonsterOutput _output = null!;
    private QuakeMonsterTransformations _transformations = null!;
    private Func<string, Vector3, Entity, Entity?>? _summon;
    private Func<Entity, string>? _powerBefore;
    private bool _started, _restart;

    /// <summary>The players who play as Floyd or a kiwi.</summary>
    public QuakeMonsterTransformations Transformations => _transformations;

    /// <summary>Every map entity this module builds.</summary>
    public static IReadOnlyCollection<string> MapClassnames { get; } = [.. AllSpawners().Keys];

    // ---- life cycle ---------------------------------------------------------------------------------------------------

    public void OnLoad(SmbQuakeMod mod, IServerModContext context)
    {
        _mod = mod;
        _context = context;
        MonsterRuntime.Game = mod.Game;
        MonsterRuntime.Triggers = mod.World;
        foreach (QuakeCvar cvar in Cvars.All)
            context.RegisterCvar(cvar.Name, cvar.Default, cvar.Help);

        foreach (string name in MapClassnames)
            if (!QuakeTriggerRegistry.Knows(name)) context.RegisterMapEntitySpawner(name, SpawnFromMap);
        context.AddHook(GameHooks.MapWorldspawn, (ref GameHooks.MapWorldspawnArgs _) =>
        {
            // The host creates the whole map now, perhaps not for the first time.
            Clear();
            _definitions.Clear();
            _waiting.Clear();
            _started = false;
            return false;
        });

        _output = new QuakeMonsterOutput(mod, context);
        _transformations = new QuakeMonsterTransformations(mod.Modules.OfType<Champions.QuakeChampionsModule>().Single());
        Shop.QuakePresents.SpawnMonster = static (name, origin) =>
            QuakeMonsterRegistry.Find(name) is { } def ? QuakeMonsterRegistry.Spawn(def.Id, origin) : null;
        _summon = Summon;
        Qc.SummonAlly = _summon;
        _powerBefore = Star.PowerOf;
        Star.PowerOf = static eaten => QuakeMonsterRegistry.Of(eaten)?.MapClassname ?? eaten.ClassName;
        AddStarAbilities();
    }

    public void OnMapStart(string mapName)
    {
        Entity anchor = Api.Entities.Spawn();
        anchor.ClassName = "smb_quake_monster_anchor";
        anchor.Reset = _ => _restart = true;
        Start();
    }

    public void OnTick(float dt)
    {
        if (_restart) Restart();
        else if (!_started && _waiting.Count > 0) Start();
        RunHands();
        HitAtMuzzle();
        List<Ent> monsters = MonsterEnts();
        HurtByContents();
        Settle(monsters);
        TouchTriggers(monsters);
        TouchCorners(monsters);
        _output.Update(Time);
    }

    public void OnUnload()
    {
        Shop.QuakePresents.SpawnMonster = null;
        if (Qc.SummonAlly == _summon) Qc.SummonAlly = null;
        if (_powerBefore is not null) Star.PowerOf = _powerBefore;
        foreach ((string name, Action<WeaponContext, bool> ability) in _abilities)
            if (Star.Abilities.GetValueOrDefault(name) == ability) Star.Abilities.Remove(name);
        _abilities.Clear();
        ForgetDeathListeners();
        Clear();
        _definitions.Clear();
        _waiting.Clear();
        MonsterRuntime.Triggers = null;
    }

    // ---- the map ------------------------------------------------------------------------------------------------------

    private static Dictionary<string, Action<Ent>> AllSpawners()
    {
        Dictionary<string, Action<Ent>> all = new(Monsters.Spawners, StringComparer.Ordinal);
        foreach ((string name, Action<Ent> spawner) in OwnSpawners) all[name] = spawner;
        // Parts and forms that only other monsters make in the modpack, and names other mods' maps use.
        foreach (string name in QuakeMonsterRegistry.Classnames)
            if (!all.ContainsKey(name) && QuakeMonsterRegistry.ByClassname(name) is { } def)
                all[name] = self => MonsterStart(self, true, Monsters.ById(def.Id));
        return all;
    }

    private static readonly Dictionary<string, Action<Ent>> Spawners = AllSpawners();

    /// <summary>
    /// The host does not know the name of the map while it creates the entities, and some monsters are different on certain
    /// maps, so everything is built when the map starts.
    /// </summary>
    private bool SpawnFromMap(MapEntitySpawnContext map)
    {
        Definition definition = new(map.ClassName, map.Origin, map.Angles, map.Fields);
        if (_started)
        {
            if (map.Entity is { } body && !Build(definition, body)) map.Entity = null;
            return true;
        }
        _definitions.Add(definition);
        if (map.Entity is { } edict) _waiting.Add((definition, edict));
        return true;
    }

    private void Start()
    {
        MonsterRuntime.Game = _mod.Game;
        MonsterRuntime.Triggers = _mod.World;
        MonsterRuntime.Season = SeasonNow();
        GameOver = false;
        Ent.ResetWorld(_mod.Game.MapName);
        Lists.Clear();
        foreach (FieldInfo field in MapState)
            field.SetValue(null, field.FieldType == typeof(Ent) ? Ent.World : Activator.CreateInstance(field.FieldType));
        _started = true;
        foreach ((Definition definition, Entity edict) in _waiting.ToArray())
            if (!edict.IsFreed) Build(definition, edict);
        _waiting.Clear();
        ReadCorners();
    }

    private void Restart()
    {
        _restart = false;
        // The mod has counted the monsters that still stood.
        _mod.Game.MonstersTotal = Math.Max(0, _mod.Game.MonstersTotal - MonsterEnts().Count(static e => QuakeGame.IsAlive(e.Host)));
        Clear();
        _waiting.Clear();
        foreach (Definition definition in _definitions)
        {
            if (_mod.World.IsLeftOut(QuakeTriggerWorld.FlagsOf(definition.Fields))) continue;
            Entity edict = Api.Entities.Spawn();
            Api.Entities.SetOrigin(edict, definition.Origin);
            _waiting.Add((definition, edict));
        }
        Start();
    }

    private void Clear()
    {
        RemoveEverything(_built);
        _built.Clear();
    }

    /// <summary>Builds an entity; one that fails is left out instead of taking the rest of the map down.</summary>
    private bool Build(in Definition definition, Entity edict)
    {
        SmbStates.Forget(edict);
        Ent self = Ent.Of(edict);
        try
        {
            edict.ClassName = definition.ClassName;
            foreach ((string key, string value) in definition.Fields)
                if (key is not ("classname" or "origin" or "angle" or "angles")) self.SetField(key, value);
            edict.Angles = definition.Angles;
            _built.Add(self);
            Spawners[definition.ClassName](self);
        }
        catch (Exception e)
        {
            _context.LogWarning($"The {definition.ClassName} at {definition.Origin} is left out: {e}");
            Delete(self);
        }
        return self;
    }

    private static float SeasonNow()
    {
        if (Cvars.Season >= 0f) return Cvars.Season;
        return DateTime.Now.Month switch
        {
            12 => SeasonXmas,
            10 => SeasonHalloween,
            _ => MapName == "xm01" || MapName.StartsWith("bored2_", StringComparison.Ordinal) ? SeasonXmas : 0f,
        };
    }

    /// <summary>A leftover of the Hipnotic pack: it looks like a fiend and does nothing.</summary>
    private static void SpawnSpikemine(Ent self)
    {
        if (MonsterRuntime.Deathmatch != 0f)
        {
            Delete(self);
            return;
        }
        self.Solid = SolidSlidebox;
        SetMovetype(self, MovetypeStep);
        SetModel(self, "progs/demon.mdl");
        SetSize(self, new Vector3(-32f, -32f, -24f), new Vector3(32f, 32f, 64f));
    }

    // ---- what the engine does not do for monsters ---------------------------------------------------------------------

    /// <summary>Lava and slime hurt whatever is no player: monsters more than others, and the undead most.</summary>
    private static void HurtByContents()
    {
        foreach (Ent self in Each(Lists.Damagedbycontents))
        {
            if (self.Health <= 0f || IsPlayer(self) || self.Movetype == MovetypeNoclip) continue;
            LookForWater(self);
            bool wet = self.Watertype <= ContentWater && self.Waterlevel > 0f;
            if (!wet)
            {
                if ((self.Flags & FlInwater) != 0)
                {
                    self.Flags &= ~FlInwater;
                    self.DmgTime = 0f;
                }
                self.AirFinished = Time + AirTime;
                continue;
            }
            if ((self.Flags & FlInwater) == 0)
            {
                self.Flags |= FlInwater;
                self.DmgTime = 0f;
            }
            if (self.DmgTime > Time) continue;
            bool suit = StatusActive(QuakeStatusEffectId.Biosuit, self);
            if (self.Watertype == ContentLava)
            {
                self.DmgTime = Time + (suit ? 1f : 0.2f);
                if ((self.Monsterdef.Spawnflags & MonsterBit.Undead) != 0) TDamage(self, World, World, LavaDamageUndead, DeathType.Lava);
                else TDamage(self, World, World, (IsMonster(self) ? LavaDamage : LavaDamageOther) * self.Waterlevel, DeathType.Lava);
            }
            else if (self.Watertype == ContentSlime && !suit)
            {
                self.DmgTime = Time + 1f;
                TDamage(self, World, World, SlimeDamage * self.Waterlevel, DeathType.SlimeLiquid);
            }
        }
    }

    /// <summary>How deep something stands in a liquid. The engine only looks at what it moves itself.</summary>
    private static void LookForWater(Ent self)
    {
        if (self.Origin == self.WaterOrigin && Time < self.WaterChecked + WaterCheckInterval) return;
        self.WaterOrigin = self.Origin;
        self.WaterChecked = Time;
        float feet = PointContents(self.Origin + new Vector3(0f, 0f, self.Mins.Z + 1f));
        if (feet > ContentWater || feet < ContentLava)
        {
            self.Waterlevel = 0f;
            self.Watertype = ContentEmpty;
            return;
        }
        self.Watertype = feet;
        self.Waterlevel = 1f;
        if (!InLiquid((self.Mins.Z + self.Maxs.Z) * 0.5f)) return;
        self.Waterlevel = InLiquid(self.ViewOfs.Z) ? 3f : 2f;

        bool InLiquid(float height) => PointContents(self.Origin + new Vector3(0f, 0f, height)) is <= ContentWater and >= ContentLava;
    }

    /// <summary>A push does not stay with a monster that stands: its own steps are what moves it.</summary>
    private static void Settle(List<Ent> monsters)
    {
        foreach (Ent self in monsters)
            if (self && self.Health > 0f && self.Host.MoveType == MoveType.Step && (self.Host.Flags & EntFlags.OnGround) != 0 && self.Velocity.Z < 1f / 32f)
                self.Velocity = Vector3.Zero;
    }

    /// <summary>The engine lets those touch triggers that it moves; monsters that walk or fly by their script do it here.</summary>
    private void TouchTriggers(List<Ent> monsters)
    {
        if (monsters.Count == 0 || Api.Entities.All is not { } all) return;
        _touchable.Clear();
        for (int i = 0; i < all.Count; i++)
            if (all[i] is { IsFreed: false, Solid: VortexArena.Common.Framework.Solid.Trigger, Touch: not null } trigger) _touchable.Add(trigger);
        if (_touchable.Count == 0) return;
        foreach (Ent self in monsters)
        {
            if (!self || self.Health <= 0f) continue;
            bool falls = self.Host.MoveType is not (MoveType.Step or MoveType.None) || self.Host.MoveType == MoveType.Step && (self.Host.Flags & EntFlags.OnGround) == 0;
            if (!falls) TriggerTouch.Run(_touchable, self.Host);
        }
    }

    // ---- path_corner --------------------------------------------------------------------------------------------------

    /// <summary>The corners belong to the trains; the monsters need how long to wait there.</summary>
    private void ReadCorners()
    {
        foreach (PathCorner corner in _mod.World.OfType<PathCorner>())
        {
            Ent self = Ent.Of(corner.Edict);
            self.Wait = corner.Wait < 0f ? 999999f : corner.Wait;
            self.Delay = corner.Delay;
        }
    }

    private static void TouchCorners(List<Ent> monsters)
    {
        var reach = new Vector3(9f);
        foreach (Ent self in monsters)
        {
            if (!self || self.Health <= 0f || self.Solid == SolidNot) continue;
            Ent corner = self.Movetarget;
            if (corner.Classname != "path_corner") continue;
            Vector3 low = self.Origin + self.Mins - reach, high = self.Origin + self.Maxs + reach, at = corner.Origin;
            if (at.X >= low.X && at.Y >= low.Y && at.Z >= low.Z && at.X <= high.X && at.Y <= high.Y && at.Z <= high.Z)
                TMovetarget(corner, self);
        }
    }

    // ---- players and their weapons ------------------------------------------------------------------------------------

    private static Entity? Summon(string name, Vector3 origin, Entity owner)
    {
        if (name.Length != 0)
            return QuakeMonsterRegistry.Find(name) is { } def ? QuakeMonsterRegistry.SpawnAlly(def.Id, origin, owner) : null;
        if (QuakeMonsterRegistry.SpawnAlly(QuakeMonsterId.None, origin, owner) is not { } conjured) return null;
        conjured.Health = MathF.Max(conjured.Health, ConjuredHealth);
        conjured.MaxHealth = MathF.Max(conjured.MaxHealth, conjured.Health);
        return conjured;
    }

    /// <summary>What a player with the Star can do after eating a monster.</summary>
    private void AddStarAbilities()
    {
        foreach (QuakeMonsterScript script in Monsters.All)
        {
            // KirbyAbilities owns both transformation powers, including their attack timing.
            if (script.Def.Id is QuakeMonsterId.Floyd or QuakeMonsterId.Kiwi) continue;
            if (script.StarFire is not { } fire || !script.StarValid) continue;
            Add(script.Def, (c, held) =>
            {
                Ent actor = Ent.Of(c.Actor);
                actor.Button0 = held;
                fire(script, actor, Slot.Weapon);
            });
        }
        void Add(QuakeMonsterDef def, Action<WeaponContext, bool> ability)
        {
            foreach (string name in def.Aliases.Prepend(def.MapClassname)) AddName(name, ability);
        }

        void AddName(string name, Action<WeaponContext, bool> ability)
        {
            if (name.Length != 0 && Star.Abilities.TryAdd(name, ability)) _abilities.Add((name, ability));
        }
    }
}
