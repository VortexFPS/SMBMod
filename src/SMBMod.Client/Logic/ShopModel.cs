using SMBMod.Shared;

namespace SMBMod.Client.Logic;

/// <summary>Which category and item the shop has selected. The catalogue itself is the server's.</summary>
public sealed class ShopModel
{
    public const int VisibleRows = 11;

    private readonly int[] _rows = new int[ShopStateMessage.MaxItems];

    public ShopCategory Category { get; private set; }
    public int RowCount { get; private set; }
    public int Selected { get; private set; }
    /// <summary>First row on screen.</summary>
    public int Scroll { get; private set; }

    /// <summary>Lists the items of the category again; call when the catalogue may have changed.</summary>
    public void Refresh(ShopStateMessage shop)
    {
        RowCount = Fill(shop, Category);
        if (RowCount == 0)
        {
            // An empty tab is no use as a starting point: go to the first with something in it.
            for (int c = 0; c < ShopStateMessage.Categories && !_chosen; c++)
                if (Fill(shop, (ShopCategory)c) is > 0 and int count) { Category = (ShopCategory)c; RowCount = count; break; }
        }
        Select(Selected);
    }

    private bool _chosen;

    private int Fill(ShopStateMessage shop, ShopCategory category)
    {
        int count = 0;
        for (int i = 0; i < shop.Total; i++)
            if (shop.Items[i].Category == category) _rows[count++] = i;
        return count;
    }

    public ShopItem? Item(ShopStateMessage shop, int row) => row >= 0 && row < RowCount ? shop.Items[_rows[row]] : null;
    public ShopItem? Current(ShopStateMessage shop) => Item(shop, Selected);

    public void SelectCategory(ShopStateMessage shop, int category)
    {
        _chosen = true;
        Category = (ShopCategory)((category % ShopStateMessage.Categories + ShopStateMessage.Categories) % ShopStateMessage.Categories);
        Selected = Scroll = 0;
        Refresh(shop);
    }

    /// <summary>Moves the selection, from the last row round to the first.</summary>
    public void Move(int step)
    {
        if (RowCount > 0) Select(((Selected + step) % RowCount + RowCount) % RowCount);
    }

    public void Select(int row)
    {
        Selected = Math.Clamp(row, 0, Math.Max(RowCount - 1, 0));
        Scroll = Math.Clamp(Scroll, Math.Max(0, Selected - VisibleRows + 1), Selected);
        Scroll = Math.Min(Scroll, Math.Max(0, RowCount - VisibleRows));
    }

    public void Reset()
    {
        _chosen = false;
        Category = ShopCategory.Weapons;
        Selected = Scroll = 0;
    }

    public static bool CanBuy(ShopStateMessage shop, ShopItem item) =>
        (item.Flags & (ShopItemFlags.Owned | ShopItemFlags.Unavailable)) == 0 && shop.Gold >= item.Cost;
}

/// <summary>A held direction: acts at once, then repeats.</summary>
public struct KeyRepeat
{
    public const float Delay = 0.28f, Interval = 0.11f;
    private float _next;

    public bool Fire(bool pressed, bool held, float dt)
    {
        if (pressed) { _next = Delay; return true; }
        if (!held) return false;
        _next -= dt;
        if (_next > 0f) return false;
        _next = Interval;
        return true;
    }
}
