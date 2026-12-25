using SMBMod.Shared;
using Xunit;

namespace SMBMod.Tests.Core;

/// <summary>What the server writes is what the client reads, and broken messages are turned away.</summary>
public sealed class WireTests
{
    private static SmbHudSnapshot FullSnapshot()
    {
        var hud = new SmbHudSnapshot
        {
            Health = -12,
            MaxHealth = 250,
            Armor = 200,
            ArmorType = QuakeArmorType.Heavy,
            Items = QuakeItems.KeyGold | QuakeItems.SuperHealth,
            Powerups = QuakePowerups.Quad | QuakePowerups.Invulnerability | QuakePowerups.FieldGenerator,
            Passives = QuakePassives.Sponge,
            Runes = (QuakeRunes)0b101,
            Weapons = (1L << 40) | 3,
            ActiveWeapon = 4,
            Shells = 100,
            Nails = 200,
            Rockets = 99,
            Cells = 98,
            LavaNails = 97,
            MultiRockets = 96,
            Plasma = 95,
            Gold = 123_456,
            Champion = 7,
            Mana = 88,
            WorldType = QuakeWorldType.Base,
            Skill = (QuakeSkill)3,
            SecretsFound = 2,
            SecretsTotal = 9,
            MonstersKilled = 300,
            MonstersTotal = 301,
            Air = 7.5f,
            MoveState = SmbMoveState.Sliding | SmbMoveState.Grappling,
            TrickScore = 77,
            RunTime = 61.25f,
            Checkpoint = 3,
        };
        for (int i = 0; i < SmbHudSnapshot.PowerupCount; i++)
        {
            if (((int)hud.Powerups & (1 << i)) != 0)
                hud.PowerupTimers[i] = 10f + i;
        }
        return hud;
    }

    [Fact]
    public void HudSnapshotSurvivesTheTrip()
    {
        SmbHudSnapshot sent = FullSnapshot();
        Span<byte> buffer = stackalloc byte[SmbHudSnapshot.MaxSize];
        int length = sent.Write(buffer);

        Assert.InRange(length, 1, SmbHudSnapshot.MaxSize);
        Assert.True(SmbHudSnapshot.TryRead(buffer[..length], out SmbHudSnapshot read));
        Assert.Equal(sent, read);
        Assert.Equal(-12, read.Health);
        Assert.Equal((1L << 40) | 3, read.Weapons);
        Assert.Equal(123_456, read.Gold);
        Assert.Equal(7.5f, read.Air);
        Assert.Equal(QuakeWorldType.Base, read.WorldType);
        Assert.Equal(301, read.MonstersTotal);
        for (int i = 0; i < SmbHudSnapshot.PowerupCount; i++)
            Assert.Equal(sent.PowerupTimers[i], read.PowerupTimers[i]);
    }

    [Fact]
    public void ASnapshotWithEveryPowerupStillFits()
    {
        SmbHudSnapshot hud = FullSnapshot();
        hud.Powerups = (QuakePowerups)((1 << SmbHudSnapshot.PowerupCount) - 1);
        Assert.InRange(hud.Write(new byte[SmbHudSnapshot.MaxSize]), 1, SmbHudSnapshot.MaxSize);
    }

    [Fact]
    public void HudSnapshotRejectsEveryTruncationAndForeignVersion()
    {
        byte[] buffer = new byte[SmbHudSnapshot.MaxSize];
        int length = FullSnapshot().Write(buffer);
        for (int size = 0; size < length; size++)
        {
            Assert.False(SmbHudSnapshot.TryRead(buffer.AsSpan(0, size), out _));
            Assert.Equal(-1, FullSnapshot().Write(new byte[size]));
        }
        buffer[0]++;
        Assert.False(SmbHudSnapshot.TryRead(buffer.AsSpan(0, length), out _));
    }

    [Theory]
    [InlineData("You found a secret area!")]
    [InlineData("")]
    [InlineData("Zwei Zeilen\nmit Ümläuten und ★")]
    public void CenterPrintSurvivesTheTrip(string text)
    {
        var sent = new SmbCenterPrint(text, 3.5f, SmbCenterPrintStyle.Secret);
        byte[] buffer = new byte[SmbCenterPrint.MaxSize];
        int length = sent.Write(buffer);

        Assert.True(SmbCenterPrint.TryRead(buffer.AsSpan(0, length), out SmbCenterPrint read));
        Assert.Equal(sent, read);
        for (int size = 0; size < length; size++)
            Assert.False(SmbCenterPrint.TryRead(buffer.AsSpan(0, size), out _));
    }

    [Fact]
    public void LongTextIsCutBetweenCharacters()
    {
        var sent = new SmbCenterPrint("x" + new string('ä', 2000), 1f, SmbCenterPrintStyle.Normal);
        byte[] buffer = new byte[SmbCenterPrint.MaxSize];
        int length = sent.Write(buffer);

        Assert.True(SmbCenterPrint.TryRead(buffer.AsSpan(0, length), out SmbCenterPrint read));
        Assert.StartsWith("xä", read.Text);
        Assert.EndsWith("ä", read.Text);
        Assert.InRange(System.Text.Encoding.UTF8.GetByteCount(read.Text), 1, SmbCenterPrint.MaxTextBytes);
    }

    [Fact]
    public void EffectsScreenAndMusicSurviveTheTrip()
    {
        byte[] buffer = new byte[256];
        var effect = new SmbParticleEffect(SmbParticleKind.Grapple, 1f, -2f, 3f, 4f, 5f, -6f, 300, 75, 0.5f);
        Assert.Equal(SmbParticleEffect.Size, effect.Write(buffer));
        Assert.True(SmbParticleEffect.TryRead(buffer.AsSpan(0, SmbParticleEffect.Size), out SmbParticleEffect readEffect));
        Assert.Equal(effect, readEffect);
        Assert.False(SmbParticleEffect.TryRead(buffer.AsSpan(0, SmbParticleEffect.Size - 1), out _));

        var screen = new SmbScreenChange(0.1f, 0.2f, 0.3f, 0.4f, 5f, 0.6f, 7f);
        Assert.Equal(SmbScreenChange.Size, screen.Write(buffer));
        Assert.True(SmbScreenChange.TryRead(buffer.AsSpan(0, SmbScreenChange.Size), out SmbScreenChange readScreen));
        Assert.Equal(screen, readScreen);
        Assert.False(SmbScreenChange.TryRead(buffer.AsSpan(0, SmbScreenChange.Size - 1), out _));

        var music = new SmbMusicChange("music/track02.ogg", 0.8f, 1f, 2f);
        int length = music.Write(buffer);
        Assert.True(SmbMusicChange.TryRead(buffer.AsSpan(0, length), out SmbMusicChange readMusic));
        Assert.Equal(music, readMusic);
        Assert.False(SmbMusicChange.TryRead(buffer.AsSpan(0, length - 1), out _));
    }

    [Fact]
    public void EventIdsDoNotCollide()
    {
        var ids = typeof(SmbNetEvents).GetFields().Where(field => field.FieldType == typeof(int))
            .Select(field => (int)field.GetRawConstantValue()!).ToArray();
        Assert.Equal(ids.Length, ids.Distinct().Count());
        Assert.Equal((10, 11, 12, 13), (SmbNetEvents.Nameplates, SmbNetEvents.Scoreboard, SmbNetEvents.ScreenChange, SmbNetEvents.MusicChange));
    }
}
