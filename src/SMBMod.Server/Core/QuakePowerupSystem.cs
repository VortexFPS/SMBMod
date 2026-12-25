using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Services;

namespace SMBMod.Server.Core;

/// <summary>Runs down the timed powerups: warnings before the end, the glow, and what each gives while it lasts.</summary>
public static class QuakePowerupSystem
{
    private const float WarningTime = 3f;
    private const float InvisibleAlpha = 0.25f;
    private const int DimLight = 8; // EF_DIMLIGHT

    private const QuakePowerups Glowing = QuakePowerups.Quad | QuakePowerups.Invulnerability
        | QuakePowerups.EmpathyShields | QuakePowerups.Shield;

    /// <summary>What a powerup says and plays shortly before it ends.</summary>
    private sealed record Ending(QuakePowerups Powerup, string Text, string Sample);

    private static readonly Ending[] Endings =
    [
        new(QuakePowerups.Quad, "Quad Damage is wearing off", "items/damage2.wav"),
        new(QuakePowerups.Invulnerability, "Protection is almost burned out", "items/protect2.wav"),
        new(QuakePowerups.Invisibility, "Ring of Shadows magic is fading", "items/inv2.wav"),
        new(QuakePowerups.Suit, "Air supply in Biosuit expiring", "items/suit2.wav"),
        new(QuakePowerups.Wetsuit, "Air supply in Wetsuit is running out", "items/suit2.wav"),
        new(QuakePowerups.EmpathyShields, "Empathy Shields are running out", "items/suit2.wav"),
        new(QuakePowerups.Shield, "Shield failing...", "shield/fadeout.wav"),
        new(QuakePowerups.AntiGrav, "Antigrav failing...", "belt/fadeout.wav"),
        new(QuakePowerups.JumpBoots, "Jump Boots battery is depleting...", "items/jboots_timed.wav"),
        new(QuakePowerups.DoubleJumpBoots, "Double Jump Boots losing charge...", "items/jboots_timed.wav"),
        new(QuakePowerups.Sharpshooter, "Sharp Shooter ammo supply depleting", "items/sharp2.wav"),
        new(QuakePowerups.Vampirism, "You feel sated...", "items/vampfade.wav"),
        new(QuakePowerups.Berserk, "Your rage subsides...", "items/berserk_fade.wav"),
    ];

    public static void Update(QuakeGame game, QuakePlayerState state, float now, float frameTime)
    {
        Entity player = state.Player;
        foreach (Ending ending in Endings)
        {
            float left = state.PowerupTimeLeft(ending.Powerup, now);
            if (left is <= 0f or > WarningTime || left + frameTime <= WarningTime)
                continue;
            game.CenterPrint(player, ending.Text);
            QuakeGame.Sound(player, ending.Sample, channel: SoundChannel.TriggerAuto);
        }

        UpdateLook(state, now);
        if (state.HasPowerup(QuakePowerups.FieldGenerator, now) && state.FieldGeneratorHealth <= 0f)
            state.RemovePowerup(QuakePowerups.FieldGenerator);
    }

    private static void UpdateLook(QuakePlayerState state, float now)
    {
        Entity player = state.Player;
        bool glow = (state.ActivePowerups(now) & Glowing) != 0;
        if (glow != state.Glowing)
        {
            state.Glowing = glow;
            player.Effects = glow ? player.Effects | DimLight : player.Effects & ~DimLight;
        }

        bool invisible = state.HasPowerup(QuakePowerups.Invisibility, now);
        if (invisible != state.Invisible)
        {
            state.Invisible = invisible;
            player.Alpha = invisible ? InvisibleAlpha : 1f;
        }
    }
}
