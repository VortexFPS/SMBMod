namespace SMBMod.Pico8;

internal enum GameBoyMenuCommand : byte
{
    None,
    /// <summary>The cursor moved or a setting in the menu changed.</summary>
    Moved,
    Resume,
    Lower,
    Restart,
    ToggleSound,
    ToggleCorner,
    /// <summary>Back to the cartridge that loaded this one.</summary>
    GoBack,
    /// <summary>A menuitem() of the cartridge, see <see cref="GameBoyMenu.ChosenItem"/>.</summary>
    CartItem,
    /// <summary>Insert the cartridge <see cref="GameBoyMenu.ChosenCart"/>.</summary>
    Launch,
}

/// <summary>What was pressed since the last update.</summary>
internal readonly record struct GameBoyMenuInput(bool Up, bool Down, bool HoldsUp, bool HoldsDown, bool Left, bool Right, bool Confirm, bool Back, bool Favorite);

/// <summary>
/// The Game Boy's menu on its own screen: actions, the running cartridge's menu items, and the cartridges.
/// Large collections are shown as categories that open into a list of their own.
/// </summary>
internal sealed class GameBoyMenu(GameBoyCatalog catalog, P8Console console)
{
    /// <summary>O, X and pause: the buttons a menu item is told about when it is chosen.</summary>
    public const int ConfirmMask = P8Input.O | P8Input.X | P8Input.Pause;
    private const int CategoryRows = 9, NameLength = 24;
    private const float RepeatDelay = 0.28f, RepeatInterval = 0.11f;

    private readonly int[] _items = new int[8];
    private readonly List<string> _view = [];
    private int _itemCount;
    private int _selected, _scroll;
    private int _category = -1, _categorySelected, _categoryScroll;
    private float _repeat;

    // Set by the controller before each update and drawing.
    public bool IsSpectator { get; set; }
    public bool Muted { get; set; }
    public bool Corner { get; set; }

    public int ChosenItem { get; private set; }
    public string ChosenCart { get; private set; } = "";

    private int Actions => IsSpectator ? 5 : 4;
    private int VisibleRows => IsSpectator ? 4 : 5;
    private int CatalogRows => catalog.IsGrouped ? catalog.Categories.Count : catalog.Categories.Count + catalog.Names.Count;

    public void Open()
    {
        _category = -1;
        _selected = _scroll = 0;
        _repeat = 0.3f;
        CollectItems();
    }

    /// <summary>Lists the cartridge's menu items again; the cartridge can change them at any time.</summary>
    public void CollectItems()
    {
        _itemCount = 0;
        if (console.BackLabel != null) _items[_itemCount++] = 0;
        for (int i = 1; i <= console.MenuItemCount; i++) if (console.MenuLabel(i) != null) _items[_itemCount++] = i;
    }

    // ---- moving around

    public GameBoyMenuCommand Update(float dt, GameBoyMenuInput input)
    {
        bool up = input.Up, down = input.Down;
        if (up || down) _repeat = RepeatDelay;
        else if (input.HoldsUp || input.HoldsDown)
        {
            _repeat -= dt;
            if (_repeat <= 0)
            {
                _repeat = RepeatInterval;
                (up, down) = (input.HoldsUp, input.HoldsDown);
            }
        }
        if (_category >= catalog.Categories.Count) _category = -1;
        return _category >= 0 ? UpdateCategory(up, down, input) : UpdateMain(up, down, input);
    }

    private GameBoyMenuCommand UpdateMain(bool up, bool down, GameBoyMenuInput input)
    {
        CollectItems();
        int total = Actions + _itemCount + CatalogRows;
        _selected = Math.Min(_selected, total - 1);
        int row = _selected - Actions, entry = row - _itemCount, cart = entry - catalog.Categories.Count;
        if (input.Back) return GameBoyMenuCommand.Resume;
        if (input.Favorite && !catalog.IsGrouped && cart >= 0)
        {
            int before = catalog.Categories.Count;
            catalog.ToggleFavorite(catalog.Names[cart]);
            _selected += catalog.Categories.Count - before;
            return GameBoyMenuCommand.Moved;
        }
        if (up || down)
        {
            _selected = (_selected + (up ? total - 1 : 1)) % total;
            return GameBoyMenuCommand.Moved;
        }
        if (!input.Confirm && !input.Left && !input.Right) return GameBoyMenuCommand.None;

        if (row >= 0 && row < _itemCount)
        {
            ChosenItem = _items[row];
            if (ChosenItem == 0) return input.Confirm ? GameBoyMenuCommand.GoBack : GameBoyMenuCommand.None;
            return GameBoyMenuCommand.CartItem;
        }
        if (!input.Confirm)
        {
            if (entry < 0) return GameBoyMenuCommand.None;
            if (_itemCount + CatalogRows > VisibleRows)
            {
                _selected = Actions + _itemCount + Math.Clamp(entry + (input.Left ? -VisibleRows : VisibleRows), 0, CatalogRows - 1);
                return GameBoyMenuCommand.Moved;
            }
            if (!input.Right || cart >= 0) return GameBoyMenuCommand.None;
            OpenCategory(entry, false);
            return GameBoyMenuCommand.Moved;
        }
        if (row < 0) return (GameBoyMenuCommand)((int)GameBoyMenuCommand.Resume + _selected);
        if (cart < 0)
        {
            OpenCategory(entry, false);
            return GameBoyMenuCommand.Moved;
        }
        ChosenCart = catalog.Names[cart];
        return GameBoyMenuCommand.Launch;
    }

    private GameBoyMenuCommand UpdateCategory(bool up, bool down, GameBoyMenuInput input)
    {
        int total = 1 + _view.Count;
        if (input.Back || input.Confirm && _categorySelected == 0)
        {
            _category = -1;
            return GameBoyMenuCommand.Moved;
        }
        if (input.Favorite)
        {
            if (_categorySelected == 0) return GameBoyMenuCommand.None;
            GameBoyCategory open = catalog.Categories[_category];
            catalog.ToggleFavorite(_view[_categorySelected - 1]);
            Reopen(open);
            return GameBoyMenuCommand.Moved;
        }
        if (up || down)
        {
            _categorySelected = (_categorySelected + (up ? total - 1 : 1)) % total;
            return GameBoyMenuCommand.Moved;
        }
        if (input.Left || input.Right)
        {
            if (_categorySelected == 0)
            {
                int count = catalog.Categories.Count;
                if (count < 2) return GameBoyMenuCommand.None;
                OpenCategory((_category + (input.Left ? count - 1 : 1)) % count, true);
            }
            else _categorySelected = Math.Clamp(_categorySelected + (input.Left ? 1 - CategoryRows : CategoryRows - 1), 1, _view.Count);
            return GameBoyMenuCommand.Moved;
        }
        if (!input.Confirm) return GameBoyMenuCommand.None;
        ChosenCart = _view[_categorySelected - 1];
        return GameBoyMenuCommand.Launch;
    }

    private void OpenCategory(int index, bool stayOnTop)
    {
        _category = index;
        _selected = Actions + _itemCount + index;
        _categoryScroll = 0;
        catalog.Fill(catalog.Categories[index], _view);
        _categorySelected = stayOnTop || _view.Count == 0 ? 0 : 1;
        if (stayOnTop || CurrentCart.Length == 0) return;
        for (int i = 0; i < _view.Count; i++)
        {
            if (!IsCurrent(_view[i])) continue;
            _categorySelected = i + 1;
            _categoryScroll = Math.Clamp(i - CategoryRows / 2, 0, Math.Max(0, _view.Count - CategoryRows));
        }
    }

    /// <summary>Finds the open category again after the categories changed.</summary>
    private void Reopen(GameBoyCategory open)
    {
        for (int i = 0; i < catalog.Categories.Count; i++)
        {
            GameBoyCategory category = catalog.Categories[i];
            if (category.Group != open.Group || category.Name != open.Name) continue;
            _category = i;
            _selected = Actions + _itemCount + i;
            catalog.Fill(category, _view);
            _categorySelected = Math.Min(_categorySelected, _view.Count);
            return;
        }
        _category = -1;
    }

    // ---- drawing

    private string CurrentCart => GameBoyCatalog.NameOf(console.CartPath);

    private bool IsCurrent(string name) => name.Equals(CurrentCart, StringComparison.OrdinalIgnoreCase);

    public void Draw(GameBoyCanvas canvas, int framesPerSecond)
    {
        canvas.Rect(0, 0, 128, 128, 1);
        canvas.Rect(1, 1, 126, 126, 17);
        canvas.Rect(2, 2, 124, 12, 3);
        if (_category >= 0 && _category < catalog.Categories.Count) DrawCategory(canvas, catalog.Categories[_category]);
        else DrawMain(canvas, framesPerSecond);
    }

    private void DrawMain(GameBoyCanvas canvas, int framesPerSecond)
    {
        canvas.Text(6, 5, IsSpectator ? "SPECTATOR // PICO-8" : "GAME BOY // PICO-8", 7);
        string cart = CurrentCart.Length > 0 ? P8Cart.BaseName(CurrentCart) : "NONE";
        canvas.Text(5, 16, $"CART:{Head(cart, 13)} {framesPerSecond}FPS", 15);
        canvas.Rect(4, 23, 120, 1, 12);

        int height = IsSpectator ? 7 : 8;
        for (int i = 0; i < Actions; i++)
        {
            int y = 25 + i * height;
            bool selected = _selected == i;
            if (selected) canvas.Rect(4, y - 1, 120, 7, 10);
            string label = i switch
            {
                0 => "RESUME GAME",
                1 => IsSpectator ? "CLOSE GAMEBOY" : "LOWER GAMEBOY",
                2 => "RESTART CART",
                3 => Muted ? "AUDIO: MUTED" : "AUDIO: ON",
                _ => Corner ? "VIEW: CORNER PIP" : "VIEW: CENTERED",
            };
            DrawRow(canvas, y, selected, false, label, i switch { 1 => 14, 4 => 12, _ => 7 });
        }

        int divider = 25 + Actions * height + 1, list = divider + 11, categories = catalog.Categories.Count, rows = _itemCount + CatalogRows;
        canvas.Rect(4, divider, 120, 1, 5);
        string groups = catalog.HasFolders ? "CATEGORIES" : "A-Z GROUPS";
        canvas.Text(5, divider + 3, catalog.IsGrouped
            ? _itemCount > 0 ? $"CART / {groups} ({categories})" : $"{groups} ({categories}) - {catalog.Names.Count} GAMES"
            : _itemCount > 0 ? $"CART MENU / CARTS ({catalog.Names.Count})" : $"CARTRIDGES ({catalog.Names.Count}):", 11);

        int visible = VisibleRows;
        if (_selected >= Actions) _scroll = Math.Clamp(_scroll, _selected - Actions - visible + 1, _selected - Actions);
        _scroll = Math.Clamp(_scroll, 0, Math.Max(0, rows - visible));
        bool bar = rows > visible;
        if (rows == 0) canvas.Text(8, list + 2, "(NO CARTS IN DATA/P8)", 8);
        for (int i = _scroll; i < Math.Min(rows, _scroll + visible); i++)
        {
            int y = list + (i - _scroll) * 9;
            bool selected = _selected == Actions + i;
            if (selected) canvas.Rect(4, y - 1, bar ? 117 : 120, 8, 12);
            if (i < _itemCount)
            {
                string label = _items[i] == 0 ? "< " + console.BackLabel : console.MenuLabel(_items[i]) ?? "";
                DrawRow(canvas, y, selected, false, Head(label, 16), 11);
            }
            else if (i - _itemCount < categories)
            {
                GameBoyCategory category = catalog.Categories[i - _itemCount];
                string count = $" ({category.Count})";
                bool active = category.Group >= GameBoyGroup.Root && CurrentCart.Length > 0 && catalog.Belongs(CurrentCart, category);
                byte color = category.Group switch
                {
                    GameBoyGroup.Favorites => 14,
                    GameBoyGroup.Recent => 9,
                    GameBoyGroup.All => 11,
                    _ => active ? (byte)10 : (byte)7,
                };
                DrawRow(canvas, y, selected, active, Tail(category.Name, Math.Max(4, NameLength + 1 - count.Length)) + count, color);
            }
            else DrawCart(canvas, y, selected, bar, catalog.Names[i - _itemCount - categories], true);
        }
        if (bar) canvas.ScrollBar(list, visible * 9 - 2, _scroll, visible, rows);

        int entry = _selected - Actions - _itemCount;
        DrawFooter(canvas, entry < 0 ? "W/S:SEL  FIRE:OK  R:BACK"
            : entry >= categories ? "OK:PLAY  F:FAV  R:BACK"
            : bar ? "W/S:SEL  A/D:PG  FIRE:OPEN" : "W/S:SEL  FIRE:OPEN  R:BACK");
    }

    private void DrawCategory(GameBoyCanvas canvas, in GameBoyCategory category)
    {
        string count = $" ({_view.Count})";
        canvas.Text(5, 5, Tail(category.Name, 29 - count.Length) + count, 7);
        bool top = _categorySelected == 0;
        canvas.Text(5, 16, top ? "< A/D:SWITCH CAT  OK:BACK >" : $"GAME {_categorySelected}/{_view.Count}  A/D:PG  F:FAV", top ? (byte)11 : (byte)15);
        canvas.Rect(4, 23, 120, 1, 12);
        if (top) canvas.Rect(4, 24, 120, 8, 10);
        DrawRow(canvas, 25, top, false, "< BACK  [A/D: CAT]", 14);
        canvas.Rect(4, 33, 120, 1, 5);

        const int List = 35;
        if (!top) _categoryScroll = Math.Clamp(_categoryScroll, _categorySelected - CategoryRows, _categorySelected - 1);
        _categoryScroll = Math.Clamp(_categoryScroll, 0, Math.Max(0, _view.Count - CategoryRows));
        bool bar = _view.Count > CategoryRows, paths = catalog.HasFolders && category.Group <= GameBoyGroup.All;
        if (_view.Count == 0) canvas.Text(8, List + 4, "(EMPTY CATEGORY)", 8);
        for (int i = _categoryScroll; i < Math.Min(_view.Count, _categoryScroll + CategoryRows); i++)
        {
            int y = List + (i - _categoryScroll) * 9;
            bool selected = _categorySelected == i + 1;
            if (selected) canvas.Rect(4, y - 1, bar ? 117 : 120, 8, 12);
            DrawCart(canvas, y, selected, bar, _view[i], paths);
        }
        if (bar) canvas.ScrollBar(List, CategoryRows * 9 - 2, _categoryScroll, CategoryRows, _view.Count);
        DrawFooter(canvas, top ? "FIRE:BACK  A/D:CAT  R:EXIT" : "OK:PLAY  F:FAV  BKSP:BACK");
    }

    private void DrawCart(GameBoyCanvas canvas, int y, bool selected, bool bar, string name, bool showPath)
    {
        bool loaded = IsCurrent(name);
        string label = showPath ? Tail(name, NameLength) : Head(P8Cart.BaseName(name), NameLength);
        DrawRow(canvas, y, selected, loaded, label, loaded ? (byte)10 : (byte)6);
        if (catalog.IsFavorite(name)) canvas.Star(bar ? 115 : 118, y, selected ? (byte)0 : (byte)10);
    }

    private static void DrawRow(GameBoyCanvas canvas, int y, bool selected, bool marked, string label, byte color)
    {
        if (selected) canvas.Text(6, y, ">", 0);
        else if (marked) canvas.Text(6, y, "*", color);
        canvas.Text(14, y, label, selected ? (byte)0 : color);
    }

    private static void DrawFooter(GameBoyCanvas canvas, string text)
    {
        canvas.Rect(2, 117, 124, 9, 1);
        canvas.Text(5, 119, text, 6);
    }

    private static string Head(string text, int length) => text.Length <= length ? text : text[..length];

    /// <summary>Keeps the end of a long path, where the name is.</summary>
    private static string Tail(string text, int length) => text.Length <= length ? text : ".." + text[^(length - 2)..];
}
