using SMBMod.Server.Weapons;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;

namespace SMBMod.Server.Core;

/// <summary>Builds the status bar of a player and decides when it is worth sending.</summary>
public static class QuakeHud
{
    /// <summary>Everything is sent again after this long, for a client that missed something.</summary>
    private const float FullInterval = 2f;

    /// <summary>The client counts timers down on its own; a smaller difference than this is not sent.</summary>
    private const float TimerTolerance = 0.25f;

    public static SmbHudSnapshot Build(QuakeGame game, QuakePlayerState state, float now)
    {
        Entity player = state.Player;
        var gun = Shared.Catalogs.QuakeWeapons.Get(player.Smb().Selected);
        var ammo = gun.Ammo switch
        {
            Shared.Catalogs.QuakeAmmo.MultiRockets => AmmoKind.MultiRockets,
            Shared.Catalogs.QuakeAmmo.Plasma => AmmoKind.Plasma,
            _ => (AmmoKind)gun.Ammo,
        };
        var hud = new SmbHudSnapshot
        {
            Flags = (game.Coop ? HudFlags.Coop : game.Deathmatch ? HudFlags.Deathmatch : 0)
                | (gun.Has(Shared.Catalogs.QuakeWeaponFlags.Mana) ? HudFlags.Mana : 0),
            WeaponName = gun.DisplayName,
            MapTitle = game.MapTitle,
            Frags = player is Player p ? (int)p.ScoreFrags : (int)player.Frags,
            ActiveAmmo = ammo,
            ActiveAmmoCount = ammo == AmmoKind.None ? -1 : (int)Qc.Ammo(player, gun.Ammo),
            Health = (int)MathF.Ceiling(player.Health),
            MaxHealth = (int)(player.MaxHealth > 0f ? player.MaxHealth : 100f),
            Armor = (int)MathF.Ceiling(player.ArmorValue),
            ArmorType = state.ArmorType,
            Items = state.Items,
            Powerups = state.ActivePowerups(now),
            Passives = state.Passives,
            Runes = state.Runes,
            Weapons = state.Weapons,
            ActiveWeapon = (byte)state.ActiveWeapon,
            Shells = state.GetAmmo(QuakeAmmo.Shells),
            Nails = state.GetAmmo(QuakeAmmo.Nails),
            Rockets = state.GetAmmo(QuakeAmmo.Rockets),
            Cells = state.GetAmmo(QuakeAmmo.Cells),
            LavaNails = state.GetAmmo(QuakeAmmo.LavaNails),
            MultiRockets = state.GetAmmo(QuakeAmmo.MultiRockets),
            Plasma = state.GetAmmo(QuakeAmmo.Plasma),
            Gold = state.Gold,
            Champion = state.Champion,
            Mana = (byte)Math.Clamp(state.Mana, 0, 255),
            WorldType = game.WorldType,
            Skill = game.Skill,
            SecretsFound = game.SecretsFound,
            SecretsTotal = game.SecretsTotal,
            MonstersKilled = game.MonstersKilled,
            MonstersTotal = game.MonstersTotal,
            Air = player.WaterLevel >= 3 ? MathF.Max(0f, state.AirFinished - now) : -1f,
            MoveState = MoveStateOf(state, game.Mode, now),
            TrickScore = state.Skate.Score,
            RunTime = RunTimeOf(state, game.Mode, now),
            Checkpoint = CheckpointOf(state, game.Mode),
        };
        for (int i = 0; i < SmbHudSnapshot.PowerupCount; i++)
            hud.PowerupTimers[i] = state.PowerupTimeLeft((QuakePowerups)(1 << i), now);
        return hud;
    }

    /// <summary>Whether <paramref name="hud"/> tells the client something it does not know or work out itself.</summary>
    internal static bool IsNews(QuakePlayerState receiver, SmbHudSnapshot hud, float now)
    {
        if (!receiver.SnapshotSent || now >= receiver.NextFullSnapshot)
            return true;

        ref SmbHudSnapshot last = ref receiver.LastSnapshot;
        float passed = now - receiver.SnapshotTime;
        hud.Air = Expected(hud.Air, last.Air, last.Air < 0f ? 0f : -passed);
        hud.RunTime = Expected(hud.RunTime, last.RunTime, last.RunTime > 0f ? passed : 0f);
        for (int i = 0; i < SmbHudSnapshot.PowerupCount; i++)
            hud.PowerupTimers[i] = Expected(hud.PowerupTimers[i], last.PowerupTimers[i], -passed);
        return !hud.Equals(last);
    }

    internal static void Sent(QuakePlayerState receiver, in SmbHudSnapshot hud, float now)
    {
        receiver.LastSnapshot = hud;
        receiver.SnapshotSent = true;
        receiver.SnapshotTime = now;
        receiver.NextFullSnapshot = now + FullInterval;
    }

    /// <summary>The value last sent, when a clock that ran on from there shows about the current one.</summary>
    private static float Expected(float value, float sent, float passed)
        => MathF.Abs(MathF.Max(sent < 0f ? sent : 0f, sent + passed) - value) <= TimerTolerance ? sent : value;

    private static SmbMoveState MoveStateOf(QuakePlayerState state, QuakeGameMode mode, float now)
    {
        SmbMoveState move = default;
        if (state.Slide.Active || state.Slide.Crouching)
            move |= SmbMoveState.Sliding;
        if (state.Skate.Active)
            move |= SmbMoveState.Skating;
        if (state.Skate.Active && state.Skate.Grind != SkateGrind.None)
            move |= SmbMoveState.Grinding;
        if (state.Grapple.Attached)
            move |= SmbMoveState.Grappling;
        if (mode == QuakeGameMode.JumpsDoneWell)
            move |= SmbMoveState.JumpRun;
        if (state.Skate.Falling)
            move |= SmbMoveState.BoardFalling;
        if (state.GameBoyActive)
            move |= SmbMoveState.GameBoy;
        if (state.FrozenUntil > now)
            move |= SmbMoveState.Frozen;
        return move;
    }

    private static float RunTimeOf(QuakePlayerState state, QuakeGameMode mode, float now) => mode switch
    {
        QuakeGameMode.JumpsDoneWell => state.JumpRun.Run.Elapsed(now),
        QuakeGameMode.Slide when state.Slide.Checkpoints != 0 => now - state.Slide.StartTime,
        _ => 0f,
    };

    /// <summary>How many checkpoints of the run lie behind the player.</summary>
    private static byte CheckpointOf(QuakePlayerState state, QuakeGameMode mode) => mode switch
    {
        QuakeGameMode.JumpsDoneWell => (byte)Math.Min(255, state.JumpRun.Run.Splits.Count),
        QuakeGameMode.Slide => (byte)System.Numerics.BitOperations.PopCount((uint)state.Slide.Checkpoints >> 1),
        _ => 0,
    };
}
