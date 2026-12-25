using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;

namespace SMBMod.Server.Core;

/// <summary>What the map itself does to a player: lava, slime, drowning and hard landings.</summary>
public static class QuakeHazards
{
    /// <summary>Seconds a player can hold their breath.</summary>
    public const float AirSupply = 12f;

    private const float LavaInterval = 0.2f;
    private const float LavaIntervalSuit = 1f;
    private const float LavaDamage = 10f;
    private const float SlimeInterval = 1f;
    private const float SlimeDamage = 4f;
    private const float LandingSpeed = -300f;
    private const float HurtingSpeed = -650f;

    public static void Update(QuakeGame game, QuakePlayerState state, float now)
    {
        Entity player = state.Player;
        if (!QuakeGame.IsAlive(player))
            return;
        UpdateLanding(game, state);
        UpdateAir(game, state, now);
        UpdateLiquid(game, state, now);
    }

    /// <summary>The damage of the next second without air: 4, 6, 8 … 14, then 10 each.</summary>
    public static float NextDrownDamage(float previous)
    {
        float next = previous + 2f;
        return next > 15f ? 10f : next;
    }

    private static void UpdateAir(QuakeGame game, QuakePlayerState state, float now)
    {
        Entity player = state.Player;
        bool breathing = player.WaterLevel < 3
            || state.HasPowerup(QuakePowerups.Wetsuit, now)
            || state.HasPowerup(QuakePowerups.Suit, now);
        if (breathing)
        {
            if (player.WaterLevel < 3)
            {
                if (state.AirFinished < now)
                    QuakeGame.Sound(player, "player/gasp2.wav", channel: SoundChannel.VoiceAuto);
                else if (state.AirFinished < now + AirSupply - 3f)
                    QuakeGame.Sound(player, "player/gasp1.wav", channel: SoundChannel.VoiceAuto);
            }
            state.AirFinished = now + AirSupply;
            state.DrownDamage = 2f;
            return;
        }

        if (state.AirFinished >= now || state.NextDrownPain >= now)
            return;
        state.NextDrownPain = now + 1f;
        state.DrownDamage = NextDrownDamage(state.DrownDamage);
        game.Combat.HurtByMap(player, state.DrownDamage, QuakeDeathType.Drown);
    }

    private static void UpdateLiquid(QuakeGame game, QuakePlayerState state, float now)
    {
        Entity player = state.Player;
        if (player.WaterLevel <= 0)
        {
            if (!state.InWater)
                return;
            state.InWater = false;
            state.NextLiquidDamage = 0f;
            QuakeGame.Sound(player, "misc/quake_outwater.wav", channel: SoundChannel.Body);
            return;
        }

        var contents = (Contents)player.WaterType;
        if (!state.InWater)
        {
            state.InWater = true;
            state.NextLiquidDamage = 0f;
            QuakeGame.Sound(player, contents switch
            {
                Contents.Lava => "player/inlava.wav",
                Contents.Slime => "player/slimbrn2.wav",
                _ => "player/inh2o.wav",
            }, channel: SoundChannel.Body);
        }

        if (state.NextLiquidDamage > now)
            return;
        bool suit = state.HasPowerup(QuakePowerups.Suit, now);
        if (contents == Contents.Lava)
        {
            state.NextLiquidDamage = now + (suit ? LavaIntervalSuit : LavaInterval);
            game.Combat.HurtByMap(player, LavaDamage * player.WaterLevel, QuakeDeathType.Lava);
        }
        else if (contents == Contents.Slime && !suit)
        {
            state.NextLiquidDamage = now + SlimeInterval;
            game.Combat.HurtByMap(player, SlimeDamage * player.WaterLevel, QuakeDeathType.Slime);
        }
    }

    private static void UpdateLanding(QuakeGame game, QuakePlayerState state)
    {
        Entity player = state.Player;
        if (state.Skate.Active || state.Slide.Active || game.Mode == QuakeGameMode.JumpsDoneWell)
        {
            state.FallSpeed = 0f;
            return;
        }
        if (!QuakeGame.OnGround(player))
        {
            state.FallSpeed = player.Velocity.Z;
            return;
        }

        float speed = state.FallSpeed;
        state.FallSpeed = 0f;
        // Whoever jumps higher also lands harder without getting hurt.
        float scale = MathF.Max(1f, state.JumpFactor);
        if (speed >= LandingSpeed * scale)
            return;
        if (player.WaterLevel > 0 && (Contents)player.WaterType == Contents.Water)
        {
            QuakeGame.Sound(player, "player/h2ojump.wav", channel: SoundChannel.PlayerAuto);
        }
        else if (speed < HurtingSpeed * scale)
        {
            QuakeGame.Sound(player, "player/land2.wav", channel: SoundChannel.PlayerAuto);
            game.Combat.HurtByMap(player, QuakeCvars.FallDamage.Value, QuakeDeathType.Fall);
        }
        else
        {
            QuakeGame.Sound(player, "player/land.wav", channel: SoundChannel.PlayerAuto);
        }
    }
}
