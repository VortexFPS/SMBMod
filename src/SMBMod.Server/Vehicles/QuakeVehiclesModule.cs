using SMBMod.Server.Core;
using SMBMod.Server.Weapons;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;

namespace SMBMod.Server.Vehicles;

/// <summary>
/// Vehicles players can drive: the <c>func_vehicle</c> family with its springs and wheels, and the tank from
/// <c>item_tank</c>. The use key gets in and out.
/// </summary>
public sealed class QuakeVehiclesModule : ISmbServerModule
{
    internal static readonly QuakeCvar
        Enabled = new("g_func_vehicle", "1", "Drivable func_vehicle entities; 0 leaves them out of the map"),
        Seats = new("g_func_vehicle_passengers", "1", "How many players can ride along with the driver of a func_vehicle");

    private static readonly string[] Parts =
    [
        "phys_hitmodel", "func_vehicle_hitmodel", "phys_particle", "func_prefab_model", "func_template_model", "phys_static",
        "func_vehicle_static", "phys_wheel", "func_vehicle_wheel",
    ];

    private SmbQuakeMod _mod = null!;
    private VehicleMapParts _parts = null!;
    private bool _built;

    public QuakeVehicleSystem Vehicles { get; } = new();
    public QuakeTankSystem Tanks { get; private set; } = null!;

    public void OnLoad(SmbQuakeMod mod, IServerModContext context)
    {
        _mod = mod;
        Tanks = new QuakeTankSystem(mod.Game);
        _parts = new VehicleMapParts(Vehicles) { Warn = context.LogWarning };
        context.RegisterCvar(Enabled.Name, Enabled.Default, Enabled.Help);
        context.RegisterCvar(Seats.Name, Seats.Default, Seats.Help);

        void Register(string name, Func<MapEntitySpawnContext, bool> spawn) => context.RegisterMapEntitySpawner(name, map =>
        {
            if (Enabled.Bool) return spawn(map);
            map.Entity = null;
            return true;
        });
        Register("func_vehicle", map => _parts.AddBody(map, vehicle: true));
        Register("phys_object", map => _parts.AddBody(map, vehicle: false));
        foreach (string name in Parts) Register(name, _parts.AddPart);
        Register("func_vehicle_builtins", map => _parts.AddBuiltin(map, map.GetString("netname")));
        Register("vehicle_hotrod", map => _parts.AddBuiltin(map, "hotrod"));
        Register("func_vehicle_spawner", _parts.AddSpawner);
        context.RegisterMapEntitySpawner("item_tank", map => Tanks.PlaceItem(map.Entity ??= Qc.Spawn(map.ClassName, map.Origin), MayEnterTank));

        context.AddHook<MutatorHooks.PlayerUseKeyArgs>(MutatorHooks.PlayerUseKey, OnUse);
        context.AddHook<MutatorHooks.PlayerJumpArgs>(MutatorHooks.PlayerJump, OnJump, HookOrder.First);
        context.AddHook<MutatorHooks.DamageCalculateArgs>(MutatorHooks.DamageCalculate, Tanks.OnArmor, HookOrder.First);
        context.AddHook<MutatorHooks.DamageCalculateArgs>(MutatorHooks.DamageCalculate, Tanks.OnLethal, HookOrder.Last);
        context.AddHook<GameHooks.PlayerDamageArgs>(GameHooks.PlayerDamageSplitHealthArmor, Tanks.OnSplit, HookOrder.Last);
        context.AddHook<GameHooks.PlayerDeathArgs>(GameHooks.PlayerDeath, OnDeath);
        context.AddHook<GameHooks.ClientArgs>(GameHooks.ClientDisconnected, OnLeave);
    }

    public void OnTick(float dt)
    {
        if (!_built)
        {
            _built = true;
            _parts.Build();
        }
        Vehicles.PassengerSeats = Math.Max(0, Seats.Int);
        Vehicles.Update(dt);
        Tanks.Update(dt);
    }

    public void OnUnload()
    {
        Vehicles.Clear();
        Tanks.Clear();
    }

    /// <summary>Whether a player is themselves enough to climb into a tank.</summary>
    private bool MayEnterTank(Entity player)
    {
        SmbState s = player.Smb();
        return Qc.IsAlive(player) && s.BodyDouble is null && s.Cannon is null && Vehicles.VehicleOf(player) is null && !SmbRules.Slide
            && _mod.Game.Players.Of(player).Skate is not { Active: true };
    }

    private bool OnUse(ref MutatorHooks.PlayerUseKeyArgs args)
    {
        if (Tanks.Eject(args.Player, dying: false) || Enabled.Bool && Vehicles.Use(args.Player)) args.Handled = true;
        return args.Handled;
    }

    private bool OnJump(ref MutatorHooks.PlayerJumpArgs args) => Tanks.Of(args.Player) is not null;

    private bool OnDeath(ref GameHooks.PlayerDeathArgs args)
    {
        Vehicles.Leave(args.Victim);
        Tanks.Eject(args.Victim, dying: true);
        return false;
    }

    private bool OnLeave(ref GameHooks.ClientArgs args)
    {
        Vehicles.Leave(args.Player);
        Tanks.Eject(args.Player, dying: true);
        return false;
    }
}
