using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Triggers;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;
using VortexArena.Common.Physics;
using VortexArena.Common.Services;
using VortexArena.Engine.Collision;
using VortexArena.Engine.Simulation;
using VortexArena.Server;
using VortexArena.Server.Modding;
using Xunit;

namespace SMBMod.Tests.Core;

/// <summary>Everything that boots a server shares the host's static registries, so these tests take turns.</summary>
[CollectionDefinition("GlobalState", DisableParallelization = true)]
public sealed class GlobalStateCollection;

/// <summary>What a player presses.</summary>
public sealed class TestInput : IMovementInput
{
    public Vector3 ViewAngles { get; set; }
    public Vector3 MoveValues { get; set; }
    public float FrameTime => SimulationLoop.TicRate;
    public bool ButtonJump { get; set; }
    public bool ButtonCrouch { get; set; }
    public bool ButtonUse => false;
    public bool ButtonAttack1 { get; set; }
    public bool ButtonHook { get; set; }
    public bool ButtonAttack2 => false;
    public bool Typing => false;
}

/// <summary>Stands in for the network: keeps what the mod sends and passes on what a client would send.</summary>
public sealed class TestTransport : IServerModTransport
{
    private readonly Queue<(int, byte[])> _incoming = new();

    public List<(int Peer, int Event, byte[] Payload)> Sent { get; } = [];

    /// <summary>Clients that run the client half of the mod.</summary>
    public HashSet<int> Peers { get; } = [];

    public bool SendToClient(int peerId, int eventId, ReadOnlySpan<byte> payload)
    {
        if (!Peers.Contains(peerId))
            return false;
        Sent.Add((peerId, eventId, payload.ToArray()));
        return true;
    }

    public int BroadcastToClients(int eventId, ReadOnlySpan<byte> payload)
    {
        foreach (int peer in Peers)
            Sent.Add((peer, eventId, payload.ToArray()));
        return Peers.Count;
    }

    public void Receive(int peerId, params byte[] payload) => _incoming.Enqueue((peerId, payload));

    public bool TryReceive(out int peerId, out byte[] payload)
    {
        bool any = _incoming.TryDequeue(out (int Peer, byte[] Payload) message);
        (peerId, payload) = any ? message : (0, []);
        return any;
    }
}

/// <summary>A real server on a flat floor with the mod loaded and any map entities a test needs.</summary>
public sealed class QuakeTestMap : IDisposable
{
    public QuakeTestMap(Action<QuakeTestMap>? prepare = null, string? assembly = null, bool registerContent = false)
    {
        Api.Services = new EngineServices(new CollisionWorld());
        GameRegistries.Bootstrap();
        if (registerContent)
        {
            _registered = typeof(SmbQuakeMod).Assembly;
            Assert.Empty(GameRegistries.RegisterModAssembly(_registered).Problems);
        }
        Collision.AddBrush(Brush.FromBox(new Vector3(-4096f, -4096f, -64f), new Vector3(4096f, 4096f, 0f), SuperContents.Solid));
        Entities.Add(new EntityDict("worldspawn"));
        Entities.Add(new EntityDict("info_player_deathmatch", new Vector3(0f, 0f, 32f)));
        prepare?.Invoke(this);
        Collision.BuildGrid();

        Host = new GameWorld(Collision, Entities) { MapName = MapName };
        if (assembly is null)
            Host.InProcessMods.Add(Mod);
        Host.InputProvider = player => Inputs.GetValueOrDefault(player) ?? new TestInput();
        Host.Boot("dm", applyStartupOverrides: cvars =>
        {
            cvars.Set(ServerModManager.AssemblyCvar, assembly ?? "");
            foreach ((string name, string value) in Cvars)
                cvars.Set(name, value);
        });
        Host.Mods!.AttachTransport(Transport);
        Host.GameStartTime = 0f;
    }

    public string MapName { get; set; } = "testmap";

    public CollisionWorld Collision { get; } = new();

    public List<EntityDict> Entities { get; } = [];

    public Dictionary<string, string> Cvars { get; } = [];

    public SmbQuakeMod Mod { get; } = new();

    public GameWorld Host { get; }

    public TestTransport Transport { get; } = new();

    public Dictionary<Entity, TestInput> Inputs { get; } = new(ReferenceEqualityComparer.Instance);

    public QuakeGame Game => Mod.Game;

    public QuakeTriggerWorld World => Mod.World;

    public static float Now => Api.Clock.Time;

    /// <summary>Adds a map entity before the server starts.</summary>
    public QuakeTestMap Add(string className, Vector3 origin, params (string Key, string Value)[] keys)
    {
        var entity = new EntityDict(className, origin);
        if (origin != Vector3.Zero)
            entity.Fields["origin"] = FormattableString.Invariant($"{origin.X} {origin.Y} {origin.Z}");
        foreach ((string key, string value) in keys)
            entity.Fields[key] = value;
        Entities.Add(entity);
        return this;
    }

    public QuakeTestMap Block(Vector3 mins, Vector3 maxs, int contents = SuperContents.Solid)
    {
        Collision.AddBrush(Brush.FromBox(mins, maxs, contents));
        return this;
    }

    /// <summary>A player who is in the game, without spawn protection.</summary>
    public (Player Player, QuakePlayerState State, TestInput Input) Join(string name = "mario")
    {
        Host.Services.Cvars.Set("sv_spectate", "0");
        Player player = Host.Clients.ClientConnect(isBot: false, netName: name).Player;
        Host.Clients.Join(player);
        player.SpawnShieldExpire = 0f;
        var input = new TestInput();
        Inputs[player] = input;
        return (player, Game.Players.Of(player), input);
    }

    public void Place(Entity player, Vector3 origin)
    {
        Api.Entities.SetOrigin(player, origin);
        player.OldOrigin = origin;
        player.Velocity = Vector3.Zero;
    }

    public void Run(float seconds)
    {
        int ticks = Math.Max(1, (int)MathF.Round(seconds / SimulationLoop.TicRate));
        for (int i = 0; i < ticks; i++)
        {
            Host.Frame(SimulationLoop.TicRate);
            // On a real server the network layer does this.
            Host.Mods!.PumpMessages();
        }
        Assert.Empty(Host.Mods!.Errors);
    }

    public T Single<T>() where T : QuakeTriggerEntity => Assert.Single(World.OfType<T>());

    public static void Use(QuakeTriggerEntity entity, Entity activator) => entity.Edict.Use!(entity.Edict, activator);

    private readonly System.Reflection.Assembly? _registered;

    public void Dispose()
    {
        Host.Shutdown();
        if (_registered != null) GameRegistries.UnregisterModAssembly(_registered);
    }
}
