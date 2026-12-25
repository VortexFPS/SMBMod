using SMBMod.Client.Logic;
using SMBMod.Shared;
using Vortex.Modding;

namespace SMBMod.Client;

/// <summary>What the parts of the HUD are given each frame. One object, filled again every frame.</summary>
internal sealed class FrameContext
{
    public readonly ClientState State = new();
    public float Dt, Width, Height;
    public double Time;
    public ModInputState Input;
    /// <summary>False until the client is connected and knows where its player is.</summary>
    public bool HasPlayer;
    public LocalPlayerState Local;
    public PlayerView View;
    public ViewProjection Projection;
    public MatchState Match;
    /// <summary>The Game Boy is raised: the bars stay, everything in the middle of the screen goes.</summary>
    public bool GameBoyRaised;
    /// <summary>The shop or the wheel is open.</summary>
    public bool MenuOpen;

    public bool Has(HudFlags flag) => State.HasHud && State.Hud.Has(flag);
    public bool ShowScores => Has(HudFlags.ShowScores | HudFlags.Intermission) || (HasPlayer && !View.Alive && !GameBoyRaised);
    public bool HudHidden => Has(HudFlags.Hidden);

    private float _fov = 100f, _fovCheck;

    public void Begin(float dt)
    {
        Dt = dt;
        Time = Mod.Time;
        ScreenState screen = Mod.Screen;
        // Never 0: sizes are divided by.
        Width = screen.VirtualWidth > 0f ? screen.VirtualWidth : 800f;
        Height = screen.VirtualHeight > 0f ? screen.VirtualHeight : 600f;
        Input = Mod.Input;
        Local = Mod.LocalPlayer;
        Match = Mod.Match;
        HasPlayer = Local.EntityIndex != 0 || Local.Health != 0f;
        bool hasExtra = Mod.TryGetHudExtra(out ModHudExtraState extra);
        State.Advance(dt);
        if (State.HasHud) FromSnapshot(State.Hud, extra);
        else FromClient(hasExtra, extra);

        // Reading a setting makes a string, so only now and then: nobody changes fov sixty times a second.
        if ((_fovCheck -= dt) <= 0f)
        {
            _fovCheck = 5f;
            if (Mod.TryGetCvar("fov", out string text) && float.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float fov) && fov is > 1f and < 179f)
                _fov = fov;
        }
        Projection = new ViewProjection(Local.OriginX, Local.OriginY, Local.OriginZ + ViewProjection.EyeHeight, Local.Pitch, Local.Yaw, Local.Roll, _fov, Width, Height);
    }

    private void FromSnapshot(HudSnapshotMessage hud, in ModHudExtraState extra)
    {
        View = new PlayerView
        {
            Health = hud.Health, Armor = hud.ArmorValue, ArmorKind = hud.Armor, AmmoKind = hud.ActiveAmmo, Ammo = hud.ActiveAmmoCount,
            Shells = hud.Ammo[0], Nails = hud.Ammo[1], Rockets = hud.Ammo[2], Cells = hud.Ammo[3],
            WeaponsOwned = hud.WeaponsOwned, ActiveSlot = hud.ActiveSlot, Frags = hud.Frags, Alive = hud.Health > 0,
            Quad = State.HasEffect(StatusEffect.Quad), Invulnerable = State.HasEffect(StatusEffect.Pentagram), Invisible = State.HasEffect(StatusEffect.Ring),
            DamageFlash = Finite(extra.DamageFlash), Underwater = Finite(extra.UnderwaterFraction),
        };
    }

    private void FromClient(bool hasExtra, in ModHudExtraState extra)
    {
        float armor = Finite(Local.Armor), health = Finite(Local.Health);
        View = new PlayerView
        {
            Health = health, Armor = armor,
            ArmorKind = armor <= 0f ? ArmorKind.None : armor <= 100f ? ArmorKind.Green : armor <= 150f ? ArmorKind.Yellow : ArmorKind.Red,
            AmmoKind = AmmoKind.None, Ammo = -1, ActiveSlot = 255,
            Alive = hasExtra ? extra.AliveState != 0 : health > 0f,
        };
        if (!hasExtra) return;
        (View.Shells, View.Nails, View.Rockets, View.Cells) = (extra.AmmoShells, extra.AmmoNails, extra.AmmoRockets, extra.AmmoCells);
        View.Frags = extra.Frags;
        (View.Quad, View.Invulnerable, View.Invisible) = (extra.QuadTime > 0f, extra.InvulnTime > 0f, extra.InvisTime > 0f);
        (View.DamageFlash, View.Underwater) = (Finite(extra.DamageFlash), Finite(extra.UnderwaterFraction));
        float[] left = State.Effects.TimeLeft;
        left[(int)StatusEffect.Quad] = Math.Max(0f, Finite(extra.QuadTime));
        left[(int)StatusEffect.Pentagram] = Math.Max(0f, Finite(extra.InvulnTime));
        left[(int)StatusEffect.Ring] = Math.Max(0f, Finite(extra.InvisTime));
        left[(int)StatusEffect.Biosuit] = Math.Max(0f, Finite(extra.SuitTime));
    }

    private static float Finite(float value) => float.IsFinite(value) ? value : 0f;
}
