using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary><c>trigger_changelevel</c>: the exit, once enough players have reached it.</summary>
public sealed class LevelExit : QuakeTriggerEntity
{
    /// <summary>The map where players choose where to go next.</summary>
    internal const string HubMap = "quake";

    private const float DefaultShare = 0.7f;
    private const int HeartsForTrueEnding = 8;
    private const float EndingPause = 20f;

    /// <summary>Quake's own episodes return to its start map; everywhere else that is this mod's hub.</summary>
    private static readonly string[] MapsBeforeStart = ["quake", "e1m7", "e2m6", "e3m6", "e4m7"];

    private static readonly string[] StartMaps = ["start", "hipstart", "rstart", "aopstart", "mgstart", "quake"];

    private readonly Dictionary<Entity, float> _nextRefusal = [];
    private readonly Dictionary<Entity, float> _nextEnding = [];
    private float _share;
    private float _openAt;
    private bool _found;
    private bool _left;
    private bool _wayOpen;

    /// <summary><c>hub_trigger_changelevel</c>: exists only for players who brought all four runes.</summary>
    public bool NeedsRunes { get; init; }

    /// <summary>
    /// The two ends of a JumpsDoneWell map, <c>trigger_end1</c> and <c>trigger_end2</c>; 0 for every other exit.
    /// </summary>
    public int JumpRunEnding { get; init; }

    public string NextMap { get; private set; } = "";

    public bool IsActive { get; private set; } = true;

    private readonly HashSet<Entity> _arrived = [];

    public override void Spawn()
    {
        if (JumpRunEnding > 0 && Game.Mode != QuakeGameMode.JumpsDoneWell)
        {
            Remove();
            return;
        }
        NextMap = JumpRunEnding > 0 ? HubMap : Map.GetString("map");
        if (NextMap.Length == 0)
        {
            World.Warn($"{ClassName} at {Origin} does not say which map comes next.");
            Remove();
            return;
        }
        if (NeedsRunes && (World.RunesFound & QuakeRunes.AllClassic) != QuakeRunes.AllClassic)
        {
            Remove();
            return;
        }
        if (NextMap == "start" && !MapsBeforeStart.Contains(Game.MapName, StringComparer.OrdinalIgnoreCase))
            NextMap = HubMap;
        SetUpVolume();
        IsActive = !HasTargetName || JumpRunEnding > 0;
        _share = MathF.Min(1f, Key("count", DefaultShare));
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null) => IsActive = true;

    public override void Touch(Entity other)
    {
        if (_left || !QuakeGame.IsPlayer(other) || !QuakeGame.IsAlive(other) || !IsActive || Locked)
            return;
        if (JumpRunEnding > 0)
            EndJumpRun(other);
        if (QuakeCvars.NoExitWithBoss.Bool && World.IsBossAlive())
        {
            if (_nextRefusal.GetValueOrDefault(other) <= Now)
            {
                _nextRefusal[other] = Now + 2f;
                World.Tell(other, "You can't leave while the boss lives!");
            }
            return;
        }
        if (QuakeCvars.NoExit.Int == 1 || (QuakeCvars.NoExit.Int == 2 && !StartMaps.Contains(Game.MapName, StringComparer.OrdinalIgnoreCase)))
        {
            Hurt(other, Edict, Edict, QuakeCombatSystem.LethalDamage, QuakeDeathType.NoExit);
            return;
        }
        if (Delay > 0f)
        {
            _openAt = Now + Delay;
            Delay = 0f;
            return;
        }
        if (Now < _openAt)
            return;

        foreach (LevelExit exit in World.OfType<LevelExit>())
            exit._arrived.Remove(other);
        _arrived.Add(other);

        Entity[] players = [.. Game.ActivePlayers.Where(static player => player is not Player { IsBot: true })];
        LevelExit[] same = [.. World.OfType<LevelExit>().Where(exit => exit.NextMap == NextMap)];
        if (!_found && players.Length > 1)
            Game.CenterPrintAll($"{other.NetName} found the exit!", SmbCenterPrintStyle.Objective);
        foreach (LevelExit exit in same)
            exit._found = true;
        int here = players.Count(player => same.Any(exit => exit._arrived.Contains(player)));
        if (here < MathF.Ceiling(players.Length * _share))
            return;

        _left = true;
        IgnoreTouch();
        Game.Announce($"{other.NetName} exited the level");
        FireTargets(other, silent: true);
        if (Map.GetString("endtext") is { Length: > 0 } text)
            Game.CenterPrintAll(text, SmbCenterPrintStyle.Story, 10f);
        Game.RequestLevel(NextMap);
    }

    /// <summary>
    /// The clock stops. Whoever found enough hearts opens the way to the second end, which lies behind the
    /// map's only door.
    /// </summary>
    private void EndJumpRun(Entity player)
    {
        QuakePlayerState state = Game.Players.Of(player);
        JumpRunMovement.Finish(Game, state, Now);
        if (JumpRunEnding == 1 && state.JumpRun.MaxHealth >= HeartsForTrueEnding)
        {
            if (_wayOpen)
                return;
            _wayOpen = true;
            if (World.OfType<Door>().FirstOrDefault() is not { } door)
                return;
            Vector3 center = QuakeCombatSystem.CenterOf(door.Edict);
            Game.Particles(SmbParticleKind.Smoke, center, 10);
            Api.Sound.PlayAt(center, SoundChannel.Auto, "sword2.wav", 1f, SoundLevels.AttenNorm);
            door.Remove();
            return;
        }
        if (_nextEnding.GetValueOrDefault(player) > Now)
            return;
        _nextEnding[player] = Now + EndingPause;
        Game.CenterPrint(player, JumpRunEnding == 1
            ? "Congratulations!\nBut you haven't found\nmany hearts..."
            : "Congratulations!\nYou found the...\nTRUE ENDING!!", SmbCenterPrintStyle.Story, 8f);
    }
}

/// <summary><c>info_fog</c>: the settings that fog triggers refer to.</summary>
public sealed class FogSettings : QuakeTriggerEntity
{
    private const int EvenIfEmpty = 1;

    public Vector3 Color { get; private set; }

    public float Density { get; private set; }

    public bool IsSet => Density != 0f || Color != Vector3.Zero || HasFlag(EvenIfEmpty);

    public override void Spawn()
    {
        Density = Key("fog_density", 0.05f);
        Color = Map.GetVector("fog_color");
        if (Color.X > 1f || Color.Y > 1f || Color.Z > 1f)
            Color /= 255f;
    }

    internal static FogSettings? Find(QuakeTriggerWorld world, string name) => world.Of(QuakeTriggerWorld.FirstNamed(name)) as FogSettings;
}

/// <summary><c>trigger_fog</c>: changes the fog for a player who walks through or sets it off. Single player only.</summary>
public sealed class FogTrigger : QuakeTriggerEntity
{
    private const int NoTouch = 1;

    public override void Spawn()
    {
        if (Game.Coop || Game.Deathmatch)
        {
            Remove();
            return;
        }
        Delay = Key("delay", 0.5f);
        SetUpVolume();
        if (HasFlag(NoTouch))
            IgnoreTouch();
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (activator is not null)
            Touch(activator);
    }

    public override void Touch(Entity other)
    {
        if (!QuakeGame.IsPlayer(other) || World.FogOf.GetValueOrDefault(other) == this)
            return;
        World.FogOf[other] = this;
        if (FogSettings.Find(World, Map.GetString("fog_info_entity")) is { IsSet: true } fog)
            World.ChangeScreen(other, new ScreenChange(fog.Color, 1f, Delay, fog.Density));
    }
}

/// <summary><c>trigger_fog_transition</c>: blends between two fogs along one axis of the trigger.</summary>
public sealed class FogTransition : QuakeTriggerEntity
{
    private readonly Dictionary<Entity, float> _sent = [];

    public override void Spawn()
    {
        if (Game.Coop || Game.Deathmatch)
        {
            Remove();
            return;
        }
        if (Map.GetInt("style") is < 0 or > 2)
        {
            World.Warn($"{ClassName} at {Origin} has a style other than 0, 1 and 2.");
            Remove();
            return;
        }
        SetUpVolume();
    }

    public override void Touch(Entity other)
    {
        if (!QuakeGame.IsPlayer(other)
            || FogSettings.Find(World, Map.GetString("fog_info_entity")) is not { } from
            || FogSettings.Find(World, Targets[0]) is not { } to)
            return;
        Vector3 way = (other.Origin - Edict.AbsMin) / Vector3.Max(Edict.Size, Vector3.One);
        float part = Math.Clamp(Map.GetInt("style") switch { 0 => way.X, 1 => way.Y, _ => way.Z }, 0f, 1f);
        // Standing still changes nothing, and a client cannot see smaller steps than these.
        if (_sent.TryGetValue(other, out float last) && MathF.Abs(last - part) < 0.01f && part is > 0f and < 1f)
            return;
        if (last == part && _sent.ContainsKey(other))
            return;
        _sent[other] = part;
        World.FogOf.Remove(other);
        World.ChangeScreen(other, new ScreenChange(Vector3.Lerp(from.Color, to.Color, part), 1f, 0f, float.Lerp(from.Density, to.Density, part)));
    }
}
