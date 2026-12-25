namespace SMBMod.Pico8;

/// <summary>Buttons of both players, and the mouse and keyboard that 0x5f2d switches on.</summary>
public sealed class P8Input
{
    public const int Left = 1, Right = 2, Up = 4, Down = 8, O = 16, X = 32, Pause = 64;
    private const int EnableDevkit = 1, MouseButtons = 2, LockPointer = 4;
    private const int KeyQueueSize = 64;

    private readonly byte[] _ram;
    private readonly int[] _held = new int[16];
    private readonly bool[] _keys = new bool[256];
    private readonly byte[] _typed = new byte[KeyQueueSize];
    private int _typedCount;
    private int _pendingWheel, _pendingX, _pendingY;

    public P8Input(P8Memory memory)
    {
        _ram = memory.Ram;
        memory.DevkitChanged += (old, value) =>
        {
            if (((old ^ value) & EnableDevkit) != 0) ReleaseKeys();
        };
    }

    /// <summary>Buttons held now, as bits. The console reads them once per frame.</summary>
    public int Player1 { get; set; }
    public int Player2 { get; set; }

    /// <summary>True once the cartridge has asked for the second player's buttons.</summary>
    public bool UsesPlayer2 { get; private set; }
    /// <summary>True once the cartridge has asked for the second player's directions.</summary>
    public bool UsesPlayer2Directions { get; private set; }

    internal bool FastRepeat { get; set; }

    // ---- mouse and keyboard

    public bool WantsMouse => (_ram[P8Memory.Devkit] & EnableDevkit) != 0;
    public bool WantsPointerLock => (_ram[P8Memory.Devkit] & (EnableDevkit | LockPointer)) == (EnableDevkit | LockPointer);

    /// <summary>True once the cartridge has read the keyboard, and not only the mouse.</summary>
    public bool UsesKeyboard { get; private set; }

    /// <summary>Pointer position in screen pixels.</summary>
    public int MouseX { get; set; }
    public int MouseY { get; set; }
    /// <summary>1 left, 2 right, 4 middle.</summary>
    public int Mouse { get; set; }
    internal int Wheel { get; private set; }
    internal int DeltaX { get; private set; }
    internal int DeltaY { get; private set; }

    public void MoveMouse(int dx, int dy)
    {
        _pendingX += dx;
        _pendingY += dy;
    }

    /// <summary>Wheel steps; positive is up.</summary>
    public void Scroll(int steps) => _pendingWheel += steps;

    /// <summary>Marks a key as held. The number is an SDL scancode.</summary>
    public void SetKey(int scancode, bool down)
    {
        if ((uint)scancode < 256) _keys[scancode] = down;
    }

    /// <summary>Lets go of every key.</summary>
    public void ReleaseKeys()
    {
        Array.Clear(_keys);
        _typedCount = 0;
    }

    internal bool IsKeyDown(int scancode) => WantsMouse && (uint)scancode < 256 && _keys[scancode];

    /// <summary>Remembers that the cartridge asked for a key or for typed text.</summary>
    internal void NoteKeyboard() => UsesKeyboard |= WantsMouse;

    /// <summary>Queues a typed P8SCII character for stat(31).</summary>
    public void Type(byte character)
    {
        if (WantsMouse && _typedCount < KeyQueueSize) _typed[_typedCount++] = character;
    }

    internal bool HasTyped => WantsMouse && _typedCount > 0;

    internal int TakeTyped()
    {
        if (!HasTyped) return -1;
        int c = _typed[0];
        _typed.AsSpan(1, --_typedCount).CopyTo(_typed);
        return c;
    }

    // ---- frames

    internal void PowerOn()
    {
        Array.Clear(_held);
        Array.Clear(_keys);
        Player1 = Player2 = 0;
        UsesPlayer2 = UsesPlayer2Directions = UsesKeyboard = false;
        _typedCount = 0;
        Wheel = DeltaX = DeltaY = _pendingWheel = _pendingX = _pendingY = 0;
    }

    /// <summary>Takes over the mouse movement since the last frame.</summary>
    internal void BeginFrame()
    {
        (Wheel, DeltaX, DeltaY) = (_pendingWheel, _pendingX, _pendingY);
        _pendingWheel = _pendingX = _pendingY = 0;
    }

    private int Player1Bits
    {
        get
        {
            int bits = Player1 & 127;
            if ((_ram[P8Memory.Devkit] & (EnableDevkit | MouseButtons)) == (EnableDevkit | MouseButtons))
                bits |= ((Mouse & 1) != 0 ? X : 0) | ((Mouse & 2) != 0 ? O : 0) | ((Mouse & 4) != 0 ? Pause : 0);
            return bits;
        }
    }

    /// <summary>Updates the button registers without counting repeats.</summary>
    internal void Refresh()
    {
        _ram[P8Memory.Buttons] = (byte)Player1Bits;
        _ram[P8Memory.Buttons + 1] = (byte)(Player2 & 63);
    }

    /// <summary>Reads the buttons for a new frame.</summary>
    internal void Sample()
    {
        Refresh();
        Count();
    }

    /// <summary>Reads all buttons as released, so that ones held during loading count as pressed in the first frame.</summary>
    internal void Release()
    {
        _ram[P8Memory.Buttons] = _ram[P8Memory.Buttons + 1] = 0;
        Count();
    }

    private void Count()
    {
        int bits = _ram[P8Memory.Buttons] | _ram[P8Memory.Buttons + 1] << 8;
        for (int i = 0; i < _held.Length; i++) _held[i] = (bits >> i & 1) != 0 ? _held[i] + 1 : 0;
    }

    // ---- btn() and btnp()

    internal int HeldBits => _ram[P8Memory.Buttons] | _ram[P8Memory.Buttons + 1] << 8;

    internal int PressedBits
    {
        get
        {
            int bits = 0;
            for (int i = 0; i < 14; i++) if (i != 7 && IsRepeat(_held[i])) bits |= 1 << i;
            return bits;
        }
    }

    private void Note(int button, int player)
    {
        if (player != 1) return;
        UsesPlayer2 = true;
        if ((uint)button < 4) UsesPlayer2Directions = true;
    }

    internal bool IsHeld(int button, int player)
    {
        Note(button, player);
        return (uint)button < 8 && (uint)player < 8 && (_ram[P8Memory.Buttons + player] >> button & 1) != 0;
    }

    internal bool IsPressed(int button, int player)
    {
        Note(button, player);
        if ((uint)player > 1 || (uint)button > (player == 0 ? 6 : 5)) return false;
        return IsRepeat(_held[player * 8 + button]);
    }

    private bool IsRepeat(int held)
    {
        if (held <= 1) return held == 1;
        int delay = _ram[P8Memory.RepeatDelay], interval = _ram[P8Memory.RepeatInterval];
        if (delay == 255) return false;
        if (delay == 0) delay = 15;
        if (interval == 0) interval = 4;
        if (FastRepeat)
        {
            delay *= 2;
            interval *= 2;
        }
        return held > delay && (held - delay - 1) % interval == 0;
    }
}
