using SMBMod.Server.Champions;
using SMBMod.Server.Core;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;

namespace SMBMod.Server.Monsters;

/// <summary>Monster stars and map triggers use the same champion state, timers and damage hooks.</summary>
public sealed class QuakeMonsterTransformations(QuakeChampionsModule champions)
{
    public string? FormOf(Entity player) => champions.Find(player)?.Form switch
    {
        QuakeChampionId.Floyd => "floyd",
        QuakeChampionId.Kiwi => "kiwi",
        _ => null,
    };

    public float FuelOf(Entity player) => champions.Find(player) is { Form: QuakeChampionId.Floyd } c ? c.Fuel : 0f;

    public bool Become(Entity entity, string name, float seconds, float health)
    {
        if (entity is not Player player || !QuakeGame.IsAlive(player)
            || champions.Find(player) is not { Form: QuakeChampionId.None } c
            || QuakeChampions.Find(name) is not { Id: QuakeChampionId.Floyd or QuakeChampionId.Kiwi } def
            || c.State.Slide.Active || c.State.Skate.Active || SmbRules.Dodgeball
            || champions.Game.Mode == QuakeGameMode.JumpsDoneWell) return false;
        c.Transform(def.Id, seconds, health);
        return true;
    }

    public void End(Entity player)
    {
        if (FormOf(player) is not null) champions.Find(player)!.EndForm();
    }
}
