using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using Xunit;
using static SMBMod.Tests.Weapons.Arena;

namespace SMBMod.Tests.Weapons;

[Collection("Quake arsenal")]
public sealed class StatusEffectTests : IDisposable
{
    private readonly Arena _arena = new();
    private readonly Player _p;
    public StatusEffectTests() => _p = _arena.Player();
    public void Dispose() => _arena.Dispose();

    public static TheoryData<QuakeStatusEffectId> Every() => [.. Enum.GetValues<QuakeStatusEffectId>().Where(id => id != QuakeStatusEffectId.None)];

    private void Tick(float seconds, params Entity[] who) => _arena.Run(seconds, () => { foreach (Entity e in who) StatusEffectManager.Tick(e); });

    [Theory, MemberData(nameof(Every))]
    public void StartsRefreshesStacksAndRunsOut(QuakeStatusEffectId id)
    {
        List<EffectRemoval> ended = [];
        void Ended(Entity e, QuakeStatusEffectId what, EffectRemoval why) { if (what == id) ended.Add(why); }
        StatusEffectManager.Removed += Ended;
        try
        {
            Player p = _arena.Player(200f, health: 100000f);
            Assert.True(StatusEffectManager.Apply(p, id, 1f));
            Assert.True(StatusEffectManager.Apply(p, id, 2f));
            Assert.Equal(1, p.Smb().Effects.Count);
            Assert.Equal(2f, StatusEffectManager.Remaining(p, id), 0.01f);
            Assert.False(StatusEffectManager.Extend(p, id, 1f));
            Assert.True(StatusEffectManager.Stack(p, id, 1f));
            Assert.Equal(3f, StatusEffectManager.Remaining(p, id), 0.01f);
            Tick(2.5f, p);
            Assert.True(Has(p, id));
            Tick(1f, p);
            Assert.False(Has(p, id));
            Assert.Equal([EffectRemoval.Timeout], ended);
        }
        finally { StatusEffectManager.Removed -= Ended; }
    }

    [Theory, MemberData(nameof(Every))]
    public void CanBeDispelledAndLeavesNothingBehind(QuakeStatusEffectId id)
    {
        float gravity = _p.Gravity, alpha = _p.Alpha;
        int effects = _p.Effects;
        StatusEffectManager.ApplyPersistent(_p, id);
        Tick(0.1f, _p);
        Assert.Equal(float.PositiveInfinity, StatusEffectManager.Remaining(_p, id));
        Assert.True(StatusEffectManager.Remove(_p, id));
        Assert.False(StatusEffectManager.Remove(_p, id));
        Assert.Equal(StatusModifiers.None, StatusEffectManager.Modifiers(_p));
        Assert.Equal(effects, _p.Effects);
        if (id is QuakeStatusEffectId.Antigrav or QuakeStatusEffectId.Levitation) Assert.Equal(1f, _p.Gravity); else Assert.Equal(gravity, _p.Gravity);
        if (id is QuakeStatusEffectId.Invisibility) Assert.Equal(1f, _p.Alpha); else Assert.Equal(alpha, _p.Alpha);
    }

    [Fact]
    public void TheDeadCannotHaveEffects()
    {
        _p.DeadState = DeadFlag.Dead;
        Assert.False(StatusEffectManager.Apply(_p, QuakeStatusEffectId.Quad, 30f));
    }

    [Theory]
    [InlineData(QuakeStatusEffectId.Burning, 0, 1f, 1f)]
    [InlineData(QuakeStatusEffectId.Burning, 1, 10f, 1f)]
    [InlineData(QuakeStatusEffectId.Poisoned, 0, 1f, 1f)]
    [InlineData(QuakeStatusEffectId.Poisoned, 1, 5f, 1f)]
    [InlineData(QuakeStatusEffectId.Withering, 0, 5f, 2f)]
    public void DamageOverTime(QuakeStatusEffectId id, int deathmatch, float damage, float every)
    {
        SmbRules.Deathmatch = deathmatch;
        StatusEffectManager.Apply(_p, id, 30f);
        Tick(every * 3.5f, _p);
        Assert.Equal(100f - 4f * damage, Health(_p)); // at once, then three more
    }

    [Theory]
    [InlineData(QuakeStatusEffectId.Burning, QuakeStatusEffectId.Biosuit)]
    [InlineData(QuakeStatusEffectId.Poisoned, QuakeStatusEffectId.Biosuit)]
    [InlineData(QuakeStatusEffectId.Withering, QuakeStatusEffectId.Invulnerability)]
    [InlineData(QuakeStatusEffectId.Darkness, QuakeStatusEffectId.Biosuit)]
    public void ProtectionPutsEffectsOut(QuakeStatusEffectId bad, QuakeStatusEffectId good)
    {
        StatusEffectManager.Apply(_p, good, 30f);
        StatusEffectManager.Apply(_p, bad, 30f);
        Tick(0.05f, _p);
        Assert.False(Has(_p, bad));
        Assert.True(Has(_p, good));
        Assert.Equal(100f, Health(_p));
    }

    [Fact]
    public void WaterPutsFireOut()
    {
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.Burning, 30f);
        _p.WaterLevel = 1;
        Tick(0.05f, _p);
        Assert.False(Has(_p, QuakeStatusEffectId.Burning));
    }

    [Fact]
    public void ModifiersMultiply()
    {
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.Quad, 9f);
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.Weakness, 9f, 50f);
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.Berserk, 9f);
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.Slowness, 9f);
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.JesterSpeed, 9f);
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.JumpBoots, 9f);
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.Antigrav, 9f);
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.TacoPower, 9f);
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.Corrosion, 9f);
        Assert.Equal(new StatusModifiers(2f, 0.5f, 0.3f, 0.375f, 1.5f, 0.25f, 2f), StatusEffectManager.Modifiers(_p));
    }

    [Fact]
    public void DamageRulesUseTheEffects()
    {
        Player attacker = _arena.Player(100f);
        string shot = Qc.DeathTypeOf(QuakeWeaponId.Shotgun);
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.Invulnerability, 30f);
        Qc.Damage(_p, attacker, attacker, 50f, shot);
        Assert.Equal(100f, Health(_p));
        StatusEffectManager.RemoveAll(_p);

        StatusEffectManager.Apply(_p, QuakeStatusEffectId.EmpathyShields, 30f);
        Qc.Damage(_p, attacker, attacker, 40f, shot);
        Assert.Equal(80f, Health(_p));
        Assert.Equal(80f, Health(attacker));
        StatusEffectManager.RemoveAll(_p);

        StatusEffectManager.Apply(_p, QuakeStatusEffectId.FieldGen, 30f);
        Qc.Damage(_p, attacker, attacker, 150f, shot);
        Assert.Equal(80f, Health(_p));
        Assert.Equal(50f, _p.Smb().FieldGeneratorHealth);
        Qc.Damage(_p, attacker, attacker, 60f, shot);
        Assert.Equal(70f, Health(_p));
        Tick(0.05f, _p);
        Assert.False(Has(_p, QuakeStatusEffectId.FieldGen));
    }

    [Fact]
    public void VampirismHealsWithAKill()
    {
        _p.SetResourceExplicit(ResourceType.Health, 50f);
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.Vampirism, 30f);
        Entity victim = _arena.Monster(100f, health: 20f);
        Qc.Damage(victim, _p, _p, 50f, Qc.DeathTypeOf(QuakeWeaponId.Shotgun));
        _arena.Loop.ClientMove = static _ => { }; // players move every tick, which is when they touch things
        _arena.Run(3f);
        Assert.True(Health(_p) > 50f);
    }

    [Fact]
    public void BerserkBringsTheFistsAndTakesThemAway()
    {
        Arm(_p, QuakeWeaponId.Shotgun);
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.Berserk, 1f);
        Assert.Equal(QuakeWeaponId.BerserkerFists, _p.Smb().Selected);
        Tick(1.1f, _p);
        Assert.False(QuakeWeaponRegistry.Has(_p, QuakeWeaponId.BerserkerFists));
        Assert.Equal(QuakeWeaponId.Shotgun, _p.Smb().Selected);
    }

    [Fact]
    public void InvisibilityMakesMonstersForget()
    {
        Entity monster = _arena.Monster(200f);
        monster.Enemy = _p;
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.Invisibility, 30f);
        Assert.Null(monster.Enemy);
    }

    [Fact]
    public void CleanseTakesOneHarmfulEffect()
    {
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.Quad, 30f);
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.Poisoned, 30f);
        Assert.Equal(QuakeStatusEffectId.Poisoned, StatusEffectManager.Cleanse(_p));
        Assert.Equal(QuakeStatusEffectId.None, StatusEffectManager.Cleanse(_p));
        Assert.True(Has(_p, QuakeStatusEffectId.Quad));
    }

    [Fact]
    public void SerializationRoundTrips()
    {
        foreach (QuakeStatusEffectDef def in QuakeStatusEffects.All) StatusEffectManager.Apply(_p, def.Id, 10f + (int)def.Id);
        StatusEffectManager.ApplyPersistent(_p, QuakeStatusEffectId.Golden);
        byte[] data = StatusEffectManager.Serialize(_p);
        Assert.Equal(2 + 32 * 5, data.Length);
        Assert.True(StatusEffectManager.TryDeserialize(data, out var effects));
        Assert.Equal(32, effects.Count);
        foreach ((QuakeStatusEffectId id, float seconds) in effects)
            Assert.Equal(id == QuakeStatusEffectId.Golden ? -1f : 10f + (int)id, seconds, 0.01f);
        Assert.False(StatusEffectManager.TryDeserialize(data.AsSpan(0, data.Length - 1), out _));
        Assert.False(StatusEffectManager.TryDeserialize([], out _));
        data[0]++;
        Assert.False(StatusEffectManager.TryDeserialize(data, out _));
    }

    [Fact]
    public void TheVersionTellsWhenToSend()
    {
        int before = _p.Smb().Effects.Version;
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.Quad, 30f);
        int applied = _p.Smb().Effects.Version;
        StatusEffectManager.Apply(_p, QuakeStatusEffectId.Quad, 40f);
        int again = _p.Smb().Effects.Version;
        StatusEffectManager.Remove(_p, QuakeStatusEffectId.Quad);
        Assert.True(before < applied && applied < again && again < _p.Smb().Effects.Version);
    }
}
