using System.Globalization;
using VortexArena.Common.Framework;

namespace SMBMod.Server.Core;

/// <summary>The best run on a map: how long it took, who ran it, and the time at each checkpoint on the way.</summary>
public sealed record QuakeRunRecord(float Time, string Name, IReadOnlyList<float> Splits);

/// <summary>What the clock says at a checkpoint or at the finish.</summary>
/// <param name="Index">Number of the checkpoint, counted from 1 in the order it was reached.</param>
/// <param name="Time">Seconds since the start.</param>
/// <param name="Difference">Seconds behind the record at the same checkpoint (negative when ahead), or null without one.</param>
public readonly record struct QuakeSplit(int Index, float Time, float? Difference);

/// <summary>One player's stopwatch for a run from the start line past the checkpoints to the finish.</summary>
public sealed class QuakeRunTimer
{
    private readonly List<float> _splits = [];
    private readonly HashSet<Entity> _passed = new(ReferenceEqualityComparer.Instance);
    private float _start;

    public bool Running { get; private set; }

    public IReadOnlyList<float> Splits => _splits;

    public float Elapsed(float now) => Running ? MathF.Max(0f, now - _start) : 0f;

    public void Start(float now)
    {
        Stop();
        Running = true;
        _start = now;
    }

    public void Stop()
    {
        Running = false;
        _splits.Clear();
        _passed.Clear();
    }

    /// <summary>Notes a checkpoint; null when the clock is not running or the checkpoint was passed before.</summary>
    public QuakeSplit? Pass(Entity checkpoint, float now, QuakeRunRecord? record)
    {
        if (!Running || !_passed.Add(checkpoint))
            return null;

        float time = Elapsed(now);
        float? difference = record is not null && _splits.Count < record.Splits.Count ? time - record.Splits[_splits.Count] : null;
        _splits.Add(time);
        return new QuakeSplit(_splits.Count, time, difference);
    }

    /// <summary>Stops the clock at the finish and returns the run, or null when no run was under way.</summary>
    public QuakeRunRecord? Finish(float now, string name)
    {
        if (!Running)
            return null;
        var run = new QuakeRunRecord(Elapsed(now), name, _splits.ToArray());
        Stop();
        return run;
    }

    public static string Format(float seconds)
    {
        int hundredths = (int)MathF.Round(MathF.Abs(seconds) * 100f);
        return string.Create(CultureInfo.InvariantCulture, $"{hundredths / 6000}:{hundredths / 100 % 60:00}.{hundredths % 100:00}");
    }

    public static string FormatDifference(float seconds) => (seconds < 0f ? "-" : "+") + Format(seconds);
}

/// <summary>The best run of every map and mode, kept in a text file next to the mod.</summary>
public sealed class QuakeRunRecords
{
    private readonly Dictionary<string, QuakeRunRecord> _records = new(StringComparer.OrdinalIgnoreCase);

    public string? Path { get; private set; }

    public QuakeRunRecord? Get(string mode, string map) => _records.GetValueOrDefault(Key(mode, map));

    /// <summary>Stores <paramref name="run"/> when it beats the record, and says whether it did.</summary>
    public bool Submit(string mode, string map, QuakeRunRecord run)
    {
        if (run.Time <= 0f || (Get(mode, map) is { } record && record.Time <= run.Time))
            return false;
        _records[Key(mode, map)] = run;
        Save();
        return true;
    }

    /// <summary>Reads the records of <paramref name="path"/> and writes new ones there from now on.</summary>
    public void Open(string path)
    {
        Path = path;
        _records.Clear();
        if (!File.Exists(path))
            return;

        foreach (string line in File.ReadLines(path))
        {
            string[] parts = line.Split('\t');
            if (parts.Length < 4 || !TryParse(parts[2], out float time))
                continue;
            var splits = new List<float>();
            foreach (string text in parts[3].Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (TryParse(text, out float split))
                    splits.Add(split);
            }
            _records[Key(parts[0], parts[1])] = new QuakeRunRecord(time, parts.Length > 4 ? parts[4] : "", splits);
        }
    }

    private void Save()
    {
        if (Path is null)
            return;
        IEnumerable<string> lines = _records.OrderBy(static pair => pair.Key, StringComparer.Ordinal).Select(static pair =>
            string.Join('\t', pair.Key, Text(pair.Value.Time), string.Join(' ', pair.Value.Splits.Select(Text)),
                pair.Value.Name.Replace('\t', ' ').ReplaceLineEndings(" ")));
        try
        {
            File.WriteAllLines(Path, lines);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // A read-only installation keeps its records until the map ends.
            Path = null;
        }
    }

    private static string Key(string mode, string map) => $"{mode}\t{map}";

    private static string Text(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    private static bool TryParse(string text, out float value)
        => float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
}
