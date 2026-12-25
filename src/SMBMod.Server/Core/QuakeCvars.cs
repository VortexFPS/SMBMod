using System.Globalization;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;

namespace SMBMod.Server.Core;

/// <summary>A setting of the mod: its name, default and help text, and typed access to its current value.</summary>
public sealed class QuakeCvar
{
    private readonly float _defaultValue;

    internal QuakeCvar(string name, string defaultValue, string help)
    {
        Name = name;
        Default = defaultValue;
        Help = help;
        _ = float.TryParse(defaultValue, NumberStyles.Float, CultureInfo.InvariantCulture, out _defaultValue);
    }

    public string Name { get; }

    public string Default { get; }

    public string Help { get; }

    /// <summary>The current value, or the default while the cvar store does not hold this cvar yet.</summary>
    public float Value => Api.Services is null || Text.Length == 0 ? _defaultValue : Api.Cvars.GetFloat(Name);

    public int Int => (int)Value;

    public bool Bool => Value != 0f;

    public string Text => Api.Services is null ? Default : Api.Cvars.GetString(Name) ?? "";

    public void Set(string value)
    {
        if (Api.Services is not null)
            Api.Cvars.Set(Name, value);
    }

    public void Set(float value) => Set(value.ToString(CultureInfo.InvariantCulture));
}

/// <summary>Every setting the Quake core registers.</summary>
public static class QuakeCvars
{
    private static readonly List<QuakeCvar> Registered = [];

    // ----- game rules -----
    public static readonly QuakeCvar Coop = Add("coop", "0", "Cooperative play: map entities marked single player only are left out");
    public static readonly QuakeCvar Deathmatch = Add("deathmatch", "1", "Deathmatch rules: map entities marked not in deathmatch are left out");
    public static readonly QuakeCvar Skill = Add("g_quake_skill", "1", "Quake skill: 0 easy, 1 normal, 2 hard, 3 nightmare");
    public static readonly QuakeCvar Mode = Add("g_quake_mode", "", "Special movement mode: empty (none), slide, skate or jdw (JumpsDoneWell)");
    public static readonly QuakeCvar WorldType = Add("g_quake_worldtype", "-1", "Overrides the map's worldtype (0 medieval, 1 metal, 2 base, 3 hub, 4 skate, 5 slide, 6 dodgeball); -1 uses the map");
    public static readonly QuakeCvar MessageRange = Add("g_quake_message_range", "512", "Distance within which other players also read a trigger's message");
    public static readonly QuakeCvar MessageRangeRetrigger = Add("g_quake_message_range_retrigger", "32", "The same distance for triggers that can fire again");
    public static readonly QuakeCvar PlatformDelay = Add("g_quake_platform_delay", "1.5", "Seconds before a platform starts to rise under a player");
    public static readonly QuakeCvar GlobalKeys = Add("g_quake_globalkeys", "0", "Keys stay with the player after they open a door");
    public static readonly QuakeCvar ChangeLevel = Add("g_quake_changelevel", "1", "Level exits change the map; 0 only prints the message");
    public static readonly QuakeCvar NoExit = Add("noexit", "0", "Level exits kill whoever tries to leave: 1 on every map, 2 everywhere but on start maps");
    public static readonly QuakeCvar NoExitWithBoss = Add("g_quake_noexit_boss", "0", "Level exits stay closed while a boss monster is alive");
    public static readonly QuakeCvar MapCommands = Add("g_quake_map_commands", "0", "Lets maps run commands on the server console with info_command");
    public static readonly QuakeCvar ServerFlags = Add("g_quake_serverflags", "0", "Runes the team starts the map with besides those it brought along (1 to 32, added up)");
    public static readonly QuakeCvar RegisteredGame = Add("registered", "1", "Quake's registered flag, checked by trigger_onlyregistered");

    // ----- Quake 1 player movement -----
    public static readonly QuakeCvar Physics = Add("g_quake_physics", "1", "0 the server's own movement settings, 1 Quake's settings in the server's movement code (clients predict it), 2 the mod moves the players itself (Quake exact, not predicted)");
    public static readonly QuakeCvar Gravity = Add("q1_gravity", "800", "Quake gravity");
    public static readonly QuakeCvar MaxSpeed = Add("q1_maxspeed", "320", "Quake ground speed");
    public static readonly QuakeCvar MaxAirSpeed = Add("q1_maxairspeed", "30", "Speed along the wished direction that air acceleration can add up to");
    public static readonly QuakeCvar StopSpeed = Add("q1_stopspeed", "100", "Ground friction works at least as if the player moved this fast");
    public static readonly QuakeCvar Accelerate = Add("q1_accelerate", "10", "Ground acceleration");
    public static readonly QuakeCvar AirAccelerate = Add("q1_airaccelerate", "10", "Air acceleration");
    public static readonly QuakeCvar AirControl = Add("q1_aircontrol", "0", "Challenge ProMode style air control when only forward is held");
    public static readonly QuakeCvar Friction = Add("q1_friction", "4", "Ground friction");
    public static readonly QuakeCvar EdgeFriction = Add("q1_edgefriction", "1", "Friction factor when the player is about to walk off a ledge (Quake 2)");
    public static readonly QuakeCvar WaterFriction = Add("q1_waterfriction", "4", "Water friction");
    public static readonly QuakeCvar JumpVelocity = Add("q1_jumpvelocity", "270", "Upward speed of a jump");
    public static readonly QuakeCvar StepHeight = Add("q1_stepheight", "18", "Highest step a player walks up");
    public static readonly QuakeCvar BunnyHop = Add("q1_bunnyhop", "0", "Holding jump jumps again on every landing");

    // ----- combat -----
    public static readonly QuakeCvar Combat = Add("g_quake_combat", "1", "Quake armor, powerup and hazard rules");
    public static readonly QuakeCvar ArmorGreen = Add("g_quake_armor_green", "0.3", "Share of the damage that green armor takes");
    public static readonly QuakeCvar ArmorYellow = Add("g_quake_armor_yellow", "0.5", "Share of the damage that yellow armor takes (the QuakeC mod used 0.5)");
    public static readonly QuakeCvar ArmorRed = Add("g_quake_armor_red", "0.8", "Share of the damage that red armor takes");
    public static readonly QuakeCvar ArmorMage = Add("g_quake_armor_mage", "0.6", "Share of the damage that mage armor takes, half as much again from magic");
    public static readonly QuakeCvar ArmorTech = Add("g_quake_armor_tech", "0.7", "Share of the damage that tech armor takes; tech armor recharges");
    public static readonly QuakeCvar ArmorHeavy = Add("g_quake_armor_heavy", "1", "Share of the damage that heavy armor takes");
    public static readonly QuakeCvar QuadDamage = Add("g_quake_quad_damage", "4", "Damage factor of Quad Damage");
    public static readonly QuakeCvar PowerupTime = Add("g_quake_powerup_time", "30", "Seconds a powerup lasts");
    public static readonly QuakeCvar SelfDamage = Add("g_quake_selfdamage", "0.5", "Share of their own splash damage that players take");
    public static readonly QuakeCvar FallDamage = Add("g_quake_falldamage", "5", "Damage of a hard landing");
    public static readonly QuakeCvar Knockback = Add("g_quake_knockback", "8", "Velocity a hit gives per point of damage");
    public static readonly QuakeCvar MaxPushTime = Add("g_quake_maxpushtime", "8", "Seconds a player who pushed another is credited with a death by the map");
    public static readonly QuakeCvar Regeneration = Add("g_quake_regeneration", "0", "Health slowly comes back below 100");
    public static readonly QuakeCvar Antilag = Add("g_quake_antilag", "2", "0 no lag compensation, 2 traces see players where the shooter saw them");
    public static readonly QuakeCvar Obituaries = Add("g_quake_obituaries", "1", "Print Quake style death messages");

    public static readonly QuakeCvar HudRate = Add("g_quake_hud_rate", "20", "How often per second the status bar of a player is updated at most");

    // ----- slide -----
    public static readonly QuakeCvar SlideFriction = Add("g_slide_friction", "7", "Friction in the slide mode");
    public static readonly QuakeCvar SlideAccelerate = Add("g_slide_accelerate", "8", "Acceleration in the slide mode");
    public static readonly QuakeCvar SlideMaxSpeed = Add("g_slide_maxspeed", "400", "Top speed in the slide mode");
    public static readonly QuakeCvar SlideMaxAirSpeed = Add("g_slide_maxairspeed", "220", "Air speed in the slide mode");
    public static readonly QuakeCvar SlideAirAccelerate = Add("g_slide_airaccelerate", "32", "Air acceleration in the slide mode");
    public static readonly QuakeCvar SlideJump = Add("g_slide_jumpvelocity", "300", "Jump speed on the slide board");
    public static readonly QuakeCvar SlideTimeLimit = Add("g_slide_timelimit", "300", "Seconds a slide run may take, 0 for no limit");
    public static readonly QuakeCvar CrouchSlide = Add("g_slide_crouch", "0", "Crouching at speed slides, outside the slide mode as well");
    public static readonly QuakeCvar CrouchSlideMinSpeed = Add("g_slide_crouch_minspeed", "250", "Speed needed to start a crouch slide");
    public static readonly QuakeCvar CrouchSlideBoost = Add("g_slide_crouch_boost", "120", "Speed gained when a crouch slide starts");
    public static readonly QuakeCvar CrouchSlideMaxSpeed = Add("g_slide_crouch_maxspeed", "700", "The start of a crouch slide never boosts beyond this speed");
    public static readonly QuakeCvar CrouchSlideFriction = Add("g_slide_crouch_friction", "0.6", "Friction during a crouch slide");
    public static readonly QuakeCvar CrouchSlideCooldown = Add("g_slide_crouch_cooldown", "1", "Seconds between two crouch slide boosts");
    public static readonly QuakeCvar CrouchSlideSlope = Add("g_slide_crouch_slope", "1", "How strongly slopes speed up or slow down a crouch slide");

    // ----- skateboard -----
    public static readonly QuakeCvar KickflipPush = Add("g_kickflip_push", "460", "Speed of the skateboard's fast push");
    public static readonly QuakeCvar KickflipPushTime = Add("g_kickflip_pushtime", "1.5", "Seconds a fast push lasts");
    public static readonly QuakeCvar KickflipSpeed = Add("g_kickflip_speed", "320", "Rolling speed of a normal push");
    public static readonly QuakeCvar KickflipDrag = Add("g_kickflip_drag", "10", "Speed the board loses per tenth of a second");
    public static readonly QuakeCvar KickflipGrind = Add("g_kickflip_grindspeed", "280", "Speed along a rail");
    public static readonly QuakeCvar KickflipFrags = Add("g_kickflip_frags", "1", "Trick points also count as frags");

    // ----- JumpsDoneWell -----
    public static readonly QuakeCvar JdwSpeed = Add("g_jdw_speed", "350", "Run speed in JumpsDoneWell");
    public static readonly QuakeCvar JdwJump = Add("g_jdw_jumpvelocity", "420", "Jump speed in JumpsDoneWell");
    public static readonly QuakeCvar JdwCoyoteTime = Add("g_jdw_coyotetime", "0.15", "Seconds after leaving a ledge in which a jump still works");
    public static readonly QuakeCvar JdwPreLandTime = Add("g_jdw_prelandtime", "0.15", "Seconds before landing in which a jump press is remembered");
    public static readonly QuakeCvar JdwJumps = Add("g_jdw_jumps", "2", "Jumps in a row a player starts with");
    public static readonly QuakeCvar JdwHealth = Add("g_jdw_health", "3", "Hearts a player starts with");
    public static readonly QuakeCvar JdwRespawn = Add("g_jdw_respawntime", "3", "Seconds until a player comes back at the last checkpoint");

    // ----- grapple -----
    public static readonly QuakeCvar Grapple = Add("g_grapple_offhand", "0", "Every player has the grappling hook on the +hook key");
    public static readonly QuakeCvar GrappleSpeed = Add("g_grapple_speed", "800", "Flight speed of the hook");
    public static readonly QuakeCvar GrappleTime = Add("g_grapple_flighttime", "2", "Seconds the hook flies before it comes back");
    public static readonly QuakeCvar GrappleClassic = Add("g_grapple_classic", "0", "Pull at a constant speed like the original hook instead of a rubber rope");
    public static readonly QuakeCvar GrappleClassicSpeed = Add("g_grapple_classic_speed", "1000", "Pull speed of the original hook");
    public static readonly QuakeCvar GrapplePullSpeed = Add("g_grapple_pullspeed", "2000", "How fast the rope shortens");
    public static readonly QuakeCvar GrappleForceRubber = Add("g_grapple_force_rubber", "2000", "Pull force of a fully stretched rope");
    public static readonly QuakeCvar GrappleOverstretch = Add("g_grapple_overstretch", "1000", "Rope length beyond which the player cannot get away");
    public static readonly QuakeCvar GrappleMinLength = Add("g_grapple_minlength", "50", "Shortest rope");
    public static readonly QuakeCvar GrappleStretch = Add("g_grapple_stretch", "50", "Stretch at which the rope pulls with its full force");
    public static readonly QuakeCvar GrappleAirFriction = Add("g_grapple_airfriction", "0.2", "Friction in the air while hooked");
    public static readonly QuakeCvar GrappleDamage = Add("g_grapple_damage", "10", "Damage of the hook when it hits a player");
    public static readonly QuakeCvar GrappleTarzan = Add("g_grapple_tarzan", "2", "0 hooks only pull the shooter, 1 also swing with moving things, 2 also pull hooked players");

    public static IReadOnlyList<QuakeCvar> All => Registered;

    /// <summary>Registers every setting with the host. A value the operator has already set stays.</summary>
    public static void Register(IServerModContext context)
    {
        foreach (QuakeCvar cvar in Registered)
            context.RegisterCvar(cvar.Name, cvar.Default, cvar.Help);
    }

    private static QuakeCvar Add(string name, string defaultValue, string help)
    {
        var cvar = new QuakeCvar(name, defaultValue, help);
        Registered.Add(cvar);
        return cvar;
    }
}
