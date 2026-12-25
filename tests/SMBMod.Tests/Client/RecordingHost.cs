using System.Runtime.InteropServices;
using System.Text;
using VortexArena.Modding;

namespace SMBMod.Tests.Client;

/// <summary>One drawing command as the client received it. Unused numbers are 0.</summary>
public readonly record struct DrawCall(string Op, int Id, float A, float B, float C, float D, float Size, uint Rgba, string Text);

/// <summary>
/// The client's side of the sandbox, without a client: a world set by the test, the repository's Game Boy pack as
/// the mod's data, and a record of everything the mod asked for.
/// </summary>
public sealed class RecordingHost(string assets, ModPackScope? scope = null) : IModHost
{
    public readonly List<string> Logs = new();
    public readonly List<DrawCall> Draws = new();
    public readonly List<byte[]> Sent = new();
    public readonly Dictionary<int, byte[]?> Textures = new();
    public readonly List<ModEntityState> Entities = new();
    public readonly List<string> Sounds = new();
    private readonly List<string> _assets = new();
    private int _nextTexture = 1;

    public ModScreenState Screen = new() { Width = 1280, Height = 720, VirtualWidth = 1067, VirtualHeight = 600 };
    public ModLocalPlayerState Player = new() { Health = 100, Armor = 50, EntityIndex = 1 };
    public ModInputState Input;
    public ModHudExtraState Extra = new() { AliveState = 1 };
    public bool Connected = true, ServerListens = true;
    /// <summary>The console or chat has the keyboard, or the window is not in front: nothing is captured for now.</summary>
    public bool InputElsewhere;
    public int Capture, BoundTexture, TextureUpdates, PcmSamples, PcmPeak;
    public double Clock = 10.0;

    public bool Drew(string text) => Draws.Any(d => d.Op == "text" && d.Text.Contains(text, StringComparison.Ordinal));

    public void Log(ModLogLevel level, string message) => Logs.Add(message);
    public int EntityCount => Entities.Count;
    public double Time => Clock;

    public int ReadState(ModStateKind kind, int index, Span<byte> destination)
    {
        switch (kind)
        {
            case ModStateKind.Screen: return Copy(Screen, destination);
            case ModStateKind.LocalPlayer: return Connected ? Copy(Player, destination) : -1;
            case ModStateKind.Entity: return index >= 0 && index < Entities.Count ? Copy(Entities[index], destination) : -1;
            case ModStateKind.Match: return Connected ? Copy(new ModMatchState { Time = 75f, PlayerCount = 2 }, destination) : -1;
            case ModStateKind.Input: return Copy(Input with { CaptureFlags = InputElsewhere ? 0 : Capture }, destination);
            case ModStateKind.HudExtra: return Connected ? Copy(Extra, destination) : -1;
            default: return -1;
        }
    }

    private static int Copy<T>(T record, Span<byte> destination) where T : unmanaged
    {
        ReadOnlySpan<byte> bytes = MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref record, 1));
        int count = Math.Min(bytes.Length, destination.Length);
        bytes[..count].CopyTo(destination);
        return count;
    }

    public bool TryGetCvar(string name, out string value) { value = name == "fov" ? "100" : ""; return name == "fov"; }

    public int ResolveAsset(ModAssetKind kind, string path)
    {
        string file = Path.Combine(assets, path);
        if (!File.Exists(file) && !File.Exists(file + ".png")) return 0;
        _assets.Add(path);
        return _assets.Count;
    }

    public float MeasureText(int fontId, float size, string text) => text.Length * size * 0.52f;
    public bool SendToServer(ReadOnlySpan<byte> payload) { if (ServerListens) Sent.Add(payload.ToArray()); return ServerListens; }

    public int CreateDynamicTexture(int width, int height) { Textures[_nextTexture] = null; return _nextTexture++; }
    public bool UpdateDynamicTexture(int texId, ReadOnlySpan<byte> rgba8)
    {
        if (!Textures.ContainsKey(texId) || rgba8.Length != 128 * 128 * 4) return false;
        Textures[texId] = rgba8.ToArray();
        TextureUpdates++;
        return true;
    }
    public void DestroyDynamicTexture(int texId) => Textures.Remove(texId);
    public void BindViewmodelScreenTexture(int texId, int surfaceSlot) => BoundTexture = texId;

    public int DataReads;
    public int ReadModData(string path, Span<byte> destination)
    {
        DataReads++;
        if (scope != null) return scope.TryReadInto(path, destination, out int length) ? length : -1;
        string file = Path.Combine(assets, path);
        if (!File.Exists(file)) return -1;
        byte[] bytes = File.ReadAllBytes(file);
        bytes.AsSpan(0, Math.Min(bytes.Length, destination.Length)).CopyTo(destination);
        return bytes.Length;
    }

    public int ListModData(string prefix, Span<byte> destination)
    {
        if (scope != null) return ModPackScope.CopyListing(scope.ListFiles(prefix), destination);
        IEnumerable<string> files = Directory.EnumerateFiles(assets, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(assets, f).Replace('\\', '/')).Where(f => f.StartsWith(prefix, StringComparison.Ordinal));
        byte[] bytes = Encoding.UTF8.GetBytes(string.Join('\n', files));
        bytes.AsSpan(0, Math.Min(bytes.Length, destination.Length)).CopyTo(destination);
        return bytes.Length;
    }

    public void SetInputCapture(int flags) => Capture = flags;
    public bool PushAudioPcm(int channel, int sampleRate, ReadOnlySpan<byte> pcm16)
    {
        foreach (short sample in MemoryMarshal.Cast<byte, short>(pcm16)) PcmPeak = Math.Max(PcmPeak, Math.Abs((int)sample));
        PcmSamples += pcm16.Length / 2;
        return true;
    }

    public void DrawRect(float x, float y, float w, float h, uint rgba) => Draws.Add(new("rect", 0, x, y, w, h, 0, rgba, ""));
    public void DrawPic(int id, float x, float y, float w, float h, uint rgba) => Draws.Add(new("pic", id, x, y, w, h, 0, rgba, ""));
    public void DrawText(int font, float x, float y, float size, uint rgba, ReadOnlySpan<byte> utf8) => Draws.Add(new("text", font, x, y, 0, 0, size, rgba, Encoding.UTF8.GetString(utf8)));
    public void SetClip(float x, float y, float w, float h) => Draws.Add(new("clip", 0, x, y, w, h, 0, 0, ""));
    public void ResetClip() { }
    public void PlaySound(int id, int channel, float volume, float pitch) => Sounds.Add(_assets[id - 1]);
    public void DrawDynamicTex(int id, float x, float y, float w, float h, uint rgba) => Draws.Add(new("tex", id, x, y, w, h, 0, rgba, ""));
    public void DrawSubPic(int id, float x, float y, float w, float h, float u0, float v0, float u1, float v1, uint rgba) => Draws.Add(new("pic", id, x, y, w, h, 0, rgba, ""));
    public void DrawLine(float x0, float y0, float x1, float y1, float thickness, uint rgba) => Draws.Add(new("line", 0, x0, y0, x1, y1, thickness, rgba, ""));
}
