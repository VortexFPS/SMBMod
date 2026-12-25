using System.Text;
using SMBMod.Shared;
using SMBMod.Shared.GameBoy;

namespace SMBMod.Pico8;

/// <summary>Sounds of the Game Boy itself. The host plays them from its own sound files.</summary>
public enum GameBoySound : byte { PowerOn, Blip }

/// <summary>Where the raised Game Boy's picture goes.</summary>
public enum GameBoyView : byte
{
    /// <summary>Large in the middle of the screen.</summary>
    Centered,
    /// <summary>Small in the lower right corner.</summary>
    Corner,
    /// <summary>Only on the screen of the weapon model.</summary>
    Weapon,
}

/// <summary>Keys that are for the Game Boy and not for its cartridge.</summary>
[Flags]
public enum GameBoyKeys
{
    None = 0,
    /// <summary>Opens and closes the menu (Enter or secondary fire).</summary>
    Menu = 1,
    /// <summary>PICO-8's pause button (P): opens the menu unless the cartridge wants it for itself.</summary>
    Pause = 2,
    /// <summary>Chooses in the menu, beside O and X (fire).</summary>
    Confirm = 4,
    /// <summary>One level up in the menu (R or Backspace).</summary>
    Back = 8,
    /// <summary>Marks a cartridge as a favourite.</summary>
    Favorite = 16,
    NextCart = 32,
    PreviousCart = 64,
    Mute = 128,
    /// <summary>Goes to the next <see cref="GameBoyView"/>.</summary>
    View = 256,
    /// <summary>Puts the Game Boy away.</summary>
    Lower = 512,
}

/// <summary>
/// The player's input for one update: what is held down now. The controller finds out itself what is newly pressed.
/// </summary>
public struct GameBoyInput
{
    /// <summary>Buttons as in btn(): left 1, right 2, up 4, down 8, O 16, X 32.</summary>
    public int Player1, Player2;
    public GameBoyKeys Keys;
    /// <summary>Press edges already detected by the host, including two taps on consecutive frames.</summary>
    public GameBoyKeys PressedKeys;

    /// <summary>The mouse in screen pixels, 0 to 127; see <see cref="GameBoyController.PointAt"/>.</summary>
    public int MouseX, MouseY;
    /// <summary>1 left, 2 right, 4 middle.</summary>
    public int MouseButtons;
    /// <summary>Movement since the last update, for cartridges that lock the pointer.</summary>
    public int MouseDeltaX, MouseDeltaY;
    /// <summary>Wheel steps since the last update; positive is up.</summary>
    public float Wheel;
}

/// <summary>What the Game Boy needs from the game around it.</summary>
public interface IGameBoyHost
{
    /// <summary>Sends a message to the server. False when it was dropped, for example by the rate limit.</summary>
    bool SendToServer(ReadOnlySpan<byte> message);

    void PlaySound(GameBoySound sound, float volume);
}

/// <summary>
/// The Game Boy weapon: a PICO-8 that is raised to the face to play, with a cartridge menu on its own screen, and lowered
/// to throw cartridges. Call <see cref="Update"/> once per frame, then show <see cref="Rgba"/> if it returned true and
/// play what <see cref="ReadAudio"/> gives.
/// </summary>
/// <remarks>
/// An update never runs more than <see cref="MaxInstructionsPerFrame"/> instructions, whatever the cartridge does:
/// a slow cartridge slows down, and the game around it does not.
/// </remarks>
public sealed class GameBoyController
{
    public const int SampleRate = P8Audio.SampleRate;
    public const string DefaultCart = "elephant";

    private const float RaiseSpeed = 3.6f, LowerSpeed = 4.2f, CornerSpeed = 4.8f, RecoilSpeed = 3.8f;
    private const float BootSeconds = 1.1f;
    private const float LoweredRate = 10;
    private const int MaxFramesPerUpdate = 4;
    // At most this much sound is made up after a hitch.
    private const float MaxAudioSeconds = 0.1f;

    // A client mod may send 20 messages and 8 KiB a second. The picture gets 8 messages and 6 KiB of that.
    private const float ScreenInterval = 0.125f, SyncInterval = 0.2f, StatusInterval = 0.25f, KeyInterval = 30f, LaunchInterval = 0.5f;
    private const int ScreenMessageSize = 768;

    private const int GameButtons = 63, MenuButtons = P8Input.O | P8Input.X;

    private readonly IGameBoyHost _host;
    private readonly GameBoyCatalog _catalog;
    private readonly GameBoyMenu _menu;
    private readonly GameBoyCanvas _canvas = new();
    private readonly byte[] _shown = new byte[P8Renderer.PixelCount];
    private readonly byte[] _rgba = new byte[P8Renderer.RgbaSize];
    private readonly byte[] _message = new byte[GameBoyProtocol.MaxToServer];

    private bool _menuOpen, _canvasStale = true, _frameChanged = true, _frameUnfinished;
    private bool _equipped, _raised, _poweredOn;
    private float _bootLeft;
    private float _frameTime, _audioOwed;
    private float _raise, _corner, _recoil;

    private GameBoyKeys _previousKeys;
    private int _previousButtons;
    private int _swallowed;
    private bool _pausePulse;
    private float _wheel;

    private int _framesCounted, _framesPerSecond;
    private float _fpsTime;

    private Screen _drawn = (Screen)255;
    private int _drawnDetail;

    // network
    private readonly GameBoyScreenEncoder _encoder = new();
    private readonly GameBoyAudioCue[] _cues = new GameBoyAudioCue[GameBoyProtocol.MaxCues];
    private int _cueCount;
    private byte _session;
    private bool _watched;
    private float _screenWait, _syncWait, _statusWait, _keyWait, _launchWait;
    private GameBoyStatus _reported = new(GameBoyMode.Closed, 0, GameBoyFlags.None, "");
    private GameBoyButtons _buttons, _sentButtons;
    private byte _shot;
    private string _cartName = "";
    private string _cartPath = "";

    private enum Screen : byte { Empty, Boot, Loading, Game, Menu, Watched }

    public GameBoyController(IP8CartSource carts, IP8Storage storage, IGameBoyHost host)
    {
        _host = host;
        Library = new P8CartLibrary(carts);
        Console = new P8Console(Library, storage) { SfxCalled = OnSfx, MusicCalled = OnMusic };
        Watcher = new GameBoyWatcher(Library) { SoundCalled = sound => _host.PlaySound(sound, 0.75f) };
        _catalog = new GameBoyCatalog(Library, storage);
        _menu = new GameBoyMenu(_catalog, Console);
        _catalog.Refresh();
        P8Renderer.ToRgba(_shown, _rgba);
    }

    public P8Console Console { get; }
    public P8CartLibrary Library { get; }

    /// <summary>Another player's Game Boy, shown instead of the own one while that is lowered.</summary>
    public GameBoyWatcher Watcher { get; }

    // ---- settings

    /// <summary>Most instructions one <see cref="Update"/> runs, over all frames it catches up on.</summary>
    public int MaxInstructionsPerFrame { get; set; } = 200_000;

    public float Volume { get; set; } = 0.75f;
    public bool Muted { get; set; }
    public GameBoyView View { get; set; }

    /// <summary>The player is a spectator with a Game Boy of their own; the menu then offers the corner view.</summary>
    public bool IsSpectator { get; set; }

    /// <summary>This player's slot. Server messages about it concern the own Game Boy.</summary>
    public int LocalSlot { get; set; } = -1;

    // ---- state

    public bool IsMenuOpen => _menuOpen;

    /// <summary>True while the Game Boy is held to the face and takes the player's keys.</summary>
    public bool IsRaised => _raised;

    /// <summary>The Game Boy is the weapon in hand. While it is lowered, its cartridge goes on slowly without input.</summary>
    public bool IsEquipped
    {
        get => _equipped;
        set
        {
            if (value == _equipped) return;
            _equipped = value;
            if (value) return;
            Lower();
            Console.Flush();
        }
    }

    /// <summary>The running cartridge's path without extension, or empty.</summary>
    public string CartName
    {
        get
        {
            if (!ReferenceEquals(_cartPath, Console.CartPath))
            {
                _cartPath = Console.CartPath;
                _cartName = GameBoyCatalog.NameOf(_cartPath);
            }
            return _cartName;
        }
    }

    /// <summary>Every cartridge's path without extension, in the menu's order.</summary>
    public IReadOnlyList<string> Carts => _catalog.Names;

    /// <summary>The keyboard and mouse belong to the cartridge now, so the host should capture them.</summary>
    public bool WantsMouse => _raised && !_menuOpen && Console.State == P8State.Running && Console.Input.WantsMouse;
    /// <summary>The cartridge reads the keyboard, so letters are for it and not shortcuts of the Game Boy.</summary>
    public bool WantsKeyboard => WantsMouse && Console.Input.UsesKeyboard;
    public bool WantsPointerLock => WantsMouse && Console.Input.WantsPointerLock;

    /// <summary>The cartridge reads the second player's directions, so keys used for them are no longer player 1's.</summary>
    public bool UsesPlayer2Directions => Console.Input.UsesPlayer2Directions;

    /// <summary>0 lowered to 1 raised, eased, for the weapon's pose.</summary>
    public float RaiseAmount => Ease(_raise);
    /// <summary>0 centred to 1 in the corner, eased.</summary>
    public float CornerAmount => Ease(_corner);
    /// <summary>1 when a cartridge was just thrown, falling to 0.</summary>
    public float Recoil => _recoil * _recoil;

    public bool IsWatching => !_raised && Watcher.Slot >= 0;

    /// <summary>The picture as 128x128 RGBA8 pixels, for DynamicTexture.Update.</summary>
    public ReadOnlySpan<byte> Rgba => _rgba;

    /// <summary>The same picture as display colours 0-31.</summary>
    public ReadOnlySpan<byte> Pixels => _shown;

    private static float Ease(float t) => t * t * (3 - 2 * t);

    // ---- what the player does with it

    /// <summary>Reads the list of cartridges again.</summary>
    public void RefreshCarts()
    {
        _catalog.Refresh();
        _canvasStale = true;
    }

    /// <summary>Raises the Game Boy to play. The first time it is switched on, with the default cartridge if none is in.</summary>
    public void Raise()
    {
        if (_raised) return;
        _raised = true;
        SwallowHeld();
        if (_poweredOn) return;
        PowerOn();
    }

    /// <summary>Lowers it. The cartridge stays in.</summary>
    public void Lower()
    {
        if (!_raised) return;
        _raised = _menuOpen = false;
        _buttons = default;
        ReleaseDevices();
    }

    /// <summary>Asks the server to throw the current cartridge. False while the last throw is still recent.</summary>
    public bool Launch()
    {
        if (_raised || !_equipped || _launchWait > 0) return false;
        EnsureCart();
        int length = GameBoyProtocol.WriteLaunchCart(_message, _shot, CartName);
        if (length == 0 || !_host.SendToServer(_message.AsSpan(0, length))) return false;
        _shot++;
        _launchWait = LaunchInterval;
        _recoil = 1;
        return true;
    }

    /// <summary>Puts in a cartridge by name or path. False when there is none.</summary>
    public bool LoadCart(string name)
    {
        if (_catalog.PathOf(name) is not { } path) return false;
        Console.Load(path);
        _catalog.NotePlayed(GameBoyCatalog.NameOf(path));
        CloseMenu();
        _frameChanged = true;
        return true;
    }

    public void ToggleMenu()
    {
        if (!_raised) return;
        Play(GameBoySound.Blip, 0.65f);
        if (_menuOpen) CloseMenu();
        else OpenMenu();
    }

    /// <summary>Frees the console and saves what the cartridge stored. Call before the Game Boy goes away for good.</summary>
    public void TurnOff()
    {
        Lower();
        Console.TurnOff();
        _poweredOn = false;
        _bootLeft = 0;
    }

    private void PowerOn()
    {
        _poweredOn = true;
        _bootLeft = BootSeconds;
        Play(GameBoySound.PowerOn, 0.85f);
        EnsureCart();
    }

    private void EnsureCart()
    {
        if (Console.State != P8State.Off) return;
        if (_catalog.PathOf(DefaultCart) is { } path) Console.Load(path);
        else if (Library.Paths.Count > 0) Console.Load(Library.Paths[0]);
    }

    private void StepCart(int direction)
    {
        int count = _catalog.Names.Count;
        if (count == 0) return;
        int index = _catalog.IndexOf(CartName);
        LoadCart(_catalog.Names[((index < 0 ? 0 : index + direction) % count + count) % count]);
        Play(GameBoySound.Blip, 0.6f);
    }

    private void OpenMenu()
    {
        _menuOpen = true;
        _canvasStale = true;
        _menu.Open();
        ReleaseDevices();
    }

    private void CloseMenu()
    {
        if (!_menuOpen) return;
        _menuOpen = false;
        _frameChanged = true;
        SwallowHeld();
    }

    /// <summary>Buttons held now do not reach the cartridge until they are let go: they were meant for the menu.</summary>
    private void SwallowHeld() => _swallowed = MenuButtons;

    private void ReleaseDevices()
    {
        P8Input input = Console.Input;
        input.Mouse = 0;
        input.ReleaseKeys();
    }

    private void Play(GameBoySound sound, float volume)
    {
        if (!Muted) _host.PlaySound(sound, volume);
        AddCue(new GameBoyAudioCue(GameBoyAudioCueKind.Interface, (sbyte)sound, 0, 0, 0));
    }

    // ---- keyboard, for cartridges that switch it on

    /// <summary>
    /// A key went down or up. The number is an SDL scancode. With <paramref name="repeat"/> the keyboard repeats a held
    /// key: that types again, but does not press a key whose first press the cartridge never saw.
    /// </summary>
    public void SetKey(int scancode, bool down, bool repeat = false)
    {
        P8Input input = Console.Input;
        if (down && (!WantsMouse || repeat && !input.IsKeyDown(scancode))) return;
        input.SetKey(scancode, down);
        const int Enter = 40, Backspace = 42, Tab = 43, Delete = 76, KeypadEnter = 88;
        byte typed = scancode switch { Enter or KeypadEnter => 13, Backspace or Delete => 8, Tab => 9, _ => 0 };
        if (down && typed != 0) input.Type(typed);
    }

    /// <summary>Lets go of every key, for when the host no longer hears about releases.</summary>
    public void ReleaseKeys() => Console.Input.ReleaseKeys();

    /// <summary>The player typed text. Capital letters become PICO-8's symbols, as on its own keyboard.</summary>
    public void TypeText(string text) => TypeText(Encoding.UTF8.GetBytes(text));

    /// <summary>The same for UTF-8 text, without allocating.</summary>
    public void TypeText(ReadOnlySpan<byte> utf8)
    {
        if (!WantsMouse) return;
        while (!utf8.IsEmpty)
        {
            Rune.DecodeFromUtf8(utf8, out Rune rune, out int used);
            utf8 = utf8[used..];
            if (!P8Charset.TryFromRune(rune, out byte c) || c is < 32 or 127) continue;
            Console.Input.Type(c is >= (byte)'A' and <= (byte)'Z' ? (byte)(c - 'A' + 128) : c);
        }
    }

    // ---- each frame

    /// <summary>Lets <paramref name="dt"/> seconds pass. True when the picture changed.</summary>
    public bool Update(float dt, in GameBoyInput input)
    {
        dt = float.IsFinite(dt) ? Math.Clamp(dt, 0, 0.25f) : 0;
        Animate(dt);
        _launchWait -= dt;

        GameBoyKeys pressed = input.PressedKeys | (input.Keys & ~_previousKeys);
        int buttons = input.Player1 & GameButtons, pressedButtons = buttons & ~_previousButtons;
        _previousKeys = input.Keys;
        _previousButtons = buttons;
        if (_raised) HandleKeys(dt, input, pressed, buttons, pressedButtons);

        Advance(dt, input, buttons);
        bool changed = Compose();
        if (changed) P8Renderer.ToRgba(_shown, _rgba);
        Communicate(dt);
        return changed;
    }

    private void Animate(float dt)
    {
        _raise = _raised ? Math.Min(1, _raise + dt * RaiseSpeed) : Math.Max(0, _raise - dt * LowerSpeed);
        _corner = View == GameBoyView.Corner ? Math.Min(1, _corner + dt * CornerSpeed) : Math.Max(0, _corner - dt * CornerSpeed);
        _recoil = Math.Max(0, _recoil - dt * RecoilSpeed);
    }

    private void HandleKeys(float dt, in GameBoyInput input, GameBoyKeys pressed, int buttons, int pressedButtons)
    {
        if ((pressed & GameBoyKeys.Mute) != 0) ToggleSound();
        if ((pressed & GameBoyKeys.View) != 0)
        {
            View = (GameBoyView)(((int)View + 1) % 3);
            _canvasStale = true;
        }
        if ((pressed & GameBoyKeys.Lower) != 0)
        {
            Lower();
            return;
        }
        if ((pressed & GameBoyKeys.Menu) != 0)
        {
            ToggleMenu();
            return;
        }
        if (_menuOpen)
        {
            HandleMenu(dt, input, pressed, buttons, pressedButtons);
            return;
        }
        if ((pressed & GameBoyKeys.Pause) != 0 && !Console.Input.WantsMouse)
        {
            if (Console.SuppressesPause)
            {
                Console.Memory.Ram[P8Memory.SuppressPause] = 0;
                _pausePulse = true;
            }
            else ToggleMenu();
            return;
        }
        if ((pressed & GameBoyKeys.NextCart) != 0) StepCart(1);
        else if ((pressed & GameBoyKeys.PreviousCart) != 0) StepCart(-1);
    }

    private void HandleMenu(float dt, in GameBoyInput input, GameBoyKeys pressed, int buttons, int pressedButtons)
    {
        _menu.IsSpectator = IsSpectator;
        bool confirm = (pressed & GameBoyKeys.Confirm) != 0 || (pressedButtons & MenuButtons) != 0;
        var keys = new GameBoyMenuInput((pressedButtons & P8Input.Up) != 0, (pressedButtons & P8Input.Down) != 0,
            (buttons & P8Input.Up) != 0, (buttons & P8Input.Down) != 0, (pressedButtons & P8Input.Left) != 0,
            (pressedButtons & P8Input.Right) != 0, confirm, (pressed & GameBoyKeys.Back) != 0, (pressed & GameBoyKeys.Favorite) != 0);
        GameBoyMenuCommand command = _menu.Update(dt, keys);
        if (command == GameBoyMenuCommand.None) return;
        _canvasStale = true;
        Play(GameBoySound.Blip, confirm ? 0.75f : 0.5f);
        switch (command)
        {
            case GameBoyMenuCommand.Resume:
                CloseMenu();
                break;
            case GameBoyMenuCommand.Lower:
                Lower();
                break;
            case GameBoyMenuCommand.Restart:
                Console.Restart();
                CloseMenu();
                break;
            case GameBoyMenuCommand.ToggleSound:
                ToggleSound();
                break;
            case GameBoyMenuCommand.ToggleCorner:
                View = View == GameBoyView.Corner ? GameBoyView.Centered : GameBoyView.Corner;
                break;
            case GameBoyMenuCommand.GoBack:
                Console.GoBack();
                CloseMenu();
                break;
            case GameBoyMenuCommand.CartItem:
                int mask = (confirm ? GameBoyMenu.ConfirmMask : 0) | pressedButtons & (P8Input.Left | P8Input.Right);
                if (!Console.ActivateMenuItem(_menu.ChosenItem, mask)) CloseMenu();
                break;
            case GameBoyMenuCommand.Launch:
                LoadCart(_menu.ChosenCart);
                break;
        }
    }

    private void ToggleSound()
    {
        Muted = !Muted;
        _canvasStale = true;
    }

    // ---- running the cartridge

    private void Advance(float dt, in GameBoyInput input, int buttons)
    {
        if (!_poweredOn && _equipped && Console.State == P8State.Off)
        {
            // Its screen can be seen in the hand before it is first raised.
            EnsureCart();
        }
        _bootLeft = Math.Max(0, _bootLeft - dt);
        bool visible = _equipped || _raised || _raise > 0;
        if (Console.State == P8State.Loading && visible) _frameChanged |= Console.Step();

        bool runs = visible && !_menuOpen && _bootLeft <= 0 && Console.State is P8State.Running or P8State.Stopped;
        _swallowed &= buttons;
        P8Input keys = Console.Input;
        bool controls = _raised && !_menuOpen;
        keys.Player1 = controls ? buttons & ~_swallowed : 0;
        keys.Player2 = controls ? input.Player2 & GameButtons : 0;
        _buttons = new GameBoyButtons((byte)keys.Player1, (byte)keys.Player2);
        if (WantsMouse)
        {
            keys.MouseX = Math.Clamp(input.MouseX, 0, P8Renderer.Width - 1);
            keys.MouseY = Math.Clamp(input.MouseY, 0, P8Renderer.Height - 1);
            keys.Mouse = input.MouseButtons & 7;
            keys.MoveMouse(input.MouseDeltaX, input.MouseDeltaY);
            _wheel += float.IsFinite(input.Wheel) ? Math.Clamp(input.Wheel, -100, 100) : 0;
            keys.Scroll((int)_wheel);
            _wheel -= (int)_wheel;
        }
        if (!runs)
        {
            _frameTime = 0;
            // 0x5f2f = 2 lets the sound go on behind the menu.
            bool plays = _menuOpen && Console.State == P8State.Running && Console.Memory.Ram[P8Memory.MusicPause] == 2;
            _audioOwed = plays ? AddAudio(dt) : 0;
        }
        else
        {
            _audioOwed = AddAudio(dt);
            RunFrames(dt);
            CountFrames(dt);
        }
        if (IsWatching && !runs) _audioOwed = Watcher.IsAudible ? AddAudio(dt) : 0;
    }

    private float AddAudio(float dt) => Math.Min(_audioOwed + dt * SampleRate, MaxAudioSeconds * SampleRate + dt * SampleRate);

    private void RunFrames(float dt)
    {
        // The first Lua slice coincides with starting audio and building the cartridge's globals.
        // Yield long main/_init routines sooner, without throttling ordinary update/draw frames.
        int left = Console.InInit ? Math.Min(MaxInstructionsPerFrame, 50_000) : MaxInstructionsPerFrame;
        float rate = _raised || _raise >= 0.05f ? Console.FrameRate : Math.Min(LoweredRate, Console.FrameRate);
        _frameTime = Math.Min(_frameTime + dt, MaxFramesPerUpdate / rate);
        for (int frames = 0; frames < MaxFramesPerUpdate && left > 0 && Console.State == P8State.Running;)
        {
            // Rounding must not cost a frame when the game runs at exactly the cartridge's rate.
            if (!_frameUnfinished && _frameTime < 1 / rate - 0.0005f) break;
            if (_pausePulse)
            {
                Console.Input.Player1 |= P8Input.Pause;
                _pausePulse = false;
            }
            Console.MaxInstructionsPerFrame = left;
            bool finished = Console.Step();
            Console.Input.Player1 &= GameButtons;
            left -= Console.InstructionsUsed;
            _frameUnfinished = !finished;
            if (!finished) break;
            _frameChanged = true;
            _frameTime = Math.Max(0, _frameTime - 1 / rate);
            _framesCounted++;
            frames++;
            if (!Console.PauseRequested) continue;
            Console.PauseRequested = false;
            if (_raised)
            {
                ToggleMenu();
                break;
            }
        }
        if (Console.State != P8State.Running) _frameUnfinished = false;
    }

    private void CountFrames(float dt)
    {
        _fpsTime += dt;
        if (_fpsTime < 1) return;
        _framesPerSecond = (int)(_framesCounted / _fpsTime + 0.5f);
        _framesCounted = 0;
        _fpsTime = 0;
    }

    /// <summary>
    /// Fills <paramref name="destination"/> with the sound that is due, 16-bit mono at <see cref="SampleRate"/>, and
    /// returns how many samples were written. Call after every <see cref="Update"/>, also while muted.
    /// </summary>
    public int ReadAudio(Span<short> destination)
    {
        int count = Math.Min((int)_audioOwed, destination.Length);
        if (count <= 0) return 0;
        _audioOwed -= count;
        float volume = float.IsFinite(Volume) ? Math.Clamp(Volume, 0, 1) : 0;
        bool silent = Muted || volume == 0;
        bool own = !IsWatching || !Watcher.IsAudible;
        if (silent)
        {
            if (own) Console.Audio.Skip(count);
            else Watcher.Skip(count);
            return 0;
        }
        if (own)
        {
            Console.Audio.Volume = volume;
            Console.Audio.Render(destination[..count]);
        }
        else Watcher.Render(destination[..count], volume);
        return count;
    }

    // ---- the picture

    /// <summary>Brings <see cref="_shown"/> up to date. True when it changed.</summary>
    private bool Compose()
    {
        Screen screen = IsWatching && Watcher.Status.Mode != GameBoyMode.Closed && Watcher.HasPicture ? Screen.Watched
            : _menuOpen ? Screen.Menu
            : _bootLeft > 0 ? Screen.Boot
            : Console.State switch { P8State.Off => Screen.Empty, P8State.Loading => Screen.Loading, _ => Screen.Game };
        int detail = screen switch
        {
            Screen.Boot => (int)((BootSeconds - _bootLeft) * 60),
            Screen.Loading => Console.LoadProgress,
            Screen.Menu => _framesPerSecond,
            _ => 0,
        };
        bool stale = screen != _drawn || detail != _drawnDetail || screen switch
        {
            Screen.Watched => Watcher.Changed,
            Screen.Game => _frameChanged,
            _ => _canvasStale,
        };
        if (!stale) return false;
        (_drawn, _drawnDetail) = (screen, detail);
        ReadOnlySpan<byte> picture;
        switch (screen)
        {
            case Screen.Watched:
                Watcher.Changed = false;
                picture = Watcher.Pixels;
                break;
            case Screen.Game:
                _frameChanged = false;
                picture = Console.Pixels;
                break;
            default:
                _canvasStale = false;
                if (screen == Screen.Menu)
                {
                    (_menu.IsSpectator, _menu.Muted, _menu.Corner) = (IsSpectator, Muted, View == GameBoyView.Corner);
                    _menu.Draw(_canvas, _framesPerSecond);
                }
                else if (screen == Screen.Boot) DrawBoot(detail);
                else DrawStatus(screen);
                picture = _canvas.Pixels;
                break;
        }
        if (picture.SequenceEqual(_shown)) return false;
        picture.CopyTo(_shown);
        return true;
    }

    private void DrawBoot(int frame)
    {
        // The name slides down to the middle, as on the real one, while the cartridge loads.
        int y = Math.Min(56, frame * 56 / 32);
        _canvas.Rect(0, 0, 128, 128, 0);
        for (int i = 0; i < 8; i++) _canvas.Rect(32 + i * 8, y + 10, 8, 2, (byte)(8 + i));
        _canvas.Text(34, y, "SMB // GAME BOY", 7);
        if (frame >= 34) _canvas.Text(50, 76, "PICO-8", 6);
    }

    private void DrawStatus(Screen screen)
    {
        _canvas.Rect(0, 0, 128, 128, 1);
        _canvas.Rect(2, 2, 124, 124, 0);
        _canvas.Rect(2, 2, 124, 13, 3);
        _canvas.Text(6, 6, "GAME BOY // PICO-8", 7);
        if (screen == Screen.Loading)
        {
            string name = P8Cart.BaseName(Console.CartPath);
            _canvas.Text(6, 26, "LOADING", 10);
            _canvas.Text(6, 38, name.Length > 28 ? name[..28] : name, 6);
            _canvas.Rect(10, 62, 108, 10, 5);
            _canvas.Rect(12, 64, 104, 6, 0);
            _canvas.Rect(12, 64, 104 * Console.LoadProgress / 100, 6, 11);
        }
        else _canvas.Text(6, 26, "NO CARTRIDGE LOADED", 10);
        _canvas.Text(6, 114, "ALT-FIRE: MENU", 12);
    }

    /// <summary>
    /// The picture with at most 16 colours: positions 0-15 in <paramref name="palette"/>, whose entries are PICO-8 colour
    /// numbers (0-15 and 128-143). A picture with more colours loses the ones that appear last to the nearest others.
    /// </summary>
    public void CopyIndexed(Span<byte> pixels, Span<byte> palette)
    {
        Span<byte> positions = stackalloc byte[32]; // display colour -> position + 1
        positions.Clear();
        palette[..16].Clear();
        int count = 0;
        for (int i = 0; i < _shown.Length; i++)
        {
            int color = _shown[i];
            if (positions[color] == 0)
            {
                if (count < 16)
                {
                    palette[count] = (byte)(color & 15 | (color & 16) << 3);
                    positions[color] = (byte)++count;
                }
                else positions[color] = (byte)(Nearest(color, palette) + 1);
            }
            pixels[i] = (byte)(positions[color] - 1);
        }
    }

    private static int Nearest(int color, ReadOnlySpan<byte> palette)
    {
        int best = 0, shortest = int.MaxValue, rgb = P8Renderer.PaletteRgb[color];
        for (int i = 0; i < 16; i++)
        {
            int other = P8Renderer.PaletteRgb[palette[i] & 15 | (palette[i] & 128) >> 3];
            int r = (rgb >> 16) - (other >> 16), g = (rgb >> 8 & 255) - (other >> 8 & 255), b = (rgb & 255) - (other & 255);
            int distance = r * r + g * g + b * b;
            if (distance < shortest) (shortest, best) = (distance, i);
        }
        return best;
    }

    /// <summary>
    /// Where to draw the picture on a screen of this size: rising from below while it is raised, and gliding between the
    /// middle and the corner. Empty when it is only on the weapon.
    /// </summary>
    public (float X, float Y, float Size) GetScreenRect(float width, float height)
    {
        bool watching = IsWatching && Watcher.Status.Mode != GameBoyMode.Closed;
        float raise = watching ? 1 : RaiseAmount, corner = watching ? 1 : CornerAmount;
        if (raise <= 0 || !watching && View == GameBoyView.Weapon && !_menuOpen) return default;
        float shorter = Math.Min(width, height), size = shorter * (0.72f - 0.40f * corner), margin = shorter * 0.04f;
        float x = (width - size) / 2 * (1 - corner) + (width - size - margin) * corner;
        float y = (height - size) * 0.4f * (1 - corner) + (height - size - margin) * corner;
        return (x, y + (height - y) * (1 - raise), size);
    }

    /// <summary>Converts a position on the host's screen to the Game Boy's mouse position for <see cref="GameBoyInput"/>.</summary>
    public (int X, int Y) PointAt(float x, float y, float width, float height)
    {
        (float left, float top, float size) = GetScreenRect(width, height);
        // On the weapon alone there is no rectangle: the whole host screen stands for the picture.
        if (size <= 0) return (Pixel(x / Math.Max(1, width)), Pixel(y / Math.Max(1, height)));
        return (Pixel((x - left) / size), Pixel((y - top) / size));

        static int Pixel(float t) => float.IsFinite(t) ? Math.Clamp((int)(t * P8Renderer.Width), 0, P8Renderer.Width - 1) : 0;
    }

    // ---- the server

    /// <summary>Takes a Game Boy message from the server. False when it is not one or is of no use here.</summary>
    public bool Receive(int messageId, ReadOnlySpan<byte> payload)
    {
        if (messageId != SmbNetEvents.GameBoyState || payload.IsEmpty || payload[0] != LocalSlot) return Watcher.Receive(messageId, payload);
        if (!GameBoyProtocol.TryReadState(payload, out _, out GameBoyStatus status, out _)) return false;
        SetWatched((status.Flags & GameBoyFlags.Watched) != 0);
        if ((status.Flags & GameBoyFlags.PutAway) != 0) Lower();
        return true;
    }

    /// <summary>Whether somebody watches this Game Boy, so that its picture and sounds are worth sending.</summary>
    public void SetWatched(bool watched)
    {
        if (watched == _watched) return;
        _watched = watched;
        _cueCount = 0;
        if (!watched) return;
        RestartPicture();
        // Newcomers hear the music that is already playing.
        if (Console.State == P8State.Running && Console.Audio.IsMusicPlaying) OnMusic(Console.Audio.Status(54), 0, 0);
    }

    private void RestartPicture()
    {
        _encoder.Restart(_session);
        _keyWait = KeyInterval;
    }

    private void OnSfx(int id, int channel, int offset, int length)
    {
        if (id is < -2 or > 63 || channel is < -2 or > 3) return;
        AddCue(new GameBoyAudioCue(GameBoyAudioCueKind.Sfx, (sbyte)id, (sbyte)channel, (byte)Math.Clamp(offset, 0, 255), (byte)Math.Clamp(length, 0, 255)));
    }

    private void OnMusic(int pattern, int fade, int mask)
    {
        if (pattern > 63) return;
        AddCue(new GameBoyAudioCue(GameBoyAudioCueKind.Music, (sbyte)Math.Max(-1, pattern), (sbyte)(mask & 15), 0, (byte)Math.Clamp(fade / 16, 0, 255)));
    }

    private void AddCue(in GameBoyAudioCue cue)
    {
        if (!_watched) return;
        // A cartridge that restarts a sound every frame needs it sent only once per message.
        for (int i = 0; i < _cueCount; i++) if (_cues[i] == cue) return;
        if (_cueCount < _cues.Length) _cues[_cueCount++] = cue;
    }

    private void Communicate(float dt)
    {
        ReportStatus(dt);
        _syncWait -= dt;
        _screenWait -= dt;
        if (!_watched || !_raised) return;

        if (_syncWait <= 0 && (_buttons != _sentButtons || _cueCount > 0))
        {
            int length = GameBoyProtocol.WriteButtonSync(_message, _buttons, _cues.AsSpan(0, _cueCount));
            if (_host.SendToServer(_message.AsSpan(0, length)))
            {
                _sentButtons = _buttons;
                _cueCount = 0;
                _syncWait = SyncInterval;
            }
        }
        // Everything again now and then, in case the server lost a piece on the way to somebody.
        if ((_keyWait -= dt) <= 0) RestartPicture();
        if (_screenWait > 0) return;
        _screenWait = ScreenInterval;
        int size = _encoder.Encode(_shown, _message.AsSpan(1, ScreenMessageSize - 1));
        if (size == 0) return;
        _message[0] = SmbNetEvents.C2S_GameBoyScreenFrame;
        if (_host.SendToServer(_message.AsSpan(0, 1 + size))) _encoder.Commit();
    }

    /// <summary>Tells the server the mode and cartridge when they change, again and again until it went out.</summary>
    private void ReportStatus(float dt)
    {
        _statusWait -= dt;
        GameBoyMode mode = !_raised ? GameBoyMode.Closed : _menuOpen ? GameBoyMode.Menu : GameBoyMode.Playing;
        GameBoyFlags flags = Muted ? GameBoyFlags.Muted : GameBoyFlags.None;
        bool sameCart = _reported.Cart == CartName;
        if (mode == _reported.Mode && flags == _reported.Flags && sameCart || _statusWait > 0) return;
        if (mode == GameBoyMode.Closed && _reported.Mode == GameBoyMode.Closed) return;
        byte session = sameCart ? _session : (byte)(_session + 1);
        var status = new GameBoyStatus(mode, session, flags, CartName);
        int length = GameBoyProtocol.WriteActive(_message, status);
        if (!_host.SendToServer(_message.AsSpan(0, length))) return;
        _statusWait = StatusInterval;
        _reported = status;
        if (session == _session) return;
        _session = session;
        RestartPicture();
    }
}
