using SMBMod.Shared;
using VortexArena.Common.Modding;

namespace SMBMod.Server.Triggers;

/// <summary>Every classname of a Quake map that this mod builds, and what it builds for it.</summary>
public static partial class QuakeTriggerRegistry
{
    private delegate QuakeTriggerEntity Factory(MapEntitySpawnContext map);

    private static readonly Dictionary<string, Factory> Factories = new(StringComparer.OrdinalIgnoreCase)
    {
        // Doors, buttons and lifts
        ["func_door"] = static _ => new Door(),
        ["func_door_secret"] = static _ => new SecretDoor(),
        ["func_door_secret_doom"] = static _ => new SecretDoor(),
        ["func_button"] = static _ => new Button(),
        ["func_button_skill"] = static _ => new SkillButton(),
        ["func_elvtr_button"] = static _ => new ElevatorButton(),
        ["func_plat"] = static _ => new Platform(),
        ["func_new_plat"] = static _ => new RoguePlatform(),

        // Trains
        ["path_corner"] = static _ => new PathCorner(),
        ["func_train"] = static _ => new Train(),
        ["func_train_point"] = static _ => new Train { IsPoint = true },
        ["func_flytrain"] = static _ => new FlyTrain(),
        ["func_flytrain_point"] = static _ => new FlyTrain { IsPoint = true },
        ["misc_teleporttrain"] = static _ => new TeleportTrain(),
        ["misc_teleporttrain_shub2"] = static _ => new TeleportTrain(),
        ["func_train2"] = static _ => new ModelTrain(),
        ["misc_modeltrain"] = static _ => new ModelTrain { IsModel = true },

        // What turns and swings
        ["func_bob"] = static _ => new Bob(),
        ["func_bobbing"] = static _ => new Bobbing(),
        ["func_bobbing_point"] = static _ => new Bobbing(),
        ["func_bobbingwater"] = static _ => new BobbingWater(),
        ["func_rotate_entity"] = static _ => new SpinningPivot(),
        ["func_clock"] = static _ => new ClockHand(),
        ["path_rotate"] = static _ => new PivotCorner(),
        ["func_rotate_train"] = static _ => new PivotTrain(),
        ["func_rotate_door"] = static _ => new PivotDoor(),
        ["func_movewall"] = static _ => new MoveWall(),
        ["rotate_object"] = static _ => new RotatingObject(),
        ["rotate_train"] = static _ => new RotatingObject(),
        ["info_rotate"] = static _ => new CompilerHint(),
        ["info_rotate_axis"] = static _ => new CompilerHint(),
        ["info_null"] = static _ => new CompilerHint(),

        // Lamps, jets and other fixtures
        ["light_torch_small_walltorch"] = static _ => new LightFixture { Model = "progs/quake_flame.mdl", Sample = LightFixture.Fire, SilentFlags = 3 },
        ["light_flame_large_yellow"] = static _ => new LightFixture { Model = "progs/quake_flame2.mdl", Frame = 1, Sample = LightFixture.Fire, SilentFlags = 2 },
        ["light_flame_small_yellow"] = static _ => new LightFixture { Model = "progs/quake_flame2.mdl", Sample = LightFixture.Fire, SilentFlags = 2 },
        ["light_flame_small_white"] = static _ => new LightFixture { Model = "progs/quake_flame2.mdl", Sample = LightFixture.Fire, SilentFlags = 2 },
        ["light_fluoro"] = static _ => new LightFixture { Sample = "ambience/fl_hum1.wav" },
        ["light_fluorospark"] = static _ => new LightFixture { Sample = "ambience/buzz1.wav" },
        ["light_globe"] = static _ => new LightFixture { Model = "progs/s_light.spr" },
        ["light_lantern"] = static _ => new LightFixture { Model = "progs/lantern.mdl" },
        ["light_candle"] = static _ => new LightFixture { Model = "progs/candle.mdl" },
        ["light_fixture1"] = static _ => new LightFixture { Model = "progs/fixture1.mdl", TurnsToSecondAngle = true },
        ["light_beacon"] = static _ => new LightFixture { Model = "progs/beacon.mdl", TurnsToSecondAngle = true, BlinkFlag = 1 },
        ["misc_flag"] = static _ => new LightFixture { Model = "progs/flag.mdl", FrameFromFlags = true },
        ["viewthing"] = static _ => new LightFixture { Model = "progs/player.mdl" },
        ["air_bubbles"] = static _ => new BubbleSource(),
        ["misc_sparks"] = static _ => new SparkSource(),
        ["misc_smoke"] = static _ => new Jet(),
        ["misc_flame"] = static _ => new Jet { Burns = true },
        ["misc_splash"] = static _ => new WaterSplash(),
        ["rubble_generator"] = static _ => new RockThrower(),
        ["func_laser"] = static _ => new LaserWall(),
        ["ltrail_start"] = static _ => new LightningLink { Role = LightningLinkRole.Start },
        ["ltrail_relay"] = static _ => new LightningLink { Role = LightningLinkRole.Relay },
        ["ltrail_end"] = static _ => new LightningLink { Role = LightningLinkRole.End },
        ["item_circuitboard"] = static _ => new CircuitBoard(),

        // Where players of a cooperative game come in
        ["info_player_coop"] = static _ => new CoopSpawnPoint(),
        ["trigger_activate_coop_spawns"] = static _ => new CoopSpawnSwitch(),

        // Walls
        ["func_wall"] = static _ => new Wall(),
        ["func_fade"] = static _ => new Wall(),
        ["func_illusionary"] = static _ => new IllusionaryWall(),
        ["func_episodegate"] = static _ => new RuneGate(),
        ["func_bossgate"] = static _ => new RuneGate { OpensWithRunes = true },
        ["func_togglewall"] = static _ => new ToggleWall(),
        ["func_togglevisiblewall"] = static _ => new ToggleVisibleWall(),
        ["func_breakawaywall"] = static _ => new BreakawayWall(),
        ["trigger_damagethreshold"] = static _ => new DamageThreshold(),
        ["func_hurt"] = static _ => new HurtBrush(),
        ["func_pushable"] = static _ => new PushableBlock(),
        ["func_skill"] = static _ => new SkillBrush(),

        // What breaks
        ["func_breakable"] = static _ => new Breakable(),
        ["func_breakable_spawner"] = static _ => new Breakable { IsSource = true },
        ["func_breakable_wall"] = static _ => new BrokenWall(),
        ["func_breakable_ceramic_model"] = static _ => new BreakableVessel(),
        ["func_breakable_vase"] = static _ => new BreakableVessel(),
        ["misc_breakable_vase1"] = static _ => new BreakableVessel(),
        ["misc_breakable_pot1a"] = static _ => new BreakableVessel { Shape = 11 },
        ["misc_breakable_pot1b"] = static _ => new BreakableVessel { Shape = 12 },
        ["misc_breakable_pot1c"] = static _ => new BreakableVessel { Shape = 13 },
        ["misc_breakable_pot1d"] = static _ => new BreakableVessel { Shape = 14 },
        ["misc_breakable_pot1aflr"] = static _ => new BreakableVessel { Shape = 15 },
        ["misc_breakable_pot2a"] = static _ => new BreakableVessel { Shape = 21 },
        ["misc_breakable_pot2b"] = static _ => new BreakableVessel { Shape = 22 },
        ["misc_breakable_pot2c"] = static _ => new BreakableVessel { Shape = 23 },
        ["misc_breakable_pot2d"] = static _ => new BreakableVessel { Shape = 24 },
        ["misc_breakable_pot2aflr"] = static _ => new BreakableVessel { Shape = 25 },
        ["trigger_monsterbreak"] = static _ => new MonsterBreakTrigger(),
        ["wall_explode"] = static _ => new ExplodingWall(),
        ["func_rubble"] = static _ => new RubbleThrower(),
        ["func_rubble1"] = static _ => new RubbleThrower { Size = 1 },
        ["func_rubble2"] = static _ => new RubbleThrower { Size = 2 },
        ["func_rubble3"] = static _ => new RubbleThrower { Size = 3 },

        // Traps
        ["pendulum"] = static _ => new Pendulum { IsOld = true },
        ["trap_pendlong"] = static _ => new Pendulum(),
        ["trap_pendlongx"] = static _ => new Pendulum { AlongX = true },
        ["trap_pendshort"] = static _ => new Pendulum { IsShort = true },
        ["trap_pendshortx"] = static _ => new Pendulum { IsShort = true, AlongX = true },
        ["trap_lightning"] = static _ => new LightningTrap(),
        ["trap_lightning_triggered"] = static _ => new LightningTrap { IsTriggered = true },
        ["trap_lightning_switched"] = static _ => new LightningTrap { IsSwitched = true },
        ["trap_spikeshooter"] = static _ => new ShooterTrap(),
        ["trap_shooter"] = static _ => new ShooterTrap { IsAutomatic = true },
        ["trap_switched_shooter"] = static _ => new ShooterTrap { IsAutomatic = true, IsSwitched = true },
        ["misc_pinhead"] = static _ => new HookTrap(),
        ["misc_pinhead_triggered"] = static _ => new HookTrap { IsTriggered = true },
        ["trap_tesla_coil"] = static _ => new TeslaCoil(),
        ["trap_gods_wrath"] = static _ => new TeslaCoil { IsWrath = true },
        ["trapbar"] = static _ => new SpinningBlades(),
        ["trap_spike_mine"] = static _ => new SpikeMine(),
        ["buzzsaw"] = static _ => new BuzzSaw(),
        ["trap_gravity_well"] = static _ => new GravityWell(),

        // Triggers
        ["trigger_multiple"] = static _ => new BasicTrigger(),
        ["trigger_multiple_box"] = static _ => new BasicTrigger(),
        ["trigger_once"] = static _ => new BasicTrigger { Once = true },
        ["trigger_once_box"] = static _ => new BasicTrigger { Once = true },
        ["trigger_textstory"] = static _ => new BasicTrigger { DefaultWait = 5f },
        ["target_textstory"] = static _ => new BasicTrigger { DefaultWait = 5f, IsPoint = true },
        ["trigger_secret"] = static _ => new SecretTrigger(),
        ["target_secret"] = static _ => new SecretTrigger { IsPoint = true },
        ["trigger_counter"] = static _ => new CounterTrigger(),
        ["trigger_counter_timed"] = static _ => new TimedCounterTrigger(),
        ["trigger_relay"] = static _ => new RelayTrigger(),
        ["trigger_hurt"] = static _ => new HurtTrigger(),
        ["trigger_void"] = static _ => new HurtTrigger { IsVoid = true },
        ["func_void"] = static map => map.GetString("target").Length > 0 ? new Teleporter() : new HurtTrigger { FixedDamage = 5000f },
        ["trigger_usekey"] = static _ => new KeyTrigger(),
        ["trigger_setskill"] = static _ => new SkillTrigger(),
        ["target_setskill"] = static _ => new SkillTrigger { IsPoint = true },
        ["trigger_onlyregistered"] = static _ => new RegisteredTrigger(),
        ["target_lock"] = static _ => new TargetLock(),

        // Teleports
        ["trigger_teleport"] = static _ => new Teleporter(),
        ["trigger_teleport_box"] = static _ => new Teleporter(),
        ["trigger_instateleport"] = static _ => new SeamlessTeleporter(),
        ["info_teleport_destination"] = static _ => new TeleportDestination(),
        ["trigger_teleport_instadestination"] = static _ => new TeleportDestination { IsVolume = true },
        ["trigger_instateleport_destination"] = static _ => new TeleportDestination { IsVolume = true, IsSeamless = true },
        ["info_teleport_target"] = static _ => new TeleportCaller(),
        ["effect_teleport"] = static _ => new TeleportEffect(),
        ["info_notnull"] = static _ => new Marker(),

        // Counting and repeating
        ["func_counter"] = static _ => new StepCounter(),
        ["func_oncount"] = static _ => new StepFilter(),
        ["trigger_command"] = static _ => new StepFilter(),
        ["trigger_repeat"] = static _ => new RepeatTrigger(),
        ["trigger_repeater"] = static _ => new SwitchedRepeater(),
        ["trigger_timer"] = static _ => new TimerTrigger(),
        ["trigger_multitouch"] = static _ => new CrowdTrigger(),
        ["trigger_changetarget"] = static _ => new TargetChanger(),
        ["trigger_cleanup_corpses"] = static _ => new CorpseCleaner(),
        ["mge2m2_cleanup_corpses"] = static _ => new CorpseCleaner(),
        ["trigger_decoy_use"] = static _ => new DecoyTrigger(),
        ["trigger_remove"] = static _ => new RemovingTrigger(),

        // Pushes
        ["trigger_push"] = static _ => new PushTrigger(),
        ["trigger_monsterjump"] = static _ => new MonsterJump(),
        ["trigger_monsterjump_box"] = static _ => new MonsterJump(),
        ["trigger_waterfall"] = static _ => new Waterfall(),
        ["trigger_setgravity"] = static _ => new GravityTrigger(),
        ["trigger_shelter_portal"] = static _ => new ShelterPortal(),
        ["trigger_ladder"] = static _ => new Ladder(),

        // Exits, fog and earthquakes
        ["trigger_changelevel"] = static _ => new LevelExit(),
        ["hub_trigger_changelevel"] = static _ => new LevelExit { NeedsRunes = true },
        ["trigger_end1"] = static _ => new LevelExit { JumpRunEnding = 1 },
        ["trigger_end2"] = static _ => new LevelExit { JumpRunEnding = 2 },
        ["info_fog"] = static _ => new FogSettings(),
        ["trigger_fog"] = static _ => new FogTrigger(),
        ["trigger_fog_transition"] = static _ => new FogTransition(),
        ["func_earthquake"] = static _ => new EarthquakeButton(),
        ["earthquake"] = static _ => new Earthquake(),
        ["trigger_earthquake"] = static _ => new EarthquakeArea(),
        ["trigger_earthquake_kill"] = static _ => new EarthquakeEnd(),
        ["trigger_screenshake"] = static _ => new ViewShaker(),
        ["target_screenshake"] = static _ => new ViewShaker { HasCurve = true },

        // Explosions and what falls apart
        ["func_exploder"] = static _ => new Exploder(),
        ["func_multi_exploder"] = static _ => new ExplosionField(),
        ["misc_explobox"] = static _ => new ExplosiveBox { Models = ["maps/b_explob.bsp"] },
        ["misc_explobox2"] = static _ => new ExplosiveBox { Models = ["maps/b_exbox2.bsp"] },
        ["ExplosiveBarrel"] = static _ => new ExplosiveBox { Models = ["maps/b_explob.bsp", "maps/b_exbox2.bsp"] },
        ["func_explobox"] = static _ => new ExplosiveBox(),
        ["func_explode"] = static _ => new ExplosiveBox(),
        ["trigger_explosion"] = static _ => new ExplosionTrigger(),
        ["target_explosion"] = static _ => new ExplosionTarget(),
        ["func_toss"] = static _ => new TossedBrush(),
        ["func_shatter"] = static _ => new ShatteredPiece(),
        ["func_debris"] = static _ => new FallingDebris(),
        ["func_spawn"] = static _ => new Spawner(),
        ["func_spawn_small"] = static _ => new Spawner(),

        // Weather and particles
        ["snow_fall"] = static _ => new DriftSource(),
        ["smallsnow_fall"] = static _ => new DriftSource { Pause = 0f, MorePause = 15f, Count = 12 },
        ["leaf_fall"] = static _ => new DriftSource { Kind = SmbParticleKind.Leaves },
        ["lostbubbles"] = static _ => new DriftSource { Kind = SmbParticleKind.Bubble },
        ["rain_fall"] = static _ => new DriftSource { Kind = SmbParticleKind.Rain, Spread = 120f, Pause = 0.2f, MorePause = 0f },
        ["func_rain"] = static _ => new WeatherVolume(),
        ["func_snow"] = static _ => new WeatherVolume { IsSnow = true },
        ["func_particlefield"] = static _ => new ParticleBarrier(),
        ["misc_particlefield_box"] = static _ => new ParticleBox(),
        ["particle_embers"] = static _ => new ParticleFountain { Size = new(128f, 128f, 32f), Color = 234 },
        ["particle_embers_tall"] = static _ => new ParticleFountain { Size = new(40f, 40f, 128f), Color = 234 },
        ["particle_tele"] = static _ => new ParticleFountain { Size = new(128f), Color = 3, Count = 3 },
        ["particle_tele_fountain"] = static _ => new ParticleFountain { Size = new(16f, 16f, 96f), Color = 13, CanWait = true },
        ["misc_pixel"] = static _ => new ParticleFountain { Size = new(16f), Kind = SmbParticleKind.Spark },

        // Sounds
        ["sound_alarm"] = static _ => new Alarm(),
        ["ambient_suck_wind"] = static _ => new AmbientSound { Sample = "ambience/suck1.wav", Volume = 1f },
        ["ambient_drone"] = static _ => new AmbientSound { Sample = "ambience/drone6.wav", Volume = 0.5f },
        ["ambient_flouro_buzz"] = static _ => new AmbientSound { Sample = "ambience/buzz1.wav", Volume = 1f },
        ["ambient_drip"] = static _ => new AmbientSound { Sample = "ambience/drip1.wav", Volume = 0.5f },
        ["ambient_comp_hum"] = static _ => new AmbientSound { Sample = "ambience/comp1.wav", Volume = 1f },
        ["ambient_thunder"] = static _ => new AmbientSound { Sample = "ambience/thunder1.wav", Volume = 0.5f },
        ["ambient_light_buzz"] = static _ => new AmbientSound { Sample = "ambience/fl_hum1.wav", Volume = 0.5f },
        ["ambient_swamp1"] = static _ => new AmbientSound { Sample = "ambience/swamp1.wav", Volume = 0.5f },
        ["ambient_swamp2"] = static _ => new AmbientSound { Sample = "ambience/swamp2.wav", Volume = 0.5f },
        ["ambient_humming"] = static _ => new AmbientSound { Sample = "ambient/humming.wav" },
        ["ambient_rushing"] = static _ => new AmbientSound { Sample = "ambient/rushing.wav" },
        ["ambient_running_water"] = static _ => new AmbientSound { Sample = "ambient/runwater.wav" },
        ["ambient_fan_blowing"] = static _ => new AmbientSound { Sample = "ambient/fanblow.wav" },
        ["ambient_waterfall"] = static _ => new AmbientSound { Sample = "ambient/waterfal.wav" },
        ["ambient_riftpower"] = static _ => new AmbientSound { Sample = "ambient/riftpowr.wav" },
        ["ambient_generic"] = static _ => new AmbientSound { HasReach = true },
        ["ambient_generalpurpose"] = static _ => new AmbientSound { HasReach = true },
        ["ambient_general"] = static _ => new AmbientSound { Volume = 0.5f },
        ["play_sound"] = static _ => new PlayedSound { Repeats = true },
        ["play_sound_triggered"] = static _ => new PlayedSound(),
        ["random_thunder"] = static _ => new PlayedSound { Sample = "ambience/thunder1.wav", Repeats = true },
        ["random_thunder_triggered"] = static _ => new PlayedSound { Sample = "ambience/thunder1.wav" },
        ["trigger_sound"] = static _ => new SoundTrigger(),
        ["target_sound"] = static _ => new SoundTarget(),

        // Models and decoration
        ["misc_model"] = static _ => new ModelProp(),
        ["misc_corpse"] = static _ => new CorpseProp(),
        ["misc_gib"] = static _ => new GibProp(),
        ["misc_gib2"] = static _ => new GibProp { HasModelKey = true },
        ["wallsprite"] = static _ => new WallPicture(),
        ["misc_drip"] = static _ => new DripSource(),
        ["misc_bloodspitter"] = static _ => new BloodSource(),
        ["misc_fireball"] = static _ => new FireballSource(),
        ["rotate_object_continuously"] = static _ => new SpinningObject(),

        // Targets
        ["target_kill"] = static _ => new KillTargetEntity(),
        ["target_move"] = static _ => new MoveTarget(),
        ["target_multiprint"] = static _ => new MessageSequence(),
        ["target_state"] = static _ => new StateTarget(),
        ["info_command"] = static _ => new CommandInfo(),
        ["trigger_lightning"] = static _ => new LightningSource(),
        ["trigger_fade"] = static _ => new CorpseFader(),
        ["trigger_freeze"] = static _ => new Freezer(),
        ["effect_finale"] = static _ => new Finale(),
        ["info_startendtext"] = static _ => new FinaleEnd(),

        // Made for single maps
        ["func_levelgate"] = static _ => new LevelGate(),
        ["target_transform"] = static _ => new TransformTarget(),
        ["mge2m2_electrode_target"] = static _ => new Marker(),
        ["mge2m2_electrode_button"] = static _ => new ElectrodeButton(),
        ["mge2m2_rune_egg_opener"] = static _ => new RuneEggOpener(),
        ["mge2m2_rune_pickup_fixer"] = static _ => new RunePickupSwitch(),

        // The slide mode
        ["point_zip"] = static _ => new SlideZipper { IsPoint = true },
        ["trigger_zip"] = static _ => new SlideZipper(),
        ["point_start"] = static _ => new SlideStart { IsPoint = true },
        ["trigger_start"] = static _ => new SlideStart(),
        ["point_check"] = static _ => new SlideCheckpoint { IsPoint = true },
        ["trigger_check"] = static _ => new SlideCheckpoint(),
        ["point_end"] = static _ => new SlideEnd { IsPoint = true },
        ["trigger_end"] = static _ => new SlideEnd(),
        ["item_reslide"] = static _ => new SlideBoardReturn { IsPoint = true },
        ["trigger_reslide"] = static _ => new SlideBoardReturn(),
        ["item_bonus"] = static _ => new SlideBonus(),
        ["trigger_impact"] = static _ => new SlideImpact(),
        ["trigger_peace"] = static _ => new SlidePeace(),
        ["trigger_trip"] = static _ => new SlideTrip(),
        ["dummy_check"] = static _ => new SlideSign(),
        ["dummy_end"] = static _ => new SlideSign { IsEnd = true },

        // The JumpsDoneWell mode
        ["item_heart"] = static _ => new JumpRunItem { Kind = JumpRunPrize.Heart },
        ["item_feather"] = static _ => new JumpRunItem { Kind = JumpRunPrize.Feather },
        ["item_sword"] = static _ => new JumpRunItem { Kind = JumpRunPrize.Sword },
        ["misc_checkpoint"] = static _ => new JumpRunCheckpoint(),
        ["misc_vine"] = static _ => new JumpRunPlant { IsVine = true },
        ["misc_bamboo"] = static _ => new JumpRunPlant(),
        ["monster_shroom"] = static _ => new Shroom(),
        ["target_teleporter"] = static _ => new Marker(),
        ["misc_teleporter_dest"] = static _ => new Marker(),
    };

    /// <summary>What entities of this mod create for themselves; a map cannot place them.</summary>
    private static readonly Dictionary<string, Factory> Helpers = new(StringComparer.Ordinal)
    {
        [DoorField.Name] = static _ => new DoorField(),
        [LiftField.Name] = static _ => new LiftField(),
        [FlyTrain.GuideName] = static _ => new FlyTrain.Guide(),
    };

    /// <summary>
    /// Entities of the QuakeC mod that came from Xonotic. The host already builds them the same way and its
    /// clients know them, so they stay with the host.
    /// </summary>
    public static IReadOnlyCollection<string> HostClassNames { get; } =
    [
        "func_ladder", "func_pointparticles", "func_sparks", "misc_clientmodel", "misc_gamemodel", "target_music",
        "target_viewlocation", "target_viewlocation_end", "target_viewlocation_start", "trigger_heal", "trigger_music",
        "trigger_viewlocation",
    ];

    /// <summary>The classnames that a map can use.</summary>
    public static IReadOnlyCollection<string> ClassNames => Factories.Keys;

    public static bool Knows(string className) => Factories.ContainsKey(className);

    internal static QuakeTriggerEntity? Create(MapEntitySpawnContext map, string mapName)
        => map.ClassName.Equals("func_breakable", StringComparison.OrdinalIgnoreCase) && SimpleBreakable.IsMeant(map, mapName) ? new SimpleBreakable()
        : Factories.TryGetValue(map.ClassName, out Factory? factory) || Helpers.TryGetValue(map.ClassName, out factory) ? factory(map) : null;

    /// <summary>Tells the server that this mod builds these entities.</summary>
    public static void RegisterAll(IServerModContext context, QuakeTriggerWorld world)
    {
        foreach (string className in ClassNames)
        {
            context.RegisterMapEntitySpawner(className, map =>
            {
                world.SpawnFromMap(map);
                return true;
            });
        }
    }
}
