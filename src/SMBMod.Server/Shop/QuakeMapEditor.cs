using System.Globalization;
using System.Numerics;
using System.Text;
using SMBMod.Server.Core;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;

namespace SMBMod.Server.Shop;

/// <summary>
/// The <c>editor</c> command (editor.qc): place, change and link map entities while walking through the map, and save them as an
/// entity file. The entities do nothing until a map is made with that file.
/// </summary>
public sealed class QuakeMapEditor(QuakeGame game, string? modDirectory)
{
    internal static readonly QuakeCvar Enabled = new("sv_quake_editor", "0", "Let every player use the editor command to place map entities");
    private const string Help = "Possible commands: spawn path remove info classname origin angles v_angle spawnflags count model target target2 target3 target4 targetname killtarget save list";
    private static readonly string[] Links = ["target", "target2", "target3", "target4", "killtarget"];
    private const int MaxEntities = 1024;

    /// <summary>An entity being edited: what will be in the file, and the marker that stands for it.</summary>
    internal sealed class Draft(int number, Entity marker)
    {
        public int Number { get; } = number;
        public Entity Marker { get; } = marker;
        public string ClassName = "";
        public Vector3 Origin, Angles;
        public int SpawnFlags, Count;
        /// <summary>model, targetname and the links, by key.</summary>
        public Dictionary<string, string> Texts { get; } = [];
    }

    private sealed class Path { public string Name = ""; public int Index; public Draft? Previous; }

    private readonly SortedDictionary<int, Draft> _drafts = [];
    private readonly Dictionary<Player, Path> _paths = [];
    private int _next = 1;
    private float _nextLinks;

    internal IReadOnlyDictionary<int, Draft> Drafts => _drafts;

    public string Run(Player player, IReadOnlyList<string> args)
    {
        string verb = args.Count > 0 ? args[0].ToLowerInvariant() : "", value = args.Count > 2 ? args[2] : "", first = args.Count > 1 ? args[1] : "";
        switch (verb)
        {
            case "spawn":
                if (first.Length == 0) return "You must provide a classname";
                return Create(first, player) is { } made ? $"Spawning {made.ClassName} ({made.Number}) at your current position and angles" : "Too many entities";
            case "path": return AddToPath(player, first);
            case "list":
                return "Listing all entities currently in the map:" + string.Concat(_drafts.Values.Select(static d => $"\n{d.Number}: {d.ClassName} at {Text(d.Origin)}"));
            case "save": return Save();
            case "": return Help;
        }
        if (verb is not ("info" or "remove" or "delete" or "classname" or "origin" or "pos" or "position" or "spawnflags" or "count" or "angle" or "angles"
            or "v_angle" or "model" or "targetname") && !Links.Contains(verb)) return Help;
        if (!int.TryParse(first, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number) || !_drafts.TryGetValue(number, out Draft? draft)) return "Invalid entity";
        switch (verb)
        {
            case "info":
                return $"Entity {draft.ClassName} is at {Text(draft.Origin)} with target {draft.Texts.GetValueOrDefault("target")} and targetname {draft.Texts.GetValueOrDefault("targetname")}";
            case "remove" or "delete":
                _drafts.Remove(number);
                Qc.Remove(draft.Marker);
                return $"Deleting {draft.ClassName}";
            case "classname":
                if (value.Length == 0) return "Invalid classname";
                draft.ClassName = value;
                return $"Classname updated to {value}";
            case "origin" or "pos" or "position":
                draft.Origin = player.Origin;
                Api.Entities.SetOrigin(draft.Marker, player.Origin);
                return $"Position of {draft.ClassName} updated to your current location";
            case "spawnflags":
                int flags = Number(value is "add" or "remove" ? args.Count > 3 ? args[3] : "" : value);
                draft.SpawnFlags = value switch { "add" => draft.SpawnFlags | flags, "remove" => draft.SpawnFlags & ~flags, _ => flags };
                return $"Spawn flags of {draft.ClassName} set to {draft.SpawnFlags}";
            case "count":
                draft.Count = Number(value);
                return $"Count field of {draft.ClassName} set to {draft.Count}";
            case "angle" or "angles":
                draft.Marker.Angles = draft.Angles = new Vector3(0f, player.ViewAngles.Y, 0f);
                return $"Angles of {draft.ClassName} updated to your current yaw angle";
            case "v_angle":
                draft.Marker.Angles = draft.Angles = player.ViewAngles;
                return $"Angles of {draft.ClassName} updated to your current view angle";
            case "model" when value.Length == 0:
                return "Invalid model";
            default:
                draft.Texts[verb] = value;
                return verb == "model" ? $"Model updated to {value}" : $"Entity {draft.ClassName} {verb} set to {value}";
        }
    }

    private Draft? Create(string className, Player player)
    {
        if (_drafts.Count >= MaxEntities) return null;
        Entity marker = Qc.Spawn("quake_editor", player.Origin);
        marker.Solid = Solid.Not;
        marker.MoveType = MoveType.None;
        Draft draft = new(_next++, marker) { ClassName = className, Origin = player.Origin, Angles = new Vector3(0f, player.ViewAngles.Y, 0f) };
        marker.Angles = draft.Angles;
        _drafts.Add(draft.Number, draft);
        return draft;
    }

    private string AddToPath(Player player, string name)
    {
        if (!_paths.TryGetValue(player, out Path? path))
        {
            if (name.Length == 0) return "You must provide a name for the path targets";
            if (name == "end") return "You didn't have an active path network";
            _paths[player] = path = new Path { Name = name };
        }
        else if (name == "end")
        {
            _paths.Remove(player);
            return "Finished path";
        }
        if (Create("path_corner", player) is not { } corner) return "Too many entities";
        string target = path.Name + ++path.Index;
        corner.Texts["targetname"] = target;
        if (path.Previous is { } previous) previous.Texts["target"] = target;
        path.Previous = corner;
        return $"Spawning a path_corner ({corner.Number}) at your current position and angles with targetname {target}";
    }

    private string Save()
    {
        if (modDirectory is null || game.MapName.Length == 0) return "The mod has no folder to save to";
        string directory = System.IO.Path.Combine(modDirectory, "maps"), file = System.IO.Path.GetFileName(game.MapName) + ".ent";
        try
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(System.IO.Path.Combine(directory, file), Export());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return $"The file could not be written: {e.Message}";
        }
        return $"File saved to maps/{file} in the mod's folder, overwriting any existing data!";
    }

    internal string Export()
    {
        StringBuilder text = new();
        foreach (Draft d in _drafts.Values)
        {
            text.Append("{\n");
            Field("classname", d.ClassName);
            Field("origin", Text(d.Origin));
            Field("angles", Text(d.Angles));
            if (d.SpawnFlags != 0) Field("spawnflags", d.SpawnFlags.ToString(CultureInfo.InvariantCulture));
            foreach ((string key, string value) in d.Texts)
                if (value.Length != 0) Field(key, value);
            if (d.Count != 0) Field("count", d.Count.ToString(CultureInfo.InvariantCulture));
            text.Append("}\n");
        }
        return text.ToString();

        // A quote or line break in a value would end it early.
        void Field(string key, string value) => text.Append('"').Append(key).Append("\" \"")
            .Append(string.Concat(value.Where(static c => c != '"' && c != '\\' && !char.IsControl(c)))).Append("\"\n");
    }

    /// <summary>Shows which entity sets off which.</summary>
    public void Tick()
    {
        if (_drafts.Count == 0 || Qc.Time < _nextLinks) return;
        _nextLinks = Qc.Time + 1.5f;
        foreach (Draft from in _drafts.Values)
            foreach (string link in Links)
                if (from.Texts.TryGetValue(link, out string? name) && name.Length != 0)
                    foreach (Draft to in _drafts.Values)
                        if (to != from && to.Texts.GetValueOrDefault("targetname") == name)
                            game.Beam(link == "killtarget" ? SmbParticleKind.Lightning : SmbParticleKind.Beam, from.Origin, to.Origin);
    }

    public void Forget(Player player) => _paths.Remove(player);

    public void Clear()
    {
        foreach (Draft draft in _drafts.Values) Qc.Remove(draft.Marker);
        _drafts.Clear();
        _paths.Clear();
        _next = 1;
        _nextLinks = 0f;
    }

    private static int Number(string text) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : 0;

    private static string Text(Vector3 v) => FormattableString.Invariant($"{v.X:0.###} {v.Y:0.###} {v.Z:0.###}");
}
