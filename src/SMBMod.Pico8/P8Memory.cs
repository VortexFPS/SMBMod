using System.Buffers.Binary;
using System.Runtime.CompilerServices;

namespace SMBMod.Pico8;

/// <summary>
/// The console's 64 KiB address space. RAM is the only copy of the machine's state: the draw state, palettes,
/// button registers and screen all live at the addresses a cartridge can peek and poke.
/// </summary>
public sealed class P8Memory
{
    public const int Size = 0x10000;

    public const int Gfx = 0x0000, SharedGfx = 0x1000, Map = 0x2000, Flags = 0x3000, Music = 0x3100, Sfx = 0x3200;
    public const int User = 0x4300, CustomFont = 0x5600, CartData = 0x5e00, Registers = 0x5f00, Gpio = 0x5f80;
    public const int Screen = 0x6000, Upper = 0x8000;
    public const int VideoSize = 0x2000;

    // Draw state
    public const int DrawPalette = 0x5f00, DisplayPalette = 0x5f10, Clip = 0x5f20, CursorHome = 0x5f24, Pen = 0x5f25;
    public const int CursorX = 0x5f26, CursorY = 0x5f27, CameraX = 0x5f28, CameraY = 0x5f2a, VideoMode = 0x5f2c;
    public const int Devkit = 0x5f2d, MusicPause = 0x5f2f, SuppressPause = 0x5f30, FillPattern = 0x5f31, FillFlags = 0x5f33;
    public const int ColorFill = 0x5f34, LineState = 0x5f35, DrawMisc = 0x5f36, TlineMask = 0x5f38, LineX = 0x5f3c, LineY = 0x5f3e;
    // Hardware state
    public const int AudioHalfRate = 0x5f40, AudioReverb = 0x5f41, AudioDistort = 0x5f42, AudioDampen = 0x5f43, Rng = 0x5f44;
    public const int Buttons = 0x5f4c, GfxPage = 0x5f54, ScreenPage = 0x5f55, MapPage = 0x5f56, MapWidth = 0x5f57;
    public const int PrintAttributes = 0x5f58, PrintSize = 0x5f59, SgetDefault = 0x5f59, MgetDefault = 0x5f5a, PgetDefault = 0x5f5b;
    public const int RepeatDelay = 0x5f5c, RepeatInterval = 0x5f5d, Bitplanes = 0x5f5e, RasterMode = 0x5f5f;
    public const int SecondaryPalette = 0x5f60, RasterLines = 0x5f70;

    private static ReadOnlySpan<byte> DefaultSecondary => [0, 1, 18, 19, 36, 21, 214, 103, 72, 73, 154, 59, 220, 93, 142, 239];

    /// <summary>Raw RAM without address mapping or side effects. Use <see cref="Peek"/> and <see cref="Poke"/> for cartridge access.</summary>
    public readonly byte[] Ram = new byte[Size];

    /// <summary>The running cartridge's asset ROM, 0x0000-0x42ff. reload() reads it and cstore() writes it.</summary>
    public readonly byte[] Rom = new byte[P8Cart.RomSize];

    /// <summary>Physical start of the memory that sprites are read from.</summary>
    public int GfxBase { get; private set; }

    /// <summary>Physical start of the memory that drawing writes to. The display always shows 0x6000.</summary>
    public int ScreenBase { get; private set; } = Screen;

    private bool _remapped;

    /// <summary>Set when a cartridge writes to 0x5e00-0x5eff.</summary>
    public bool CartDataDirty { get; set; }

    /// <summary>Raised when 0x5f2d changes, with the old and the new value.</summary>
    public Action<byte, byte>? DevkitChanged { get; set; }

    // ---- lifecycle

    /// <summary>Clears RAM for a new cartridge. A cartridge change keeps user RAM, GPIO, the screen and upper memory.</summary>
    public void PowerOn(bool keepUserRam)
    {
        if (keepUserRam)
        {
            Array.Clear(Ram, 0, User);
            Array.Clear(Ram, CartData, Gpio - CartData);
        }
        else Array.Clear(Ram);
        ResetRegisters();
        CartDataDirty = false;
        LoadRom();
    }

    public void LoadRom() => Rom.AsSpan().CopyTo(Ram);

    /// <summary>Restores 0x5f00-0x5f7f, as the reset() call does. The print cursor and the random numbers go on.</summary>
    public void ResetRegisters()
    {
        byte home = Ram[CursorHome], x = Ram[CursorX], y = Ram[CursorY], devkit = Ram[Devkit];
        int rngA = Peek4(Rng), rngB = Peek4(Rng + 4);
        Array.Clear(Ram, Registers, 0x80);
        BinaryPrimitives.WriteInt32LittleEndian(Ram.AsSpan(Rng), rngA);
        BinaryPrimitives.WriteInt32LittleEndian(Ram.AsSpan(Rng + 4), rngB);
        Ram[CursorHome] = home;
        Ram[CursorX] = x;
        Ram[CursorY] = y;
        ResetDrawPalette();
        ResetDisplayPalette();
        ResetSecondaryPalette();
        Ram[Clip + 2] = Ram[Clip + 3] = 128;
        Ram[Pen] = 6;
        Ram[ScreenPage] = 0x60;
        Ram[MapPage] = 0x20;
        Ram[MapWidth] = 128;
        Ram[Bitplanes] = 255;
        UpdateMapping();
        if (devkit != 0) DevkitChanged?.Invoke(devkit, 0);
    }

    public void ResetDrawPalette()
    {
        for (int i = 0; i < 16; i++) Ram[DrawPalette + i] = (byte)i;
        Ram[DrawPalette] = 16;
    }

    public void ResetTransparency()
    {
        for (int i = 0; i < 16; i++) Ram[DrawPalette + i] &= 15;
        Ram[DrawPalette] |= 16;
    }

    public void ResetDisplayPalette()
    {
        for (int i = 0; i < 16; i++) Ram[DisplayPalette + i] = (byte)i;
    }

    public void ResetSecondaryPalette() => DefaultSecondary.CopyTo(Ram.AsSpan(SecondaryPalette));

    // ---- mapping

    private static bool IsVideoPage(int page) => page is 0x00 or 0x60 or >= 0x80;

    private void UpdateMapping()
    {
        int gfx = Ram[GfxPage], screen = Ram[ScreenPage], map = Ram[MapPage];
        if (!IsVideoPage(gfx)) Ram[GfxPage] = (byte)(gfx = 0);
        if (!IsVideoPage(screen)) Ram[ScreenPage] = (byte)(screen = 0x60);
        if (map is not (>= 0x10 and <= 0x3f or >= 0x80)) Ram[MapPage] = 0x20;
        GfxBase = gfx << 8;
        ScreenBase = screen << 8;
        _remapped = gfx != 0 || screen != 0x60;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int Physical(int address)
    {
        if (_remapped)
        {
            if (address < VideoSize) return (GfxBase + address) & 0xffff;
            if ((address & 0xe000) == Screen) return (ScreenBase + address - Screen) & 0xffff;
        }
        return address;
    }

    // ---- byte, word and long access

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Peek(int address) => Ram[Physical(address & 0xffff)];

    /// <summary>Two bytes as a signed 16-bit number.</summary>
    public int Peek2(int address) => (short)(Peek(address) | Peek(address + 1) << 8);

    /// <summary>Four bytes as a raw 16.16 number.</summary>
    public int Peek4(int address)
    {
        address &= 0xffff;
        if (!_remapped && address <= Size - 4) return BinaryPrimitives.ReadInt32LittleEndian(Ram.AsSpan(address));
        return Peek(address) | Peek(address + 1) << 8 | Peek(address + 2) << 16 | Peek(address + 3) << 24;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Poke(int address, int value)
    {
        address &= 0xffff;
        if ((address & 0xfe00) == CartData) PokeRegister(address, (byte)value);
        else Ram[Physical(address)] = (byte)value;
    }

    public void Poke2(int address, int value)
    {
        Poke(address, value);
        Poke(address + 1, value >> 8);
    }

    public void Poke4(int address, int raw)
    {
        address &= 0xffff;
        if (!_remapped && address <= Size - 4 && (address + 3 < CartData || address >= Screen))
        {
            BinaryPrimitives.WriteInt32LittleEndian(Ram.AsSpan(address), raw);
            return;
        }
        Poke(address, raw);
        Poke(address + 1, raw >> 8);
        Poke(address + 2, raw >> 16);
        Poke(address + 3, raw >> 24);
    }

    private void PokeRegister(int address, byte value)
    {
        byte old = Ram[address];
        Ram[address] = value;
        if (address < Registers) { CartDataDirty = true; return; }
        switch (address)
        {
            case >= Clip and < Clip + 4:
                Ram[address] = Math.Min(value, (byte)128);
                break;
            case GfxPage or ScreenPage or MapPage:
                UpdateMapping();
                break;
            case Devkit:
                if (old != value) DevkitChanged?.Invoke(old, value);
                break;
        }
    }

    // ---- block operations

    private byte[]? _scratch;

    private bool IsPlain(int start, int length) => !_remapped && start + length <= Size && (start + length <= CartData || start >= Screen);

    public void Copy(int dest, int source, int length)
    {
        dest &= 0xffff;
        source &= 0xffff;
        length = Math.Min(length, Size);
        if (length <= 0) return;
        if (IsPlain(dest, length) && source + length <= Size)
        {
            Buffer.BlockCopy(Ram, source, Ram, dest, length);
            return;
        }
        _scratch ??= new byte[Size];
        Read(source, _scratch.AsSpan(0, length));
        Write(dest, _scratch.AsSpan(0, length));
    }

    public void Set(int dest, int value, int length)
    {
        dest &= 0xffff;
        length = Math.Min(length, Size);
        if (length <= 0) return;
        if (IsPlain(dest, length))
        {
            Ram.AsSpan(dest, length).Fill((byte)value);
            return;
        }
        _scratch ??= new byte[Size];
        _scratch.AsSpan(0, length).Fill((byte)value);
        Write(dest, _scratch.AsSpan(0, length));
    }

    /// <summary>Copies from a cartridge ROM into RAM. Reads past the asset area give zero.</summary>
    public void CopyFromRom(ReadOnlySpan<byte> rom, int dest, int source, int length)
    {
        length = Math.Min(length, Size);
        source &= 0xffff;
        while (length > 0)
        {
            int count = Math.Min(length, Size - source);
            _scratch ??= new byte[Size];
            Span<byte> data = _scratch.AsSpan(0, count);
            data.Clear();
            if (source < rom.Length) rom.Slice(source, Math.Min(count, rom.Length - source)).CopyTo(data);
            Write(dest, data);
            dest += count;
            length -= count;
            source = 0;
        }
    }

    /// <summary>Reads any range, wrapping at the end of memory and following the screen and sprite mapping.</summary>
    private void Read(int address, Span<byte> data)
    {
        while (!data.IsEmpty)
        {
            address &= 0xffff;
            int physical = Physical(address), count = RunLength(address, physical, data.Length);
            Ram.AsSpan(physical, count).CopyTo(data);
            data = data[count..];
            address += count;
        }
    }

    private void Write(int address, ReadOnlySpan<byte> data)
    {
        while (!data.IsEmpty)
        {
            address &= 0xffff;
            // A register just written may have changed the mapping, so it is looked up for each piece.
            int physical = Physical(address), count = RunLength(address, physical, data.Length);
            if (address is >= CartData and < Screen) for (int i = 0; i < count; i++) PokeRegister(address + i, data[i]);
            else data[..count].CopyTo(Ram.AsSpan(physical));
            data = data[count..];
            address += count;
        }
    }

    /// <summary>How many bytes from here on lie together in memory and are of the same kind.</summary>
    private static int RunLength(int address, int physical, int length)
    {
        int end = address < CartData ? Math.Min((address | 0x1fff) + 1, CartData) : (address | 0x1fff) + 1;
        return Math.Min(length, Math.Min(end - address, Size - physical));
    }

    // ---- helpers for the draw state

    public int Read16(int address) => (short)(Ram[address] | Ram[address + 1] << 8);

    public void Write16(int address, int value)
    {
        Ram[address] = (byte)value;
        Ram[address + 1] = (byte)(value >> 8);
    }

    /// <summary>Physical address of a map cell, or -1 outside the map.</summary>
    public int MapAddress(int x, int y)
    {
        int width = Ram[MapWidth], page = Ram[MapPage];
        if (page == 0x20 && width == 128)
        {
            if ((uint)x >= 128 || (uint)y >= 64) return -1;
            // Rows 32-63 share memory with the lower half of the sprite sheet.
            return y < 32 ? Map + y * 128 + x : SharedGfx + (y - 32) * 128 + x;
        }
        if (width == 0) width = 256;
        int start = (page < 0x20 ? page + 0x20 : page) << 8;
        int height = ((start >= Upper ? Size : 0x4000) - start) / width;
        if (x < 0 || y < 0 || x >= width || y >= height) return -1;
        int address = start + y * width + x;
        return address is >= 0x3000 and < 0x4000 ? address - 0x2000 : address;
    }

    /// <summary>Size of the map in cells, which is also the default size that map() draws.</summary>
    public (int Columns, int Rows) MapSize()
    {
        int width = Ram[MapWidth], page = Ram[MapPage];
        if (page == 0x20 && width == 128) return (128, 64);
        if (width == 0) width = 256;
        int start = (page < 0x20 ? page + 0x20 : page) << 8;
        return (width, ((start >= Upper ? Size : 0x4000) - start) / width);
    }
}
