using System.Diagnostics;
using System.IO.Compression;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SMBMod.Pico8;
using SMBMod.Server.Core;
using SMBMod.Tests.Core;
using SMBMod.Tests.Pico8;
using VortexArena.Common.Config;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Services;
using VortexArena.Engine.Collision;
using VortexArena.Engine.Simulation;
using VortexArena.Formats.Mdl;
using VortexArena.Formats.Vfs;
using VortexArena.Modding;
using VortexArena.Server;
using VortexArena.Server.Modding;
using Xunit;
using Xunit.Abstractions;

namespace SMBMod.Tests.Integration;

/// <summary>
/// The mod as a server operator gets it: the packs through the host's real pack reader, the server half loaded from
/// a file, the build script's output and the example server config. Tests that need the downloaded Quake packs do
/// nothing where those are missing; run scripts/download-packs first to include them.
/// </summary>
[Collection("GlobalState")]
public sealed class FullModPackIntegrationTests : IDisposable
{
    private const string GameBoyPackName = "zzz-smbmod-gameboy.pk3";

    private static readonly string[] QuakePackNames =
    [
        "zzz-quake1-assets_05.pk3", "zzz-quake1-champions_01.pk3", "zzz-quake1-items_01.pk3", "zzz-quake1-monsters_01.pk3",
    ];

    private readonly ITestOutputHelper _output;
    private readonly string _dir = Directory.CreateTempSubdirectory("smbmod-integration-").FullName;

    public FullModPackIntegrationTests(ITestOutputHelper output) => _output = output;

    public void Dispose()
    {
        // Windows keeps a loaded assembly's file open until the runtime has freed it.
        try { Directory.Delete(_dir, recursive: true); }
        catch (Exception e) when (OperatingSystem.IsWindows() && e is IOException or UnauthorizedAccessException) { }
    }

    // ---- packs ----

    [Fact]
    public void TheGameBoyPack_MountsThroughModPackScope()
    {
        string pack = PackGameBoyAssets();
        using (ModPackScope scope = ModPackScope.Open([pack]))
        {
            Assert.Equal(1, scope.MountedPackCount);
            AssertGameBoyAssets(scope);
        }
        // The scope has let go of the file.
        File.Delete(pack);
        Assert.False(File.Exists(pack));
    }

    [Fact]
    public void AllFivePacks_MountTogetherWithinTheDefaultLimits()
    {
        if (QuakePacks() is not { } quake) return;
        string[] packs = [.. quake, PackGameBoyAssets()];

        // Opening checks the limits on count, size and compression ratio, and throws when a pack breaks one.
        using ModPackScope scope = ModPackScope.Open(packs, ModPackLimits.Default);
        Assert.Equal(5, scope.MountedPackCount);
        Assert.InRange(scope.EntryCount, 4000, ModPackLimits.Default.MaxTotalEntries);
        AssertGameBoyAssets(scope);
        AssertQuakeAssets(path => scope.TryReadBytes(path, 64 << 20, out byte[] data) ? data : null);

        // Reading a file checks what it really unpacks to against what the pack says.
        IReadOnlyList<string> files = [.. scope.ListFiles("")];
        long bytes = 0;
        Parallel.ForEach(files, file =>
        {
            Assert.True(scope.TryReadBytes(file, int.MaxValue, out byte[] data), file);
            Interlocked.Add(ref bytes, data.Length);
        });
        Assert.InRange(bytes, 200L << 20, scope.TotalUncompressedBytes);
        _output.WriteLine($"{scope.MountedPackCount} packs, {files.Count} files, {bytes} bytes read");
    }

    [Fact]
    public void AllFivePacks_SitBelowTheBaseGameInTheVirtualFileSystem()
    {
        if (QuakePacks() is not { } quake) return;
        string[] packs = [.. quake, PackGameBoyAssets()];

        // A base game that has two of the packs' files already.
        string game = Path.Combine(_dir, "base");
        const string model = "progs/v_rock.mdl", cart = "data/p8/elephant.p8";
        foreach (string path in new[] { model, cart })
        {
            string full = Path.Combine(game, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, "base " + path);
        }

        using var vfs = new VirtualFileSystem();
        Assert.True(vfs.Mount(game));
        vfs.MountModPackOverlay(packs);
        Assert.Equal(5, vfs.MountedModPackPaths.Count);

        Assert.Equal("base " + model, vfs.ReadText(model));
        Assert.Equal("base " + cart, vfs.ReadText(cart));
        Assert.False(vfs.IsModPackFile(model));
        Assert.True(vfs.IsModPackFile("progs/v_shot.mdl"));
        AssertQuakeAssets(path => path == model || !vfs.Exists(path) ? null : vfs.ReadBytes(path), except: model);
        Assert.Equal(3, vfs.Find("progs/", ".mdl").Count(static p => p.Contains("gameboy", StringComparison.Ordinal)));

        vfs.UnmountModPacks();
        Assert.Empty(vfs.MountedModPackPaths);
        Assert.False(vfs.Exists("progs/v_shot.mdl"));
        Assert.Equal("base " + model, vfs.ReadText(model));
    }

    private static void AssertGameBoyAssets(ModPackScope scope, bool serverPack = false)
    {
        byte[] Read(string path)
        {
            Assert.True(scope.TryReadBytes(path, 16 << 20, out byte[] data), path);
            return data;
        }

        string[] carts = [.. scope.ListFiles("data/p8/", ".p8")];
        // The server build excludes local-only downloads even if they landed in the asset tree.
        Assert.Equal(5, TestPaths.BundledCarts.Length);
        var expected = Directory.EnumerateFiles(TestPaths.Games, "*.p8", SearchOption.AllDirectories)
            .Where(path => !serverPack || Path.GetFileName(path).ToLowerInvariant() is not ("goat.p8" or "smb.p8"))
            .Select(path => "data/p8/" + Path.GetRelativePath(TestPaths.Games, path).Replace('\\', '/'));
        Assert.Equal(expected.Order(StringComparer.Ordinal), carts.Order(StringComparer.Ordinal));
        foreach (string name in TestPaths.BundledCarts)
            Assert.Contains($"data/p8/{name}.p8", carts);
        foreach (string cart in carts)
            Assert.NotEmpty(P8Cart.Parse(cart, Read(cart)).Code);

        foreach (string name in new[] { "g_gameboy", "v_gameboy", "p_gameboy_cart" })
        {
            Assert.NotEmpty(MdlReader.Read(Read($"progs/{name}.mdl")).Frames);
            AssertPng(Read($"progs/{name}.mdl_0.png"));
        }

        string source = Path.Combine(TestPaths.Root, "assets", "gameboy");
        string[] sounds = [.. Directory.GetFiles(source, "*.wav", SearchOption.AllDirectories)
            .Select(p => Path.GetRelativePath(source, p).Replace('\\', '/'))];
        Assert.Equal(73, sounds.Length);
        foreach (string sound in sounds)
            Assert.Equal("RIFF", Encoding.ASCII.GetString(Read(sound), 0, 4));

        AssertPng(Read("gfx/p8_white.png"));
        AssertPng(Read("gfx/quake/inv_gameboy.png"));
    }

    private static void AssertPng(byte[] data) => Assert.Equal("PNG", Encoding.ASCII.GetString(data, 1, 3));

    private static void AssertQuakeAssets(Func<string, byte[]?> read, string? except = null)
    {
        string[] models =
        [
            // weapons and items
            "progs/v_axe.mdl", "progs/v_shot.mdl", "progs/v_nail.mdl", "progs/v_rock.mdl", "progs/v_light.mdl",
            "progs/g_rock.mdl", "progs/grenade.mdl", "progs/armor.mdl", "progs/quaddama.mdl",
            // monsters
            "progs/soldier.mdl", "progs/ogre.mdl", "progs/demon.mdl", "progs/shambler.mdl",
            // champions, and the shared player and projectile models
            "progs/player_caleb.mdl", "progs/player.mdl", "progs/missile.mdl",
        ];
        foreach (string path in models.Where(p => p != except))
        {
            byte[]? data = read(path);
            Assert.True(data != null, path);
            Assert.NotEmpty(MdlReader.Read(data).Frames);
        }
        foreach (string path in new[]
                 {
                     "sound/weapons/r_exp3.wav", "sound/weapons/guncock.wav", "sound/items/armor1.wav",
                     "sound/shambler/ssight.wav", "sound/soldier/sight1.wav", "sound/player_mario/start.wav",
                 })
        {
            byte[]? data = read(path);
            Assert.True(data != null, path);
            Assert.Equal("RIFF", Encoding.ASCII.GetString(data, 0, 4));
        }
        Assert.NotEmpty(read("gfx/quake/inv_rock.tga") ?? []);
        Assert.NotEmpty(read("maps/b_bh100.bsp") ?? []);
    }

    // ---- the server half, loaded from a file ----

    [Fact]
    public void TheServerAssembly_LoadsFromDiskAndUnloadsCleanly()
    {
        string path = CopyServerMod();
        Api.Services = new EngineServices(new CollisionWorld());
        GameRegistries.Bootstrap();
        var collision = new CollisionWorld();
        collision.AddBrush(Brush.FromBox(new Vector3(-1024f, -1024f, -64f), new Vector3(1024f, 1024f, 0f), SuperContents.Solid));
        collision.BuildGrid();
        var world = new GameWorld(collision, [new EntityDict("worldspawn"), new EntityDict("info_player_deathmatch", new Vector3(0f, 0f, 32f))]) { MapName = "testmap" };
        world.Boot("dm", applyStartupOverrides: static cvars => cvars.Set(ServerModManager.AssemblyCvar, ""));
        try
        {
            int[] before = HookCounts();
            using (var manager = new ServerModManager(world))
            {
                bool loaded = manager.LoadAssembly(path);
                Assert.True(manager.Errors.Count == 0, string.Join("\n", manager.Errors));
                Assert.True(loaded);

                ServerModHost host = Assert.Single(manager.Mods);
                Assert.Equal("smb-quake", host.Id);
                Assert.Equal(_dir, Path.GetDirectoryName(host.ModDirectory!.TrimEnd(Path.DirectorySeparatorChar)));
                AssertIsExternal(host);

                Assert.True(GameHooks.MapEntitySpawn.Count > 0);
                Assert.True(GameHooks.ServerTick.Count > 0);
                Assert.True(GameHooks.PlayerSpawn.Count > 0);
                Assert.True(HookCounts().Sum() > before.Sum());

                Assert.True(Spawns("trigger_relay"));
                Assert.True(Spawns("func_button"));
                Assert.False(Spawns("smb_no_such_entity"));
                Assert.Empty(manager.Errors);

                manager.Dispose();
                Assert.Empty(manager.Mods);
                Assert.True(manager.Errors.Count == 0, string.Join("\n", manager.Errors));
            }
            Assert.Equal(before, HookCounts());
            Assert.False(Spawns("trigger_relay"));
        }
        finally { world.Shutdown(); }
    }

    [Fact]
    public void AServerThatLoadsTheModFromDisk_PlaysAMatchAndFreesTheAssembly()
    {
        WeakReference context = PlayAMatch(CopyServerMod());

        // Some of the host's static hooks point at the last match until the next one takes them over.
        using var next = new QuakeTestMap();
        next.Join("luigi");
        next.Run(0.5f);
        for (int i = 0; i < 20 && context.IsAlive; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        Assert.False(context.IsAlive, "something still refers to the mod's assembly");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference PlayAMatch(string assembly)
    {
        using var map = new QuakeTestMap(static m =>
        {
            m.Add("trigger_relay", new Vector3(0f, 0f, 64f), ("targetname", "relay"));
            m.Add("weapon_rocketlauncher", new Vector3(300f, 0f, 32f));
            m.Add("item_armor1", new Vector3(400f, 0f, 32f));
        }, assembly);
        Assert.True(map.Host.Mods!.Errors.Count == 0, string.Join("\n", map.Host.Mods.Errors));
        ServerModHost host = Assert.Single(map.Host.Mods.Mods);
        AssertIsExternal(host);
        Assert.NotEmpty(MapMover.FindByTargetName("relay"));

        Player player = map.Host.Clients.ClientConnect(isBot: false, netName: "mario").Player;
        map.Host.Clients.Join(player);
        map.Run(1f);
        return new WeakReference(AssemblyLoadContext.GetLoadContext(host.Mod.GetType().Assembly));
    }

    private static void AssertIsExternal(ServerModHost host)
    {
        Type type = host.Mod.GetType();
        Assert.Equal(typeof(SmbQuakeMod).FullName, type.FullName);
        Assert.NotSame(typeof(SmbQuakeMod).Assembly, type.Assembly);
        AssemblyLoadContext context = AssemblyLoadContext.GetLoadContext(type.Assembly)!;
        Assert.NotSame(AssemblyLoadContext.Default, context);
        Assert.True(context.IsCollectible);
    }

    private static bool Spawns(string className)
    {
        var entity = new Entity { ClassName = className };
        var args = new GameHooks.MapEntitySpawnArgs(className, new Vector3(0f, 0f, 64f), Vector3.Zero,
            new Dictionary<string, string> { ["classname"] = className, ["targetname"] = "t_" + className }, entity);
        GameHooks.MapEntitySpawn.Call(ref args);
        return args.Handled;
    }

    private static int[] HookCounts() =>
    [
        GameHooks.MapEntitySpawn.Count, GameHooks.ServerTick.Count, GameHooks.PlayerSpawn.Count,
        GameHooks.PlayerPreThink.Count, GameHooks.PlayerPostThink.Count, GameHooks.PlayerDeath.Count,
        GameHooks.PlayerImpulse.Count, GameHooks.ClientConnected.Count, GameHooks.ClientDisconnected.Count,
        GameHooks.ClientCommand.Count, GameHooks.PlayerPhysicsModify.Count, GameHooks.PlayerDamageSplitHealthArmor.Count,
        MutatorHooks.DamageCalculate.Count, MutatorHooks.PMPhysics.Count, MutatorHooks.PlayerJump.Count, Combat.Death.Count,
    ];

    // ---- the build script ----

    [Fact]
    public void TheBuildScript_FillsDist()
    {
        string dist = Path.Combine(TestPaths.Root, "dist");
        string? wasiSdk = WasiSdk();
        RunBuildScript(wasiSdk);

        List<string> expected = ["SMBMod.Server.dll", "SMBMod.Shared.dll", GameBoyPackName];
        if (wasiSdk != null) expected.Add("SMBMod.Client.wasm");
        else Assert.False(File.Exists(Path.Combine(dist, "SMBMod.Client.wasm")), "a client module of an earlier build was left behind");

        using JsonDocument manifest = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(dist, "smbmod-manifest.json")));
        var mod = new SmbQuakeMod();
        Assert.Equal(mod.Id, manifest.RootElement.GetProperty("id").GetString());
        Assert.Equal(mod.Version, manifest.RootElement.GetProperty("version").GetString());
        var listed = manifest.RootElement.GetProperty("files").EnumerateArray().ToDictionary(static f => f.GetProperty("name").GetString()!);
        Assert.Equal(expected.Order(StringComparer.Ordinal), listed.Keys.Order(StringComparer.Ordinal));
        foreach ((string name, JsonElement file) in listed)
        {
            byte[] data = File.ReadAllBytes(Path.Combine(dist, name));
            Assert.Equal(data.Length, file.GetProperty("bytes").GetInt64());
            Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(data)), file.GetProperty("sha256").GetString());
        }

        string pack = Path.Combine(dist, GameBoyPackName);
        using (ModPackScope scope = ModPackScope.Open([pack]))
            AssertGameBoyAssets(scope, serverPack: true);

        // What a server would offer to its players, checked as the players' game checks it.
        if (wasiSdk != null)
        {
            string module = Path.Combine(dist, "SMBMod.Client.wasm");
            Assert.Equal("\0asm"u8.ToArray(), File.ReadAllBytes(module)[..4]);
            var description = new ModOfferDescription
            {
                ModId = mod.Id, ModVersion = mod.Version, BaseProtocol = 1, Capabilities = ["net", "sound"],
                Consent = new ModConsent { Title = "SMB Quake", Description = mod.Description, Author = "SMBMod" },
            };
            ModOffer offer = ModOffer.FromFiles(description, module, [.. QuakePacks() ?? [], pack]);
            Assert.InRange(offer.Manifest.TotalBytes, 1, new ModClientOptions().MaxDownloadBytes);
            _output.WriteLine($"offer: {offer.Manifest.TotalBytes} bytes");
        }

        // The build, the downloaded packs and cartridges without a suitable licence stay out of the repository.
        if (Directory.Exists(Path.Combine(TestPaths.Root, ".git")) || File.Exists(Path.Combine(TestPaths.Root, ".git")))
        {
            foreach (string path in expected.Append("smbmod-manifest.json").Select(static n => "dist/" + n)
                         .Concat(QuakePackNames.SelectMany(static n => new[] { n, "packs/" + n })))
                Assert.True(Git("check-ignore", "-q", path).ExitCode == 0, $"{path} is not ignored");
            Assert.Equal("", Git("ls-files", "--", "dist", "packs", "*.pk3", "*.wasm", "goat.p8", "smb.p8", "*/goat.p8", "*/smb.p8").Output);
            Assert.Equal("", Git("status", "--porcelain", "--", "dist").Output);

            const string games = "assets/gameboy/data/p8/";
            foreach (string name in new[] { "goat.p8", "smb.p8", "mine.p8.png", "local/mine.p8", "carts/mine.p8" })
                Assert.True(Git("check-ignore", "-q", games + name).ExitCode == 0, $"{games}{name} is not ignored");
            Assert.Equal(TestPaths.BundledCarts.Select(static n => $"{games}{n}.p8").Prepend(games + "LICENSES.md"),
                Git("ls-files", "--", games).Output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }
    }

    private void RunBuildScript(string? wasiSdk)
    {
        string log = Path.Combine(_dir, "build.log");
        ProcessStartInfo start;
        if (OperatingSystem.IsWindows())
        {
            start = new ProcessStartInfo("pwsh") { ArgumentList = { "-NoProfile", "-Command", "& $env:SMB_SCRIPT *> $env:SMB_LOG; exit $LASTEXITCODE" } };
            start.Environment["SMB_SCRIPT"] = Path.Combine(TestPaths.Root, "scripts", "build-mod.ps1");
        }
        else
        {
            start = new ProcessStartInfo("bash") { ArgumentList = { "-c", "\"$SMB_SCRIPT\" > \"$SMB_LOG\" 2>&1" } };
            start.Environment["SMB_SCRIPT"] = Path.Combine(TestPaths.Root, "scripts", "build-mod.sh");
        }
        // To a file and not a pipe: a compiler server the build leaves running would keep a pipe open.
        start.Environment["SMB_LOG"] = log;
        // The test runner is an MSBuild child itself, and its settings are not meant for another build.
        foreach (string name in start.Environment.Keys.Where(static n => n.StartsWith("MSBUILD", StringComparison.OrdinalIgnoreCase)).ToArray())
            start.Environment.Remove(name);
        start.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        start.Environment.Remove("WASI_SDK_PATH");
        if (wasiSdk != null) start.Environment["WASI_SDK_PATH"] = wasiSdk;

        using Process build = Process.Start(start)!;
        bool finished = build.WaitForExit(TimeSpan.FromMinutes(15));
        if (!finished) build.Kill(entireProcessTree: true);
        string text = File.Exists(log) ? File.ReadAllText(log) : "";
        _output.WriteLine(text);
        Assert.True(finished, "the build script did not finish in 15 minutes\n" + text);
        Assert.True(build.ExitCode == 0, text);
    }

    private static (int ExitCode, string Output) Git(params string[] arguments)
    {
        var start = new ProcessStartInfo("git") { RedirectStandardOutput = true, WorkingDirectory = TestPaths.Root };
        foreach (string argument in arguments) start.ArgumentList.Add(argument);
        using Process git = Process.Start(start)!;
        string output = git.StandardOutput.ReadToEnd();
        git.WaitForExit();
        return (git.ExitCode, output.Trim());
    }

    // ---- the example config ----

    [Fact]
    public void TheExampleConfig_SetsWhatTheServerAndTheModRead()
    {
        var cvars = new CvarService();
        var config = new ConfigInterpreter(cvars, static _ => null);
        config.ExecuteScript(File.ReadAllText(Path.Combine(TestPaths.Root, "configs", "smbmod-server.cfg.example")));
        Assert.Equal(0, config.UnknownCommands);
        Assert.Empty(config.Diagnostics);

        var mod = new SmbQuakeMod();
        Assert.Equal(mod.Id, cvars.GetString("sv_mod_id"));
        Assert.Equal(mod.Version, cvars.GetString("sv_mod_version"));
        Assert.EndsWith("/SMBMod.Server.dll", cvars.GetString(ServerModManager.AssemblyCvar));
        Assert.EndsWith("/SMBMod.Client.wasm", cvars.GetString("sv_mod_module"));
        Assert.Equal([.. QuakePackNames, GameBoyPackName], cvars.GetString("sv_mod_packs").Split(';').Select(static p => Path.GetFileName(p)));
        Assert.Equal("net sound", cvars.GetString("sv_mod_capabilities"));
        Assert.Equal("0", cvars.GetString("sv_mod_required"));
        foreach (string name in new[] { "sv_mod_title", "sv_mod_description", "sv_mod_author" })
            Assert.NotEqual("", cvars.GetString(name));

        Assert.Equal("1", cvars.GetString("coop"));
        Assert.Equal("0", cvars.GetString("deathmatch"));
        Assert.Equal("1", cvars.GetString("g_quake_skill"));
        foreach (string name in new[] { "g_quake_physics", "g_quake_changelevel", "g_quake_map_commands", "g_quake_mode" })
            Assert.Contains(QuakeCvars.All, cvar => cvar.Name == name);
        Assert.Equal("1", cvars.GetString("g_quake_physics"));
        Assert.Equal("0", cvars.GetString("g_quake_map_commands"));
    }

    // ---- helpers ----

    private string PackGameBoyAssets()
    {
        string pack = Path.Combine(_dir, GameBoyPackName);
        ZipFile.CreateFromDirectory(Path.Combine(TestPaths.Root, "assets", "gameboy"), pack);
        return pack;
    }

    /// <summary>The downloaded Quake packs, or null when this computer does not have them all.</summary>
    private string[]? QuakePacks()
    {
        string folder = Environment.GetEnvironmentVariable("SMBMOD_PACKS_DIR") is { Length: > 0 } set
            ? set
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "XonData", "mods", "smbmod", "packs");
        string[] packs = [.. QuakePackNames.Select(name => Path.Combine(folder, name))];
        if (packs.All(File.Exists)) return packs;
        _output.WriteLine($"SKIPPED the Quake packs: not all of them are in {folder}");
        return null;
    }

    private static string? WasiSdk()
    {
        if (Environment.GetEnvironmentVariable("WASI_SDK_PATH") is { Length: > 0 } set) return set;
        string local = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "opt", "wasi-sdk-29.0");
        return Directory.Exists(local) ? local : null;
    }

    /// <summary>The two assemblies a server needs, alone in a folder as in dist/, so that nothing else can be missing.</summary>
    private string CopyServerMod()
    {
        string folder = Directory.CreateDirectory(Path.Combine(_dir, "mod")).FullName;
        foreach (string name in new[] { "SMBMod.Server.dll", "SMBMod.Shared.dll" })
            File.Copy(Path.Combine(AppContext.BaseDirectory, name), Path.Combine(folder, name));
        return Path.Combine(folder, "SMBMod.Server.dll");
    }
}
