using System.Numerics;
using SMBMod.Server.Items;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;
using VortexArena.Engine.Collision;
using VortexArena.Engine.Simulation;
using VortexArena.Server;
using Xunit;

namespace SMBMod.Tests.Weapons;

/// <summary>The game keeps its services, registries and hooks in statics, so these tests take turns.</summary>
[CollectionDefinition("Quake arsenal", DisableParallelization = true)]
public sealed class ArsenalCollection;

/// <summary>
/// A real engine world: a closed room 2048 units wide, 512 high, floor at 0, with the server's own entity service. As on a
/// server, players are not in <c>Api.Entities.All</c>.
/// </summary>
public sealed class Arena : IDisposable
{
    public const float Half = 1024f;
    private readonly ServerServices _services;
    private readonly Func<Entity, bool>? _autoswitch = ItemPickupRules.AutoswitchProvider;
    private int _nextId;

    public Arena(float wallX = Half)
    {
        CollisionWorld world = new();
        Box(new(-Half - 64f, -Half - 64f, -64f), new(Half + 64f, Half + 64f, 0f));
        Box(new(-Half - 64f, -Half - 64f, 512f), new(Half + 64f, Half + 64f, 576f));
        Box(new(wallX, -Half, 0f), new(Half + 64f, Half, 512f));
        Box(new(-Half - 64f, -Half, 0f), new(-Half, Half, 512f));
        Box(new(-Half, Half, 0f), new(Half, Half + 64f, 512f));
        Box(new(-Half, -Half - 64f, 0f), new(Half, -Half, 512f));
        world.BuildGrid();
        EngineServices engine = new(world);
        Loop = new SimulationLoop(engine, world);
        _services = new ServerServices(engine);
        GameInit.Boot(_services);
        ItemPickupRules.AutoswitchProvider = null; // no replicated client preferences in this fixture
        GameRegistries.RegisterModAssembly(typeof(QuakeWeaponRegistry).Assembly);
        SmbRules.Reset();
        QuakeProjectileManager.Reset();
        QuakeShopkeeper.Reset();
        QuakeDamageRules.Uninstall();
        QuakeDamageRules.Install();
        Prandom.Seed(1);
        // Real servers are never at time zero.
        for (int i = 0; i < 72; i++) Loop.Tick();

        void Box(Vector3 mins, Vector3 maxs) => world.AddBrush(Brush.FromBox(mins, maxs, SuperContents.Solid));
    }

    public SimulationLoop Loop { get; }

    public void Dispose()
    {
        ItemPickupRules.AutoswitchProvider = _autoswitch;
        GameRegistries.UnregisterModAssembly(typeof(QuakeWeaponRegistry).Assembly);
        QuakeDamageRules.Uninstall();
        QuakeProjectileManager.Reset();
        QuakeShopkeeper.Reset();
        SmbRules.Reset();
    }

    public Player Player(float x = 0f, float y = 0f, float yaw = 0f, float health = 100f)
    {
        Player p = new()
        {
            NetName = "Player" + ++_nextId, PlayerId = _nextId, Flags = EntFlags.Client | EntFlags.OnGround, TakeDamage = DamageMode.Aim,
            Solid = Solid.SlideBox, MoveType = MoveType.Walk, ViewOfs = new(0f, 0f, 20f), Index = -_nextId, IsFreed = false,
            DeadState = DeadFlag.No, MaxHealth = 100f, Angles = new(0f, yaw, 0f), ViewAngles = new(0f, yaw, 0f),
        };
        _services.ServerEntities.RegisterPlayer(p);
        Api.Entities.SetSize(p, new(-16f, -16f, -24f), new(16f, 16f, 45f));
        Api.Entities.SetOrigin(p, new(x, y, 24.1f));
        p.SetResourceExplicit(ResourceType.Health, health);
        Loop.Clients.Add(p);
        return p;
    }

    public Entity Monster(float x, float y = 0f, float health = 1000f)
    {
        Entity e = Api.Entities.Spawn();
        e.ClassName = "monster_test";
        e.Flags |= EntFlags.Monster;
        e.TakeDamage = DamageMode.Aim;
        e.Solid = Solid.SlideBox;
        e.MoveType = MoveType.None;
        e.MaxHealth = health;
        Api.Entities.SetSize(e, new(-16f, -16f, -24f), new(16f, 16f, 45f));
        Api.Entities.SetOrigin(e, new(x, y, 24.1f));
        e.SetResourceExplicit(ResourceType.Health, health);
        return e;
    }

    public void Run(float seconds, Action? each = null)
    {
        for (float end = Loop.Time + seconds; Loop.Time < end;)
        {
            Loop.Tick();
            each?.Invoke();
        }
    }

    /// <summary>Holds the buttons down for this long, one weapon tick per server tick.</summary>
    public void Hold(Player p, QuakeWeaponId id, float seconds, bool fire = true, bool alt = false)
        => Run(seconds, () =>
        {
            if (p.Smb().Selected == id) QuakeWeaponRegistry.Drive(QuakeWeaponRegistry.Get(id)!, p, fire, alt);
        });

    /// <summary>One tick with the trigger down.</summary>
    public void Pull(Player p, QuakeWeaponId id) => QuakeWeaponRegistry.Drive(QuakeWeaponRegistry.Get(id)!, p, true, false);

    public static void Arm(Player p, QuakeWeaponId id, float ammo = 100f)
    {
        QuakeWeaponRegistry.Give(p, id, ammo: false);
        foreach (QuakeAmmo kind in Enum.GetValues<QuakeAmmo>())
            if (kind != QuakeAmmo.None) Qc.SetAmmo(p, kind, ammo);
        QuakeWeaponRegistry.Select(p, id, true);
    }

    public static float Health(Entity e) => e.GetResource(ResourceType.Health);
    public static float Armor(Entity e) => e.GetResource(ResourceType.Armor);
    public static bool Has(Entity e, QuakeStatusEffectId id) => StatusEffectManager.IsActive(e, id);

    public static List<Entity> Live(string className) => [.. QuakeProjectileManager.Live.Where(p => !p.IsFreed && p.ClassName == className)];
}
