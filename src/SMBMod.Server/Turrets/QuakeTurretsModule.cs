using System.Numerics;
using SMBMod.Server.Champions;
using SMBMod.Server.Core;
using SMBMod.Server.Gametypes;
using SMBMod.Server.Shop;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;

namespace SMBMod.Server.Turrets;

/// <summary>
/// Turrets and Tower Defense. Every turret can be placed in a map as <c>turret_</c> and its short name; the original only
/// has <c>turret_jumpingcastle</c> and <c>turret_swings</c>. With a <c>td_manager</c> on the map, players build them.
/// </summary>
public sealed class QuakeTurretsModule : ISmbServerModule
{
    internal static readonly QuakeCvar
        BuildTime = new("sv_quake_td_buildtime", "90", "Tower Defense: seconds to build before each wave; 0 waits until the players are ready"),
        Majority = new("sv_quake_td_majority_factor", "1", "Tower Defense: share of the players that must be ready to start a wave early"),
        WaveLimit = new("sv_quake_td_wavelimit", "6", "Tower Defense: waves to survive when the map does not say"),
        UnitLimit = new("sv_quake_td_units", "40", "Tower Defense: how many defence units may stand at once when the map does not say"),
        BuildRange = new("sv_quake_td_buildrange", "150", "Tower Defense: how far away players can build and repair"),
        RepairCost = new("sv_quake_td_repaircost", "2", "Tower Defense: fuel for each stroke of the wrench"),
        MostFuel = new("sv_quake_td_maxfuel", "200", "Tower Defense: how many cans of fuel may lie about"),
        MostLoot = new("sv_quake_td_maxloot", "25", "Tower Defense: how many dropped items may lie about");

    private static readonly QuakeCvar[] Cvars = [BuildTime, Majority, WaveLimit, UnitLimit, BuildRange, RepairCost, MostFuel, MostLoot];

    private SmbQuakeMod _mod = null!;
    private WaveSpawner _spawner = null!;

    public QuakeTurretSystem Turrets { get; } = new();
    public TurretBuilder Builder { get; private set; } = null!;
    public TowerDefense Defense { get; private set; } = null!;

    public void OnLoad(SmbQuakeMod mod, IServerModContext context)
    {
        _mod = mod;
        foreach (QuakeCvar cvar in Cvars) context.RegisterCvar(cvar.Name, cvar.Default, cvar.Help);
        WaveRecords records = new();
        records.Open(context.ModDirectory);
        _spawner = new WaveSpawner();
        Defense = new TowerDefense(Turrets, mod, _spawner, records, new WaveBroadcast(context));
        var champions = mod.Modules.OfType<QuakeChampionsModule>().Single();
        Builder = new TurretBuilder(Turrets)
        {
            ChampionOf = player => champions.Find(player)?.Def.NetName ?? "Ranger",
        };
        QuakeRadialMenus.HoldsBuildTool = p => Builder.ModeOf(p) == BuildMode.Tool;
        QuakeRadialMenus.BuildTool = p => (int)Builder.ToolOf(p);
        QuakeRadialMenus.SetBuildTool = Builder.Select;
        JesterBehavior.ChangeTowerLevel = (player, delta) =>
        {
            float Distance(QuakeTurret t) => Vector3.Distance(player.Origin,
                Vector3.Clamp(player.Origin, t.Edict.AbsMin, t.Edict.AbsMax));
            var tower = Turrets.All.Where(static t => t.IsAlive).MinBy(Distance);
            if (tower is null || Distance(tower) > BuildRange.Value) return;
            if (delta > 0) Turrets.Upgrade(tower);
            else if (delta < 0 && tower.Level > 0)
            {
                tower.Level--;
                tower.ApplyLevel();
            }
        };
        Turrets.DropItem = origin => Defense.DropItem(origin);
        Turrets.SpawnMonster = (name, origin, yaw) => WaveMonsters.Find(name) is { } monster ? _spawner.Spawn(monster, origin, yaw, QuakeTurretSystem.MonsterGroup) : null;

        foreach (QuakeTurretDef def in QuakeTurrets.All.ToArray())
            context.RegisterMapEntitySpawner(def.ClassName, map => Place(def, map));
        context.RegisterMapEntitySpawner("td_manager", map => Defense.SpawnManager(map));
        context.RegisterMapEntitySpawner("td_wave", map => Defense.SpawnWave(map));
        context.RegisterMapEntitySpawner("td_spawnpoint", map => Defense.SpawnMonsterPoint(map, TowerSpawnKind.Normal));
        context.RegisterMapEntitySpawner("td_spawnpoint_flying", map => Defense.SpawnMonsterPoint(map, TowerSpawnKind.Flying));
        context.RegisterMapEntitySpawner("td_spawnpoint_swimming", map => Defense.SpawnMonsterPoint(map, TowerSpawnKind.Swimming));
        context.RegisterMapEntitySpawner("td_spawnpoint_boss", map => Defense.SpawnMonsterPoint(map, TowerSpawnKind.Boss));
        context.RegisterMapEntitySpawner("td_tower", map => Defense.SpawnTower(map));
        context.RegisterMapEntitySpawner("td_chest", map => Defense.SpawnChest(map));

        context.RegisterClientCommand("quake_td_build", c => Toggle(c, BuildMode.Build), "quake_td_build: hold the plans for a turret, or put them away");
        context.RegisterClientCommand("quake_td_tool", c => Toggle(c, BuildMode.Tool), "quake_td_tool: hold the wrench, or put it away");
        context.RegisterClientCommand("quake_td_next", c => { Builder.SelectNext(c.Player); Describe(c); return true; }, "quake_td_next: the next turret or tool");
        context.RegisterClientCommand("quake_td_ready", c =>
        {
            c.Reply(Defense.SetReady(c.Player) ? "You are ready for the wave." : "There is nothing to be ready for.");
            return true;
        }, "quake_td_ready: start the next wave early");
        context.RegisterClientCommand("quake_td_dropfuel", c =>
        {
            if (Qc.IsAlive(c.Player)) Turrets.Fuel.DropFrom(c.Player);
            return true;
        }, "quake_td_dropfuel: leave some of your fuel to others");

        context.AddHook<MutatorHooks.DamageCalculateArgs>(MutatorHooks.DamageCalculate, Turrets.OnDamageCalculate, HookOrder.First);
        context.AddHook<GameHooks.PlayerDeathArgs>(GameHooks.PlayerDeath, OnPlayerDeath);
        context.AddHook<GameHooks.ClientArgs>(GameHooks.ClientDisconnected, OnLeave);
        QuakeDamageRules.Killed += Defense.CreditKill;
    }

    public void OnMapStart(string mapName) => Defense.StartMap();

    public void OnTick(float dt)
    {
        if (Turrets.Defense is not null)
            foreach (Entity player in Qc.Players())
                Builder.Update(player, PlayerKeys.Attack(player));
        Turrets.Update(dt);
        Defense.Update();
    }

    public void OnUnload()
    {
        JesterBehavior.ChangeTowerLevel = null;
        QuakeRadialMenus.HoldsBuildTool = static _ => false;
        QuakeRadialMenus.BuildTool = static _ => 0;
        QuakeRadialMenus.SetBuildTool = static (_, _) => { };
        QuakeDamageRules.Killed -= Defense.CreditKill;
        Turrets.Clear();
        Builder.Clear();
    }

    private bool Place(QuakeTurretDef def, MapEntitySpawnContext map)
    {
        Entity e = map.Entity ??= Qc.Spawn(map.ClassName, map.Origin);
        QuakeTurret? turret = Turrets.Spawn(def.Id, map.Origin, map.Angles.Y, null, map.GetInt("level"), null, e);
        return turret is not null;
    }

    private bool Toggle(ClientCommandContext c, BuildMode mode)
    {
        if (Turrets.Defense is null)
        {
            c.Reply("This is not a Tower Defense map.");
            return true;
        }
        Builder.SetMode(c.Player, Builder.ModeOf(c.Player) == mode ? BuildMode.Off : mode);
        Describe(c);
        return true;
    }

    private void Describe(ClientCommandContext c) => c.Reply(Builder.ModeOf(c.Player) switch
    {
        BuildMode.Build => $"{Builder.Selected(c.Player).DisplayName}: {Builder.Selected(c.Player).Cost} fuel, you have {Turrets.Fuel.Of(c.Player)}",
        BuildMode.Tool => $"Wrench: {Builder.ToolOf(c.Player)}",
        _ => "You hold your weapon.",
    });

    private bool OnPlayerDeath(ref GameHooks.PlayerDeathArgs args)
    {
        if (Turrets.Defense is not null) Defense.PlayerDied(args.Victim);
        Builder.Forget(args.Victim);
        return false;
    }

    private bool OnLeave(ref GameHooks.ClientArgs args)
    {
        if (Turrets.Defense is not null) Defense.PlayerLeft(args.Player);
        Builder.Forget(args.Player);
        Turrets.Fuel.Forget(args.Player);
        return false;
    }
}
