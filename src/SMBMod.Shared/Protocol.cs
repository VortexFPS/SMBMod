namespace SMBMod.Shared;

/// <summary>
/// Wire event IDs exchanged between SMBMod.Server (via IServerModChannel.SendToClient)
/// and SMBMod.Client WASM (via mod_event / send_to_server).
/// All IDs are >= 0 (negative IDs are reserved for client-local Vortex events).
/// </summary>
public static class SmbNetEvents
{
    // Server -> Client (mod_event id)
    public const int HudSnapshot = 1;           // Quake player HUD/sbar/inventory/powerups/champion/shop/score snapshot
    public const int CenterPrint = 2;           // Quake centerprint / notification text + duration + style
    public const int ShopState = 3;             // Shop catalog / prices / player currency / open-close state
    public const int RadialMenuState = 4;       // Radial menu entries & active selection
    public const int VoteState = 5;             // Active vote prompt, yes/no tallies, timer
    public const int ChampionState = 6;         // Selected champion id, cooldowns, passive/active status
    public const int HordeWaveState = 7;        // Horde / TD wave number, monsters remaining, boss HP bar
    public const int StatusEffectsSync = 8;     // Active status effects bitmask & remaining timers
    public const int ParticleEffect = 9;        // Custom Quake particle/beam/explosion visual hint
    public const int Nameplates = 10;
    public const int Scoreboard = 11;
    public const int ScreenChange = 12;
    public const int MusicChange = 13;
    public const int GameBoyState = 20;         // Game Boy weapon active/equipped/spectator target/cartridge sync
    public const int GameBoyScreenDelta = 21;   // Compressed/tiled 128x128 spectator screen stream chunk
    public const int GameBoyAudioHint = 22;     // Spectator audio cue sync

    // Client -> Server (first byte opcode of send_to_server payload)
    public const byte C2S_ShopPurchase = 1;
    public const byte C2S_ShopClose = 2;
    public const byte C2S_SelectChampion = 3;
    public const byte C2S_ChampionAbility = 4;
    public const byte C2S_RadialSelect = 5;
    public const byte C2S_VoteCast = 6;
    public const byte C2S_GameBoyActive = 20;     // Playing / menu / closed state + current cart name
    public const byte C2S_GameBoyLaunchCart = 21; // Launch cartridge projectile on fire
    public const byte C2S_GameBoyScreenFrame = 22;// Spectator screen frame packet (rate-limited)
    public const byte C2S_GameBoyButtonSync = 23; // Compact P1/P2 button bitmask for spectators
}
