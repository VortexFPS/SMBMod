using SMBMod.Shared;
using SMBMod.Shared.GameBoy;

namespace SMBMod.Pico8;

/// <summary>
/// Another player's Game Boy as a spectator sees and hears it. The picture arrives in pieces; the sound is played by a
/// sound chip of its own from the cartridge's data, so only the names of the sounds travel.
/// </summary>
public sealed class GameBoyWatcher
{
    private readonly P8CartLibrary _library;
    private readonly GameBoyScreenDecoder _decoder = new();
    private readonly byte[] _pixels = new byte[GameBoyScreen.Pixels];
    private readonly P8Memory _memory = new();
    private readonly P8Audio _audio;
    private readonly GameBoyAudioCue[] _cues = new GameBoyAudioCue[GameBoyProtocol.MaxCues];
    private string _soundCart = "";

    internal GameBoyWatcher(P8CartLibrary library)
    {
        _library = library;
        _audio = new P8Audio(_memory);
    }

    /// <summary>The player being watched, or -1.</summary>
    public int Slot { get; private set; } = -1;

    public GameBoyStatus Status { get; private set; }

    /// <summary>What the player holds down, to show on the buttons of the drawn Game Boy.</summary>
    public GameBoyButtons Buttons { get; private set; }

    /// <summary>128x128 display colours 0-31.</summary>
    public ReadOnlySpan<byte> Pixels => _pixels;

    /// <summary>True once there is a picture of this player's Game Boy.</summary>
    public bool HasPicture { get; private set; }

    internal bool Changed { get; set; }

    /// <summary>Receives sounds of the Game Boy itself, not of its cartridge.</summary>
    internal Action<GameBoySound>? SoundCalled { get; set; }

    public void Watch(int slot)
    {
        if (slot == Slot) return;
        Slot = slot;
        Status = new GameBoyStatus(GameBoyMode.Closed, 0, GameBoyFlags.None, "");
        Buttons = default;
        _decoder.Reset();
        _soundCart = "";
        _audio.PowerOn();
        Array.Clear(_pixels);
        HasPicture = false;
        Changed = true;
    }

    /// <summary>Takes a server message. False when it is not about the watched player or is malformed.</summary>
    public bool Receive(int messageId, ReadOnlySpan<byte> payload)
    {
        if (Slot < 0 || payload.IsEmpty || payload[0] != Slot) return false;
        switch (messageId)
        {
            case SmbNetEvents.GameBoyState:
                if (!GameBoyProtocol.TryReadState(payload, out _, out GameBoyStatus status, out GameBoyButtons buttons)) return false;
                if (status.Session != Status.Session || status.Cart != Status.Cart || status.Mode == GameBoyMode.Closed) _audio.PowerOn();
                (Status, Buttons) = (status, buttons);
                return true;
            case SmbNetEvents.GameBoyScreenDelta:
                if (!GameBoyProtocol.TryReadScreenDelta(payload, out _, out ReadOnlySpan<byte> chunk) || !_decoder.Apply(chunk)) return false;
                if (_decoder.Rebuilding) return true;
                _decoder.Picture.CopyTo(_pixels);
                HasPicture = Changed = true;
                return true;
            case SmbNetEvents.GameBoyAudioHint:
                if (!GameBoyProtocol.TryReadAudioHint(payload, out _, _cues, out int count)) return false;
                foreach (GameBoyAudioCue cue in _cues.AsSpan(0, count)) Play(cue);
                return true;
            default:
                return false;
        }
    }

    /// <summary>Plays a sound of the watched cartridge.</summary>
    public void Play(in GameBoyAudioCue cue)
    {
        switch (cue.Kind)
        {
            case GameBoyAudioCueKind.Interface:
                if (cue.Id is >= 0 and <= (int)GameBoySound.Blip) SoundCalled?.Invoke((GameBoySound)cue.Id);
                break;
            case GameBoyAudioCueKind.Sfx when LoadSounds():
                _audio.Sfx(cue.Id, cue.Channel, cue.Offset, cue.Length);
                break;
            case GameBoyAudioCueKind.Music when LoadSounds():
                _audio.Music(cue.Id, cue.Length * 16, cue.Channel);
                break;
        }
    }

    /// <summary>Puts the cartridge's sounds in memory. False when this player does not have the cartridge.</summary>
    private bool LoadSounds()
    {
        string cart = Status.Cart;
        if (cart.Length == 0) return false;
        if (cart == _soundCart) return true;
        // The name comes from another machine; the library only ever finds cartridges it has listed itself.
        if (_library.Find(cart) is not { } path) return false;
        try
        {
            if (_library.Source.ReadFile(path) is not { } file) return false;
            P8Cart.Parse(path, file, _library.Source).Rom.CopyTo(_memory.Ram, 0);
        }
        catch (P8CartException)
        {
            return false;
        }
        _audio.PowerOn();
        _soundCart = cart;
        return true;
    }

    internal bool IsAudible => Status.Mode == GameBoyMode.Playing && (Status.Flags & GameBoyFlags.Muted) == 0;

    internal void Render(Span<short> samples, float volume)
    {
        _audio.Volume = volume;
        _audio.Render(samples);
    }

    internal void Skip(int samples) => _audio.Skip(samples);
}
