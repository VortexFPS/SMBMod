using System.Globalization;
using System.Numerics;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Gametypes;

/// <summary>One note of a song: when it sounds, how high (100 is the instrument's own pitch) and how loud.</summary>
public readonly record struct SongNote(float Time, float Pitch, float Volume, int Track = 0);

/// <summary>
/// Reads songs. A typed song is words like <c>c</c>, <c>d+</c> (sharp), <c>e-1</c> (flat, an octave up), <c>&lt;g</c> (twice as
/// long) and <c>&gt;a</c> (half as long); <c>|: :|</c> repeats, <c>1|</c> and <c>2|</c> begin the first and second ending. A
/// song file is a MIDI file written out as text by the program midicsv.
/// </summary>
public static class SongReader
{
    internal const int MostNotes = 20000, FastestSpeed = 240, UsualSpeed = 60;

    /// <summary>Notes of a typed song, and how long it lasts.</summary>
    public static (List<SongNote> Notes, float Length) Typed(IReadOnlyList<string> words, float beatsPerMinute)
    {
        float speed = beatsPerMinute <= 0f ? UsualSpeed : MathF.Min(FastestSpeed, beatsPerMinute), time = 0f;
        List<SongNote> notes = [];
        // The first repeat sign stays marked after going back, so that the second pass runs through it.
        int repeatStart = 0, repeatEnd = -1;
        for (int i = 0, steps = 0; i < words.Count && steps < MostNotes; i++, steps++)
        {
            switch (words[i])
            {
                case "1|" or "|1":
                    if (i < repeatEnd) i = repeatEnd;
                    continue;
                case "2|" or "|2": continue;
                case "|:":
                    repeatStart = i;
                    continue;
                case ":|":
                    if (i == repeatEnd) continue;
                    repeatEnd = i;
                    i = repeatStart - 1;
                    continue;
            }
            (float? pitch, float factor) = Read(words[i]);
            if (pitch is { } p) notes.Add(new SongNote(time, p, 1f));
            time += 60f / (speed * factor);
        }
        return (notes, time);
    }

    /// <summary>The pitch of one word (none: a pause) and how much shorter it is than a beat.</summary>
    internal static (float? Pitch, float SpeedFactor) Read(string word)
    {
        int index = -1, octave = 0;
        float sharp = 0f, factor = 1f;
        foreach (char c in word)
        {
            switch (c)
            {
                case >= 'a' and <= 'g': index = (c - 'a' + 5) % 7; break;
                case '+': sharp += 0.5f; break;
                case '-': sharp -= 0.5f; break;
                case >= '0' and <= '9': octave = c == '0' ? -1 : c - '0'; break;
                case '<': factor /= 2f; break;
                case '>': factor *= 2f; break;
                case '.': factor *= 0.5f; break;
                case '*': factor *= 1.333f; break;
            }
        }
        if (index < 0) return (null, factor);
        // Between e and f, and between b and c, there is only half a step.
        sharp += index switch { 3 => -0.5f, 5 => 0.5f, 6 => 1f, _ => 0f };
        return ((100f + 12.5f * (int)MathF.Truncate(index + sharp) + 12.5f * Fraction(index + sharp)) * MathF.Pow(2f, octave), factor);

        static float Fraction(float value) => value - MathF.Truncate(value);
    }

    /// <summary>Notes of a song file; null when it is not one.</summary>
    public static (List<SongNote> Notes, float Length)? File(IEnumerable<string> lines, float lowestNote)
    {
        List<(int Tick, int Order, int Track, string Type, int A, int B)> events = [];
        int division = 0;
        foreach (string line in lines)
        {
            string[] cells = line.Split(',', StringSplitOptions.TrimEntries);
            if (cells.Length < 3 || !Number(cells[0], out int track) || !Number(cells[1], out int tick)) continue;
            switch (cells[2])
            {
                case "Header" when cells.Length >= 6: Number(cells[5], out division); break;
                case "Tempo" when cells.Length >= 4 && Number(cells[3], out int tempo): events.Add((tick, 0, track, "Tempo", tempo, 0)); break;
                case "Control_c" or "Note_on_c" when cells.Length >= 6 && Number(cells[4], out int a) && Number(cells[5], out int b):
                    events.Add((tick, cells[2] == "Note_on_c" ? 2 : 1, track, cells[2], a, b));
                    break;
            }
            if (events.Count > MostNotes * 4) break;
        }
        if (division <= 0) return null;
        List<SongNote> notes = [];
        Dictionary<int, int> volumes = [];
        double time = 0d, perTick = 0.5d / division;
        int now = 0;
        foreach (var e in events.OrderBy(static e => e.Tick).ThenBy(static e => e.Order))
        {
            time += (e.Tick - now) * perTick;
            now = e.Tick;
            if (e.Type == "Tempo") perTick = Math.Max(1, e.A) / 1e6d / division;
            else if (e.Type == "Control_c")
            {
                if (e.A == 7) volumes[e.Track] = Math.Clamp(e.B, 0, 127);
            }
            else if (e.B > 0 && PitchOf(e.A) is var pitch && pitch > lowestNote && notes.Count < MostNotes)
                notes.Add(new SongNote((float)time, pitch, volumes.GetValueOrDefault(e.Track) is > 0 and var v ? v / 127f : 1f, e.Track));
        }
        return (notes, (float)time);

        static bool Number(string text, out int value) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    /// <summary><c>noteToFreq</c>.</summary>
    internal static float PitchOf(int note) => MathF.Floor(100f / 32f * MathF.Pow(2f, (note - 9) / 12f));
}

/// <summary>Players play songs on the instrument they hold (common/music.qc). Whoever holds the wand conducts: everybody else plays along.</summary>
public sealed class SongPlayer(string? modDirectory)
{
    private const string NoInstrument = "You need to be holding an instrument to play music!";
    private const float Hearing = 1024f, FileCooldown = 1f;

    /// <summary><c>m_musicnote</c>: the instruments, and the weapons that are one as well.</summary>
    private static readonly Dictionary<QuakeWeaponId, string> Notes = new()
    {
        [QuakeWeaponId.Bagpipes] = "weapons/bagpipes_music.wav", [QuakeWeaponId.Banjo] = "weapons/banjo_music.wav", [QuakeWeaponId.Bongos] = "weapons/bongos_fire.wav",
        [QuakeWeaponId.Chimes] = "weapons/chimes_music.wav", [QuakeWeaponId.Doot] = "weapons/doot_music.wav", [QuakeWeaponId.Kazoo] = "weapons/kazoo_music.wav",
        [QuakeWeaponId.Mayo] = "weapons/mayo_music.wav", [QuakeWeaponId.Meowmere] = "weapons/meowmere_music.wav", [QuakeWeaponId.Mic] = "weapons/mic_music.wav",
        [QuakeWeaponId.Mushroom] = "weapons/mushroom_music.wav", [QuakeWeaponId.Ocarina] = "weapons/ocarina_music.wav",
        [QuakeWeaponId.Otamatone] = "weapons/otamatone_music.wav", [QuakeWeaponId.Pan] = "weapons/fryingpan_music.wav",
        [QuakeWeaponId.Pewpew] = "weapons/whistle_music.wav", [QuakeWeaponId.Piano] = "weapons/piano_music.wav",
        [QuakeWeaponId.Speaknspell] = "weapons/speaknspell_music.wav", [QuakeWeaponId.Star] = "kirby/star_music.wav", [QuakeWeaponId.Theaxe] = "weapons/theaxe_music.wav",
        [QuakeWeaponId.Tuba] = "weapons/tuba_music.wav", [QuakeWeaponId.Violin] = "weapons/violin_music.wav", [QuakeWeaponId.Wand] = "",
    };

    private sealed class Performance(string key, List<SongNote> notes, float length, float start)
    {
        public string Key { get; } = key;
        public List<SongNote> Notes { get; } = notes;
        public float Length { get; } = length;
        public float Start = start, NextModel;
        public int Next;
        public Performance Follow() => new(Key, Notes, Length, Start) { Next = Next };
    }

    private readonly Dictionary<Player, Performance> _playing = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<Player, (bool Loop, int Track, float NextFile)> _settings = new(ReferenceEqualityComparer.Instance);

    /// <summary>A player is heard playing one note.</summary>
    public event Action<Player, SongNote>? NotePlayed;

    public bool IsPlaying(Player player) => _playing.ContainsKey(player);

    private static bool HoldsInstrument(Player player) => Notes.ContainsKey(player.Smb().Selected);

    /// <summary>The command: <c>copy</c>, <c>stop</c>, <c>loop</c>, <c>track n</c>, <c>list</c>, <c>random</c>, the name of a song file, or a song.</summary>
    public string Command(Player player, IReadOnlyList<string> args)
    {
        // A song may come as one quoted word.
        string[] words = [.. args.SelectMany(static a => a.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Select(static a => a.ToLowerInvariant())];
        var settings = _settings.GetValueOrDefault(player);
        switch (words.FirstOrDefault())
        {
            case null or "copy": return Join(player) ?? "You play along.";
            case "stop":
                Stop(player);
                return "";
            case "loop":
                bool loop = words.Length > 1 ? words[1] is "1" or "on" or "true" or "yes" : !settings.Loop;
                _settings[player] = settings with { Loop = loop };
                return loop ? "Looping enabled" : "Looping disabled";
            case "track":
                _settings[player] = settings with { Track = words.Length > 1 && int.TryParse(words[1], out int track) ? track : 0 };
                return "";
            case "list":
                return Files() is { Count: > 0 } all ? "Songs: " + string.Join(", ", all) : "The server has no songs.";
            case "random":
                return Files() is { Count: > 0 } files ? files[Qc.RandomInt(files.Count)] is var chosen && PlayFile(player, chosen) is { } why ? why : "Playing." : "The server has no songs.";
        }
        if (words.Length == 1 && Files().Contains(words[0], StringComparer.OrdinalIgnoreCase)) return PlayFile(player, words[0]) ?? "Playing.";
        return Play(player, words) ?? "Playing.";
    }

    /// <summary>Plays a typed song, its speed first. Returns why not.</summary>
    public string? Play(Player player, IReadOnlyList<string> words)
    {
        if (!HoldsInstrument(player)) return NoInstrument;
        if (words.Count > SongReader.MostNotes) return "Song is too long!";
        bool hasSpeed = words.Count > 0 && float.TryParse(words[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float speed) && float.IsFinite(speed);
        float bpm = hasSpeed ? float.Parse(words[0], NumberStyles.Float, CultureInfo.InvariantCulture) : SongReader.UsualSpeed;
        string[] song = [.. words.Skip(hasSpeed ? 1 : 0)];
        (List<SongNote> notes, float length) = SongReader.Typed(song, bpm);
        if (notes.Count == 0) return "There are no notes in this song.";
        string key = string.Join(' ', song);
        // The same song nearby: fall in with the others.
        Performance? other = _playing.FirstOrDefault(p => p.Key != player && p.Value.Key == key && (p.Key.Origin - player.Origin).Length() < Hearing).Value;
        Begin(player, other?.Follow() ?? new Performance(key, notes, length, Qc.Time));
        return null;
    }

    /// <summary>Plays a song file of the server. Returns why not.</summary>
    public string? PlayFile(Player player, string name)
    {
        if (!HoldsInstrument(player)) return NoInstrument;
        var settings = _settings.GetValueOrDefault(player);
        if (Qc.Time < settings.NextFile) return "Hey you - no spamming!";
        _settings[player] = settings with { NextFile = Qc.Time + FileCooldown };
        // Only names from the folder's own listing: whatever else a player types never reaches the disk.
        if (Files().Find(f => f.Equals(name, StringComparison.OrdinalIgnoreCase)) is not { } file) return "File does not exist on the server, sorry!";
        try
        {
            if (SongReader.File(File.ReadLines(Path.Combine(Folder!, file + ".txt")), QuakeGametypesModule.LowestNote.Value) is not { Notes.Count: > 0 } song)
                return "Not a valid MIDI text!";
            List<SongNote> notes = settings.Track > 0 ? song.Notes.FindAll(n => n.Track == settings.Track) : song.Notes;
            Begin(player, new Performance(file, notes, song.Length, Qc.Time));
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return "File does not exist on the server, sorry!";
        }
    }

    private string? Folder => modDirectory is null ? null : Path.Combine(modDirectory, "midis");

    private List<string> Files()
    {
        if (Folder is not { } folder || !Directory.Exists(folder)) return [];
        return [.. Directory.EnumerateFiles(folder, "*.txt").Select(static f => Path.GetFileNameWithoutExtension(f)).Order(StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>Plays what somebody else plays, from where they are. Returns why not.</summary>
    public string? Join(Player player)
    {
        if (!HoldsInstrument(player)) return NoInstrument;
        if (_playing.FirstOrDefault(p => p.Key != player).Value is not { } other) return "Nobody plays a song.";
        _playing[player] = other.Follow();
        return null;
    }

    private void Begin(Player player, Performance song)
    {
        _playing[player] = song;
        if (player.Smb().Selected != QuakeWeaponId.Wand) return;
        foreach (Player other in PlayerRespawn.Living().ToArray())
            if (other != player && HoldsInstrument(other)) _playing[other] = song.Follow();
    }

    public void Stop(Entity player)
    {
        if (player is Player p) _playing.Remove(p);
    }

    /// <summary>The player left; their settings go too.</summary>
    internal void Forget(Entity player)
    {
        Stop(player);
        if (player is Player p) _settings.Remove(p);
    }

    public void Update()
    {
        foreach ((Player player, Performance song) in _playing.ToArray())
        {
            if (player.IsFreed || !Qc.IsAlive(player) || !HoldsInstrument(player))
            {
                _playing.Remove(player);
                continue;
            }
            while (song.Next < song.Notes.Count && Qc.Time >= song.Start + song.Notes[song.Next].Time) Sound(player, song, song.Notes[song.Next++]);
            if (Qc.Time < song.Start + song.Length || song.Next < song.Notes.Count) continue;
            if (_settings.GetValueOrDefault(player).Loop && song.Length > 0.1f)
            {
                song.Start = Qc.Time;
                song.Next = 0;
            }
            else _playing.Remove(player);
        }
    }

    private void Sound(Player player, Performance song, SongNote note)
    {
        QuakeWeaponId weapon = player.Smb().Selected;
        // Bongos have no pitch to speak of.
        float pitch = weapon == QuakeWeaponId.Bongos ? 1f / Math.Clamp(Qc.Random() * 2f, 0.8f, 1.3f) : note.Pitch / 100f;
        if (Notes[weapon] is { Length: > 0 } sample) Qc.Sound(player, SoundChannel.ShotsAuto, sample, note.Volume, pitch: pitch);
        NotePlayed?.Invoke(player, note);
        if (Qc.Time < song.NextModel) return;
        song.NextModel = Qc.Time + 0.1f;
        Entity e = Qc.Spawn("musicnote", player.Origin + QMath.Forward(Qc.ViewAngles(player)) * 45f);
        Api.Entities.SetModel(e, "progs/piano_musicnote_white.mdl");
        e.Solid = Solid.Not;
        e.MoveType = MoveType.Noclip;
        e.Angles = new Vector3(0f, player.Angles.Y, 0f);
        e.Velocity = new Vector3(0f, 0f, 200f);
        Qc.RemoveAfter(e, 0.6f);
    }

    public void Clear()
    {
        _playing.Clear();
        _settings.Clear();
    }
}
