using System.Numerics;
using SMBMod.Server.Champions;
using SMBMod.Server.Core;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using SMBMod.Tests.Core;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;
using Xunit;

namespace SMBMod.Tests.Champions;

/// <summary>A running server with the champions module, one player at the middle of an empty floor and dummies to hit.</summary>
public sealed class ChampionFixture : IDisposable
{
    public ChampionFixture(Action<QuakeTestMap>? prepare = null, string name = "mario")
    {
        Map = new QuakeTestMap(m =>
        {
            m.Mod.Modules.Add(Module);
            foreach (string list in new[] { "dingus", "goatlist", "mime", "speciallist" }) m.Cvars["sv_allow_customplayermodels_" + list] = "mario";
            prepare?.Invoke(m);
        }, registerContent: true);
        (Player, State, Input) = Map.Join(name);
        Map.Run(0.1f);
    }

    public QuakeTestMap Map { get; }
    public QuakeChampionsModule Module { get; } = new();
    public Player Player { get; }
    public QuakePlayerState State { get; }
    public TestInput Input { get; }
    public ChampionPlayer Champion => Module.Of(Player);

    public ChampionFixture As(QuakeChampionId id)
    {
        ChampionPlayer c = Champion;
        if (QuakeChampions.Get(id).Has(QuakeChampionFlags.NotSelectable)) c.Transform(id, 0f, QuakeChampions.Get(id).BaseHealth);
        else Assert.True(Module.Select(Player, id));
        // Past the short wait after every change, and standing on the floor.
        Map.Run(1.2f);
        return this;
    }

    public Entity Dummy(Vector3 origin, float health = 1000f)
    {
        Entity e = Api.Entities.Spawn();
        e.ClassName = "monster_test";
        e.Flags |= EntFlags.Monster;
        e.Solid = Solid.SlideBox;
        e.MoveType = MoveType.Step;
        e.TakeDamage = DamageMode.Aim;
        e.MaxHealth = health;
        e.SetResourceExplicit(ResourceType.Health, health);
        e.GtEventDamage = static (self, _, _, _, damage, _, _) => self.SetResourceExplicit(ResourceType.Health, Qc.Health(self) - damage);
        Api.Entities.SetSize(e, new Vector3(-16f, -16f, -24f), new Vector3(16f, 16f, 40f));
        Api.Entities.SetOrigin(e, origin);
        return e;
    }

    public void Ability(float hold = 0.05f)
    {
        Input.ButtonCrouch = true;
        Map.Run(hold);
        Input.ButtonCrouch = false;
    }

    public void Dispose() => Map.Dispose();
}
