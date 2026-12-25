using System.Text;

namespace SMBMod.Pico8;

/// <summary>A group of cartridges in the Game Boy's menu.</summary>
internal enum GameBoyGroup : byte { Favorites, Recent, All, Root, Letters, Folder }

internal readonly record struct GameBoyCategory(GameBoyGroup Group, string Name, int Count, int Letter = 0);

/// <summary>
/// The cartridges as the Game Boy's menu groups them, with the player's favourites and the last ones played.
/// Cartridges are named by their path without extension.
/// </summary>
internal sealed class GameBoyCatalog(P8CartLibrary library, IP8Storage storage)
{
    private const int MaxRecent = 10, GroupByLetterFrom = 16;
    private const string StorageKey = "library", Header = "p8lib 1";
    private static readonly string[] s_letters = ["0-9 / #", "A - F", "G - M", "N - S", "T - Z"];

    private readonly List<string> _favorites = [], _recent = [];
    private readonly List<GameBoyCategory> _categories = [];
    private string[] _names = [];
    private bool _loaded;

    public IReadOnlyList<string> Names => _names;
    public IReadOnlyList<GameBoyCategory> Categories => _categories;
    public bool HasFolders { get; private set; }

    /// <summary>True when the menu lists categories only; false when the cartridges follow them directly.</summary>
    public bool IsGrouped { get; private set; }

    public static string NameOf(string path) => P8Cart.StripExtension(path);

    /// <summary>Reads the list of cartridges again.</summary>
    public void Refresh()
    {
        library.Refresh();
        IReadOnlyList<string> paths = library.Paths;
        _names = new string[paths.Count];
        for (int i = 0; i < _names.Length; i++) _names[i] = NameOf(paths[i]);
        if (!_loaded) Read();
        Group();
    }

    /// <summary>The library path of a cartridge, or null.</summary>
    public string? PathOf(string name) => IndexOf(name) is >= 0 and var i ? library.Paths[i] : library.Find(name);

    public int IndexOf(string name)
    {
        for (int i = 0; i < _names.Length; i++) if (Same(_names[i], name)) return i;
        return -1;
    }

    public bool IsFavorite(string name) => Contains(_favorites, name);

    public void ToggleFavorite(string name)
    {
        if (_favorites.RemoveAll(other => Same(other, name)) == 0) _favorites.Add(name);
        Write();
        Group();
    }

    public void NotePlayed(string name)
    {
        if (_recent.Count > 0 && Same(_recent[0], name)) return;
        _recent.RemoveAll(other => Same(other, name));
        _recent.Insert(0, name);
        if (_recent.Count > MaxRecent) _recent.RemoveRange(MaxRecent, _recent.Count - MaxRecent);
        Write();
        Group();
    }

    /// <summary>Lists the cartridges of a category.</summary>
    public void Fill(in GameBoyCategory category, List<string> view)
    {
        view.Clear();
        if (category.Group == GameBoyGroup.Recent)
        {
            foreach (string name in _recent) if (IndexOf(name) is >= 0 and var i) view.Add(_names[i]);
            return;
        }
        foreach (string name in _names) if (Belongs(name, category)) view.Add(name);
    }

    public bool Belongs(string name, in GameBoyCategory category) => category.Group switch
    {
        GameBoyGroup.Favorites => IsFavorite(name),
        GameBoyGroup.Recent => Contains(_recent, name),
        GameBoyGroup.All => true,
        GameBoyGroup.Root => P8Cart.FolderOf(name).Length == 0,
        GameBoyGroup.Letters => LetterGroup(name) == category.Letter,
        _ => Same(P8Cart.FolderOf(name), category.Name),
    };

    private static bool Same(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);

    private static bool Contains(List<string> list, string name)
    {
        foreach (string other in list) if (Same(other, name)) return true;
        return false;
    }

    private static int LetterGroup(string name) => name.EndsWith('/') || name.Length == 0 ? 0 : char.ToLowerInvariant(name[name.LastIndexOf('/') + 1]) switch
    {
        >= 'a' and <= 'f' => 1,
        >= 'g' and <= 'm' => 2,
        >= 'n' and <= 's' => 3,
        >= 't' and <= 'z' => 4,
        _ => 0,
    };

    private void Group()
    {
        _categories.Clear();
        int favorites = 0, recent = 0, root = 0;
        Span<int> letters = stackalloc int[s_letters.Length];
        letters.Clear();
        var folders = new SortedDictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (string name in _names)
        {
            if (IsFavorite(name)) favorites++;
            if (Contains(_recent, name)) recent++;
            letters[LetterGroup(name)]++;
            string folder = P8Cart.FolderOf(name);
            if (folder.Length == 0) root++;
            else folders[folder] = folders.GetValueOrDefault(folder) + 1;
        }
        HasFolders = folders.Count > 0;
        IsGrouped = HasFolders || _names.Length >= GroupByLetterFrom;
        if (favorites > 0) _categories.Add(new GameBoyCategory(GameBoyGroup.Favorites, "FAVORITES", favorites));
        if (recent > 0) _categories.Add(new GameBoyCategory(GameBoyGroup.Recent, "RECENT", recent));
        if (!IsGrouped) return;
        _categories.Add(new GameBoyCategory(GameBoyGroup.All, "ALL GAMES", _names.Length));
        if (HasFolders)
        {
            if (root > 0) _categories.Add(new GameBoyCategory(GameBoyGroup.Root, "GENERAL", root));
            foreach ((string folder, int count) in folders) _categories.Add(new GameBoyCategory(GameBoyGroup.Folder, folder, count));
            return;
        }
        for (int i = 0; i < letters.Length; i++)
            if (letters[i] > 0) _categories.Add(new GameBoyCategory(GameBoyGroup.Letters, s_letters[i], letters[i], i));
    }

    // ---- saved lists: a header line, then "F name" for favourites and "R name" for the last ones played

    private void Read()
    {
        _loaded = true;
        if (storage.Load(StorageKey) is not { } data) return;
        string[] lines = Encoding.UTF8.GetString(data).Split('\n');
        if (lines[0].TrimEnd('\r') != Header) return;
        foreach (string raw in lines)
        {
            string line = raw.TrimEnd('\r');
            if (line.Length < 3 || line[1] != ' ') continue;
            string name = line[2..];
            if (!P8CartParser.IsSafeRelativePath(name)) continue;
            if (line[0] == 'F' && !Contains(_favorites, name)) _favorites.Add(name);
            else if (line[0] == 'R' && _recent.Count < MaxRecent && !Contains(_recent, name)) _recent.Add(name);
        }
    }

    private void Write()
    {
        var text = new StringBuilder(Header).Append('\n');
        foreach (string name in _favorites) text.Append("F ").Append(name).Append('\n');
        foreach (string name in _recent) text.Append("R ").Append(name).Append('\n');
        storage.Save(StorageKey, Encoding.UTF8.GetBytes(text.ToString()));
    }
}
