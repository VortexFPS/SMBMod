using System.Numerics;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Core;

/// <summary>The special movement modes of the mod.</summary>
public enum QuakeGameMode : byte
{
    None,
    Slide,
    Skate,
    JumpsDoneWell,
}

/// <summary>
/// What the systems of the mod share: the players' states, the rules of the current map, and the ways to tell
/// players something. One instance lives as long as the map.
/// </summary>
public sealed class QuakeGame
{
    public QuakeGame() => Combat = new QuakeCombatSystem(this);

    public QuakePlayerStates Players { get; } = new();

    public QuakeCombatSystem Combat { get; }

    /// <summary>Best times of the slide and JumpsDoneWell runs.</summary>
    public QuakeRunRecords Records { get; } = new();

    public string MapTitle { get; set; } = "";

    public string MapName { get; set; } = "";

    /// <summary>The <c>worldtype</c> key of the map's worldspawn.</summary>
    public QuakeWorldType MapWorldType { get; set; } = QuakeWorldType.Medieval;

    public QuakeWorldType WorldType
        => QuakeCvars.WorldType.Int >= 0 ? (QuakeWorldType)QuakeCvars.WorldType.Int : MapWorldType;

    public QuakeGameMode Mode => QuakeCvars.Mode.Text.ToLowerInvariant() switch
    {
        "slide" => QuakeGameMode.Slide,
        "skate" => QuakeGameMode.Skate,
        "jdw" or "jumpsdonewell" => QuakeGameMode.JumpsDoneWell,
        _ => QuakeGameMode.None,
    };

    public bool Coop => QuakeCvars.Coop.Bool;

    public bool Deathmatch => QuakeCvars.Deathmatch.Bool && !Coop;

    public QuakeSkill Skill => (QuakeSkill)Math.Clamp(QuakeCvars.Skill.Int, 0, 3);

    public static float Now => Api.Services is null ? 0f : Api.Clock.Time;

    // ----- counters of the map -----
    public int SecretsTotal { get; set; }

    public int SecretsFound { get; set; }

    public int MonstersTotal { get; set; }

    public int MonstersKilled { get; set; }

    /// <summary>Points of a player in the current mode; the host's scores by default.</summary>
    public Action<Entity, int> AddFrags { get; set; } = DefaultAddFrags;

    // ----- output; the mod connects these to the network -----
    public event Action<Entity, SmbCenterPrint>? CenterPrinted;

    public event Action<SmbParticleEffect>? ParticlesSpawned;

    /// <summary>A line for the console and message area of every player.</summary>
    public event Action<string>? Announced;

    /// <summary>The map asks for the next level.</summary>
    public event Action<string>? LevelChangeRequested;

    /// <summary>Every client entity that is playing (not an observer).</summary>
    public IEnumerable<Entity> ActivePlayers
        => Players.All.Select(static state => state.Player)
            .Where(static player => !player.IsFreed && player is not Player { IsObserver: true });

    public static bool IsPlayer(Entity? entity) => entity is { IsFreed: false } && (entity.Flags & EntFlags.Client) != 0;

    public static bool IsMonster(Entity? entity) => entity is { IsFreed: false } && (entity.Flags & EntFlags.Monster) != 0;

    public static bool IsAlive(Entity? entity)
        => entity is { IsFreed: false, Health: > 0f, DeadState: DeadFlag.No } && entity is not Player { IsObserver: true };

    public static bool OnGround(Entity entity) => (entity.Flags & EntFlags.OnGround) != 0;

    public static void ClearOnGround(Entity entity)
    {
        entity.Flags &= ~EntFlags.OnGround;
        entity.GroundEntity = null;
    }

    public void CenterPrint(Entity? player, string text, SmbCenterPrintStyle style = SmbCenterPrintStyle.Normal, float duration = 2f)
    {
        if (player is not null && IsPlayer(player) && text.Length > 0)
            CenterPrinted?.Invoke(player, new SmbCenterPrint(text, duration, style));
    }

    public void CenterPrintAll(string text, SmbCenterPrintStyle style = SmbCenterPrintStyle.Normal, float duration = 2f)
    {
        foreach (Entity player in ActivePlayers.ToArray())
            CenterPrint(player, text, style, duration);
    }

    public void Announce(string text)
    {
        if (text.Length > 0)
            Announced?.Invoke(text);
    }

    public void Particles(SmbParticleKind kind, Vector3 origin, int count = 1, byte color = 0, float duration = 0f)
        => Beam(kind, origin, origin, count, color, duration);

    public void Beam(SmbParticleKind kind, Vector3 start, Vector3 end, int count = 1, byte color = 0, float duration = 0f)
        => ParticlesSpawned?.Invoke(new SmbParticleEffect(kind, start.X, start.Y, start.Z, end.X, end.Y, end.Z,
            (byte)Math.Clamp(count, 0, 255), color, duration));

    public static void Sound(Entity entity, string sample, float volume = 1f, float attenuation = SoundLevels.AttenNorm,
        SoundChannel channel = SoundChannel.TriggerAuto, bool loop = false)
    {
        if (sample.Length > 0 && Api.Services is not null)
            Api.Sound.Play(entity, channel, sample, volume, attenuation, loop);
    }

    public static void StopSound(Entity entity, SoundChannel channel)
    {
        if (Api.Services is not null)
            Api.Sound.Stop(entity, channel);
    }

    public void RequestLevel(string map) => LevelChangeRequested?.Invoke(map);

    /// <summary>Hurts <paramref name="target"/> with one of Quake's causes of death.</summary>
    public static float Hurt(Entity target, Entity? inflictor, Entity? attacker, float amount, QuakeDeathType cause,
        Vector3 force = default)
        => target.IsFreed
            ? 0f
            : VortexArena.Common.Gameplay.Damage.Combat.Damage(target, inflictor, attacker, amount, QuakeDeath.HostName(cause),
                (target.AbsMin + target.AbsMax) * 0.5f, force);

    /// <summary>A random number between 0 and 1 from the game's own generator.</summary>
    public static float Random() => Prandom.Float();

    private static void DefaultAddFrags(Entity entity, int points)
    {
        if (entity is Player player)
            player.ScoreFrags += points;
        entity.Frags += points;
    }
}
