using System.Diagnostics;
using System.IO.Compression;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.GameBoy;
using SMBMod.Tests.Core;
using SMBMod.Tests.Pico8;
using VortexArena.Modding;
using Xunit;

namespace SMBMod.Tests.Client;

public partial class SandboxTests
{
    [Theory]
    [InlineData("conformance")]
    [InlineData("elephant")]
    [InlineData("goat")]
    [InlineData("smb")]
    public void GameBoyRoundTripThroughServerAndWasm(string cart)
    {
        if (TestPaths.FolderOf(cart, output) is not { } folder) return;
        string pack = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pk3");
        try
        {
            ZipFile.CreateFromDirectory(Path.Combine(Root(), "assets", "gameboy"), pack);
            if (folder != TestPaths.Games)
            {
                using ZipArchive zip = ZipFile.Open(pack, ZipArchiveMode.Update);
                zip.CreateEntryFromFile(Path.Combine(folder, cart + ".p8"), $"data/p8/{cart}.p8");
            }
            using var scope = ModPackScope.Open([pack]);
            using var map = new QuakeTestMap(m => m.Entities[0].Fields["worldtype"] = "2", registerContent: true);
            Assert.Equal(QuakeWorldType.Base, map.Game.WorldType);
            var (holder, _, _) = map.Join();
            var (viewer, _, _) = map.Join("viewer");
            viewer.IsObserver = true;
            viewer.Spectatee = holder;
            map.Host.PeerIdProvider = p => p == holder ? 7 : 8;
            map.Transport.Peers.UnionWith([7, 8]);
            Assert.True(map.Mod.Arsenal.GameBoy!.Command(holder, "gameboy"));
            GameBoy.Of(holder).Cart = cart;
            map.Game.CenterPrint(holder, "Cartridge ready");
            map.Run(0.2f);
            if (!TryStart(out var host, out var sandbox, scope)) return;
            using (sandbox)
            {
                Assert.True(TryStart(out var watcher, out var spectator, scope));
                using var watcherSandbox = spectator;
                Assert.Equal(8, sandbox.Limits.FrameBudgetMs);
                int sent = 0, received = 0;
                void Pump()
                {
                    while (sent < host.Sent.Count) map.Transport.Receive(7, host.Sent[sent++]);
                    map.Run(Tick);
                    while (received < map.Transport.Sent.Count)
                    {
                        var message = map.Transport.Sent[received++];
                        if (message.Peer == 7) Send(sandbox, message.Event, message.Payload);
                        if (message.Peer == 8) Send(spectator, message.Event, message.Payload);
                    }
                    Frames(spectator, watcher);
                }
                Pump();
                Frames(sandbox, host);
                Assert.True(host.Drew("Cartridge ready"));
                Assert.Contains(map.Transport.Sent, m => m.Peer == 7 && m.Event == SmbNetEvents.HudSnapshot);
                Assert.False(GameBoy.Of(holder).Active);
                Press(sandbox, host, ModInputButtons.SecondaryFire);
                Pump();
                Assert.Contains(host.Sent, m => GameBoyProtocol.TryReadActive(m, out var status)
                    && status.Cart == cart && status.Mode == GameBoyMode.Playing);
                Assert.True(GameBoy.Of(holder).Active);
                double[] elapsed = new double[300];
                for (int i = 0; i < elapsed.Length; i++)
                {
                    Pump();
                    if (i == 120) host.Input.Buttons = (int)ModInputButtons.Action1;
                    if (i == 130) host.Input.Buttons = 0;
                    long start = Stopwatch.GetTimestamp();
                    Frames(sandbox, host);
                    elapsed[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                }
                Array.Sort(elapsed);
                output.WriteLine($"{cart} {elapsed.Length} frames mean {elapsed.Average():F3} p95 {elapsed[284]:F3} max {elapsed[^1]:F3} ms, {host.TextureUpdates} updates, {host.PcmSamples} samples peak {host.PcmPeak}");
                output.WriteLine(string.Join(", ", host.Logs));
                Assert.Contains("PICO-8 running " + cart, host.Logs);
                Assert.True(GameBoy.Of(holder).Active);
                Assert.Equal(cart, GameBoy.Of(holder).Cart);
                Assert.True(host.PcmSamples > 1000 && host.PcmPeak > 0);
                Assert.True(host.TextureUpdates > 20);
                var picture = Assert.Single(host.Textures).Value!;
                Assert.Equal(128 * 128 * 4, picture.Length);
                Assert.True(picture.Chunk(4).Select(p => BitConverter.ToUInt32(p)).Distinct().Count() > 3);
                var decoder = new GameBoyScreenDecoder();
                foreach (var packet in map.Transport.Sent.Where(m => m.Peer == 8 && m.Event == SmbNetEvents.GameBoyScreenDelta))
                {
                    Assert.True(GameBoyProtocol.TryReadScreenDelta(packet.Payload, out byte slot, out var chunk));
                    Assert.Equal((byte)holder.PlayerId, slot);
                    Assert.True(decoder.Apply(chunk));
                }
                Assert.True(decoder.InSync);
                Assert.True(decoder.Picture.ContainsAnyExcept((byte)0));
                Assert.True(watcher.Drew("WATCHING " + cart));
                byte[] expected = new byte[picture.Length];
                SMBMod.Pico8.P8Renderer.ToRgba(decoder.Picture, expected);
                Assert.Equal(expected, Assert.Single(watcher.Textures).Value);
                Press(sandbox, host, ModInputButtons.RadialMenu);
                Pump();
                Assert.False(GameBoy.Of(holder).Active);
                // Primary fire also travels through the normal player input channel.
                map.Run(0.5f);
                map.Inputs[holder].ButtonAttack1 = true;
                Press(sandbox, host, ModInputButtons.PrimaryFire);
                Pump();
                Assert.Contains(host.Sent, m => GameBoyProtocol.TryReadLaunchCart(m, out _, out string name) && name == cart);
                Assert.NotNull(GameBoy.Of(holder).LastShot);
                map.Run(0.04f);
                Assert.Single(QuakeProjectileManager.Live, p => p.ClassName == GameBoyWeapon.CartClass && p.Owner == holder);
                Stop(spectator, watcher);
                Stop(sandbox, host);
            }
        }
        finally { File.Delete(pack); }
    }
}
