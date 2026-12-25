using SMBMod.Shared;

namespace SMBMod.Client.Logic;

/// <summary>
/// The latest of everything the server told this client. A message that does not decode changes nothing: each
/// is read into a spare object that takes the place of the current one only when all of it was good.
/// </summary>
public sealed class ClientState
{
    private HudSnapshotMessage _hudSpare = new();
    private RadialMenuMessage _radialSpare = new();
    private VoteStateMessage _voteSpare = new();
    private ChampionStateMessage _championSpare = new();
    private HordeWaveMessage _waveSpare = new();
    private StatusEffectsMessage _effectsSpare = new();
    private NameplatesMessage _platesSpare = new();
    private ScoreboardMessage _scoresSpare = new();
    public SmbScreenChange Screen { get; private set; }
    public float ScreenAge { get; private set; }
    public SmbMusicChange Music { get; private set; }
    private readonly CenterPrintMessage _centerPrint = new();

    public HudSnapshotMessage Hud { get; private set; } = new();
    public bool HasHud { get; private set; }
    public ShopStateMessage Shop { get; } = new();
    public RadialMenuMessage Radial { get; private set; } = new();
    public VoteStateMessage Vote { get; private set; } = new();
    public ChampionStateMessage Champion { get; private set; } = new();
    public HordeWaveMessage Wave { get; private set; } = new();
    public StatusEffectsMessage Effects { get; private set; } = new();
    public NameplatesMessage Nameplates { get; private set; } = new();
    public ScoreboardMessage Scoreboard { get; private set; } = new();
    public CenterPrintQueue CenterPrints { get; } = new();
    public ParticlePool Particles { get; } = new();
    /// <summary>Messages that did not decode, for the log.</summary>
    public int Rejected { get; private set; }

    /// <summary>Takes one server message. False = unknown, not for this class, or malformed.</summary>
    public bool Receive(int id, ReadOnlySpan<byte> payload)
    {
        bool ok;
        switch (id)
        {
            case SmbNetEvents.HudSnapshot:
                ok = _hudSpare.TryRead(payload);
                if (ok) { (Hud, _hudSpare) = (_hudSpare, Hud); HasHud = true; }
                break;
            case SmbNetEvents.CenterPrint:
                ok = _centerPrint.TryRead(payload);
                if (ok) CenterPrints.Add(_centerPrint);
                break;
            case SmbNetEvents.ShopState:
                // In place: a long catalogue arrives in pieces that fill the same list.
                ok = Shop.TryRead(payload);
                break;
            case SmbNetEvents.RadialMenuState:
                ok = _radialSpare.TryRead(payload);
                if (ok) (Radial, _radialSpare) = (_radialSpare, Radial);
                break;
            case SmbNetEvents.VoteState:
                ok = _voteSpare.TryRead(payload);
                if (ok) (Vote, _voteSpare) = (_voteSpare, Vote);
                break;
            case SmbNetEvents.ChampionState:
                ok = _championSpare.TryRead(payload);
                if (ok) (Champion, _championSpare) = (_championSpare, Champion);
                break;
            case SmbNetEvents.HordeWaveState:
                ok = _waveSpare.TryRead(payload);
                if (ok) (Wave, _waveSpare) = (_waveSpare, Wave);
                break;
            case SmbNetEvents.StatusEffectsSync:
                ok = _effectsSpare.TryRead(payload);
                if (ok) (Effects, _effectsSpare) = (_effectsSpare, Effects);
                break;
            case SmbNetEvents.ParticleEffect:
                ParticleMessage particle = default;
                ok = particle.TryRead(payload);
                if (ok) Particles.Add(particle);
                break;
            case SmbNetEvents.Nameplates:
                ok = _platesSpare.TryRead(payload);
                if (ok) (Nameplates, _platesSpare) = (_platesSpare, Nameplates);
                break;
            case SmbNetEvents.Scoreboard:
                ok = _scoresSpare.TryRead(payload);
                if (ok) (Scoreboard, _scoresSpare) = (_scoresSpare, Scoreboard);
                break;
            case SmbNetEvents.ScreenChange:
                ok = SmbScreenChange.TryRead(payload, out var screen);
                if (ok) { Screen = screen; ScreenAge = 0; }
                break;
            case SmbNetEvents.MusicChange:
                ok = SmbMusicChange.TryRead(payload, out var music);
                if (ok) Music = music;
                break;
            default:
                return false;
        }
        if (!ok) Rejected++;
        return ok;
    }

    /// <summary>Runs the countdowns between two server messages.</summary>
    public void Advance(float dt)
    {
        float[] left = Effects.TimeLeft;
        for (int i = 0; i < left.Length; i++)
            if (left[i] > 0f) left[i] = Math.Max(0f, left[i] - dt);
        Vote.TimeLeft = Math.Max(0f, Vote.TimeLeft - dt);
        Champion.AbilityCooldown = Math.Max(0f, Champion.AbilityCooldown - dt);
        Champion.PassiveCooldown = Math.Max(0f, Champion.PassiveCooldown - dt);
        Wave.PhaseTimeLeft = Math.Max(0f, Wave.PhaseTimeLeft - dt);
        CenterPrints.Advance(dt);
        Particles.Advance(dt);
        ScreenAge += dt;
    }

    public bool HasEffect(StatusEffect effect) => Effects.TimeLeft[(int)effect] != 0f;
}

/// <summary>
/// What the HUD shows about the viewed player this frame. The server's snapshot where there is one, otherwise
/// what the client itself knows, so the bar also works on a server without the server half of this mod.
/// </summary>
public struct PlayerView
{
    public float Health, Armor;
    public ArmorKind ArmorKind;
    public AmmoKind AmmoKind;
    /// <summary>Negative = the weapon uses none.</summary>
    public int Ammo;
    public int Shells, Nails, Rockets, Cells;
    public int WeaponsOwned, ActiveSlot;
    public int Frags;
    public bool Alive, Quad, Invulnerable, Invisible;
    public float DamageFlash, Underwater;
}
