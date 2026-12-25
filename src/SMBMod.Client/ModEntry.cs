using System.Runtime.InteropServices;
using SMBMod.Client.Logic;
using SMBMod.Client.Ui;
using SMBMod.Shared;
using Vortex.Modding;

namespace SMBMod.Client;

/// <summary>
/// The module's exports. An exception that left one of them would abort the module, and the client disables a
/// mod that aborts, so each catches everything: a fault costs one frame or one message, not the HUD.
/// </summary>
public static unsafe class ModEntry
{
    private const int MaxLoggedErrors = 8;

    private static SmbClient? s_client;
    private static int s_errors;

    [UnmanagedCallersOnly(EntryPoint = "mod_init")]
    public static void Init()
    {
        try
        {
            SmbClient client = new();
            client.Init();
            s_client = client;
            Mod.Log("SMBMod client loaded");
        }
        catch (Exception e) { Report("init", e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "mod_frame")]
    public static void Frame(float dt)
    {
        try
        {
            s_client?.Frame(float.IsFinite(dt) ? Math.Clamp(dt, 0f, 0.25f) : 0f);
        }
        catch (Exception e) { Report("frame", e); }
        // Also after a fault: what was recorded so far is whole commands, and must not pile up.
        try { Draw.Flush(); }
        catch (Exception e) { Report("draw", e); }
    }

    /// <summary>Memory for the client to write an event into; <see cref="Event"/> frees it. 0 = none left.</summary>
    [UnmanagedCallersOnly(EntryPoint = "mod_alloc")]
    public static int Alloc(int size)
    {
        try { return Mod.Alloc(size); }
        catch (Exception e) { Report("alloc", e); return 0; }
    }

    [UnmanagedCallersOnly(EntryPoint = "mod_event")]
    public static void Event(int id, IntPtr ptr, int len)
    {
        try
        {
            if (ptr != 0 && len >= 0) s_client?.Event(id, new ReadOnlySpan<byte>((void*)ptr, len));
        }
        catch (Exception e) { Report("event", e); }
        finally { if (ptr != 0) Mod.Free((int)ptr); }
    }

    [UnmanagedCallersOnly(EntryPoint = "mod_shutdown")]
    public static void Shutdown()
    {
        try
        {
            s_client?.Shutdown();
            s_client = null;
        }
        catch (Exception e) { Report("shutdown", e); }
    }

    private static void Report(string where, Exception e)
    {
        try
        {
            // The first few say what is wrong; a fault in every frame must not fill the log.
            if (s_errors++ < MaxLoggedErrors) Mod.Log($"SMBMod {where}: {e.GetType().Name}: {e.Message}", 2);
        }
        catch { /* Nothing is left to report it with. */ }
    }
}

/// <summary>The client half of the mod: decides who has the player's input, and draws the parts in order.</summary>
internal sealed class SmbClient
{
    private readonly FrameContext _context = new();
    private readonly QuakeSbar _bar = new();
    private readonly QuakeCrosshair _crosshair = new();
    private readonly QuakePowerupsHud _powerups = new();
    private readonly QuakeShopUi _shop = new();
    private readonly QuakeRadialMenu _radial = new();
    private readonly QuakeVotingUi _vote = new();
    private readonly QuakeHordeHud _horde = new();
    private readonly QuakeShownames _names = new();
    private readonly QuakeViewEffects _effects = new();
    private readonly GameBoyHostAdapter _gameBoyHost;
    private readonly GameBoyOverlay _gameBoy;
    private ModInputCapture _capture;
    private long _frames, _allocated, _keyAllocated;
    private int _rejectedLogged;

    public SmbClient()
    {
        _gameBoyHost = new GameBoyHostAdapter();
        _gameBoy = new GameBoyOverlay(_gameBoyHost);
    }

    public void Init()
    {
        Art.Load();
        _gameBoyHost.Init();
        // The first state reads and command decoder invocation also pay for the host's JIT.
        // Prime both without consuming input, advancing the game or drawing visible pixels.
        _context.Begin(0);
        Draw.Rect(0, 0, 1, 1, 0);
        Draw.Text(0, 0, 0, 1, 0, " ");
        Draw.Line(0, 0, 1, 1, 1, 0);
        if (Art.GameBoyIcon != 0) Draw.Pic(Art.GameBoyIcon, 0, 0, 1, 1, 0);
        if (_gameBoyHost.Texture.IsValid) Draw.DynamicTex(_gameBoyHost.Texture, 0, 0, 1, 1, 0);
        Draw.Flush();
        _bar.Compact = Mod.TryGetCvar("hud_smb_compact", out string compact) && compact is not ("" or "0");
    }

    public void Event(int id, ReadOnlySpan<byte> payload)
    {
        // Below zero are the client's own events. No server can send them.
        if (id < 0)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            if (id == ModClientEvent.Key) _gameBoyHost.Key(payload);
            else if (id == ModClientEvent.Text) _gameBoyHost.Text(payload);
            _keyAllocated += GC.GetAllocatedBytesForCurrentThread() - before;
            return;
        }
        if (id is SmbNetEvents.GameBoyState or SmbNetEvents.GameBoyScreenDelta or SmbNetEvents.GameBoyAudioHint)
        {
            _gameBoyHost.Receive(id, payload);
            return;
        }
        ClientState state = _context.State;
        if (state.Receive(id, payload) && id == SmbNetEvents.MusicChange)
        {
            // Only play files supplied in this mod pack. The SDK offers one-shot voices, not a music mixer.
            var music = state.Music;
            if (music.Volume > 0 && music.Track.StartsWith("music/", StringComparison.Ordinal)
                && SMBMod.Pico8.P8CartParser.IsSafeRelativePath(music.Track)
                && Array.IndexOf(Mod.ListData("music/"), music.Track) >= 0)
            {
                int asset = Mod.Asset(AssetKind.Sound, music.Track);
                if (asset != 0) Draw.Sound(asset, 7, Math.Clamp(music.Volume, 0, 1));
            }
        }
        if (state.Rejected == _rejectedLogged || _rejectedLogged >= 5) return;
        _rejectedLogged = state.Rejected;
        Mod.Log("SMBMod: a server message did not decode (is the server's version of the mod different?)", 1);
    }

    public void Frame(float dt)
    {
        long before = GC.GetAllocatedBytesForCurrentThread();
        FrameContext c = _context;
        c.Begin(dt);

        // One holder of the player's input at a time: the Game Boy, then the shop, then the wheel.
        c.MenuOpen = _shop.IsOpen || _radial.IsOpen;
        // While the console or chat has the keyboard, or the window is not in front, releases come late.
        if ((c.Input.CaptureFlags & Keyboard) == 0) _gameBoyHost.ReleaseKeys();
        // The Q press that lowers the Game Boy also means "open wheel". Only its owner gets it.
        bool wasRaised = _gameBoy.IsRaised;
        _gameBoy.Update(c);
        c.GameBoyRaised = _gameBoy.IsRaised;
        _shop.Update(c, !_gameBoy.IsRaised && !_radial.IsOpen);
        _radial.Update(c, !wasRaised && !_gameBoy.IsRaised && !_shop.IsOpen);
        _vote.Update(c);
        c.MenuOpen = _shop.IsOpen || _radial.IsOpen;
        SetCapture(_gameBoy.IsRaised ? Keyboard
                | (_gameBoyHost.Controller.WantsMouse && !_gameBoyHost.Controller.WantsPointerLock ? ModInputCapture.MouseCursor : 0)
            : c.MenuOpen ? ModInputCapture.GameplayKeys | ModInputCapture.MouseCursor : ModInputCapture.None);

        if (!_gameBoy.IsRaised && !c.MenuOpen)
        {
            if (c.Input.WasPressed(ModInputButtons.ToggleView)) _bar.Compact = !_bar.Compact;
            if (c.Input.WasPressed(ModInputButtons.Action2) && c.State.Champion.ChampionId != 0) ServerLink.ChampionAbility(0);
        }

        _bar.Update(c);
        _crosshair.Update(c);
        _powerups.Update(c);
        _horde.Update(c);
        _effects.Update(c);
        Render(c);

        // The first second fills caches and grows buffers; after it a frame should allocate nothing.
        if (++_frames > 60) _allocated += GC.GetAllocatedBytesForCurrentThread() - before;
    }

    private void Render(FrameContext c)
    {
        if (!c.HudHidden && (c.HasPlayer || c.State.HasHud))
        {
            _effects.Render(c);
            _names.Render(c);
            _crosshair.Render(c);
            _powerups.Render(c);
            _horde.Render(c);
            _bar.Render(c);
        }
        var fade = c.State.Screen;
        if (fade.Alpha > 0)
        {
            float progress = fade.Seconds > 0 ? Math.Min(1, c.State.ScreenAge / fade.Seconds) : 1;
            float alpha = fade.FogDensity > 0 ? Math.Min(0.6f, fade.FogDensity * 100) : fade.Alpha;
            Draw.Rect(0, 0, c.Width, c.Height, Tint.Rgba(fade.Red, fade.Green, fade.Blue, alpha * progress));
        }
        QuakeCenterPrint.Render(c);
        _gameBoy.Render(c);
        _vote.Render(c);
        _radial.Render(c);
        _shop.Render(c);
    }

    /// <summary>What the raised Game Boy takes. A client from before typed text ignores the second flag.</summary>
    private const ModInputCapture Keyboard = ModInputCapture.GameplayKeys | ModInputCapture.TextInput;

    private void SetCapture(ModInputCapture capture)
    {
        if (capture == _capture) return;
        // The client does not tell a mod that gave the keyboard back about keys let go after that.
        if ((capture & ModInputCapture.TextInput) == 0) _gameBoyHost.ReleaseKeys();
        _capture = capture;
        Mod.SetInputCapture(capture);
    }

    public void Shutdown()
    {
        SetCapture(ModInputCapture.None);
        _gameBoyHost.Shutdown();
        Mod.Log($"SMBMod client stopped: {_frames} frames, {_allocated} bytes allocated while drawing, {_keyAllocated} by keys");
    }
}
