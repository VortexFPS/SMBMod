using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Math;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary><c>func_levelgate</c>: a wall that stands, or does not, once some of the given runes are found.</summary>
public sealed class LevelGate : QuakeTriggerEntity
{
    private const int StandsWithRunes = 1;

    public override void Spawn()
    {
        bool found = (World.RunesFound & (QuakeRunes)Map.GetInt("svflags")) != QuakeRunes.None;
        if (found != HasFlag(StandsWithRunes))
        {
            Remove();
            return;
        }
        Edict.Angles = Vector3.Zero;
        SetUpMover();
    }

    /// <summary>Shows the other texture of its set, as every wall does.</summary>
    public override void Use(Entity? activator, QuakeTriggerEntity? source = null) => Edict.Frame = 1f - Edict.Frame;
}

/// <summary><c>target_transform</c>: turns a player into the champion that <c>message</c> names, or back.</summary>
public sealed class TransformTarget : QuakeTriggerEntity
{
    private const int Toggles = 1;

    public override void Spawn()
    {
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (!Locked && activator is not null && QuakeGame.IsPlayer(activator))
            World.RequestChampion(activator, new ChampionRequest(Message, HasFlag(Toggles), Wait, Map.GetFloat("max_health")));
    }
}

/// <summary><c>mge2m2_electrode_button</c>: works once, and takes the electrodes with the same <c>cnt</c> away.</summary>
public sealed class ElectrodeButton : PressableButton
{
    private const string ElectrodeName = "mge2m2_electrode_target";

    private bool _pressed;

    public int Number { get; private set; }

    protected override void SetUp() => Number = Map.GetInt("cnt");

    public override void Touch(Entity other)
    {
        if (_pressed || !QuakeGame.IsPlayer(other) || !QuakeGame.IsAlive(other))
            return;
        _pressed = true;
        Press(other);
        After(0.1f, () =>
        {
            foreach (Marker electrode in World.OfType<Marker>().Where(marker => marker.ClassName == ElectrodeName && marker.Number == Number).ToArray())
                electrode.Remove();
        });
    }

    protected override void Pressed() => FireTargets(Presser);
}

/// <summary><c>mge2m2_rune_egg_opener</c>: opens the shell around the rune, each part along its <c>dest2</c>.</summary>
public sealed class RuneEggOpener : QuakeTriggerEntity
{
    private const float ShellSpeed = 500f;

    public override void Spawn()
    {
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        foreach (Entity named in QuakeTriggerWorld.Named(Targets[0]))
        {
            if (World.Of(named) is Door door)
                door.OpenAlong(ShellSpeed, "doors/drclos4.wav", "doors/doormv1.wav");
        }
    }
}

/// <summary><c>mge2m2_rune_pickup_fixer</c>: nobody can take the rune through its shell; a use allows it.</summary>
public sealed class RunePickupSwitch : QuakeTriggerEntity
{
    private const string RuneName = "item_sigil";

    private readonly Dictionary<Entity, EntityTouch?> _blocked = [];
    private bool _blocking;

    public override void Spawn() => ThinkAfter(0.8f, () => Use(null));

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (_blocking)
        {
            Release();
            return;
        }
        _blocking = true;
        foreach (Entity rune in Api.Entities.FindByClass(RuneName).ToArray())
        {
            _blocked[rune] = rune.Touch;
            rune.Touch = null;
        }
    }

    private void Release()
    {
        foreach ((Entity rune, EntityTouch? touch) in _blocked)
        {
            if (!rune.IsFreed)
                rune.Touch = touch;
        }
        _blocked.Clear();
    }

    protected override void OnRemoved() => Release();
}

/// <summary>
/// <c>func_breakable</c> of the Alkaline and copper tools: plain pieces of one material, chosen by <c>style</c>.
/// </summary>
public sealed class SimpleBreakable : QuakeTriggerEntity
{
    private const int NoMonsters = 1;
    private const int Shootable = 2;
    private const int OnlyExplosions = 4;

    private readonly record struct Material(string Model, float Skin, string Sound, int Pieces, float Alpha = 0f);

    /// <summary>Maps built with those tools; by their keys alone they cannot be told from other maps.</summary>
    private static readonly string[] MapPrefixes = ["ee", "ffj_", "rub2", "sj"];

    private Material _material;

    internal static bool IsMeant(MapEntitySpawnContext map, string mapName)
        => (map.GetString("targetname").Length == 0 && (map.GetInt("spawnflags") & Shootable) != 0)
        || Array.Exists(MapPrefixes, prefix => mapName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

    public override void Spawn()
    {
        _material = Map.GetInt("style") switch
        {
            1 => new("progs/debris.mdl", 1f, "misc/metal_impact.wav", 6),
            2 => new("progs/debris.mdl", 2f, "misc/conc_impact.wav", 6),
            3 => new("maps/glass01.bsp", 0f, "misc/glass_impact.wav", 15, 0.6f),
            5 => new("maps/wood07.bsp", 0f, "misc/wood_impact.wav", 6),
            _ => new("progs/debris.mdl", 0f, "misc/metal_impact.wav", 6),
        };
        Edict.Angles = Vector3.Zero;
        SetUpMover();
        if (!HasTargetName || HasFlag(Shootable))
            SetDamageable(Key("health", 20f));
    }

    public override void Damaged(Entity? inflictor, Entity? attacker, float damage, string deathType)
    {
        if ((HasFlag(NoMonsters) && QuakeGame.IsMonster(attacker))
            || (HasFlag(OnlyExplosions) && !DeathTypes.HasHitType(deathType, DeathTypes.Splash)))
            return;
        base.Damaged(inflictor, attacker, damage, deathType);
    }

    protected override void Killed(Entity? inflictor, Entity? attacker, string deathType) => Break(attacker);

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null) => Break(activator);

    private void Break(Entity? activator)
    {
        Api.Sound.PlayAt(QuakeCombatSystem.CenterOf(Edict), SoundChannel.Auto, Key("noise1", _material.Sound), 1f, SoundLevels.AttenNorm);
        int pieces = (int)Key("cnt", _material.Pieces);
        for (int i = 0; i < pieces; i++)
        {
            Entity? piece = World.Debris.Throw(Key("mdl", _material.Model), Debris.PointIn(Edict.AbsMin, Edict.AbsMax),
                new Vector3(Prandom.Signed() * 100f, Prandom.Signed() * 100f, 100f + QuakeGame.Random() * 150f),
                10f + QuakeGame.Random() * 10f, Debris.RandomSpin(600f));
            if (piece is null)
                break;
            piece.Skin = _material.Skin;
            piece.Alpha = _material.Alpha;
        }
        FireTargets(activator);
        Remove();
    }
}

/// <summary>
/// <c>effect_finale</c>: the end of an episode. Every player watches from the target's place while the last scene
/// plays, and <c>spawnfunction</c> can bring in what the scene needs. Not in deathmatch.
/// </summary>
public sealed class Finale : QuakeTriggerEntity
{
    private const int DecoyAtPlayer = 1;
    private const int NoDecoy = 2;

    private bool _running;

    public override void Spawn()
    {
        if (Game.Deathmatch)
            Remove();
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        if (_running)
            return;
        if (QuakeTriggerWorld.FirstNamed(Targets[0]) is not { } view)
        {
            World.Warn($"{ClassName} at {Origin} has no target to watch from.");
            return;
        }
        _running = true;
        if (!HasFlag(NoDecoy))
            PlaceDecoy(activator);

        Vector3 facing = view.MAngle != Vector3.Zero ? view.MAngle : view.Angles;
        foreach (Entity player in Game.ActivePlayers.ToArray())
        {
            player.TakeDamage = DamageMode.No;
            player.Solid = Solid.Not;
            player.MoveType = MoveType.None;
            player.Effects |= EffectFlags.NoDraw;
            player.ViewOfs = Vector3.Zero;
            Game.Players.Of(player).FrozenUntil = float.PositiveInfinity;
            World.Teleport(player, view.Origin, facing, Vector3.Zero, telefrags: false);
        }
        if (Map.GetString("spawnfunction") is { Length: > 0 } className)
            ThinkAfter(Wait, () => World.SpawnEntity(className, Origin, Map.GetVector("mangle"), Map.Fields));
    }

    /// <summary>A figure that looks like one of the players takes their place in the scene.</summary>
    private void PlaceDecoy(Entity? activator)
    {
        Entity? actor = QuakeGame.IsPlayer(activator) ? activator : Game.ActivePlayers.FirstOrDefault();
        if (actor is null)
            return;
        Vector3 place = actor.Origin;
        if (!HasFlag(DecoyAtPlayer) && QuakeTriggerWorld.FirstNamed(Map.GetString("mdl")) is { } mark)
            place = mark.Origin;
        Entity decoy = Api.Entities.Spawn();
        decoy.ClassName = "decoy";
        decoy.Solid = Solid.Not;
        decoy.MoveType = MoveType.Toss;
        Api.Entities.SetModel(decoy, actor.Model);
        Api.Entities.SetSize(decoy, actor.Mins, actor.Maxs);
        decoy.Skin = actor.Skin;
        decoy.Angles = actor.Angles with { X = 0f };
        Api.Entities.SetOrigin(decoy, place);
        _decoy = decoy;
    }

    private Entity? _decoy;

    protected override void OnRemoved()
    {
        if (_decoy is { IsFreed: false })
            Api.Entities.Remove(_decoy);
    }
}

/// <summary><c>info_startendtext</c>: ends the last scene, and everybody goes back to the hub.</summary>
public sealed class FinaleEnd : QuakeTriggerEntity
{
    public override void Spawn()
    {
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        World.CarriedRunes = QuakeRunes.None;
        Game.RequestLevel(LevelExit.HubMap);
    }
}
