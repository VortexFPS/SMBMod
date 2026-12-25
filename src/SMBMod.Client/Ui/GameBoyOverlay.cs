using SMBMod.Client.Logic;
using SMBMod.Pico8;
using Vortex.Modding;

namespace SMBMod.Client.Ui;

/// <summary>
/// The Game Boy: when it is raised and lowered, where the buttons go, its cartridge menu, and the drawn
/// console. The view key goes from large, to a corner, to the weapon model's own screen only.
/// </summary>
internal sealed class GameBoyOverlay(GameBoyHostAdapter host)
{
    private const int Left = 1, Right = 2, Up = 4, Down = 8, ButtonO = 16, ButtonX = 32;
    private GameBoyController Controller => host.Controller;
    private bool _watching => Controller.IsWatching;
    private bool _menu => Controller.IsMenuOpen;
    private int _player1;
    public bool IsRaised => Controller.IsRaised;
    /// <summary>The cartridge reads the keyboard: no key is a shortcut then, and only alt-fire opens the menu.</summary>
    public bool TakesTyping => Controller.WantsKeyboard;

    public void Update(FrameContext c)
    {
        var input = c.Input;
        GameBoyInput pad = default;
        if (!c.MenuOpen && Controller.IsEquipped)
        {
            if (!IsRaised)
            {
                if (input.WasPressed(ModInputButtons.SecondaryFire)) Controller.Raise();
                else if (input.IsDown(ModInputButtons.PrimaryFire)) Controller.Launch();
            }
            else
            {
                pad.Player1 = PicoButtons(input);
                pad.Player2 = PicoButtons2(input);
                if (input.WasPressed(ModInputButtons.SecondaryFire)) pad.PressedKeys |= GameBoyKeys.Menu;
                if (!TakesTyping) pad.PressedKeys |= Shortcuts(input);
                (pad.MouseX, pad.MouseY) = Controller.PointAt(input.MouseX, input.MouseY, c.Width, c.Height);
                pad.MouseButtons = (int)input.MouseButtons;
                pad.Wheel = input.MouseWheelDelta;
            }
        }
        _player1 = pad.Player1;
        host.Step(c.Dt, pad);
    }

    private GameBoyKeys Shortcuts(in ModInputState input)
    {
        GameBoyKeys keys = GameBoyKeys.None;
        if (input.WasPressed(ModInputButtons.Menu)) keys |= GameBoyKeys.Menu;
        if (_menu && input.WasPressed(ModInputButtons.Favorite)) keys |= GameBoyKeys.Favorite;
        if (_menu && input.WasPressed(ModInputButtons.Back)) keys |= GameBoyKeys.Back;
        if (input.WasPressed(ModInputButtons.RadialMenu)) keys |= GameBoyKeys.Lower;
        if (input.WasPressed(ModInputButtons.ToggleView)) keys |= GameBoyKeys.View;
        if (input.WasPressed(ModInputButtons.Pause)) keys |= GameBoyKeys.Pause;
        if (input.WasPressed(ModInputButtons.Shop)) keys |= GameBoyKeys.Mute;
        if (input.WasPressed(ModInputButtons.NextCart)) keys |= GameBoyKeys.NextCart;
        if (input.WasPressed(ModInputButtons.PrevCart)) keys |= GameBoyKeys.PreviousCart;
        return keys;
    }

    private static int PicoButtons(in ModInputState input) =>
        (input.IsDown(ModInputButtons.Left) ? Left : 0) | (input.IsDown(ModInputButtons.Right) ? Right : 0)
        | (input.IsDown(ModInputButtons.Up) ? Up : 0) | (input.IsDown(ModInputButtons.Down) ? Down : 0)
        | (input.IsDown(ModInputButtons.Action1) ? ButtonO : 0) | (input.IsDown(ModInputButtons.Action2 | ModInputButtons.PrimaryFire) ? ButtonX : 0);

    private static int PicoButtons2(in ModInputState input) =>
        (input.IsDown(ModInputButtons.P2Left) ? Left : 0) | (input.IsDown(ModInputButtons.P2Right) ? Right : 0)
        | (input.IsDown(ModInputButtons.P2Up) ? Up : 0) | (input.IsDown(ModInputButtons.P2Down) ? Down : 0)
        | (input.IsDown(ModInputButtons.P2Action1) ? ButtonO : 0) | (input.IsDown(ModInputButtons.P2Action2) ? ButtonX : 0);

    // ---- drawing -----------------------------------------------------------------------------------------

    public void Render(FrameContext c)
    {
        if (!IsRaised && !_watching) return;
        var rect = Controller.GetScreenRect(c.Width, c.Height);
        if (rect.Size > 0) DrawConsole(c, rect.X, rect.Y, rect.Size, _watching ? Controller.Watcher.Buttons.Player1 : _player1);
        if (_watching) return;
        DrawHint(c);
    }

    private void DrawConsole(FrameContext c, float x, float y, float s, int buttons)
    {
        float unit = s / 128f, margin = 14f * unit, w = s + 2f * margin, h = s * 1.62f, left = x - margin, top = y - margin;
        Draw.Rect(left + 4f * unit, top + 4f * unit, w, h, 0x00000070);
        Draw.Rect(left, top, w, h, 0xC4BFB4FF);
        Draw.Rect(left, top, w, 2f * unit, 0xE6E2D8FF);
        Draw.Rect(left, top + h - 3f * unit, w, 3f * unit, 0x8A857AFF);
        Draw.Rect(x - 6f * unit, y - 6f * unit, s + 12f * unit, s + 12f * unit, 0x55586AFF);
        Draw.Rect(x - 4.5f * unit, y + s * 0.45f, 2.5f * unit, 2.5f * unit, 0xFF3020FF);
        Draw.Rect(x, y, s, s, 0x0A0A0AFF);
        if (host.Texture.IsValid) Draw.DynamicTex(host.Texture, x, y, s, s);
        float line = y + s + 9f * unit;
        ReadOnlySpan<char> cart = _watching ? Controller.Watcher.Status.Cart : Controller.CartName;
        HudDraw.TextFitted(x, line, 8f * unit, s * 0.72f, 0x303A8CFF, cart);
        if (Controller.Muted) HudDraw.TextRight(x + s, line, 7f * unit, 0xB02020FF, "MUTE");
        if (_watching)
        {
            Draw.Rect(left, top - 18f, w, 16f, 0x000000A0);
            Span<char> text = stackalloc char[64];
            LineBuilder badge = new(text);
            badge.Add("WATCHING ");
            badge.Add(Controller.Watcher.Status.Cart);
            HudDraw.TextFitted(left + 4f, top - 16f, 12f, w - 8f, 0xFFEC27FF, badge.Text, centered: true);
        }

        // Cross and buttons, lit while pressed.
        float cx = x + 24f * unit, cy = y + s + 38f * unit, arm = 8f * unit;
        Pad(cx - 1.5f * arm, cy - 0.5f * arm, arm, Left);
        Pad(cx + 0.5f * arm, cy - 0.5f * arm, arm, Right);
        Pad(cx - 0.5f * arm, cy - 1.5f * arm, arm, Up);
        Pad(cx - 0.5f * arm, cy + 0.5f * arm, arm, Down);
        Draw.Rect(cx - 0.5f * arm, cy - 0.5f * arm, arm, arm, 0x202024FF);
        Round(x + s - 34f * unit, cy + 5f * unit, 6.5f * unit, ButtonO, "O");
        Round(x + s - 12f * unit, cy - 5f * unit, 6.5f * unit, ButtonX, "X");

        void Pad(float px, float py, float size, int bit) => Draw.Rect(px, py, size, size, (buttons & bit) != 0 ? 0x606068FFu : 0x202024FFu);
        void Round(float px, float py, float r, int bit, string label)
        {
            HudDraw.Arc(px, py, r * 0.5f, 0f, MathF.Tau, 12, r, (buttons & bit) != 0 ? 0xF04080FF : 0xA01850FF);
            HudDraw.TextCentered(px, py - r * 0.6f, r * 1.1f, 0xFFF1E8FF, label);
        }
    }

    private void DrawHint(FrameContext c)
    {
        string hint = _menu ? "Up/Down: choose | Fire: select | F: favourite | R/Backspace: back | Enter/Alt-fire: close"
            : TakesTyping ? "This cartridge reads the keyboard  |  Alt-fire: menu"
            : "Move: D-pad  |  Z: O  |  Fire/X: X  |  [ ]: cartridge  |  P: pause  |  B: mute  |  V: view  |  Enter/Alt-fire: menu  |  Q: put away";
        float size = 11f, w = HudDraw.Measure(hint, size), x = (c.Width - w) * 0.5f, y = c.Height - 22f;
        Draw.Rect(x - 10f, y - 4f, w + 20f, size + 9f, Tint.Rgba(0.04f, 0.06f, 0.1f, 0.72f));
        HudDraw.Text(x, y, size, 0xEBF0E0FF, hint);
    }
}
