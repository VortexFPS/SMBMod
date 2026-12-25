using SMBMod.Client.Logic;
using SMBMod.Pico8;
using SMBMod.Shared;
using SMBMod.Shared.GameBoy;
using Vortex.Modding;

namespace SMBMod.Client;

/// <summary>All cartridge I/O stays inside the mod pack and the current sandbox session.</summary>
internal sealed class GameBoyHostAdapter : IGameBoyHost, IP8CartSource
{
    private const string Folder = "data/p8/";
    private readonly short[] _audio = new short[4096];
    private DynamicTexture _texture;
    private bool _bound;
    private P8State _lastState;
    public GameBoyController Controller { get; private set; } = null!;
    public ref readonly DynamicTexture Texture => ref _texture;

    public void Init()
    {
        Controller = new(this, new P8MemoryStorage(), this);
        // Read and compile the bundled fallback under mod_init's budget. Stop before the first
        // Lua instruction. No history, sound, capture or server traffic until the player equips it.
        if (Controller.Library.Find(GameBoyController.DefaultCart) is { } path)
        {
            Controller.Console.Load(path);
            while (Controller.Console.State == P8State.Loading) Controller.Console.Step();
        }
        _texture = DynamicTexture.Create(GameBoyScreen.Size, GameBoyScreen.Size);
        if (_texture.IsValid) _texture.Update(Controller.Rgba);
    }

    public IReadOnlyList<string> ListCarts() => Mod.ListData(Folder)
        .Where(path => path.StartsWith(Folder, StringComparison.Ordinal))
        .Select(path => path[Folder.Length..]).ToArray();

    public byte[]? ReadFile(string path) => P8CartParser.IsSafeRelativePath(path) ? Mod.ReadData(Folder + path) : null;
    public bool SendToServer(ReadOnlySpan<byte> message) => Mod.SendToServer(message);

    public void PlaySound(GameBoySound sound, float volume)
    {
        int asset = sound == GameBoySound.PowerOn ? Art.PowerOn : Art.Blip;
        if (asset != 0) Draw.Sound(asset, 0, volume);
    }

    public void Receive(int id, ReadOnlySpan<byte> payload)
    {
        if (id == SmbNetEvents.GameBoyState)
        {
            if (!GameBoyProtocol.TryReadState(payload, out byte slot, out var state, out _)) return;
            if ((state.Flags & GameBoyFlags.Watching) != 0)
                Controller.Watcher.Watch(state.Mode == GameBoyMode.Closed ? -1 : slot);
            else
            {
                Controller.LocalSlot = slot;
                Controller.IsSpectator = (state.Flags & GameBoyFlags.Spectator) != 0;
                Controller.IsEquipped = (state.Flags & GameBoyFlags.Equipped) != 0;
                if ((state.Flags & GameBoyFlags.HasTarget) == 0) Controller.Watcher.Watch(-1);
                if (Controller.IsEquipped && !Controller.IsRaised)
                {
                    if (state.Cart.Length > 0 && state.Cart != Controller.CartName) Controller.LoadCart(state.Cart);
                    if (state.Mode != GameBoyMode.Closed) Controller.Raise();
                }
            }
        }
        Controller.Receive(id, payload);
    }

    /// <summary>A key of the player's keyboard, for cartridges that read it with stat(28).</summary>
    public void Key(ReadOnlySpan<byte> payload)
    {
        if (!Mod.TryDecodeKeyEvent(ModClientEvent.Key, payload, out ModKeyEvent key)) return;
        int scancode = Scancodes.FromKeyCode((int)key.KeyCode);
        // Enter, Backspace and Tab come only as keys; SetKey types their characters for stat(31).
        if (scancode != 0) Controller.SetKey(scancode, key.IsPressed, key.IsRepeat);
    }

    /// <summary>Typed text as UTF-8, for stat(31).</summary>
    public void Text(ReadOnlySpan<byte> payload) => Controller.TypeText(payload);

    public void ReleaseKeys() => Controller.ReleaseKeys();

    public void Step(float dt, in GameBoyInput input)
    {
        if (_texture.IsValid && _bound != Controller.IsEquipped)
        {
            if (Controller.IsEquipped) Mod.BindViewmodelScreen(_texture);
            else Mod.UnbindViewmodelScreen();
            _bound = Controller.IsEquipped;
        }
        if (Controller.Update(dt, input) && _texture.IsValid) _texture.Update(Controller.Rgba);
        int count = Controller.ReadAudio(_audio);
        if (count > 0) Mod.PushAudioPcm(0, GameBoyController.SampleRate, _audio.AsSpan(0, count));
        if (!Controller.IsEquipped || _lastState == Controller.Console.State) return;
        _lastState = Controller.Console.State;
        if (_lastState == P8State.Failed) Mod.Log(Controller.Console.Error, 2);
        if (_lastState == P8State.Running) Mod.Log("PICO-8 running " + Controller.CartName);
    }

    public void Shutdown()
    {
        Controller.TurnOff();
        if (_bound) Mod.UnbindViewmodelScreen();
        if (_texture.IsValid) _texture.Destroy();
    }
}
