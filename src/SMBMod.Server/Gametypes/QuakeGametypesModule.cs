using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Items;
using SMBMod.Server.Triggers;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;
using QuakeItems = SMBMod.Shared.QuakeItems;
using QuakeAmmo = SMBMod.Shared.Catalogs.QuakeAmmo;

namespace SMBMod.Server.Gametypes;

/// <summary>
/// The rules around the maps: cooperative and single-player play, Horde, Dodgeball, Capture the Flag and Tag, the time
/// machine of Dissolution of Eternity, and songs on the instruments.
/// </summary>
public sealed class QuakeGametypesModule : ISmbServerModule
{
    internal static readonly QuakeCvar
        SharedKeyRule = new("sv_quake_globalkeys", "1", "Keys belong to the whole team; 0: everybody finds their own"),
        CarryInventory = new("sv_quake_carry_inventory", "1", "Players keep their weapons and ammunition on the next map, except in deathmatch"),
        RestartOnDeath = new("sv_quake_sp_restart", "1", "Single player: the map starts over when the player dies"),
        HordeMaps = new("sv_quake_horde", "1", "Maps with a horde_manager play Horde; 0: they are ordinary maps"),
        HordeHub = new("sv_quake_horde_hub", "", "Horde: the map to go to after a defeat; empty picks one of horde1 to horde7"),
        HordeTest = new("sv_quake_horde_test", "", "Horde: one more squad for trying things out, like \"2 grunt 1 dog\""),
        DodgeballBalls = new("sv_quake_dodgeball_balls", "1", "Dodgeball: how many ordinary balls there are"),
        DodgeballPointLimit = new("sv_quake_dodgeball_pointlimit", "6", "Dodgeball: rounds to win the match; 0 is no limit"),
        DodgeballTimeLimit = new("sv_quake_dodgeball_timelimit", "20", "Dodgeball: minutes until the match ends; 0 is no limit"),
        DodgeballClassic = new("sv_quake_dodgeball_classic", "0", "Dodgeball: every hit counts, and a catch brings a team mate back"),
        DodgeballDropRadius = new("sv_quake_dodgeball_copter_dropradius", "300", "Dodgeball: how far the Roflcopter scatters its balls"),
        CaptureTheFlag = new("g_rogue_ctf", "0", "Capture the Flag of Dissolution of Eternity, on maps with item_flag_team1 and item_flag_team2"),
        TagRule = new("g_rogue_tag", "0", "Tag of Dissolution of Eternity, on maps with a dmatch_tag_token"),
        LowestNote = new("sv_quake_music_note_min", "20", "Songs: notes below this pitch are left out");

    private static readonly QuakeCvar[] Cvars =
    [
        SharedKeyRule, CarryInventory, RestartOnDeath, HordeMaps, HordeHub, HordeTest, DodgeballBalls, DodgeballPointLimit, DodgeballTimeLimit, DodgeballClassic,
        DodgeballDropRadius, CaptureTheFlag, TagRule, LowestNote,
    ];

    private const float DeathPause = 1f, LongestDeathPause = 10f;

    private SmbQuakeMod _mod = null!;
    private IServerModContext _context = null!;
    private WaveSpawner _spawner = null!;
    private float _diedAt = float.PositiveInfinity;
    private bool _started;
    private readonly List<(string Name, Vector3 Origin, int Flags, Entity Entity)> _early = [];

    public Horde Horde { get; private set; } = null!;
    public Dodgeball Dodgeball { get; private set; } = null!;
    public SharedKeys Keys { get; } = new();
    public QuakeInventoryCarryover Inventory { get; } = new();
    public RogueTeamplay Rogue { get; private set; } = null!;
    public TimeMachine TimeMachine { get; private set; } = null!;
    public SongPlayer Songs { get; private set; } = null!;

    /// <summary>What is being played (<c>SetGametype</c>).</summary>
    public QuakeGametypeId Gametype
    {
        get
        {
            if (Horde.HasManager) return QuakeGametypeId.Horde;
            if (_mod.Modules.OfType<Turrets.QuakeTurretsModule>().Any(static m => m.Defense.HasManager)) return QuakeGametypeId.TowerDefense;
            if (SmbRules.Dodgeball) return QuakeGametypeId.Dodgeball;
            switch (_mod.Game.Mode)
            {
                case QuakeGameMode.Skate: return QuakeGametypeId.Skate;
                case QuakeGameMode.Slide: return QuakeGametypeId.Slide;
                case QuakeGameMode.JumpsDoneWell: return QuakeGametypeId.JumpsDoneWell;
            }
            if (SmbRules.Deathmatch != 0)
                return Rogue.Mode switch
                {
                    RogueMode.CaptureTheFlag => QuakeGametypeId.RogueCtf, RogueMode.Tag => QuakeGametypeId.RogueTag,
                    _ => SmbRules.Skill == 3 ? QuakeGametypeId.Instagib : QuakeGametypeId.Deathmatch,
                };
            return SmbRules.Coop ? QuakeGametypeId.Coop : QuakeGametypeId.SinglePlayer;
        }
    }

    /// <summary>Which mission pack the map is from.</summary>
    public QuakeMissionPack MissionPack => QuakeMissionPacks.OfMap(_mod.Game.MapName);

    public void OnLoad(SmbQuakeMod mod, IServerModContext context)
    {
        _mod = mod;
        _context = context;
        foreach (QuakeCvar cvar in Cvars) context.RegisterCvar(cvar.Name, cvar.Default, cvar.Help);
        WaveRecords records = new();
        records.Open(context.ModDirectory);
        _spawner = new WaveSpawner();
        Horde = new Horde(mod, _spawner, Keys, records, new WaveBroadcast(context));
        Dodgeball = new Dodgeball(mod);
        Rogue = new RogueTeamplay(mod);
        TimeMachine = new TimeMachine(mod);
        Songs = new SongPlayer(context.ModDirectory);

        RegisterMapEntities(context);
        RegisterCommands(context);

        context.AddHook<GameHooks.MapEntitySpawnArgs>(GameHooks.MapEntitySpawn, OnMapEntity, HookOrder.First);
        context.AddHook<GameHooks.PlayerSpawnArgs>(GameHooks.PlayerSpawn, OnPlayerSpawn, HookOrder.Last);
        context.AddHook<GameHooks.PlayerDeathArgs>(GameHooks.PlayerDeath, OnPlayerDeath);
        context.AddHook<GameHooks.ClientArgs>(GameHooks.ClientDisconnected, OnLeave);
        context.AddHook<GameHooks.PlayerPhysicsModifyArgs>(GameHooks.PlayerPhysicsModify, OnPhysics);
        mod.Game.LevelChangeRequested += OnLevelChange;
        QuakeDamageRules.Killed += OnKilled;
        QuakeItemManager.PickedUp += Horde.PickedUp;
        QuakeItemManager.ReviveAll = () =>
        {
            if (Horde.HasManager) Horde.ReviveAll();
            else PlayerRespawn.ReviveAll();
        };
        context.AddHook<MutatorHooks.DamageCalculateArgs>(MutatorHooks.DamageCalculate, OnDamage, HookOrder.Last);
    }

    private void RegisterMapEntities(IServerModContext context)
    {
        // Horde
        InHorde("horde_manager", map => Horde.SpawnManager(map, qonquer: false));
        InHorde("info_qonquer", map => Horde.SpawnManager(map, qonquer: true));
        InHorde("info_monster_start", map => Horde.SpawnMonsterPoint(map, HordeSpawnKind.Normal));
        InHorde("info_monster_start_ranged", map => Horde.SpawnMonsterPoint(map, HordeSpawnKind.Ranged));
        InHorde("info_monster_start_flying", map => Horde.SpawnMonsterPoint(map, HordeSpawnKind.Flying));
        InHorde("info_monster_start_boss", map => Horde.SpawnMonsterPoint(map, HordeSpawnKind.Boss));
        InHorde("info_horde_ammo", map => Horde.SpawnSupply(map, ammo: true));
        InHorde("info_horde_item", map => Horde.SpawnSupply(map, ammo: false));
        InHorde("info_horde_key", Horde.SpawnKeyPoint);
        InHorde("info_horde_squad", map => Horde.SpawnSquad(map, HordeSpawnKind.Normal));
        InHorde("info_horde_squad_ranged", map => Horde.SpawnSquad(map, HordeSpawnKind.Ranged));
        InHorde("info_horde_squad_flying", map => Horde.SpawnSquad(map, HordeSpawnKind.Flying));
        InHorde("info_horde_squad_boss", map => Horde.SpawnSquad(map, HordeSpawnKind.Boss));
        InHorde("info_qonquer_wave", Horde.SpawnDoorWave);

        // Dodgeball
        InDodgeball("info_ball_spot", map => Dodgeball.Balls.SpawnSpot(map));
        InDodgeball("info_player_prison1", map => Dodgeball.SpawnPrison(map, DodgeTeam.Gold));
        InDodgeball("info_player_prison2", map => Dodgeball.SpawnPrison(map, DodgeTeam.Green));
        InDodgeball("func_teamwall", Dodgeball.SpawnTeamWall);
        InDodgeball("trigger_teleportball", Dodgeball.SpawnBallTeleporter);

        // Dissolution of Eternity
        context.RegisterMapEntitySpawner("item_time_machine", map => SmbRules.Deathmatch != 0 ? LeaveOut(map) : TimeMachine.SpawnMachine(map));
        context.RegisterMapEntitySpawner("item_time_core", map => SmbRules.Deathmatch != 0 ? LeaveOut(map) : TimeMachine.SpawnCore(map));
        context.RegisterMapEntitySpawner("dmatch_tag_token", map => Rogue.SpawnToken(map));

        static bool LeaveOut(MapEntitySpawnContext map)
        {
            if (map.Entity is { } e) Qc.Remove(e);
            map.Entity = null;
            return true;
        }
        void InHorde(string name, Func<MapEntitySpawnContext, bool> spawn)
            => context.RegisterMapEntitySpawner(name, map => !HordeMaps.Bool || spawn(map));
        void InDodgeball(string name, Func<MapEntitySpawnContext, bool> spawn)
            => context.RegisterMapEntitySpawner(name, map => !SmbRules.Dodgeball || spawn(map));
    }

    private void RegisterCommands(IServerModContext context)
    {
        context.RegisterClientCommand("quake_powerthrow", c =>
        {
            if (Dodgeball.PowerThrow(c.Player) is { } why) c.Reply(why);
            return true;
        }, "quake_powerthrow: Dodgeball: throw as hard as you can, once every 20 seconds");
        context.RegisterClientCommand("quake_music", c =>
        {
            if (Songs.Command(c.Player, c.Args) is { Length: > 0 } reply) c.Reply(reply);
            return true;
        }, "quake_music [<beats per minute>] <notes...> | <song> | copy | stop | loop | track <n> | list | random: play on the instrument you hold");
        context.RegisterClientCommand("quake_gametype", c =>
        {
            QuakeGametypeDef def = QuakeGametypes.Get(Gametype);
            c.Reply($"{def.DisplayName}: {def.Description}");
            return true;
        }, "quake_gametype: what is being played");
    }

    public void OnMapStart(string mapName)
    {
        _started = true;
        if (Horde.HasManager)
        {
            // The horde is fought together, whatever the server plays otherwise.
            SmbRules.Horde = SmbRules.Coop = true;
            SmbRules.Deathmatch = 0;
            TurnIntoHorde();
            Horde.StartMap();
        }
        _early.Clear();
        if (SmbRules.Dodgeball) Dodgeball.StartMap();
        Rogue.StartMap();
        Keys.Enabled = Horde.HasManager || SharedKeyRule.Bool && SmbRules.Deathmatch == 0;
        Inventory.Load(_context.ModDirectory, mapName, MayCarry());
        foreach (Player player in PlayerRespawn.Living()) Equip(player);
    }

    public void OnTick(float dt)
    {
        if (!_started) return;
        Horde.Update();
        Dodgeball.Update(dt);
        Rogue.Update();
        TimeMachine.Update();
        Songs.Update();
        Keys.Enabled = Horde.HasManager || SharedKeyRule.Bool && SmbRules.Deathmatch == 0;
        Keys.Update();
        RestartAfterDeath();
    }

    public void OnUnload()
    {
        _mod.Game.LevelChangeRequested -= OnLevelChange;
        QuakeDamageRules.Killed -= OnKilled;
        QuakeItemManager.PickedUp -= Horde.PickedUp;
        QuakeItemManager.ReviveAll = null;
        Horde.Clear();
        Dodgeball.Clear();
        Rogue.Clear();
        TimeMachine.Clear();
        Songs.Clear();
        Keys.Clear();
    }

    // ----- players -----

    private bool MayCarry() => CarryInventory.Bool && Gametype is QuakeGametypeId.SinglePlayer or QuakeGametypeId.Coop
        && _mod.Game.WorldType != QuakeWorldType.Hub;

    private bool OnPlayerSpawn(ref GameHooks.PlayerSpawnArgs args)
    {
        // Before the map has started its mode is not known; whoever stands there by then is equipped in OnMapStart.
        if (_started && args.Player is Player player) Equip(player);
        return false;
    }

    /// <summary><c>DecodeLevelParms</c>: what a player starts with depends on the mode.</summary>
    private void Equip(Player player)
    {
        switch (Gametype)
        {
            case QuakeGametypeId.Dodgeball: Dodgeball.Spawned(player); break;
            case QuakeGametypeId.Horde: Start(player, QuakeWeaponId.Shotgun, QuakeWeaponId.Chainsaw); break;
            case QuakeGametypeId.Instagib:
                Start(player, QuakeWeaponId.Railgun, QuakeWeaponId.Katana);
                Qc.SetAmmo(player, QuakeAmmo.Cells, 100f);
                break;
            case QuakeGametypeId.SinglePlayer or QuakeGametypeId.Coop:
                if (MayCarry()) Inventory.Equip(player);
                break;
        }
        Rogue.Spawned(player);
        Keys.Spawned(player);
    }

    private static void Start(Player player, QuakeWeaponId first, QuakeWeaponId second)
    {
        QuakeWeaponRegistry.Clear(player);
        QuakeWeaponRegistry.Give(player, second, ammo: false);
        QuakeWeaponRegistry.Give(player, first, ammo: false);
        // Handed out, not found.
        player.Smb().Collected.Clear();
        QuakeWeaponRegistry.Select(player, first, force: true);
    }

    private bool OnPlayerDeath(ref GameHooks.PlayerDeathArgs args)
    {
        if (!_started) return false;
        Keys.Forget(args.Victim);
        Songs.Stop(args.Victim);
        Dodgeball.Died(args.Victim);
        Rogue.Died(args.Victim, args.Attacker);
        if (Gametype == QuakeGametypeId.SinglePlayer && RestartOnDeath.Bool && args.Victim is Player && PlayerRespawn.Playing().Count() == 1) _diedAt = Qc.Time;
        return false;
    }

    /// <summary><c>respawn</c> in single player: there is no coming back, the map starts over as it was.</summary>
    private void RestartAfterDeath()
    {
        if (float.IsPositiveInfinity(_diedAt)) return;
        Player? player = PlayerRespawn.Playing().FirstOrDefault();
        if (player is null || !PlayerRespawn.IsDead(player))
        {
            _diedAt = float.PositiveInfinity;
            return;
        }
        bool pressed = PlayerRespawn.HoldUntilPressed(player);
        if (Qc.Time < _diedAt + DeathPause || !pressed && Qc.Time < _diedAt + LongestDeathPause) return;
        _diedAt = float.PositiveInfinity;
        // Runes found on this map have to be found again.
        if (_mod.Game.Players.Find(player) is { } state) state.Runes = QuakeRunes.None;
        _mod.Game.RequestLevel(_mod.Game.MapName);
    }

    private bool OnLeave(ref GameHooks.ClientArgs args)
    {
        Dodgeball.Left(args.Player);
        Rogue.Left(args.Player);
        Songs.Forget(args.Player);
        Keys.Forget(args.Player);
        return false;
    }

    private bool OnPhysics(ref GameHooks.PlayerPhysicsModifyArgs args)
    {
        if (Dodgeball.Active) args.MaxSpeedMultiplier *= Dodgeball.SpeedFactor(args.Player);
        return false;
    }

    /// <summary>Team mates do not hurt each other.</summary>
    private bool OnDamage(ref MutatorHooks.DamageCalculateArgs args)
    {
        if (args.Attacker is not { } attacker || attacker == args.Target) return false;
        DodgeTeam team = Dodgeball.Active ? Dodgeball.TeamOf(attacker) : Rogue.TeamOf(attacker);
        if (team == DodgeTeam.None || team != (Dodgeball.Active ? Dodgeball.TeamOf(args.Target) : Rogue.TeamOf(args.Target))) return false;
        args.Damage = args.MirrorDamage = 0f;
        args.Force = Vector3.Zero;
        return false;
    }

    private void OnKilled(Entity victim, Entity? attacker, string deathType) => Horde.NoteKill(victim, attacker);

    /// <summary>The players leave: their things go with them, and everybody reads how the map went.</summary>
    private void OnLevelChange(string map)
    {
        if (MayCarry() && !QuakeInventoryCarryover.StartsFresh(map))
            Inventory.Save(_context.ModDirectory, map, PlayerRespawn.Playing());
        if (Gametype is not (QuakeGametypeId.SinglePlayer or QuakeGametypeId.Coop) || !QuakeCvars.ChangeLevel.Bool) return;
        QuakeGame game = _mod.Game;
        TimeSpan played = TimeSpan.FromSeconds(Qc.Time);
        game.Announce($"{(game.MapTitle.Length != 0 ? game.MapTitle : game.MapName)}: {(int)played.TotalMinutes}:{played.Seconds:00}, "
            + $"secrets {game.SecretsFound}/{game.SecretsTotal}, monsters {game.MonstersKilled}/{game.MonstersTotal}");
    }

    // ----- other map entities -----

    private bool OnMapEntity(ref GameHooks.MapEntitySpawnArgs args)
    {
        string name = args.ClassName;
        if (name is "info_player_team1" or "info_player_team2")
        {
            if (SmbRules.Dodgeball) Dodgeball.NoteTeamSpawn(name[^1] == '1' ? DodgeTeam.Gold : DodgeTeam.Green, args.Origin, args.Angles);
            return false;
        }
        if (name is "item_flag_team1" or "item_flag_team2")
            return Rogue.Mode == RogueMode.CaptureTheFlag && (args.Handled = Rogue.SpawnFlag(name[^1] == '1' ? DodgeTeam.Gold : DodgeTeam.Green, args.Origin, args.SpawnedEntity));
        if (_started || _mod.World.IsSpawning || !HordeMaps.Bool) return false;
        int flags = args.Fields.TryGetValue("spawnflags", out string? text) && int.TryParse(text, out int f) ? f : 0;
        if (Horde.HasManager)
        {
            if (!Horde.Replace(name, args.Origin, flags)) return false;
            args.SpawnedEntity = null;
            return args.Handled = true;
        }
        // The horde manager may stand further down in the map.
        if (args.SpawnedEntity is { } entity) _early.Add((name, args.Origin, flags, entity));
        return false;
    }

    /// <summary>What was created before the map turned out to be a horde map, and the doors its waves work.</summary>
    private void TurnIntoHorde()
    {
        foreach ((string name, Vector3 origin, int flags, Entity entity) in _early)
            if (Horde.Replace(name, origin, flags) && !entity.IsFreed && entity.ClassName == name) Qc.Remove(entity);
        foreach (Door door in _mod.World.OfType<Door>().ToArray())
        {
            (string? newName, bool needsKey) = Horde.DoorRule(door.TargetName);
            if (newName is null) continue;
            door.TargetName = newName;
            if (!needsKey) continue;
            door.Keys = QuakeItems.KeySilver;
            door.Message = "";
        }
    }
}
