using SMBMod.Client.Logic;
using SMBMod.Shared;
using Vortex.Modding;

namespace SMBMod.Client;

/// <summary>
/// Connects a console (<see cref="IGameBoyClientBridge"/>) to the client: cartridges from the mod's packs, the
/// screen as a dynamic texture and on the weapon model, sound as PCM, and the spectators' picture both ways.
/// </summary>
internal sealed class GameBoyHostAdapter(IGameBoyClientBridge console)
{
    private const string Folder = "data/p8/", Extension = ".p8", DefaultCart = "goat";
    private const int PcmChannel = 0;
    // The interface lets a mod send 8 KiB a second in all; this leaves room for everything else.
    private const float BroadcastInterval = 0.125f, FullPictureInterval = 5f;
    private const int BroadcastBytes = 850;

    private readonly uint[] _pixels = new uint[GameBoyScreenCodec.Pixels];
    private readonly byte[] _watched = new byte[GameBoyScreenCodec.Pixels], _watchedPalette = new byte[GameBoyScreenCodec.PaletteSize];
    private readonly byte[] _sent = new byte[GameBoyScreenCodec.Pixels], _sentPalette = new byte[GameBoyScreenCodec.PaletteSize];
    private readonly short[] _audio = new short[2048];
    private byte[] _file = new byte[128 * 1024];
    private DynamicTexture _texture;
    private bool _bound, _watching, _broadcasting, _dirty = true;
    private float _broadcastWait, _fullWait;
    private int _tileCursor, _lastButtons;

    public string[] Carts { get; private set; } = [];
    public int CartIndex { get; private set; } = -1;
    public FixedText CartName { get; } = new(64);
    public FixedText Message { get; } = new(64);
    public bool Muted;
    public IGameBoyClientBridge Console { get; } = console;
    public ref readonly DynamicTexture Texture => ref _texture;
    public bool HasPicture => _watching || Console.IsRunning;

    /// <summary>Call in <c>mod_init</c>.</summary>
    public void Init()
    {
        _texture = DynamicTexture.Create(GameBoyScreenCodec.Size, GameBoyScreenCodec.Size);
        if (!_texture.IsValid) Mod.Log("no dynamic texture: the Game Boy has no picture", 1);
        else Upload();

        string[] files = Mod.ListData(Folder);
        int count = 0;
        foreach (string file in files)
            if (IsCart(file)) files[count++] = file[Folder.Length..^Extension.Length];
        Array.Resize(ref files, count);
        Array.Sort(files, StringComparer.Ordinal);
        Carts = files;
    }

    private static bool IsCart(string path) =>
        path.StartsWith(Folder, StringComparison.Ordinal) && path.EndsWith(Extension, StringComparison.Ordinal) && path.Length > Folder.Length + Extension.Length;

    public void Shutdown()
    {
        Unbind();
        Console.Stop();
        if (_texture.IsValid) _texture.Destroy();
        _texture = default;
    }

    // ---- cartridges --------------------------------------------------------------------------------------

    public void EnsureCart(ReadOnlySpan<char> wanted)
    {
        if (!wanted.IsEmpty) { if (!CartName.Is(wanted)) Load(wanted); }
        else if (CartName.IsEmpty) Load(DefaultCart);
    }

    public void Step(int direction)
    {
        if (Carts.Length > 0) Load(Carts[((Math.Max(CartIndex, 0) + direction) % Carts.Length + Carts.Length) % Carts.Length]);
    }

    /// <summary>Loads a cartridge by file name. The name can come from the server; only one from this client's own list is ever opened.</summary>
    public bool Load(ReadOnlySpan<char> cart)
    {
        Console.Stop();
        _dirty = true;
        CartName.Set(cart);
        CartIndex = -1;
        for (int i = 0; i < Carts.Length; i++)
            if (cart.SequenceEqual(Carts[i])) { CartIndex = i; break; }
        if (CartIndex < 0) { Message.Set("CARTRIDGE NOT FOUND"); return false; }

        string path = Folder + Carts[CartIndex] + Extension;
        int length = Mod.ReadData(path, _file);
        if (length > _file.Length && length <= Mod.MaxDataReadBytes)
        {
            _file = new byte[length];
            length = Mod.ReadData(path, _file);
        }
        if (length <= 0 || length > _file.Length) { Message.Set("CARTRIDGE NOT READABLE"); return false; }
        bool ok = Console.Load(cart, _file.AsSpan(0, length));
        Message.Set(ok ? "" : Console.Error);
        return ok;
    }

    // ---- each frame --------------------------------------------------------------------------------------

    /// <summary>Puts the picture on the weapon model's screen while the Game Boy is in hand.</summary>
    public void SetEquipped(bool equipped)
    {
        if (!_texture.IsValid || equipped == _bound) return;
        if (!equipped) { Unbind(); return; }
        Mod.BindViewmodelScreen(_texture);
        _bound = true;
    }

    private void Unbind()
    {
        if (_bound) Mod.UnbindViewmodelScreen();
        _bound = false;
    }

    /// <summary>Switches between this player's own screen and one being watched.</summary>
    public void SetWatching(bool watching)
    {
        if (watching == _watching) return;
        _watching = watching;
        _dirty = true;
        if (watching) _watched.AsSpan().Clear();
    }

    public void Run(float dt, int player1, int player2)
    {
        _dirty |= Console.Step(dt, player1, player2);
        if (!Console.Error.IsEmpty) Message.Set(Console.Error);
        // Always taken, also while muted, so that the sound does not pile up in the console.
        int samples = Console.ReadAudio(_audio);
        if (samples > 0 && !Muted) Mod.PushAudioPcm(PcmChannel, Console.SampleRate, _audio.AsSpan(0, samples));
    }

    /// <summary>Uploads the picture if it changed. Call once, after <see cref="Run"/>.</summary>
    public void Present()
    {
        if (_dirty && _texture.IsValid) Upload();
    }

    private void Upload()
    {
        if (_watching) Pico8Palette.Convert(_watched, _watchedPalette, _pixels);
        else Pico8Palette.Convert(Console.Screen, Console.Palette, _pixels);
        _texture.Update(_pixels);
        _dirty = false;
    }

    // ---- spectators --------------------------------------------------------------------------------------

    /// <summary>A piece of the watched player's screen: a version byte, then what that player's client sent.</summary>
    public bool ReceiveScreen(ReadOnlySpan<byte> payload)
    {
        if (payload.IsEmpty || payload[0] != SmbPackets.Version) return false;
        _dirty |= _watching;
        return GameBoyScreenCodec.TryApply(payload[1..], _watched, _watchedPalette);
    }

    public void ReceiveCue(in GameBoyAudioHintMessage cue)
    {
        if (_watching && !Muted) Console.PlayCue(cue);
    }

    /// <summary>Sends what changed on the screen, and the buttons, while the server wants them.</summary>
    public void Broadcast(float dt, bool wanted, int player1, int player2)
    {
        wanted &= Console.IsRunning;
        if (wanted && !_broadcasting) (_fullWait, _broadcastWait, _lastButtons) = (0f, 0f, -1);
        _broadcasting = wanted;
        if (!wanted) return;
        _fullWait -= dt;
        if ((_broadcastWait -= dt) > 0f) return;
        _broadcastWait = BroadcastInterval;

        int buttons = player1 | player2 << 8;
        if (buttons != _lastButtons && ServerLink.GameBoyButtons(player1, player2)) _lastButtons = buttons;

        // Now and then everything again: somebody may have started watching, or a message may have been dropped on the way.
        if (_fullWait <= 0f) { _sent.AsSpan().Fill(0xFF); _fullWait = FullPictureInterval; }
        ReadOnlySpan<byte> palette = Console.Palette;
        bool recolored = !palette.SequenceEqual(_sentPalette);
        PacketWriter w = new(stackalloc byte[BroadcastBytes]);
        w.U8(SmbNetEvents.C2S_GameBoyScreenFrame);
        int tiles = GameBoyScreenCodec.WriteChanged(ref w, BroadcastBytes, Console.Screen, _sent, palette, ref _tileCursor);
        if (tiles == 0 && !recolored) return;
        if (ServerLink.Send(w)) palette.CopyTo(_sentPalette);
        else _fullWait = 0f; // these tiles were marked as sent
    }
}
