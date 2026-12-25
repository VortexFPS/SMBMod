using SMBMod.Client.Logic;
using SMBMod.Shared;
using Vortex.Modding;

namespace SMBMod.Client.Ui;

/// <summary>
/// The wheel. Hold Q, point, let go; or, when the server opened it, point and click. Letting go in the middle
/// chooses nothing.
/// </summary>
internal sealed class QuakeRadialMenu
{
    private bool _serverOpen, _held;
    private ModMouseButtons _mouseBefore;
    private int _slice = -1;

    public bool IsOpen { get; private set; }

    public void Update(FrameContext c, bool mayOpen)
    {
        RadialMenuMessage menu = c.State.Radial;
        ref readonly ModInputState input = ref c.Input;
        ModMouseButtons clicked = input.MouseButtons & ~_mouseBefore;
        _mouseBefore = input.MouseButtons;

        if (menu.Open != _serverOpen)
        {
            _serverOpen = menu.Open;
            if (_serverOpen) (IsOpen, _held, _slice) = (mayOpen && menu.Count > 0, false, -1);
            else if (!_held) IsOpen = false;
        }
        if (!IsOpen)
        {
            if (mayOpen && menu.Count > 0 && input.WasPressed(ModInputButtons.RadialMenu)) (IsOpen, _held, _slice) = (true, true, -1);
            return;
        }
        if (!mayOpen || menu.Count == 0) { IsOpen = false; return; }

        // The first frame of the mouse capture may not have a cursor position yet: 0, 0 is not a choice.
        bool pointing = input.MouseX != 0f || input.MouseY != 0f;
        _slice = pointing ? RadialMath.SliceAt(input.MouseX - c.Width * 0.5f, input.MouseY - c.Height * 0.5f, menu.Count) : -1;
        bool choose = (clicked & ModMouseButtons.Left) != 0 || (_held && !input.IsDown(ModInputButtons.RadialMenu));
        bool cancel = (clicked & ModMouseButtons.Right) != 0 || (!_held && input.WasPressed(ModInputButtons.RadialMenu));
        if (!choose && !cancel) return;
        IsOpen = false;
        bool chosen = choose && _slice >= 0 && !menu.Entries[_slice].Disabled;
        if (chosen) ServerLink.RadialSelect(menu.MenuId, menu.Entries[_slice].Id);
        else if (!_held) ServerLink.RadialSelect(menu.MenuId, SmbClientMessages.CancelledRadial); // the server opened it and waits
    }

    public void Render(FrameContext c)
    {
        if (!IsOpen) return;
        RadialMenuMessage menu = c.State.Radial;
        float cx = c.Width * 0.5f, cy = c.Height * 0.5f;
        const float inner = RadialMath.DeadZone, outer = RadialMath.Radius, middle = (inner + outer) * 0.5f;
        float step = MathF.Tau / menu.Count;
        int pieces = Math.Max(3, 48 / menu.Count);
        for (int i = 0; i < menu.Count; i++)
        {
            RadialEntry entry = menu.Entries[i];
            bool hovered = i == _slice && !entry.Disabled;
            // Thick arcs fill the slice; the small gap at each end separates it from its neighbours.
            float gap = 2f / middle, from = i * step + gap, to = (i + 1) * step - gap;
            const int bands = 5;
            const float band = (outer - inner) / bands;
            uint fill = hovered ? Tint.Rgba(0.2f, 0.5f, 1f, 0.75f) : Tint.Rgba(0.1f, 0.1f, 0.1f, 0.45f);
            for (int b = 0; b < bands; b++) HudDraw.Arc(cx, cy, inner + (b + 0.5f) * band, from, to, pieces, band, fill);
            HudDraw.Arc(cx, cy, outer, from, to, pieces, 1.5f, i == menu.Current ? HudDraw.Gold : HudDraw.PanelEdge);

            (float s, float cos) = MathF.SinCos(RadialMath.SliceMiddle(i, menu.Count));
            float x = cx + cos * middle, y = cy + s * middle, size = (hovered ? 1.25f : 1f) * Math.Min(44f, step * middle * 0.6f), alpha = entry.Disabled ? 0.35f : 1f;
            HudDraw.Icon(Art.Named(entry.Icon.Span), x - size * 0.5f, y - size * 0.6f, size, size * 0.8f, 0xC0A060FF, entry.Label.Span[..Math.Min(3, entry.Label.Length)], alpha);
            HudDraw.TextFitted(x - 45f, y + size * 0.28f, 12f, 90f, Tint.Fade(hovered ? Tint.White : HudDraw.Dim, alpha), entry.Label.Span, centered: true);
        }
        HudDraw.Arc(cx, cy, inner, 0f, MathF.Tau, 32, 1.5f, HudDraw.PanelEdge);
        ReadOnlySpan<char> title = _slice >= 0 ? menu.Entries[_slice].Label.Span : menu.Title.Span;
        HudDraw.TextFitted(cx - inner * 0.8f, cy - 8f, 15f, inner * 1.6f, Tint.White, title, centered: true);
        HudDraw.Cursor(c.Input.MouseX, c.Input.MouseY);
    }
}
