using System.Numerics;
using SMBMod.Server.Champions;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using SMBMod.Tests.Core;
using VortexArena.Common.Framework;
using Xunit;
using VortexArena.Common.Gameplay;

namespace SMBMod.Tests.Champions;

[Collection("GlobalState")]
public sealed class ChampionTests
{
    public static TheoryData<QuakeChampionId> Everyone => [.. Enum.GetValues<QuakeChampionId>().Where(id => id != QuakeChampionId.None)];
    public static TheoryData<QuakeChampionId> Choosable
        => [.. QuakeChampions.All.Where(d => !d.Has(QuakeChampionFlags.NotSelectable)).Select(d => d.Id)];

    [Fact]
    public void EveryChampionIsInTheCatalogAndHasABehavior()
    {
        Assert.Equal(44, QuakeChampions.All.Count(d => d.Id != QuakeChampionId.None));
        foreach (QuakeChampionId id in Enum.GetValues<QuakeChampionId>())
        {
            if (id == QuakeChampionId.None) continue;
            QuakeChampionDef def = QuakeChampions.Get(id);
            Assert.Equal(id, def.Id);
            Assert.Equal(id, ChampionBehavior.Of(id).Id);
            Assert.Same(def, QuakeChampions.Find(def.NetName));
            Assert.Same(def, QuakeChampions.Find(def.DisplayName));
            Assert.InRange(def.BaseHealth, 1f, 1000f);
        }
    }

    [Theory, MemberData(nameof(Choosable))]
    public void ChoosingOverTheNetworkGivesItsStats(QuakeChampionId id)
    {
        using ChampionFixture f = new();
        f.Map.Transport.Peers.Add(7);
        f.Map.Host.PeerIdProvider = p => p == f.Player ? 7 : -1;
        f.Map.Transport.Receive(7, SmbNetEvents.C2S_SelectChampion, (byte)id);
        f.Map.Run(0.3f);

        QuakeChampionDef def = QuakeChampions.Get(id);
        Assert.Equal(id, f.Champion.Base);
        Assert.Equal(def.MaxHealth, f.Player.MaxHealth);
        Assert.InRange(f.Champion.Health, 1f, MathF.Max(def.MaxHealth, def.BaseHealth));
        Assert.Equal(def.AttackInterval, f.Player.Smb().AttackInterval);
        Assert.Equal(def.ManaCost, f.Player.Smb().ManaCost);
        Assert.All(def.StartingWeapons, gun => Assert.True(QuakeWeaponRegistry.Has(f.Player, gun)));
        if (id != QuakeChampionId.Ranger)
        {
            byte[] sent = f.Map.Transport.Sent.Last(s => s.Peer == 7 && s.Event == SmbNetEvents.ChampionState).Payload;
            ChampionStateMessage state = new();
            Assert.True(state.TryRead(sent));
            Assert.Equal((int)id, state.ChampionId);
            Assert.Equal(def.DisplayName, state.Name.ToString());
        }
    }

    [Theory, MemberData(nameof(Everyone))]
    public void EveryChampionPlaysWithoutErrors(QuakeChampionId id)
    {
        using ChampionFixture f = new();
        f.As(id);
        f.Dummy(new Vector3(80f, 0f, 24f));
        f.Input.MoveValues = new Vector3(360f, 0f, 0f);
        f.Ability(0.6f);
        f.Input.ButtonJump = true;
        f.Input.ButtonAttack1 = true;
        f.Map.Run(1.5f);
        f.Input.ButtonJump = f.Input.ButtonAttack1 = false;
        f.Ability(0.3f);
        f.Map.Run(6f);
        ChampionStateMessage state = new();
        Assert.True(state.TryRead(QuakeChampionsModule.Encode(f.Champion)));
        Assert.True(state.AbilityCooldown <= MathF.Max(state.AbilityCooldownMax, 0.01f) + 0.01f);
    }

    [Theory, MemberData(nameof(Everyone))]
    public void AnAbilityWaitsForItsCooldown(QuakeChampionId id)
    {
        QuakeChampionDef def = QuakeChampions.Get(id);
        if (def.ActiveCooldown <= 0f || def.Has(QuakeChampionFlags.HoldAbility)) return;
        using ChampionFixture f = new();
        f.As(id);
        if (id == QuakeChampionId.Enyo) f.Champion.Charge = 100f;
        if (id == QuakeChampionId.Galena)
        {
            f.Input.MoveValues = new Vector3(360f, 0f, 0f);
            f.Map.Run(0.5f);
        }
        if (id == QuakeChampionId.Jester) SmbRules.Deathmatch = 0;
        f.Module.PressAbility(f.Player);
        f.Map.Run(0.1f);
        float first = f.Champion.AbilityTime;
        bool cast = first > QuakeTestMap.Now || QuakeTestMap.Now < f.Champion.ActiveUntil;
        Assert.True(cast, $"{id}: the ability did nothing");
    }

    [Fact]
    public void RefusesFormsStrangersAndNonsense()
    {
        using ChampionFixture f = new(name: "somebody");
        Assert.False(f.Module.Select(f.Player, (QuakeChampionId)200));
        Assert.False(f.Module.Select(f.Player, QuakeChampionId.None));
        Assert.False(f.Module.Select(f.Player, QuakeChampionId.Dingus));
        Assert.All(QuakeChampions.All.Where(d => d.Has(QuakeChampionFlags.NotSelectable)), d => Assert.False(f.Module.Select(f.Player, d.Id)));
        Assert.Equal(QuakeChampionId.Ranger, f.Champion.Base);
    }

    [Fact]
    public void LockedChampionsNeedAnUnlock()
    {
        using ChampionFixture f = new(m => m.Cvars["g_quake_champion_unlocks"] = "1");
        string? answer = null;
        Assert.False(f.Module.Select(f.Player, QuakeChampionId.Duke, text => answer = text));
        Assert.Contains("shopkeeper", answer);
        Assert.True(f.Module.Unlock(f.Player, QuakeChampionId.Duke));
        Assert.True(f.Module.Select(f.Player, QuakeChampionId.Duke));
    }

    [Fact]
    public void ArenaRulesCanSuspendChampions()
    {
        using ChampionFixture f = new();
        f.As(QuakeChampionId.Duke);
        f.Module.Suspended = static () => true;
        f.Map.Run(0.1f);
        Assert.Equal(QuakeChampionId.Ranger, f.Champion.Base);
        f.Module.Suspended = static () => false;
        f.Map.Run(0.1f);
        Assert.Equal(QuakeChampionId.Duke, f.Champion.Base);
    }

    [Fact]
    public void AFormGivesTheOldBodyBack()
    {
        using ChampionFixture f = new();
        f.Champion.Health = 70f;
        f.Champion.Transform(QuakeChampionId.Kiwi, 1f, 120f);
        Assert.Equal(QuakeChampionId.Kiwi, f.Champion.Id);
        Assert.Equal(120f, f.Champion.Health);
        f.Map.Run(1.2f);
        Assert.Equal(QuakeChampionId.Ranger, f.Champion.Id);
        Assert.InRange(f.Champion.Health, 69f, 73f);
    }

    [Theory]
    [InlineData(QuakeChampionId.Mario)]
    [InlineData(QuakeChampionId.Keen)]
    public void JumpersStompEnemies(QuakeChampionId id)
    {
        using ChampionFixture f = new();
        f.As(id);
        if (id == QuakeChampionId.Keen) QuakeWeaponRegistry.Select(f.Player, QuakeWeaponId.Pogo, force: true);
        Entity dummy = f.Dummy(new Vector3(0f, 0f, 24f));
        f.Map.Place(f.Player, new Vector3(-10f, 0f, 110f));
        f.Map.Run(0.8f);
        Assert.True(Qc.Health(dummy) < 1000f);
    }

    [Fact]
    public void AHeldButtonDoesNotCastTwiceDuringTheCooldown()
    {
        using ChampionFixture f = new();
        f.As(QuakeChampionId.Mime);
        f.Module.PressAbility(f.Player);
        f.Map.Run(0.05f);
        float until = f.Champion.AbilityTime;
        Assert.True(until > QuakeTestMap.Now);
        f.Input.ButtonCrouch = true;
        f.Map.Run(MathF.Min(0.3f, until - QuakeTestMap.Now - 0.1f));
        Assert.Equal(until, f.Champion.AbilityTime);
        f.Map.Run(until - QuakeTestMap.Now + 0.1f);
        Assert.True(f.Champion.AbilityTime > until);
    }

    [Fact]
    public void EnyoGrowsWingsOnlyWithAFullCharge()
    {
        using ChampionFixture f = new();
        f.As(QuakeChampionId.Enyo);
        f.Champion.Charge = 10f;
        f.Module.PressAbility(f.Player);
        f.Map.Run(0.1f);
        Assert.Equal(QuakeChampionId.Enyo, f.Champion.Id);
        f.Champion.Charge = 100f;
        f.Module.PressAbility(f.Player);
        f.Map.Run(0.1f);
        Assert.Equal(QuakeChampionId.Valkyrie, f.Champion.Id);
        f.Map.Run(QuakeChampions.Get(QuakeChampionId.Enyo).ActiveDuration + 0.3f);
        Assert.Equal(QuakeChampionId.Enyo, f.Champion.Id);
    }

    [Fact]
    public void ToughChampionsTakeLessDamage()
    {
        foreach (QuakeChampionDef def in QuakeChampions.All.Where(d => d.DamageTaken != 1f && d.Id != QuakeChampionId.CrazyDave && !d.Has(QuakeChampionFlags.NotSelectable)))
        {
            using ChampionFixture f = new();
            f.As(def.Id);
            f.Player.SetResource(ResourceType.Armor, 0f);
            float before = f.Champion.Health;
            Qc.Damage(f.Player, null, null, 20f, "fall_test");
            float lost = before - f.Champion.Health;
            Assert.True(MathF.Abs(lost - 20f * def.DamageTaken) <= 2f, $"{def.Id}: lost {lost}, takes {def.DamageTaken}");
        }
    }

    [Fact]
    public void SpeedFollowsTheCatalog()
    {
        using ChampionFixture f = new();
        f.Input.MoveValues = new Vector3(360f, 0f, 0f);
        float Speed(QuakeChampionId id)
        {
            f.As(id);
            f.Map.Place(f.Player, new Vector3(0f, 0f, 25f));
            f.Map.Run(1f);
            return f.Champion.Flat.Length();
        }
        float normal = Speed(QuakeChampionId.Ranger);
        Assert.All(QuakeChampions.All.Where(d => d.SpeedScale != 1f && !d.Has(QuakeChampionFlags.NotSelectable)
            && d.Id is not (QuakeChampionId.Galena or QuakeChampionId.V1)), d =>
        {
            float share = Speed(d.Id) / normal;
            Assert.True(MathF.Sign(share - 1f) == MathF.Sign(d.SpeedScale - 1f) && MathF.Abs(share - 1f) > 0.02f, $"{d.Id}: {share} for {d.SpeedScale}");
        });
    }
}
