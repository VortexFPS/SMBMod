using SMBMod.Server.Monsters;
using SMBMod.Shared.Catalogs;
using SMBMod.Tests.Core;
using Xunit;

namespace SMBMod.Tests.Monsters;

public class MonsterCatalogTests
{
    [Fact]
    public void EveryMonsterOfTheModpackIsInTheCatalog()
    {
        Assert.Equal(145, ModpackNames.Monsters.Length);
        Assert.Equal(ModpackNames.Monsters.Order(StringComparer.Ordinal), Enum.GetNames<QuakeMonsterId>().Skip(1).Order(StringComparer.Ordinal));
        Assert.Equal(145, QuakeMonsterRegistry.All.Count);
        Assert.Equal(145, QuakeMonsterRegistry.All.Select(static def => def.Id).Distinct().Count());
    }

    [Fact]
    public void EveryMonsterHasAScriptAndSaneNumbers()
    {
        foreach (QuakeMonsterDef def in QuakeMonsterRegistry.All)
        {
            string name = def.Id.ToString();
            Assert.Same(def, QuakeMonsterRegistry.ById(def.Id));
            Assert.NotNull(Server.Monsters.Monsters.ById(def.Id).Setup);
            Assert.False(string.IsNullOrWhiteSpace(def.NetName), name);
            Assert.False(string.IsNullOrWhiteSpace(def.DisplayName), name);
            Assert.StartsWith("monster_", def.MapClassname);
            Assert.True(def.Health >= 0f && def.Speed >= 0f && def.MeleeRange >= 0f && def.AttackRange >= 0f, name);
            Assert.True(def.Mins.X <= def.Maxs.X && def.Mins.Y <= def.Maxs.Y && def.Mins.Z <= def.Maxs.Z, name);
            Assert.InRange(def.PainChance, 0f, 1f);
            Assert.True(def.ScoreReward >= 0, name);
        }
    }

    [Fact]
    public void EveryMapEntityOfTheModpackIsBuilt()
    {
        string[] missing = [.. ModpackNames.MapClassnames.Where(static name => !QuakeMonstersModule.MapClassnames.Contains(name))];
        // The corners belong to the trains of the trigger world; monsters walk them all the same.
        Assert.Equal(["path_corner"], missing);
        using var map = new MonsterMap();
        Assert.True(Server.Triggers.QuakeTriggerRegistry.Knows("path_corner"));
    }

    [Fact]
    public void AMonsterIsFoundByAnyOfItsNames()
    {
        foreach (QuakeMonsterDef def in QuakeMonsterRegistry.All)
        {
            Assert.Same(def, QuakeMonsterRegistry.ByClassname(def.MapClassname));
            Assert.Equal(def.NetName, QuakeMonsterRegistry.ByNetName(def.NetName)!.NetName);
            foreach (string alias in def.Aliases) Assert.Same(def, QuakeMonsterRegistry.Find(alias));
        }
        Assert.Equal(QuakeMonsterId.Fiend, QuakeMonsterRegistry.Find("monster_demon1")!.Id);
        Assert.Equal(QuakeMonsterId.Fiend, QuakeMonsterRegistry.Find("demon")!.Id);
        Assert.Equal(QuakeMonsterId.Fiend, QuakeMonsterRegistry.Find("monster_demon")!.Id);
        Assert.Null(QuakeMonsterRegistry.Find("monster_nobody"));
        Assert.Null(QuakeMonsterRegistry.Find(null));
        Assert.Null(QuakeMonsterRegistry.ById(QuakeMonsterId.None));
    }

    [Theory]
    [InlineData("monster_army", QuakeMonsterId.Grunt, QuakeMonsterPack.Quake)]
    [InlineData("monster_dog", QuakeMonsterId.Rottweiler, QuakeMonsterPack.Quake)]
    [InlineData("monster_ogre", QuakeMonsterId.Ogre, QuakeMonsterPack.Quake)]
    [InlineData("monster_knight", QuakeMonsterId.Knight, QuakeMonsterPack.Quake)]
    [InlineData("monster_hell_knight", QuakeMonsterId.HellKnight, QuakeMonsterPack.Quake)]
    [InlineData("monster_wizard", QuakeMonsterId.Scrag, QuakeMonsterPack.Quake)]
    [InlineData("monster_zombie", QuakeMonsterId.Zombie, QuakeMonsterPack.Quake)]
    [InlineData("monster_shambler", QuakeMonsterId.Shambler, QuakeMonsterPack.Quake)]
    [InlineData("monster_shalrath", QuakeMonsterId.Vore, QuakeMonsterPack.Quake)]
    [InlineData("monster_fish", QuakeMonsterId.Rotfish, QuakeMonsterPack.Quake)]
    [InlineData("monster_enforcer", QuakeMonsterId.Enforcer, QuakeMonsterPack.Quake)]
    [InlineData("monster_tarbaby", QuakeMonsterId.Spawn, QuakeMonsterPack.Quake)]
    [InlineData("monster_boss", QuakeMonsterId.Chthon, QuakeMonsterPack.Quake)]
    [InlineData("monster_oldone", QuakeMonsterId.Shub, QuakeMonsterPack.Quake)]
    [InlineData("monster_armagon", QuakeMonsterId.Armagon, QuakeMonsterPack.Hipnotic)]
    [InlineData("monster_gremlin", QuakeMonsterId.Gremlin, QuakeMonsterPack.Hipnotic)]
    [InlineData("monster_scourge", QuakeMonsterId.Centroid, QuakeMonsterPack.Hipnotic)]
    [InlineData("monster_eel", QuakeMonsterId.Eel, QuakeMonsterPack.Rogue)]
    [InlineData("monster_lava_man", QuakeMonsterId.LavaMan, QuakeMonsterPack.Rogue)]
    [InlineData("monster_wrath", QuakeMonsterId.Wrath, QuakeMonsterPack.Rogue)]
    [InlineData("monster_super_wrath", QuakeMonsterId.Overlord, QuakeMonsterPack.Rogue)]
    [InlineData("monster_mummy", QuakeMonsterId.Mummy, QuakeMonsterPack.Rogue)]
    [InlineData("monster_sword", QuakeMonsterId.PhantomSwordsman, QuakeMonsterPack.Rogue)]
    public void TheOldMonstersKeepTheirMapNames(string classname, QuakeMonsterId id, QuakeMonsterPack pack)
    {
        QuakeMonsterDef def = QuakeMonsterRegistry.ByClassname(classname)!;
        Assert.Equal((id, pack), (def.Id, def.Pack));
    }

    [Fact]
    public void WavesPickFromTheRegistry()
    {
        Assert.All(QuakeMonsterRegistry.Summonable, static def => Assert.False(def.Has(QuakeMonsterFlags.Decoy) || def.Has(QuakeMonsterFlags.Part)));
        Assert.Contains(QuakeMonsterRegistry.Summonable, static def => def.Id == QuakeMonsterId.Zombie);
        Assert.Equal(QuakeHordeTier.Fodder, QuakeMonsterRegistry.HordeTier(QuakeMonsterRegistry.ById(QuakeMonsterId.Grunt)!));
        Assert.Equal(QuakeHordeTier.Elite, QuakeMonsterRegistry.HordeTier(QuakeMonsterRegistry.ById(QuakeMonsterId.Ogre)!));
        Assert.Equal(QuakeHordeTier.Boss, QuakeMonsterRegistry.HordeTier(QuakeMonsterRegistry.ById(QuakeMonsterId.Shambler)!));
        Assert.Equal(QuakeHordeTier.None, QuakeMonsterRegistry.HordeTier(QuakeMonsterRegistry.ById(QuakeMonsterId.Decoy)!));
        Assert.Equal(QuakeHordeSpot.Flying, QuakeMonsterRegistry.HordeSpot(QuakeMonsterRegistry.ById(QuakeMonsterId.Scrag)!));

        // The first wave has only fodder, every third of the effective waves brings bosses.
        Assert.All(QuakeMonsterRegistry.ForWave(1, 1), static def => Assert.Equal(QuakeHordeTier.Fodder, QuakeMonsterRegistry.HordeTier(def)));
        Assert.Contains(QuakeMonsterRegistry.ForWave(2, 1), static def => QuakeMonsterRegistry.HordeTier(def) == QuakeHordeTier.Elite);
        Assert.Contains(QuakeMonsterRegistry.ForWave(3, 1), static def => QuakeMonsterRegistry.HordeTier(def) == QuakeHordeTier.Boss);
        Assert.DoesNotContain(QuakeMonsterRegistry.ForWave(2, 1), static def => QuakeMonsterRegistry.HordeTier(def) == QuakeHordeTier.Boss);
        for (int wave = 1; wave <= 30; wave++)
            for (int skill = 0; skill <= 3; skill++)
                Assert.NotEmpty(QuakeMonsterRegistry.ForWave(wave, skill));
    }

    [Fact]
    public void AKillerIsNamedInTheObituary()
    {
        Assert.Equal(QuakeMonsterId.Grunt, QuakeMonsterObituaries.MonsterOf("quake_monster_grunt")!.Id);
        Assert.Equal("mario was shot by a Grunt", QuakeMonsterObituaries.Line("quake_monster_grunt", "mario"));
        Assert.Null(QuakeMonsterObituaries.Line("quake_lava", "mario"));
    }
}
