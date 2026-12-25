using System.Globalization;
using System.Numerics;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Modding;

namespace SMBMod.Server.Gametypes;

/// <summary>Tells every client how the wave is going (<see cref="SmbNetEvents.HordeWaveState"/>): when something changes, and once a second.</summary>
public sealed class WaveBroadcast(IServerModContext context)
{
    private readonly byte[] _buffer = new byte[512];
    private byte[] _last = [];
    private float _nextAt;

    public HordeWaveMessage Message { get; } = new();

    public void Boss(Entity? boss, string name)
    {
        bool shown = boss is not null && WaveSpawner.IsAlive(boss);
        Message.BossHealth = shown ? boss!.Health : 0f;
        Message.BossHealthMax = shown ? boss!.MaxHealth : 0f;
        Message.BossName.Set(shown ? name : "");
        Message.BossDescription.Set("");
    }

    public void Send(bool force = false)
    {
        // The clock runs on the client, so it does not count as a change.
        float left = Message.PhaseTimeLeft;
        Message.PhaseTimeLeft = 0f;
        byte[] state = Pack();
        Message.PhaseTimeLeft = left;
        if (!force && Qc.Time < _nextAt && state.AsSpan().SequenceEqual(_last)) return;
        _last = state;
        _nextAt = Qc.Time + 1f;
        context.Channel.BroadcastToClients(SmbNetEvents.HordeWaveState, Pack());
    }

    private byte[] Pack()
    {
        PacketWriter w = new(_buffer);
        Message.Write(ref w);
        return w.Written.ToArray();
    }
}

/// <summary>The best result of each map and difficulty, kept in a text file next to the mod.</summary>
public sealed class WaveRecords
{
    private readonly Dictionary<string, (float Value, string Name)> _best = new(StringComparer.OrdinalIgnoreCase);
    private string? _path;

    public void Open(string? directory)
    {
        if (directory is null) return;
        _path = Path.Combine(directory, "smb-quake-wave-records.txt");
        if (!File.Exists(_path)) return;
        foreach (string line in File.ReadLines(_path))
        {
            string[] parts = line.Split('\t');
            if (parts.Length == 3 && float.TryParse(parts[1], CultureInfo.InvariantCulture, out float value)) _best[parts[0]] = (value, parts[2]);
        }
    }

    public (float Value, string Name)? Best(string key) => _best.TryGetValue(key, out (float, string) found) ? found : null;

    /// <summary>True when this beats the record.</summary>
    public bool Submit(string key, float value, string name, bool lowerIsBetter = false)
    {
        if (_best.TryGetValue(key, out (float Value, string Name) old) && (lowerIsBetter ? value >= old.Value : value <= old.Value)) return false;
        _best[key] = (value, new string([.. name.Where(static c => !char.IsControl(c))]));
        if (_path is not null)
            File.WriteAllLines(_path, _best.Select(static p => string.Create(CultureInfo.InvariantCulture, $"{p.Key}\t{p.Value.Value}\t{p.Value.Name}")));
        return true;
    }
}

/// <summary>Small helpers the wave modes share.</summary>
internal static class Waves
{
    /// <summary>One of several values, each as likely as its weight says.</summary>
    public static T Weighted<T>(IReadOnlyList<(T Value, float Weight)> choices)
    {
        float left = Qc.Random() * choices.Sum(static c => c.Weight);
        foreach ((T value, float weight) in choices)
        {
            left -= weight;
            if (left < 0f) return value;
        }
        return choices[^1].Value;
    }

    /// <summary>Whether two boxes touch.</summary>
    public static bool Overlaps(Vector3 aMin, Vector3 aMax, Vector3 bMin, Vector3 bMax)
        => aMin.X <= bMax.X && aMax.X >= bMin.X && aMin.Y <= bMax.Y && aMax.Y >= bMin.Y && aMin.Z <= bMax.Z && aMax.Z >= bMin.Z;
}
