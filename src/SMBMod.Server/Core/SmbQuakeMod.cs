using System.Globalization;
using System.Numerics;
using SMBMod.Server.Champions;
using SMBMod.Server.Gametypes;
using SMBMod.Server.Monsters;
using SMBMod.Server.Shop;
using SMBMod.Server.Triggers;
using SMBMod.Server.Turrets;
using SMBMod.Server.Vehicles;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Math;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;

namespace SMBMod.Server.Core;

/// <summary>
/// The server half of the SMB Quake mod: connects Quake's movement, combat and map entities to the host.
/// The host makes a new instance for every map.
/// </summary>
public sealed class SmbQuakeMod : IVortexServerMod
{
    private const string RecordsFile = "smb-quake-records.txt";
    private const string RunesFile = "smb-quake-runes.txt";
    private const string SlideStartMap = "slstart";
    private const int MaxFailureReports = 5;

    private readonly Dictionary<byte, SmbMessageHandler> _messages = [];
    private readonly Dictionary<ISmbServerModule, int> _failures = [];
    private readonly QuakePhysicsSystem _physics;
    private IServerModContext? _context;
    private SmbQuakeOutput? _output;
    private float _mapStart;
    private bool _restart;
    private bool _leaving;

    public SmbQuakeMod()
    {
        Game = new QuakeGame();
        World = new QuakeTriggerWorld(Game);
        _physics = new QuakePhysicsSystem(Game);
    }

    public string Id => "smb-quake";

    public string Name => "SMB Quake Mod";

    public string Version => "1.0.0";

    public string Description => "Quake movement, combat and map entities, with slide, skateboard and JumpsDoneWell modes";

    public string Author => "SMB Quake Mod contributors";

    public QuakeArsenalModule Arsenal { get; } = new() { ChangeMovement = false, UseCoreRules = true };

    public QuakeGame Game { get; }

    public QuakeTriggerWorld World { get; }

    /// <summary>The other parts of the mod. Add them before the mod loads.</summary>
    public IList<ISmbServerModule> Modules { get; } = [];

    // Allow callers to supply a configured instance before load, retaining dependency order.
    private void PrepareModules()
    {
        var supplied = Modules.ToList();
        Modules.Clear();
        T Install<T>(Func<T> create) where T : class, ISmbServerModule
        {
            T module = supplied.OfType<T>().FirstOrDefault() ?? create();
            supplied.RemoveAll(m => m is T);
            Modules.Add(module);
            return module;
        }

        Install(() => new QuakeMonstersModule());
        var champions = Install(() => new QuakeChampionsModule());
        Install(() => new QuakeShopModule(champions));
        Install(() => new QuakeCommandsModule());
        Install(() => new QuakeTurretsModule());
        Install(() => new QuakeVehiclesModule());
        Install(() => new QuakeGametypesModule());
        foreach (var module in supplied) Modules.Add(module);
    }

    // ----- life cycle -----

    public void OnLoad(IServerModContext context)
    {
        _context = context;
        QuakeCvars.Register(context);
        _output = new SmbQuakeOutput(context, Game);
        _output.Connect(World);
        Game.LevelChangeRequested += ChangeLevel;
        World.Warn = context.LogWarning;
        World.ServerCommand = line => context.ServerCommand(line);
        if (context.ModDirectory is { } directory)
            Game.Records.Open(Path.Combine(directory, RecordsFile));
        World.CarriedRunes = LoadRunes(context.ModDirectory);

        QuakeTriggerRegistry.RegisterAll(context, World);
        SmbRules.Reset();
        Arsenal.Install(context);
        PrepareModules();
        AddHooks(context);
        context.RegisterClientCommand("smb_status", ShowStatus, "smb_status: secrets, monsters and rules of this map");
        context.RegisterClientCommand("smb_restart_run", RestartRun, "smb_restart_run: start a slide or JumpsDoneWell run again");

        foreach (ISmbServerModule module in Modules.ToArray())
        {
            if (!Guard(module, () => module.OnLoad(this, context)))
                Modules.Remove(module);
        }
    }

    public void OnMapStart(string mapName)
    {
        SmbRules.MapName = Game.MapName = mapName;
        _mapStart = QuakeGame.Now;
        _physics.UpdateHostSettings();
        WatchForRestart();
        World.Start();
        foreach (ISmbServerModule module in Modules)
            Guard(module, () => module.OnMapStart(mapName));
    }

    public void OnServerTick(float dt)
    {
        float now = QuakeGame.Now;
        if (_restart)
            Restart(now);
        _physics.UpdateHostSettings();
        World.Update();
        QuakeAntilag.Record(Game, now);
        BringBackJumpRunners();
        if (Game.Mode == QuakeGameMode.Slide && QuakeCvars.SlideTimeLimit.Value > 0f
            && now - _mapStart > QuakeCvars.SlideTimeLimit.Value
            && !Game.MapName.Equals(SlideStartMap, StringComparison.OrdinalIgnoreCase))
        {
            _mapStart = now;
            Game.RequestLevel(SlideStartMap);
        }
        foreach (ISmbServerModule module in Modules)
            Guard(module, () => module.OnTick(dt));
        _output?.UpdateHud(now);
    }

    /// <summary>
    /// Jump runners come back on their own at the time the mod sets, without a key press. The host works out its own
    /// respawn times a moment after a death, so the mod's replace them once they are there.
    /// </summary>
    private void BringBackJumpRunners()
    {
        foreach (QuakePlayerState state in Game.Players.All)
        {
            if (state.JumpRun.RespawnAt <= 0f || state.Player is not Player { IsDead: true, RespawnTimeMax: > 0f } player)
                continue;
            player.RespawnTime = player.RespawnTimeMax = state.JumpRun.RespawnAt;
            player.RespawnFlags |= RespawnFlag.Force;
            state.JumpRun.RespawnAt = 0f;
        }
    }

    /// <summary>Lets <paramref name="handler"/> have the messages from clients that start with <paramref name="id"/>.</summary>
    public void RegisterMessage(byte id, SmbMessageHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (!_messages.TryAdd(id, handler))
            throw new ArgumentException($"Message {id} already has a handler", nameof(id));
    }

    public void OnClientMessage(int peerId, ReadOnlySpan<byte> payload)
    {
        // Anybody can send anything: an unknown message or sender is no error of the server.
        if (payload.IsEmpty || _context?.PlayerOf(peerId) is not { } player) return;
        if (_messages.TryGetValue(payload[0], out var handler)) handler(player, payload[1..]);
        else Arsenal.HandlePacket(player, payload);
    }

    public void OnUnload()
    {
        foreach (ISmbServerModule module in Modules.Reverse())
            Guard(module, module.OnUnload);
        Game.LevelChangeRequested -= ChangeLevel;
        _failures.Clear();
        foreach (QuakePlayerState state in Game.Players.All)
            QuakeGrapple.Release(state);
        Arsenal.Uninstall();
        SmbRules.Reset();
        _physics.RestoreHostSettings();
        World.Clear();
        Game.Players.Clear();
        _messages.Clear();
    }

    /// <summary>Runs a call into a module, so that a mistake in one part does not stop the others.</summary>
    private bool Guard(ISmbServerModule module, Action call)
    {
        try
        {
            call();
            return true;
        }
        catch (Exception e)
        {
            int count = _failures[module] = _failures.GetValueOrDefault(module) + 1;
            if (count <= MaxFailureReports)
                _context?.LogWarning($"{module.GetType().Name} failed: {e}");
            return false;
        }
    }

    // ----- hooks -----

    private void AddHooks(IServerModContext context)
    {
        context.AddHook(GameHooks.MapWorldspawn, (ref GameHooks.MapWorldspawnArgs args) =>
        {
            string title = args.Fields.TryGetValue("message", out var text) ? text : "";
            Game.MapTitle = title[..Math.Min(title.Length, 96)];
            Game.MapWorldType = args.Fields.TryGetValue("worldtype", out var value)
                && int.TryParse(value, out int type) && type is >= 0 and <= 6
                ? (QuakeWorldType)type : QuakeWorldType.Medieval;
            SmbRules.WorldType = (int)Game.WorldType;
            SmbRules.Coop = Game.Coop;
            SmbRules.Deathmatch = Game.Deathmatch ? QuakeCvars.Deathmatch.Int : 0;
            SmbRules.Dodgeball = Game.WorldType == QuakeWorldType.Dodgeball;
            SmbRules.ServerFlags = (int)World.CarriedRunes;
            SmbRules.Skill = (int)Game.Skill;
            SmbRules.Slide = Game.Mode == QuakeGameMode.Slide;
            return false;
        });
        context.AddHook<GameHooks.MapEntitySpawnArgs>(GameHooks.MapEntitySpawn, OnMapEntity, HookOrder.First);
        context.AddHook<GameHooks.ClientArgs>(GameHooks.ClientConnected, OnConnected);
        context.AddHook<GameHooks.ClientArgs>(GameHooks.ClientDisconnected, OnDisconnected);
        context.AddHook<GameHooks.PlayerSpawnArgs>(GameHooks.PlayerSpawn, OnPlayerSpawn);
        context.AddHook<GameHooks.PlayerThinkArgs>(GameHooks.PlayerPreThink, OnPreThink);
        context.AddHook<GameHooks.PlayerThinkArgs>(GameHooks.PlayerPostThink, OnPostThink);
        context.AddHook<GameHooks.PlayerDeathArgs>(GameHooks.PlayerDeath, OnPlayerDeath);
        context.AddHook<DeathEvent>(Combat.Death, OnDeath);
        context.AddHook<GameHooks.PlayerPhysicsModifyArgs>(GameHooks.PlayerPhysicsModify, _physics.OnPhysicsModify);
        context.AddHook<MutatorHooks.PlayerJumpArgs>(MutatorHooks.PlayerJump, _physics.OnPlayerJump);
        context.AddHook<MutatorHooks.PMPhysicsArgs>(MutatorHooks.PMPhysics, _physics.OnMove);
        context.AddHook<MutatorHooks.DamageCalculateArgs>(MutatorHooks.DamageCalculate, Game.Combat.OnDamageCalculate);
        context.AddHook<GameHooks.PlayerDamageArgs>(GameHooks.PlayerDamageSplitHealthArmor, Game.Combat.OnDamageSplit);
        // Quake's health does not run back to a set point on its own; UpdateVitals has its rules.
        context.AddHook<MutatorHooks.PlayerRegenArgs>(MutatorHooks.PlayerRegen, (ref MutatorHooks.PlayerRegenArgs _) => QuakeCvars.Combat.Bool);
        context.AddHook<MutatorHooks.MonsterSpawnArgs>(MutatorHooks.MonsterSpawn, OnMonsterSpawn);
        context.AddHook<GameHooks.PlayerImpulseArgs>(GameHooks.PlayerImpulse, OnImpulse, HookOrder.First);
    }

    /// <summary>Items and monsters of the host follow Quake's skill and deathmatch spawnflags as well.</summary>
    private bool OnMapEntity(ref GameHooks.MapEntitySpawnArgs args)
    {
        if (args.Handled || World.IsSpawning || QuakeTriggerRegistry.Knows(args.ClassName)
            || !World.IsLeftOut(QuakeTriggerWorld.FlagsOf(args.Fields)))
            return false;
        args.SpawnedEntity = null;
        args.Handled = true;
        return true;
    }

    private bool OnMonsterSpawn(ref MutatorHooks.MonsterSpawnArgs args)
    {
        Game.MonstersTotal++;
        return false;
    }

    private bool OnConnected(ref GameHooks.ClientArgs args)
    {
        Game.Players.Of(args.Player);
        return false;
    }

    private bool OnDisconnected(ref GameHooks.ClientArgs args)
    {
        if (Game.Players.Find(args.Player) is { } state)
            QuakeGrapple.Release(state);
        Game.Players.Remove(args.Player);
        return false;
    }

    private bool OnPlayerSpawn(ref GameHooks.PlayerSpawnArgs args)
    {
        Player player = args.Player;
        float now = QuakeGame.Now;
        bool joins = Game.Players.Find(player) is not { } known || known.JumpRun.MaxHealth == 0;
        QuakePlayerState state = Game.Players.Of(player);
        QuakeGrapple.Release(state);

        if (Game.Mode == QuakeGameMode.JumpsDoneWell && joins)
            state.JumpRun.Begin();
        state.OnSpawn(now, keepItems: false);
        switch (Game.Mode)
        {
            case QuakeGameMode.Skate:
                state.Skate.Active = true;
                state.Skate.SpawnTime = now;
                break;
            case QuakeGameMode.JumpsDoneWell:
                player.MaxHealth = state.JumpRun.MaxHealth;
                player.Health = state.JumpRun.MaxHealth;
                if (state.JumpRun.Checkpoint is { IsFreed: false } checkpoint)
                    World.Teleport(player, checkpoint.Origin, checkpoint.Angles, Vector3.Zero);
                break;
        }

        if (Game.Coop && World.OfType<CoopSpawnPoint>().Where(static point => point.IsOpen).ToArray() is { Length: > 0 } points)
        {
            CoopSpawnPoint point = points[Prandom.RangeInt(0, points.Length)];
            World.Teleport(player, point.Edict.Origin, point.Edict.Angles, Vector3.Zero);
            point.Equip(state);
        }
        return false;
    }

    private bool OnPreThink(ref GameHooks.PlayerThinkArgs args)
    {
        if (Game.Players.Find(args.Player) is not { } state || !QuakeGame.IsAlive(args.Player))
            return false;
        float now = QuakeGame.Now;
        Player player = args.Player;
        if (Game.Mode == QuakeGameMode.Slide)
            SlideMovement.UpdateBoard(Game, state, player.ButtonCrouch, now);
        if (Game.Mode == QuakeGameMode.JumpsDoneWell)
            JumpRunMovement.UpdateSword(Game, state, PlayerKeys.Attack(player), now);
        QuakeGrapple.Update(Game, state, player.OffhandFirePressed, now);
        return false;
    }

    private bool OnPostThink(ref GameHooks.PlayerThinkArgs args)
    {
        if (Game.Players.Find(args.Player) is not { } state || args.Player.IsObserver)
            return false;
        float now = QuakeGame.Now;
        if (!QuakeGame.IsAlive(args.Player))
        {
            QuakeGrapple.Release(state);
            return false;
        }
        _physics.Collide(state);
        if (QuakeCvars.Combat.Bool)
        {
            QuakeHazards.Update(Game, state, now);
            Game.Combat.UpdateVitals(state, now);
        }
        QuakePowerupSystem.Update(Game, state, now, args.Dt);
        return false;
    }

    private bool OnPlayerDeath(ref GameHooks.PlayerDeathArgs args)
    {
        Game.Combat.OnDeath(args.Victim, args.Attacker, args.Inflictor, args.DeathType);
        if (Game.Mode == QuakeGameMode.JumpsDoneWell)
        {
            QuakePlayerState state = Game.Players.Of(args.Victim);
            state.JumpRun.RespawnAt = QuakeGame.Now + QuakeCvars.JdwRespawn.Value;
        }
        return false;
    }

    /// <summary>Players have a hook of their own; everything else that dies comes through here.</summary>
    private bool OnDeath(ref DeathEvent args)
    {
        if (args.Victim is not Player)
            Game.Combat.OnDeath(args.Victim, args.Attacker, args.Inflictor, args.DeathType);
        return false;
    }

    /// <summary>Whoever is frozen or stands still for a cutscene changes nothing.</summary>
    private bool OnImpulse(ref GameHooks.PlayerImpulseArgs args)
    {
        if (Game.Players.Find(args.Player) is not { } state)
            return false;
        float now = QuakeGame.Now;
        if (state.FrozenUntil <= now && state.PausedUntil <= now)
            return false;
        args.Handled = true;
        return true;
    }

    // ----- commands -----

    private bool ShowStatus(ClientCommandContext command)
    {
        string rules = Game.Coop ? "cooperative" : Game.Deathmatch ? "deathmatch" : "single player";
        command.Reply($"{Game.MapName}: {rules}, skill {Game.Skill}, mode {Game.Mode}");
        command.Reply($"secrets {Game.SecretsFound}/{Game.SecretsTotal}, monsters {Game.MonstersKilled}/{Game.MonstersTotal}");
        return true;
    }

    private bool RestartRun(ClientCommandContext command)
    {
        if (Game.Players.Find(command.Player) is not { } state || !QuakeGame.IsAlive(command.Player)
            || Game.Mode is not (QuakeGameMode.Slide or QuakeGameMode.JumpsDoneWell))
        {
            command.Reply("There is no run to start again.");
            return true;
        }
        state.JumpRun.Begin();
        state.Slide.Checkpoints = 0;
        // Dying is the way back to the start.
        QuakeGame.Hurt(command.Player, null, null, QuakeCombatSystem.LethalDamage, QuakeDeathType.Generic);
        return true;
    }

    // ----- the map -----

    private void ChangeLevel(string map)
    {
        if (_context is not { } context || _leaving)
            return;
        if (map.Length == 0 || map.StartsWith('-')
            || !map.All(static c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or '+' or '.'))
        {
            context.LogWarning("The map leads to a level whose name cannot be a map.");
            return;
        }
        if (!QuakeCvars.ChangeLevel.Bool)
        {
            context.LogInfo($"The players reached the exit to {map}; g_quake_changelevel is 0.");
            return;
        }
        _leaving = true;
        SaveRunes(context);
        context.ServerCommand("gotomap " + map);
    }

    private static QuakeRunes LoadRunes(string? directory)
    {
        int runes = QuakeCvars.ServerFlags.Int;
        try
        {
            if (directory is not null && Path.Combine(directory, RunesFile) is var path && File.Exists(path)
                && int.TryParse(File.ReadAllText(path), NumberStyles.Integer, CultureInfo.InvariantCulture, out int saved))
                runes |= saved;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Without the file the team starts without runes.
        }
        return (QuakeRunes)runes & QuakeRunes.All;
    }

    private void SaveRunes(IServerModContext context)
    {
        int runes = (int)World.RunesFound;
        QuakeCvars.ServerFlags.Set(runes);
        if (context.ModDirectory is not { } directory)
            return;
        try
        {
            File.WriteAllText(Path.Combine(directory, RunesFile), runes.ToString(CultureInfo.InvariantCulture));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            context.LogWarning($"The runes of the team could not be saved: {e.Message}");
        }
    }

    /// <summary>The host resets each entity when a match starts again; this one passes that on.</summary>
    private void WatchForRestart()
    {
        Entity anchor = Api.Entities.Spawn();
        anchor.ClassName = "smb_quake_anchor";
        anchor.Reset = _ => _restart = true;
    }

    private void Restart(float now)
    {
        _restart = false;
        _leaving = false;
        _mapStart = now;
        Game.MonstersKilled = 0;
        Game.MonstersTotal = Api.Entities.All?.Count(static entity => QuakeGame.IsMonster(entity) && QuakeGame.IsAlive(entity)) ?? 0;
        foreach (QuakePlayerState state in Game.Players.All)
        {
            state.JumpRun.Begin();
            state.Slide.Checkpoints = 0;
        }
        World.Reset();
    }
}
