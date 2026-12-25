using SMBMod.Client.Logic;
using SMBMod.Shared;
using Vortex.Modding;

namespace SMBMod.Client.Ui;

/// <summary>
/// The shop. The server owns the catalogue, the prices and the gold; this shows them and asks. Arrow keys or
/// the wheel move, left and right change category, Enter or a click buys, B or the right button closes.
/// </summary>
internal sealed class QuakeShopUi
{
    private const float Width = 600f, Height = 330f, RowHeight = 21f, ListWidth = 290f;
    private const float PurchasePause = 0.25f;

    private readonly ShopModel _model = new();
    private KeyRepeat _up, _down;
    private ModMouseButtons _mouseBefore;
    private bool _serverOpen, _closeUnsent;
    private float _wait, _mouseX, _mouseY;

    public bool IsOpen { get; private set; }

    /// <param name="mayOpen">False while something else holds the player's input.</param>
    public void Update(FrameContext c, bool mayOpen)
    {
        ShopStateMessage shop = c.State.Shop;
        ref readonly ModInputState input = ref c.Input;
        ModMouseButtons clicked = input.MouseButtons & ~_mouseBefore;
        _mouseBefore = input.MouseButtons;
        if (_closeUnsent) _closeUnsent = !ServerLink.ShopClose();
        _wait -= c.Dt;

        // Follow the server when it changes its mind, not on every message that repeats it.
        if (shop.Open != _serverOpen)
        {
            _serverOpen = shop.Open;
            if (!_serverOpen) IsOpen = false;
            else if (mayOpen) Open(c);
        }
        else if (!IsOpen)
        {
            if (mayOpen && shop.MayOpen && input.WasPressed(ModInputButtons.Shop)) Open(c);
            return;
        }
        if (!IsOpen) return;
        if (!mayOpen || input.WasPressed(ModInputButtons.Shop) || (clicked & ModMouseButtons.Right) != 0) { Close(); return; }

        _model.Refresh(shop);
        if (_up.Fire(input.WasPressed(ModInputButtons.Up), input.IsDown(ModInputButtons.Up), c.Dt)) _model.Move(-1);
        if (_down.Fire(input.WasPressed(ModInputButtons.Down), input.IsDown(ModInputButtons.Down), c.Dt)) _model.Move(1);
        if (input.MouseWheelDelta != 0f) _model.Move(input.MouseWheelDelta > 0f ? -1 : 1);
        if (input.WasPressed(ModInputButtons.Left)) _model.SelectCategory(shop, (int)_model.Category - 1);
        if (input.WasPressed(ModInputButtons.Right)) _model.SelectCategory(shop, (int)_model.Category + 1);

        bool buy = input.WasPressed(ModInputButtons.Menu);
        float x = Left(c), y = Top(c);
        bool moved = input.MouseX != _mouseX || input.MouseY != _mouseY, click = (clicked & ModMouseButtons.Left) != 0;
        (_mouseX, _mouseY) = (input.MouseX, input.MouseY);
        if (moved || click)
        {
            int row = RowAt(_mouseX - x, _mouseY - y);
            // Pointing selects, but a still mouse must not fight the arrow keys.
            if (row >= 0) { _model.Select(row); buy |= click; }
            else if (click && _mouseY - y is > 36f and < 60f && _mouseX > x && _mouseX < x + Width)
                _model.SelectCategory(shop, (int)((_mouseX - x) / (Width / ShopStateMessage.Categories)));
        }
        if (buy && _wait <= 0f && _model.Current(shop) is { } item) Buy(shop, item);
    }

    private void Buy(ShopStateMessage shop, ShopItem item)
    {
        bool sent;
        if (ShopModel.CanBuy(shop, item)) sent = ServerLink.ShopPurchase(item.Id);
        else if (item.Category == ShopCategory.Champions && (item.Flags & ShopItemFlags.Owned) != 0) sent = ServerLink.SelectChampion(item.Id);
        else return;
        // A second press before the answer arrives would buy twice.
        if (sent) { _wait = PurchasePause; if (Art.Blip != 0) Draw.Sound(Art.Blip, 0, 0.7f); }
    }

    private void Open(FrameContext c)
    {
        IsOpen = true;
        _model.Reset();
        _model.Refresh(c.State.Shop);
        (_mouseX, _mouseY) = (c.Input.MouseX, c.Input.MouseY);
    }

    private void Close()
    {
        IsOpen = false;
        _closeUnsent = !ServerLink.ShopClose();
    }

    private static float Left(FrameContext c) => (c.Width - Width) * 0.5f;
    private static float Top(FrameContext c) => (c.Height - Height) * 0.5f;

    private int RowAt(float x, float y)
    {
        int row = (int)MathF.Floor((y - 70f) / RowHeight);
        return x is < 10f or > ListWidth + 10f || row < 0 || row >= ShopModel.VisibleRows || row + _model.Scroll >= _model.RowCount ? -1 : row + _model.Scroll;
    }

    private static readonly string[] s_categories = ["Weapons", "Ammo", "Armor", "Powerups", "Upgrades", "Champions"];

    private static uint CategoryColor(ShopCategory category) => category switch
    {
        ShopCategory.Ammo => 0x7359FFFF, ShopCategory.Armor => 0x40FF40FF, ShopCategory.Powerups => 0xFF4040FF,
        ShopCategory.Upgrades => 0xFFFF40FF, ShopCategory.Champions => 0xFFB040FF, _ => Tint.White,
    };

    public void Render(FrameContext c)
    {
        if (!IsOpen) return;
        ShopStateMessage shop = c.State.Shop;
        float x = Left(c), y = Top(c);
        HudDraw.PanelBox(x, y, Width, Height);
        HudDraw.Text(x + 12f, y + 8f, 20f, HudDraw.Gold, "SHOP");
        Span<char> text = stackalloc char[24];
        LineBuilder line = new(text);
        line.Add('$');
        line.Add(shop.Gold);
        HudDraw.TextRight(x + Width - 12f, y + 8f, 20f, HudDraw.Gold, line.Text);

        float tab = Width / ShopStateMessage.Categories;
        for (int i = 0; i < ShopStateMessage.Categories; i++)
        {
            bool active = i == (int)_model.Category;
            uint color = CategoryColor((ShopCategory)i);
            Draw.Rect(x + i * tab + 2f, y + 36f, tab - 4f, 24f, active ? Tint.Fade(color, 0.35f) : 0xFFFFFF14);
            HudDraw.TextFitted(x + i * tab + 6f, y + 41f, 13f, tab - 12f, active ? Tint.White : HudDraw.Dim, s_categories[i], centered: true);
        }

        for (int i = 0; i < ShopModel.VisibleRows && _model.Item(shop, _model.Scroll + i) is { } item; i++)
        {
            float top = y + 70f + i * RowHeight;
            bool selected = _model.Scroll + i == _model.Selected, owned = (item.Flags & ShopItemFlags.Owned) != 0;
            bool buyable = ShopModel.CanBuy(shop, item);
            if (selected) Draw.Rect(x + 10f, top, ListWidth, RowHeight - 1f, 0xFFFFFF30);
            HudDraw.Icon(Art.Named(item.Icon.Span), x + 12f, top + 1f, 24f, RowHeight - 3f, CategoryColor(item.Category), "", buyable || owned ? 1f : 0.4f);
            uint color = buyable || owned ? CategoryColor(item.Category) : 0x80808090;
            HudDraw.TextFitted(x + 42f, top + 3f, 13f, ListWidth - 110f, color, item.Name.Span);
            line = new(text);
            if (owned) line.Add("(Owned)");
            else { line.Add('$'); line.Add(item.Cost); }
            HudDraw.TextRight(x + ListWidth + 4f, top + 3f, 13f, color, line.Text);
        }
        if (_model.RowCount == 0) HudDraw.Text(x + 14f, y + 76f, 13f, HudDraw.Dim, "Nothing for sale here");
        if (_model.RowCount > ShopModel.VisibleRows)
        {
            float track = ShopModel.VisibleRows * RowHeight, part = (float)ShopModel.VisibleRows / _model.RowCount;
            Draw.Rect(x + ListWidth + 14f, y + 70f, 4f, track, 0xFFFFFF20);
            Draw.Rect(x + ListWidth + 14f, y + 70f + track * _model.Scroll / _model.RowCount, 4f, track * part, HudDraw.Gold);
        }

        float info = x + ListWidth + 28f, infoWidth = Width - ListWidth - 40f;
        if (_model.Current(shop) is { } current)
        {
            HudDraw.Icon(Art.Named(current.Icon.Span), info + infoWidth * 0.5f - 48f, y + 74f, 96f, 64f, CategoryColor(current.Category), current.Name.Span[..Math.Min(4, current.Name.Length)]);
            HudDraw.TextFitted(info, y + 148f, 17f, infoWidth, Tint.White, current.Name.Span, centered: true);
            HudDraw.TextWrapped(info, y + 176f, 13f, infoWidth, HudDraw.Dim, current.Description.Span);
            bool owned = (current.Flags & ShopItemFlags.Owned) != 0;
            string action = owned ? current.Category == ShopCategory.Champions ? "Enter: play as this champion" : "You own this"
                : (current.Flags & ShopItemFlags.Unavailable) != 0 ? "Not available now" : shop.Gold < current.Cost ? "Not enough gold" : "Enter or click: buy";
            HudDraw.TextFitted(info, y + Height - 52f, 13f, infoWidth, ShopModel.CanBuy(shop, current) ? 0x80FF80FF : HudDraw.Dim, action, centered: true);
        }
        HudDraw.TextCentered(x + Width * 0.5f, y + Height - 20f, 11f, HudDraw.Dim, "Arrows: choose   Enter: buy   B or right click: close");
        HudDraw.Cursor(c.Input.MouseX, c.Input.MouseY);
    }
}
