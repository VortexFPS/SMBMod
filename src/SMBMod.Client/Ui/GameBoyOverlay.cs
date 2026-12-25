using SMBMod.Client.Logic;
using SMBMod.Shared;
using Vortex.Modding;

namespace SMBMod.Client.Ui;

/// <summary>
/// The Game Boy: when it is raised and lowered, where the buttons go, its cartridge menu, and the drawn
/// console. The view key goes from large, to a corner, to the weapon model's own screen only.
/// </summary>
internal sealed class GameBoyOverlay(GameBoyHostAdapter host)
{
    private enum View { Large, Corner, Model }

    private const float LaunchPause = 0.5f;
    private const int Left = 1, Right = 2, Up = 4, Down = 8, ButtonO = 16, ButtonX = 32;
    // Menu rows before the cartridges.
    private const int Resume = 0, Restart = 1, Mute = 2, ChangeView = 3, Lower = 4, Actions = 5, VisibleRows = 10;

    private View _view;
    private bool _serverActive, _menu, _paused, _watching;
    // Buttons held when the cartridge gets the controls do not count until let go: the press that chose the
    // cartridge is not its first input.
    private int _swallow, _player1, _player2;
    private int _row;
    private KeyRepeat _up, _down;
    private float _launchWait;
    private GameBoyMode _reported;
    private readonly FixedText _reportedCart = new(64);

    public bool IsRaised { get; private set; }

    public void Update(FrameContext c)
    {
        GameBoyStateMessage state = c.State.GameBoy;
        ref readonly ModInputState input = ref c.Input;
        if (state.Active != _serverActive)
        {
            _serverActive = state.Active;
            if (_serverActive) Raise(state);
            else IsRaised = _menu = false;
        }
        _watching = state.Watching && !IsRaised;
        host.SetWatching(_watching);
        host.SetEquipped(state.Equipped);
        _launchWait -= c.Dt;

        if (IsRaised) UpdateRaised(c, input);
        else
        {
            _player1 = _player2 = 0;
            if (state.Equipped && !c.MenuOpen)
            {
                host.EnsureCart(state.Cart.Span);
                if (input.WasPressed(ModInputButtons.SecondaryFire)) ServerLink.GameBoyActive(GameBoyMode.Playing, host.CartName.Span);
                else if (input.IsDown(ModInputButtons.PrimaryFire) && _launchWait <= 0f && ServerLink.GameBoyLaunchCart(host.CartName.Span)) _launchWait = LaunchPause;
            }
        }
        Report();
        host.Broadcast(c.Dt, IsRaised && !_menu && state.Broadcast, _player1, _player2);
        host.Present();
    }

    private void Raise(GameBoyStateMessage state)
    {
        (IsRaised, _menu, _paused, _swallow) = (true, false, false, -1);
        host.EnsureCart(state.Cart.Span);
        if (Art.PowerOn != 0 && !host.Muted) Draw.Sound(Art.PowerOn, 0, 0.85f);
        // The server knows already that it is raised, but not which cartridge is in.
        _reported = GameBoyMode.Closed;
    }

    private void UpdateRaised(FrameContext c, in ModInputState input)
    {
        if (input.WasPressed(ModInputButtons.ToggleView)) _view = (View)(((int)_view + 1) % 3);
        if (input.WasPressed(ModInputButtons.Shop)) host.Muted = !host.Muted;
        if (input.WasPressed(ModInputButtons.RadialMenu)) { PutDown(); return; }
        if (input.WasPressed(ModInputButtons.SecondaryFire) || (!_menu && input.WasPressed(ModInputButtons.Menu))) { SetMenu(!_menu); return; }
        if (_menu) { UpdateMenu(c, input); return; }
        if (input.WasPressed(ModInputButtons.Pause)) _paused = !_paused;
        if (input.WasPressed(ModInputButtons.NextCart)) ChangeCart(1);
        if (input.WasPressed(ModInputButtons.PrevCart)) ChangeCart(-1);

        int buttons = PicoButtons(input);
        _swallow &= buttons;
        _player1 = buttons & ~_swallow;
        _player2 = PicoButtons2(input);
        if (!_paused) host.Run(c.Dt, _player1, _player2);
    }

    private void ChangeCart(int direction)
    {
        host.Step(direction);
        (_paused, _swallow) = (false, -1);
        Blip();
    }

    private void SetMenu(bool open)
    {
        _menu = open;
        _player1 = _player2 = 0;
        _swallow = -1;
        if (open) _row = Resume;
        Blip();
    }

    private void PutDown()
    {
        // Give the player the controls back now; the server hears of it and lowers the weapon.
        IsRaised = _menu = false;
        _player1 = _player2 = 0;
    }

    private void UpdateMenu(FrameContext c, in ModInputState input)
    {
        int rows = Actions + host.Carts.Length;
        int before = _row;
        if (_up.Fire(input.WasPressed(ModInputButtons.Up), input.IsDown(ModInputButtons.Up), c.Dt)) _row = (_row - 1 + rows) % rows;
        if (_down.Fire(input.WasPressed(ModInputButtons.Down), input.IsDown(ModInputButtons.Down), c.Dt)) _row = (_row + 1) % rows;
        if (input.WasPressed(ModInputButtons.Left)) _row = Math.Max(0, _row - (VisibleRows - 1));
        if (input.WasPressed(ModInputButtons.Right)) _row = Math.Min(rows - 1, _row + (VisibleRows - 1));
        if (_row != before) Blip();
        const ModInputButtons confirm = ModInputButtons.Menu | ModInputButtons.Action1 | ModInputButtons.Action2 | ModInputButtons.PrimaryFire;
        if (!input.WasPressed(confirm)) return;
        switch (_row)
        {
            case Resume: SetMenu(false); break;
            case Restart: host.Load(host.CartName.ToString()); SetMenu(false); break;
            case Mute: host.Muted = !host.Muted; Blip(); break;
            case ChangeView: _view = (View)(((int)_view + 1) % 3); Blip(); break;
            case Lower: PutDown(); break;
            default: host.Load(host.Carts[_row - Actions]); _paused = false; SetMenu(false); break;
        }
    }

    private void Blip()
    {
        if (Art.Blip != 0 && !host.Muted) Draw.Sound(Art.Blip, 0, 0.6f);
    }

    /// <summary>Tells the server the mode and cartridge when they change, again until it went out.</summary>
    private void Report()
    {
        GameBoyMode mode = !IsRaised ? GameBoyMode.Closed : _menu ? GameBoyMode.Menu : GameBoyMode.Playing;
        if (mode == _reported && (mode == GameBoyMode.Closed || host.CartName.Is(_reportedCart.Span))) return;
        if (!ServerLink.GameBoyActive(mode, host.CartName.Span)) return;
        _reported = mode;
        _reportedCart.Set(host.CartName.Span);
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
        if (_watching) { DrawConsole(c, c.Width - 190f, 60f, 128f, c.State.GameBoy.Player1Buttons); return; }
        if (!IsRaised) return;
        // The menu needs a screen to be on, whatever the view.
        if (_view == View.Large || (_menu && _view == View.Model)) DrawConsole(c, c.Width * 0.5f - 150f, 32f, 300f, _player1);
        else if (_view == View.Corner) DrawConsole(c, c.Width - 230f, c.Height - 370f, 176f, _player1);
        DrawHint(c);
    }

    private static readonly string[] s_views = ["LARGE", "CORNER", "ON THE WEAPON"];

    private void DrawConsole(FrameContext c, float x, float y, float s, int buttons)
    {
        float unit = s / 128f, margin = 14f * unit, w = s + 2f * margin, h = s * 1.62f, left = x - margin, top = y - margin;
        Draw.Rect(left + 4f * unit, top + 4f * unit, w, h, 0x00000070);
        Draw.Rect(left, top, w, h, 0xC4BFB4FF);
        Draw.Rect(left, top, w, 2f * unit, 0xE6E2D8FF);
        Draw.Rect(left, top + h - 3f * unit, w, 3f * unit, 0x8A857AFF);
        Draw.Rect(x - 6f * unit, y - 6f * unit, s + 12f * unit, s + 12f * unit, 0x55586AFF);
        bool on = host.HasPicture && !_paused;
        Draw.Rect(x - 4.5f * unit, y + s * 0.45f, 2.5f * unit, 2.5f * unit, on ? 0xFF3020FF : 0x501810FF);
        Draw.Rect(x, y, s, s, 0x0A0A0AFF);
        if (host.HasPicture && host.Texture.IsValid) Draw.DynamicTex(host.Texture, x, y, s, s);
        if (_menu) DrawMenu(x, y, s);
        else if (!host.HasPicture && !_watching)
        {
            HudDraw.TextFitted(x + 4f, y + s * 0.4f, 8f * unit, s - 8f, 0xFFF1E8FF, host.Message.IsEmpty ? "NO CARTRIDGE" : host.Message.Span, centered: true);
            HudDraw.TextFitted(x + 4f, y + s * 0.5f, 6f * unit, s - 8f, 0x83769CFF, "Alt-fire: menu", centered: true);
        }
        else if (_paused && !_watching)
        {
            Draw.Rect(x, y, s, s, 0x00000090);
            HudDraw.TextCentered(x + s * 0.5f, y + s * 0.45f, 12f * unit, 0xFFF1E8FF, "PAUSED");
        }

        float line = y + s + 9f * unit;
        ReadOnlySpan<char> cart = _watching ? c.State.GameBoy.Cart.Span : host.CartName.Span;
        HudDraw.TextFitted(x, line, 8f * unit, s * 0.72f, 0x303A8CFF, cart);
        if (host.Muted) HudDraw.TextRight(x + s, line, 7f * unit, 0xB02020FF, "MUTE");
        if (_watching)
        {
            Draw.Rect(left, top - 18f, w, 16f, 0x000000A0);
            Span<char> text = stackalloc char[64];
            LineBuilder badge = new(text);
            badge.Add("WATCHING ");
            badge.Add(c.State.GameBoy.OwnerName.Span);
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

    private void DrawMenu(float x, float y, float s)
    {
        Draw.Rect(x, y, s, s, 0x1D2B53F0);
        float row = s / (VisibleRows + 2f), size = row * 0.72f;
        HudDraw.TextFitted(x + 6f, y + row * 0.2f, size, s - 12f, 0xFFEC27FF, "GAME BOY", centered: true);
        int rows = Actions + host.Carts.Length, first = Math.Clamp(_row - VisibleRows / 2, 0, Math.Max(0, rows - VisibleRows));
        Span<char> text = stackalloc char[96];
        for (int i = first; i < Math.Min(rows, first + VisibleRows); i++)
        {
            float top = y + row * (1.3f + i - first);
            if (i == _row) Draw.Rect(x + 3f, top - row * 0.08f, s - 6f, row * 0.95f, 0xFF004DFF);
            LineBuilder line = new(text);
            switch (i)
            {
                case Resume: line.Add("RESUME"); break;
                case Restart: line.Add("RESTART CARTRIDGE"); break;
                case Mute: line.Add(host.Muted ? "SOUND: OFF" : "SOUND: ON"); break;
                case ChangeView: line.Add("VIEW: "); line.Add(s_views[(int)_view]); break;
                case Lower: line.Add("PUT AWAY"); break;
                default: line.Add(i - Actions == host.CartIndex ? "> " : "  "); line.Add(host.Carts[i - Actions]); break;
            }
            HudDraw.TextFitted(x + 8f, top, size, s - 16f, i < Actions ? 0xFFF1E8FF : 0x29ADFFFF, line.Text);
        }
    }

    private void DrawHint(FrameContext c)
    {
        string hint = _menu ? "Up/Down: choose  |  Fire/Enter: select  |  Alt-fire: back"
            : "Move: D-pad  |  Z: O  |  Fire/X: X  |  [ ]: cartridge  |  P: pause  |  B: mute  |  V: view  |  Alt-fire: menu  |  Q: put away";
        float size = 11f, w = HudDraw.Measure(hint, size), x = (c.Width - w) * 0.5f, y = c.Height - 22f;
        Draw.Rect(x - 10f, y - 4f, w + 20f, size + 9f, Tint.Rgba(0.04f, 0.06f, 0.1f, 0.72f));
        HudDraw.Text(x, y, size, 0xEBF0E0FF, hint);
    }
}
