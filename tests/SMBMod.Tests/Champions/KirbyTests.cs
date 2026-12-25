using System.Numerics;
using SMBMod.Server.Champions;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using Xunit;

namespace SMBMod.Tests.Champions;

[Collection("GlobalState")]
public sealed class KirbyTests
{
    private static KirbyState Copy(ChampionFixture f, string monster)
    {
        f.As(QuakeChampionId.Kirby);
        Assert.Equal(QuakeWeaponId.Star, f.Player.Smb().Selected);
        Assert.Contains(monster, Star.Abilities.Keys);
        KirbyState k = f.Player.Smb().Kirby;
        k.Ability = monster;
        return k;
    }

    [Theory]
    [InlineData("monster_amalgam", 120f)]
    [InlineData("monster_bender", 200f)]
    [InlineData("monster_ogre", 200f)]
    [InlineData("monster_boil", 60f)]
    [InlineData("monster_cheddar_goblin", 120f)]
    [InlineData("monster_chthon", 150f)]
    [InlineData("monster_kangaroo", 120f)]
    [InlineData("monster_knight", 60f)]
    [InlineData("monster_shambler", 120f)]
    [InlineData("monster_vore", 80f)]
    public void CopiedPowersHurt(string monster, float distance)
    {
        using ChampionFixture f = new();
        Copy(f, monster);
        Entity dummy = f.Dummy(f.Player.Origin + new Vector3(distance, 0f, 0f), 100000f);
        f.Input.ButtonAttack1 = true;
        f.Map.Run(5f);
        Assert.True(Qc.Health(dummy) < 100000f, monster);
    }

    [Fact]
    public void TheCauldronDrawsMonstersAndServesFood()
    {
        using ChampionFixture f = new();
        Copy(f, "monster_cook");
        Entity dummy = f.Dummy(f.Player.Origin + new Vector3(180f, 0f, 0f), 100000f);
        dummy.Enemy = f.Player;
        f.Input.ButtonAttack1 = true;
        f.Map.Run(4f);
        Assert.Equal("cauldron", dummy.Enemy?.ClassName);
        Assert.True(Qc.Health(dummy) < 100000f);
        Assert.Contains(Qc.InRadius(f.Player.Origin, 1000f), e => e.ClassName is "star_food" or "cauldron");
    }

    [Theory]
    [InlineData("monster_floyd", QuakeChampionId.Floyd, 200f)]
    [InlineData("monster_kiwi", QuakeChampionId.Kiwi, 120f)]
    public void SomePowersAreWholeBodies(string monster, QuakeChampionId form, float health)
    {
        using ChampionFixture f = new();
        Copy(f, monster);
        f.Input.ButtonAttack1 = true;
        f.Map.Run(0.05f);
        f.Input.ButtonAttack1 = false;
        Assert.Equal(form, f.Champion.Id);
        Assert.Equal(health, f.Champion.Health);
        f.Map.Run(20.2f);
        Assert.Equal(QuakeChampionId.Kirby, f.Champion.Id);
    }

    [Theory]
    [InlineData("monster_knight")]
    [InlineData("monster_kangaroo")]
    [InlineData("monster_shambler")]
    public void LookingDownInTheAirStrikesBelow(string monster)
    {
        using ChampionFixture f = new();
        Copy(f, monster);
        Entity dummy = f.Dummy(new Vector3(0f, 0f, 24f), 100000f);
        f.Map.Place(f.Player, new Vector3(0f, 0f, 260f));
        f.Input.ViewAngles = new Vector3(89f, 0f, 0f);
        f.Input.ButtonAttack1 = true;
        f.Map.Run(1f);
        Assert.True(Qc.Health(dummy) < 100000f);
    }

    [Fact]
    public void UnloadingTakesThePowersAway()
    {
        using (ChampionFixture f = new()) Assert.True(KirbyAbilities.Monsters.Count >= 20);
        Assert.Empty(Star.Abilities);
    }
}
