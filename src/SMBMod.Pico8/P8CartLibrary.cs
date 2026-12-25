namespace SMBMod.Pico8;

/// <summary>The cartridges a player has, and the rules by which load() finds one of them.</summary>
public sealed class P8CartLibrary(IP8CartSource source)
{
    private string[] _paths = [];

    /// <summary>Cartridge paths in alphabetical order.</summary>
    public IReadOnlyList<string> Paths => _paths;

    public IP8CartSource Source => source;

    /// <summary>Reads the list of cartridges again.</summary>
    public void Refresh()
    {
        var paths = new List<string>();
        foreach (string path in source.ListCarts()) if (P8Cart.IsCartPath(path)) paths.Add(path);
        paths.Sort(StringComparer.OrdinalIgnoreCase);
        _paths = [.. paths];
    }

    /// <summary>
    /// Resolves a name given to load(), reload() or cstore(). A cartridge beside the running one goes first, then
    /// a name that is unique in the whole library. BBS names like "#game-3" also match other revisions.
    /// </summary>
    public string? Find(string name, string currentPath = "")
    {
        name = name.Trim();
        if (name.StartsWith('#')) name = name[1..];
        name = P8Cart.StripExtension(name);
        if (!P8CartParser.IsSafeRelativePath(name)) return null;
        string folder = P8Cart.FolderOf(currentPath);
        return FindName(name, folder) ?? FindRevision(name, folder);
    }

    private string? FindName(string name, string folder)
    {
        if (folder.Length > 0 && FindPath(folder + "/" + name) is { } beside) return beside;
        if (FindPath(name) is { } exact) return exact;
        if (name.Contains('/')) return null;
        string? found = null;
        foreach (string path in _paths)
        {
            if (!P8Cart.BaseName(path).Equals(name, StringComparison.OrdinalIgnoreCase)) continue;
            if (found != null) return null;
            found = path;
        }
        return found;
    }

    private string? FindPath(string name)
    {
        foreach (string path in _paths)
            if (path.Length > name.Length && path.StartsWith(name, StringComparison.OrdinalIgnoreCase)
                && P8Cart.StripExtension(path).Length == name.Length) return path;
        return null;
    }

    /// <summary>"game" finds the newest "game-N", and "game-N" falls back to "game".</summary>
    private string? FindRevision(string name, string folder)
    {
        string? best = null;
        int newest = -1;
        bool bestIsBeside = false;
        foreach (string path in _paths)
        {
            if (!SplitRevision(P8Cart.BaseName(path), out string title, out int revision)) continue;
            if (!title.Equals(name, StringComparison.OrdinalIgnoreCase)) continue;
            bool beside = P8Cart.FolderOf(path).Equals(folder, StringComparison.OrdinalIgnoreCase);
            if (best != null && (bestIsBeside && !beside || bestIsBeside == beside && revision <= newest)) continue;
            (best, newest, bestIsBeside) = (path, revision, beside);
        }
        if (best != null) return best;
        return SplitRevision(name, out string plain, out _) ? FindName(plain, folder) : null;
    }

    private static bool SplitRevision(string name, out string title, out int revision)
    {
        int dash = name.LastIndexOf('-');
        revision = 0;
        title = dash > 0 ? name[..dash] : name;
        return dash > 0 && int.TryParse(name.AsSpan(dash + 1), System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture, out revision);
    }
}
