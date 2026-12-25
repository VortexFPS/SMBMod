using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Math;

namespace SMBMod.Server.Triggers;

/// <summary><c>func_spawn</c>: lets a monster, or anything else, appear when it is used.</summary>
public sealed class Spawner : QuakeTriggerEntity
{
    private const float ConjuredHealth = 1000f;

    /// <summary>What appears when the map does not say, and how likely it is.</summary>
    private static readonly (float Below, string ClassName)[] RandomMonsters =
    [
        (0.5f, "monster_dog"), (0.8f, "monster_ogre"), (0.92f, "monster_demon1"), (0.97f, "monster_zombie"), (1.01f, "monster_shambler"),
    ];

    /// <summary>Keys that belong to the spawner and not to what it creates.</summary>
    private static readonly string[] OwnKeys = ["classname", "origin", "targetname", "spawnclassname", "spawnfunction", "spawnmulti", "spawnsilent", "model"];

    private string _spawns = "";
    private Vector3 _facing;

    public override void Spawn()
    {
        _facing = Edict.Angles;
        _spawns = Map.GetString("spawnclassname");
        if (_spawns.Length == 0)
            _spawns = Map.GetString("spawnfunction");
        if (_spawns.Length == 0)
        {
            float chance = QuakeGame.Random();
            _spawns = RandomMonsters.First(entry => chance < entry.Below).ClassName;
        }
    }

    public override void Use(Entity? activator, QuakeTriggerEntity? source = null)
    {
        // The Horn of Conjuring calls a friend, and leaves the spawner for its real purpose.
        QuakePlayerState? user = activator is null ? null : Game.Players.Find(activator);
        bool conjures = user?.HasPowerup(QuakePowerups.HornOfConjuring, Now) == true;
        Dictionary<string, string> fields = Map.Fields.Where(static pair => !OwnKeys.Contains(pair.Key)).ToDictionary(static pair => pair.Key, static pair => pair.Value);
        Entity? spawned = World.SpawnEntity(_spawns, Origin, _facing, fields, conjures ? activator : null);
        if (spawned is not null && conjures)
        {
            spawned.Health = MathF.Max(spawned.Health, ConjuredHealth);
            spawned.MaxHealth = spawned.Health;
            spawned.Owner = activator;
            spawned.Team = activator!.Team;
        }
        if (Map.GetFloat("spawnsilent") == 0f)
            World.TeleportFog(Origin);
        if (Map.GetFloat("spawnmulti") == 0f && !conjures)
            Remove();
    }
}
