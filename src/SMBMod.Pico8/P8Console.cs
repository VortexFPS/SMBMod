using System.Buffers.Binary;

namespace SMBMod.Pico8;

public enum P8State : byte
{
    /// <summary>No cartridge.</summary>
    Off,
    Loading,
    Running,
    /// <summary>The cartridge called stop(); its last picture stays.</summary>
    Stopped,
    /// <summary>The cartridge could not be loaded or had an error.</summary>
    Failed,
}

/// <summary>
/// A PICO-8 with a cartridge in it. The host calls <see cref="Step"/> once per console frame; a step does a bounded
/// amount of work, so a slow or endless program never holds up the game.
/// </summary>
public sealed class P8Console
{
    /// <summary>Instructions a real PICO-8 runs per 30 fps frame, for stat(1).</summary>
    private const int NominalInstructions = 139_810;
    private const int FrameLimit = 4_000_000, InitLimit = 8_000_000, CallbackLimit = 200_000;
    private const int MaxBreadcrumbs = 32, MaxMenuItems = 5, MaxStoredCarts = 64;
    private const int ClockWrap = 3_932_160;
    private const int SaveInterval = 30;

    private enum Stage : byte { Read, Lex, Parse, Compile, Main, Init, Update, Draw }

    private enum Waiting : byte { None, Flip, Print }

    private enum Transfer : byte { None, Load, Run, Back }

    private struct MenuItem
    {
        public P8String? Label;
        public P8Value Function;
        public int Ignored;
    }

    private readonly record struct Breadcrumb(string Cart, P8String Parameter, P8String Label);

    private static readonly P8String s_init = P8String.From("_init"), s_update = P8String.From("_update"),
        s_update60 = P8String.From("_update60"), s_draw = P8String.From("_draw");

    private readonly IP8Storage _storage;
    private readonly byte[]?[] _displays = new byte[]?[4];
    private readonly MenuItem[] _menu = new MenuItem[MaxMenuItems + 1];
    private readonly List<Breadcrumb> _breadcrumbs = [];
    private readonly Dictionary<string, byte[]> _storedRoms = new(StringComparer.OrdinalIgnoreCase);
    private readonly byte[] _pixels = new byte[P8Renderer.PixelCount];

    private P8Vm? _vm;
    private Stage _stage;
    private Waiting _waiting;
    private bool _calling, _midFrame, _flippedInMain, _reading;
    private int _work;
    private int _ticks, _framesSinceSave;
    private int _mapped;
    private int _activeMenuItem;
    private bool _keepRam;
    private string? _cartDataKey;

    // loading
    private string _path = "";
    private P8Cart? _cart;
    private P8Lexer? _lexer;
    private P8Token[]? _tokens;
    private P8FunctionNode? _tree;
    private P8Proto? _program;

    private Transfer _transfer;
    private string _nextCart = "";
    private P8String _nextParameter = P8String.Empty;
    private P8String? _nextLabel;

    public P8Console(P8CartLibrary library, IP8Storage storage)
    {
        Library = library;
        _storage = storage;
        Memory = new P8Memory();
        Audio = new P8Audio(Memory);
        Renderer = new P8Renderer(Memory, Audio);
        Input = new P8Input(Memory);
    }

    public P8CartLibrary Library { get; }
    public P8Memory Memory { get; }
    public P8Renderer Renderer { get; }
    public P8Audio Audio { get; }
    public P8Input Input { get; }

    /// <summary>Most instructions one <see cref="Step"/> runs. A longer frame continues in the next step.</summary>
    public int MaxInstructionsPerFrame { get; set; } = 200_000;

    /// <summary>First random seed, or null for a different one each time.</summary>
    public int? Seed { get; set; }

    public TimeProvider Clock { get; set; } = TimeProvider.System;

    /// <summary>Instructions the last <see cref="Step"/> took. Drawing and other built-in work counts too.</summary>
    public int InstructionsUsed { get; private set; }

    /// <summary>Told of every sfx(id, channel, offset, length) the cartridge calls.</summary>
    public Action<int, int, int, int>? SfxCalled { get; set; }

    /// <summary>Told of every music(pattern, fade in milliseconds, channel mask) the cartridge calls.</summary>
    public Action<int, int, int>? MusicCalled { get; set; }

    /// <summary>Receives the text of printh().</summary>
    public Action<string>? Log { get; set; }

    public P8State State { get; private set; }

    /// <summary>How far loading is, 0 to 100.</summary>
    public int LoadProgress => State == P8State.Loading ? (int)_stage * 25 : 100;

    /// <summary>What went wrong when <see cref="State"/> is <see cref="P8State.Failed"/>.</summary>
    public string Error { get; private set; } = "";

    public P8Cart? Cart => _cart;
    public string CartPath => _path;

    /// <summary>Frames per second the cartridge asks for, 30 or 60.</summary>
    public int FrameRate { get; private set; } = 30;

    /// <summary>Counts finished frames, including those shown by flip().</summary>
    public int FrameNumber { get; private set; }

    /// <summary>The last finished frame as 128x128 display colours 0-31.</summary>
    public ReadOnlySpan<byte> Pixels => _pixels;

    /// <summary>Set by extcmd("pause"); the host opens its menu and clears it.</summary>
    public bool PauseRequested { get; set; }

    /// <summary>True when the cartridge handles the pause button itself in this frame.</summary>
    public bool SuppressesPause => State == P8State.Running && Memory.Ram[P8Memory.SuppressPause] == 1;

    public P8String Clipboard { get; set; } = P8String.Empty;

    public P8String Parameter { get; private set; } = P8String.Empty;

    // ---- starting cartridges

    /// <summary>Puts in a cartridge chosen by the player. It loads during the next steps.</summary>
    public void Load(string path)
    {
        Flush();
        _breadcrumbs.Clear();
        Parameter = P8String.Empty;
        _keepRam = false;
        BeginLoad(path);
    }

    /// <summary>Starts the current cartridge again.</summary>
    public void Restart()
    {
        if (_path.Length == 0) return;
        Flush();
        _keepRam = false;
        if (_program != null) PowerOn();
        else BeginLoad(_path);
    }

    /// <summary>Takes the cartridge out.</summary>
    public void TurnOff()
    {
        Flush();
        State = P8State.Off;
        _vm = null;
        _path = "";
        _cart = null;
        _program = null;
        _breadcrumbs.Clear();
        Array.Clear(_menu);
        Array.Clear(_pixels);
        Audio.PowerOn();
        FrameNumber++;
    }

    private void BeginLoad(string path)
    {
        _path = path;
        _vm = null;
        _cart = null;
        _program = null;
        _lexer = null;
        _tokens = null;
        _tree = null;
        Array.Clear(_menu);
        Audio.PowerOn();
        State = P8State.Loading;
        Error = "";
        _stage = Stage.Read;
    }

    /// <summary>One part of loading: large programs take longer than a frame.</summary>
    private void LoadStep()
    {
        try
        {
            switch (_stage)
            {
                case Stage.Read:
                    byte[] file = Library.Source.ReadFile(_path) ?? throw new P8CartException("the cartridge is missing");
                    _cart = P8Cart.Parse(_path, file, Library.Source);
                    break;
                case Stage.Lex:
                    _lexer = new P8Lexer(_cart!.Code);
                    _tokens = _lexer.Run();
                    break;
                case Stage.Parse:
                    _tree = new P8Parser(_lexer!, _tokens!).Run();
                    _tokens = null;
                    _lexer = null;
                    break;
                case Stage.Compile:
                    _program = P8Compiler.Compile(_tree!);
                    _tree = null;
                    PowerOn();
                    return;
            }
            _stage++;
        }
        catch (P8CartException e)
        {
            Fail(e.Message);
        }
    }

    private void PowerOn()
    {
        SaveCartData();
        _cartDataKey = null;
        LoadStoredRom(_path, _cart!.Rom).CopyTo(Memory.Rom.AsSpan());
        Memory.PowerOn(_keepRam);
        if (!_keepRam) Array.Clear(_displays);
        _keepRam = false;
        _mapped = 0;
        Renderer.PowerOn();
        Audio.PowerOn();
        Input.PowerOn();
        SeedRandom(Seed ?? (int)Clock.GetTimestamp());
        Array.Clear(_menu);
        PauseRequested = false;
        _transfer = Transfer.None;
        _ticks = 2;
        FrameRate = 30;
        _vm = new P8Vm(this);
        _stage = Stage.Main;
        _waiting = Waiting.None;
        _calling = _midFrame = _flippedInMain = _reading = false;
        _work = 0;
        Error = "";
        State = P8State.Running;
    }

    // ---- running

    internal bool InInit => _stage < Stage.Update;

    /// <summary>
    /// Runs up to one frame. True when a frame was finished and <see cref="Pixels"/> changed; false while loading,
    /// or when the frame needs more steps.
    /// </summary>
    public bool Step()
    {
        InstructionsUsed = 0;
        if (State == P8State.Loading)
        {
            LoadStep();
            return State == P8State.Failed;
        }
        if (State != P8State.Running) return false;
        try
        {
            return RunFrame();
        }
        catch (P8RuntimeException e)
        {
            int line = _vm!.ErrorLine;
            Fail(line > 0 ? $"line {line}: {e.Message}" : e.Message);
            return true;
        }
    }

    private bool RunFrame()
    {
        if (!_midFrame)
        {
            Input.BeginFrame();
            if (_waiting == Waiting.Print && _stage >= Stage.Update)
            {
                if (_stage == Stage.Draw) Input.Refresh();
            }
            else if (_stage != Stage.Init || _waiting != Waiting.None)
            {
                Input.FastRepeat = FrameRate == 60;
                Input.Sample();
            }
            _reading = true;
            _midFrame = true;
        }
        int budget = MaxInstructionsPerFrame;
        for (;;)
        {
            if (_waiting == Waiting.Print && !Renderer.ContinuePrint()) return EndFrame(InInit);
            if (_waiting != Waiting.None)
            {
                _vm!.Resume();
                _waiting = Waiting.None;
            }
            else if (!_calling && !BeginCall()) return EndFrame(true);
            P8Signal signal = _vm!.Run(budget, out int used);
            budget -= used;
            _work += used;
            InstructionsUsed += used;
            switch (signal)
            {
                case P8Signal.Finished:
                    _calling = false;
                    FinishCall();
                    break;
                case P8Signal.Budget:
                    if (_work > (InInit ? InitLimit : FrameLimit))
                        throw new P8RuntimeException(InInit ? "_init ran too long" : "the frame ran too long");
                    return false;
                case P8Signal.Flip or P8Signal.Printing:
                    _waiting = signal == P8Signal.Flip ? Waiting.Flip : Waiting.Print;
                    if (InInit) _flippedInMain = true;
                    else _work = 0;
                    return EndFrame(signal == P8Signal.Flip || InInit);
                case P8Signal.Leave:
                    if (_transfer != Transfer.None) ApplyTransfer();
                    else State = P8State.Stopped;
                    return EndFrame(false);
            }
        }
    }

    /// <summary>Starts the next callback of the program. False at the end of the frame.</summary>
    private bool BeginCall()
    {
        while (true)
        {
            P8Value function;
            switch (_stage)
            {
                case Stage.Main:
                    function = P8Vm.Load(_program!);
                    break;
                case Stage.Init:
                    function = _vm!.Globals.Get(s_init);
                    break;
                case Stage.Update:
                    if (!_reading) return false;
                    _reading = false;
                    function = _vm!.Globals.Get(s_update60);
                    FrameRate = function.IsNil ? 30 : 60;
                    if (function.IsNil) function = _vm.Globals.Get(s_update);
                    break;
                default:
                    MapDisplay(0);
                    function = _vm!.Globals.Get(s_draw);
                    break;
            }
            if (!function.IsNil)
            {
                _vm!.Start(function);
                _calling = true;
                return true;
            }
            FinishCall();
        }
    }

    private void FinishCall()
    {
        switch (_stage)
        {
            case Stage.Main:
                if (!_flippedInMain) Input.Release();
                _stage = Stage.Init;
                break;
            case Stage.Init:
                _stage = Stage.Update;
                _work = 0;
                Input.Sample();
                break;
            case Stage.Update:
                _stage = Stage.Draw;
                break;
            default:
                MapDisplay(0);
                _stage = Stage.Update;
                break;
        }
    }

    private bool EndFrame(bool advanceClock)
    {
        _midFrame = false;
        if (_waiting == Waiting.None) _work = InInit ? _work : 0;
        if (advanceClock)
        {
            _ticks += FrameTicks;
            if (_ticks >= ClockWrap) _ticks -= ClockWrap;
        }
        Show();
        if (Memory.CartDataDirty && ++_framesSinceSave >= SaveInterval) SaveCartData();
        return true;
    }

    private int FrameTicks => FrameRate == 60 ? 1 : 2;

    private void Show()
    {
        ReadOnlySpan<byte> screen = _mapped == 0 ? Memory.Ram.AsSpan(P8Memory.Screen, P8Memory.VideoSize) : _displays[0];
        Renderer.Scanout(screen, _pixels);
        FrameNumber++;
    }

    /// <summary>Stops the program and shows why on its own screen.</summary>
    private void Fail(string message)
    {
        State = P8State.Failed;
        Error = message;
        Audio.PowerOn();
        MapDisplay(0);
        SaveCartData();
        Log?.Invoke($"{P8Cart.BaseName(_path)}: {message}");
        Memory.ResetRegisters();
        Renderer.Clear(0);
        Print($"{P8Cart.BaseName(_path)}", 4, 4, 6);
        Print("this cartridge has stopped", 4, 12, 8);
        const int Columns = 30;
        int y = 24;
        for (int at = 0; at < message.Length && y < 120; y += 7)
        {
            int length = Math.Min(Columns, message.Length - at);
            if (at + length < message.Length && message.LastIndexOf(' ', at + length, length) is > 0 and var space && space > at) length = space - at;
            Print(message.Substring(at, length), 4, y, 7);
            at += length;
            while (at < message.Length && message[at] == ' ') at++;
        }
        Show();
    }

    private void Print(string text, int x, int y, int color)
    {
        byte[] characters = P8Charset.FromString(text);
        foreach (ref byte c in characters.AsSpan()) if (c < 32) c = 32;
        Renderer.Print(characters, x, y, color << 16, true);
    }

    // ---- moving between cartridges

    private void ApplyTransfer()
    {
        Transfer transfer = _transfer;
        _transfer = Transfer.None;
        if (transfer == Transfer.Load)
        {
            if (_nextLabel is { Length: > 0 } label)
            {
                if (_breadcrumbs.Count == MaxBreadcrumbs) _breadcrumbs.RemoveAt(0);
                _breadcrumbs.Add(new Breadcrumb(_path, Parameter, label));
            }
            else _breadcrumbs.Clear();
        }
        else if (transfer == Transfer.Back) _breadcrumbs.RemoveAt(_breadcrumbs.Count - 1);
        Parameter = _nextParameter;
        MapDisplay(0);
        SaveCartData();
        _keepRam = true;
        if (transfer == Transfer.Run) PowerOn();
        else BeginLoad(_nextCart);
    }

    internal bool RequestLoad(string name, P8String? label, P8String? parameter)
    {
        if (name.StartsWith('@') || Library.Find(name, _path) is not { } path) return false;
        _transfer = Transfer.Load;
        _nextCart = path;
        _nextLabel = label;
        _nextParameter = parameter ?? P8String.Empty;
        return true;
    }

    internal void RequestRestart(P8String? parameter)
    {
        _transfer = Transfer.Run;
        _nextParameter = parameter ?? Parameter;
    }

    private bool RequestBack()
    {
        if (_breadcrumbs.Count == 0) return false;
        Breadcrumb last = _breadcrumbs[^1];
        _transfer = Transfer.Back;
        _nextCart = last.Cart;
        _nextParameter = last.Parameter;
        return true;
    }

    /// <summary>Label of the way back to the cartridge that loaded this one, or null.</summary>
    public string? BackLabel => _breadcrumbs.Count > 0 ? _breadcrumbs[^1].Label.ToString() : null;

    /// <summary>Returns to the cartridge that loaded this one.</summary>
    public bool GoBack()
    {
        if (!RequestBack()) return false;
        ApplyTransfer();
        return true;
    }

    /// <summary>extcmd(). True when the program ends here.</summary>
    internal bool ExternalCommand(string command)
    {
        switch (command)
        {
            case "go_back": return RequestBack();
            case "reset":
                RequestRestart(null);
                return true;
            case "pause":
                PauseRequested = true;
                return false;
            case "shutdown": return true;
            default: return false;
        }
    }

    // ---- menu items

    public int MenuItemCount => MaxMenuItems;

    /// <summary>Label of pause menu item 1 to 5, or null when the cartridge has not set it.</summary>
    public string? MenuLabel(int index) => State == P8State.Running && !InInit ? _menu[index].Label?.ToString() : null;

    internal void SetMenuItem(P8Value which, P8Value label, P8Value function)
    {
        int index = _activeMenuItem;
        if (which.IsNumber)
        {
            index = which.Raw >> 16 & 255;
            if (index is >= 1 and <= MaxMenuItems) _menu[index].Ignored = which.Raw >> 24 & 255;
        }
        else if (!which.IsNil) return;
        if (index is < 1 or > MaxMenuItems) return;
        if (label.Type is not (P8Type.Nil or P8Type.String) || !function.IsNil && !function.IsFunction) return;
        ref MenuItem item = ref _menu[index];
        if (label.IsNil && function.IsNil) item = default;
        if (!label.IsNil) item.Label = label.AsString.Length > 16 ? P8String.From(label.AsString.Span[..16]) : label.AsString;
        if (!function.IsNil) item.Function = function;
    }

    /// <summary>Runs a menu item with the buttons that activated it. True when the menu should stay open.</summary>
    public bool ActivateMenuItem(int index, int buttons)
    {
        if (MenuLabel(index) == null || _menu[index].Function.IsNil) return false;
        buttons &= ~_menu[index].Ignored;
        if (buttons == 0) return true;
        _activeMenuItem = index;
        P8Renderer.TextState printing = Renderer.Printing;
        try
        {
            P8Value result = _vm!.Invoke(_menu[index].Function, P8Value.Int(buttons), CallbackLimit);
            if (_transfer != Transfer.None)
            {
                ApplyTransfer();
                return false;
            }
            return State == P8State.Running && ((buttons & (P8Input.O | P8Input.X | P8Input.Pause)) == 0 || result.IsTruthy);
        }
        catch (P8RuntimeException e)
        {
            Fail(e.Message);
            return false;
        }
        finally
        {
            _activeMenuItem = 0;
            Renderer.Printing = printing;
        }
    }

    // ---- services for the built-in functions

    internal void VisitMemory(P8MemoryScan scan)
    {
        foreach (ref MenuItem item in _menu.AsSpan()) scan.Visit(item.Function);
    }

    internal int Time => (int)((long)(_ticks + (InInit ? 0 : FrameTicks)) * P8Fix.One / 60);

    internal void PlaySfx(int id, int channel, int offset, int length)
    {
        Audio.Sfx(id, channel, offset, length);
        SfxCalled?.Invoke(id, channel, offset, length);
    }

    internal void PlayMusic(int pattern, int fade, int mask)
    {
        Audio.Music(pattern, fade, mask);
        MusicCalled?.Invoke(pattern, fade, mask);
    }

    internal void WriteLog(P8String text) => Log?.Invoke(text.ToString());

    internal void Stop() => _transfer = Transfer.None;

    internal void OverrideFrameRate(int rate)
    {
        if (rate > 0) FrameRate = rate >= 60 ? 60 : 30;
    }

    internal uint NextRandom()
    {
        Span<byte> state = Memory.Ram.AsSpan(P8Memory.Rng, 8);
        var rng = new P8Rng { A = BinaryPrimitives.ReadUInt32LittleEndian(state), B = BinaryPrimitives.ReadUInt32LittleEndian(state[4..]) };
        uint value = rng.Next();
        StoreRandom(rng);
        return value;
    }

    internal int RandomBelow(int limit) => limit == 0 ? 0 : (int)(NextRandom() % (uint)limit);

    internal void SeedRandom(int raw)
    {
        var rng = new P8Rng();
        rng.Seed(raw);
        StoreRandom(rng);
    }

    private void StoreRandom(in P8Rng rng)
    {
        Span<byte> state = Memory.Ram.AsSpan(P8Memory.Rng, 8);
        BinaryPrimitives.WriteUInt32LittleEndian(state, rng.A);
        BinaryPrimitives.WriteUInt32LittleEndian(state[4..], rng.B);
    }

    /// <summary>Selects which of four displays the screen memory belongs to. Only the first is visible.</summary>
    internal bool MapDisplay(int display)
    {
        if (display != 0 && (Memory.Ram[P8Memory.DrawMisc] & 1) == 0) return false;
        if (display == _mapped) return true;
        Span<byte> screen = Memory.Ram.AsSpan(P8Memory.Screen, P8Memory.VideoSize);
        screen.CopyTo(_displays[_mapped] ??= new byte[P8Memory.VideoSize]);
        (_displays[display] ??= new byte[P8Memory.VideoSize]).CopyTo(screen);
        _mapped = display;
        return true;
    }

    private int Load(int used) => (int)((long)(_work + used) * P8Fix.One / (FrameRate == 60 ? NominalInstructions / 2 : NominalInstructions));

    internal P8Value Stat(int id, int argument)
    {
        bool devkit = Input.WantsMouse;
        if (id is 28 or 30 or 31) Input.NoteKeyboard();
        switch (id)
        {
            case 0: return P8Value.Number((int)Math.Min(int.MaxValue, _vm!.MemoryBytes * 64));
            case 1 or 2: return P8Value.Number(Load(_vm!.Used));
            case 3: return P8Value.Int(_mapped);
            case 4: return P8Value.String(Clipboard);
            case 5: return P8Value.Int(43);
            case 6: return P8Value.String(Parameter);
            case 7 or 8 or 9: return P8Value.Int(FrameRate);
            case 11: return P8Value.Int(1);
            case >= 16 and <= 26: return P8Value.Int(Audio.Status(id + 30));
            case 28: return P8Value.Bool(Input.IsKeyDown(argument));
            case 30: return P8Value.Bool(Input.HasTyped);
            case 31: return P8Value.String(Input.TakeTyped() is >= 0 and var c ? P8String.FromChar(c) : P8String.Empty);
            case 32: return P8Value.Int(devkit ? Input.MouseX : 0);
            case 33: return P8Value.Int(devkit ? Input.MouseY : 0);
            case 34: return P8Value.Int(devkit ? Input.Mouse & 7 : 0);
            case 36: return P8Value.Int(devkit ? Input.Wheel : 0);
            case 38: return P8Value.Int(Input.WantsPointerLock ? Input.DeltaX : 0);
            case 39: return P8Value.Int(Input.WantsPointerLock ? Input.DeltaY : 0);
            case >= 46 and <= 56: return P8Value.Int(Audio.Status(id));
            case 57: return P8Value.Bool(Audio.IsMusicPlaying);
            case >= 80 and <= 85: return P8Value.Int(DatePart(Clock.GetUtcNow(), id - 80));
            case >= 90 and <= 95: return P8Value.Int(DatePart(Clock.GetLocalNow(), id - 90));
            case 100: return _breadcrumbs.Count > 0 ? P8Value.String(_breadcrumbs[^1].Label) : default;
            case 101: return default;
            case 108: return P8Value.Int(Audio.QueuedSamples);
            case 109: return P8Value.Int(256);
            case 120 or 121: return P8Value.Bool(false);
            default: return P8Value.Int(0);
        }
    }

    private static int DatePart(DateTimeOffset now, int part) => part switch
    {
        0 => now.Year,
        1 => now.Month,
        2 => now.Day,
        3 => now.Hour,
        4 => now.Minute,
        _ => now.Second,
    };

    // ---- cartdata()

    /// <summary>cartdata(): connects 0x5e00 to storage. True when there was something saved.</summary>
    internal bool OpenCartData(string id)
    {
        if (_cartDataKey != null) return false;
        Span<char> name = stackalloc char[Math.Min(id.Length, 64)];
        for (int i = 0; i < name.Length; i++) name[i] = char.IsAsciiLetterOrDigit(id[i]) || id[i] is '-' or '_' ? id[i] : '_';
        _cartDataKey = "cartdata/" + (name.IsEmpty ? "default" : name.ToString().ToLowerInvariant());
        Span<byte> data = Memory.Ram.AsSpan(P8Memory.CartData, 256);
        data.Clear();
        Memory.CartDataDirty = false;
        if (_storage.Load(_cartDataKey) is not { Length: 256 } saved) return false;
        saved.CopyTo(data);
        return true;
    }

    private void SaveCartData()
    {
        _framesSinceSave = 0;
        if (!Memory.CartDataDirty) return;
        Memory.CartDataDirty = false;
        if (_cartDataKey != null) _storage.Save(_cartDataKey, Memory.Ram.AsSpan(P8Memory.CartData, 256));
    }

    /// <summary>Writes unsaved cartdata() now. Call it before the console goes away.</summary>
    public void Flush()
    {
        if (State is P8State.Running or P8State.Stopped) SaveCartData();
    }

    // ---- reload() and cstore()

    internal int Reload(int dest, int source, int length, P8String? cart)
    {
        if (length <= 0) return length;
        byte[]? rom = Memory.Rom;
        if (cart is { Length: > 0 })
        {
            if (ResolveRom(cart.ToString()) is not { } path) return 0;
            if (!path.Equals(_path, StringComparison.OrdinalIgnoreCase)) rom = ReadRom(path, false);
        }
        if (rom == null) return 0;
        Memory.CopyFromRom(rom, dest, source, length);
        return length;
    }

    internal int StoreRom(int dest, int source, int length, P8String? cart)
    {
        if (length <= 0) return length;
        string path = _path;
        if (cart is { Length: > 0 })
        {
            if (ResolveRom(cart.ToString()) is not { } found) return 0;
            path = found;
        }
        bool own = path.Equals(_path, StringComparison.OrdinalIgnoreCase);
        byte[]? rom = own ? Memory.Rom : ReadRom(path, true);
        string key = RomKey(path);
        if (rom == null || !_storedRoms.TryGetValue(key, out byte[]? stored) && _storedRoms.Count >= MaxStoredCarts) return 0;
        stored ??= _storage.Load(key) is { Length: StoredRomSize } saved ? (byte[])saved.Clone() : new byte[StoredRomSize];
        for (int i = 0; i < Math.Min(length, P8Memory.Size); i++)
        {
            int to = dest + i & 0xffff;
            if (to >= P8Cart.RomSize) continue;
            stored[to] = rom[to] = (byte)Memory.Peek(source + i);
            stored[P8Cart.RomSize + (to >> 3)] |= (byte)(1 << (to & 7));
        }
        _storedRoms[key] = stored;
        _storage.Save(key, stored);
        return length;
    }

    /// <summary>A stored ROM is the data followed by a bit for every byte that cstore() has written.</summary>
    private const int StoredRomSize = P8Cart.RomSize + P8Cart.RomSize / 8;

    /// <summary>
    /// The path of a named cartridge. A name that no cartridge has is good too: cstore() may create data under it.
    /// </summary>
    private string? ResolveRom(string name)
    {
        if (Library.Find(name, _path) is { } path) return path;
        name = P8Cart.StripExtension(name.Trim()).ToLowerInvariant();
        foreach (char c in name) if (!char.IsAsciiLetterOrDigit(c) && c is not (' ' or '-' or '_' or '.' or '/')) return null;
        return P8CartParser.IsSafeRelativePath(name) ? name : null;
    }

    private static string RomKey(string path)
    {
        string name = P8Cart.StripExtension(path).ToLowerInvariant();
        return "cstore/" + string.Create(name.Length, name, static (key, from) =>
        {
            for (int i = 0; i < key.Length; i++) key[i] = char.IsAsciiLetterOrDigit(from[i]) || from[i] is '-' or '_' or '.' or '/' or ' ' ? from[i] : '_';
        });
    }

    private byte[] LoadStoredRom(string path, byte[] original)
    {
        string key = RomKey(path);
        if (!_storedRoms.TryGetValue(key, out byte[]? stored)) stored = _storage.Load(key);
        if (stored is not { Length: StoredRomSize }) return original;
        var rom = (byte[])original.Clone();
        for (int i = 0; i < rom.Length; i++) if ((stored[P8Cart.RomSize + (i >> 3)] >> (i & 7) & 1) != 0) rom[i] = stored[i];
        return rom;
    }

    private string _otherPath = "";
    private byte[]? _otherRom;

    /// <summary>The ROM of another cartridge. The last one is kept, since programs read them in pieces.</summary>
    private byte[]? ReadRom(string path, bool create)
    {
        if (_otherRom != null && path == _otherPath) return _otherRom;
        try
        {
            byte[] original;
            if (P8Cart.IsCartPath(path) && Library.Source.ReadFile(path) is { } file) original = P8Cart.Parse(path, file, Library.Source).Rom;
            else if (create || _storage.Load(RomKey(path)) != null) original = new byte[P8Cart.RomSize];
            else return null;
            _otherRom = LoadStoredRom(path, original);
            _otherPath = path;
            return _otherRom;
        }
        catch (P8CartException)
        {
            return null;
        }
    }
}
