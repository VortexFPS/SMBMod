using SMBMod.Client.Logic;
using SMBMod.Shared;
using Xunit;

namespace SMBMod.Tests.Client;

public class PacketTests
{
    [Fact]
    public void HudSnapshot_SurvivesTheWire()
    {
        HudSnapshotMessage sent = SampleMessages.Hud(), read = new();
        Assert.True(read.TryRead(SampleMessages.Encode((ref PacketWriter w) => sent.Write(ref w))));
        Assert.Equal((sent.Health, sent.ArmorValue, sent.Armor, sent.ActiveSlot, sent.ActiveAmmoCount), (read.Health, read.ArmorValue, read.Armor, read.ActiveSlot, read.ActiveAmmoCount));
        Assert.Equal(sent.Ammo, read.Ammo);
        Assert.Equal((-3, 250, 40, 6), (read.LeadDifference, read.Gold, read.MonstersTotal, read.SecretsTotal));
        Assert.Equal("e1m1: the Slipgate Complex", read.MapTitle.ToString());
    }

    public static TheoryData<int, byte[]> Everything => new()
    {
        { SmbNetEvents.HudSnapshot, SampleMessages.Encode((ref PacketWriter w) => SampleMessages.Hud().Write(ref w)) },
        { SmbNetEvents.CenterPrint, SampleMessages.CenterPrint("hello") },
        { SmbNetEvents.ShopState, SampleMessages.ShopBytes(SampleMessages.Shop()) },
        { SmbNetEvents.RadialMenuState, SampleMessages.Radial() },
        { SmbNetEvents.VoteState, SampleMessages.Vote() },
        { SmbNetEvents.ChampionState, SampleMessages.Champion() },
        { SmbNetEvents.HordeWaveState, SampleMessages.Wave() },
        { SmbNetEvents.StatusEffectsSync, SampleMessages.Effects((StatusEffect.Quad, 12f)) },
        { SmbNetEvents.ParticleEffect, SampleMessages.Particle(ParticleKind.Beam, 1, 2, 3) },
        { SmbNetEvents.Nameplates, SampleMessages.Nameplates((5, "Grunt", NameplateFlags.Monster, 80)) },
        { SmbNetEvents.Scoreboard, SampleMessages.Scores() },
    };

    [Theory]
    [MemberData(nameof(Everything))]
    public void EveryMessage_IsTakenWhole_AndRefusedCutShortOrFromAnotherVersion(int id, byte[] payload)
    {
        Assert.True(new ClientState().Receive(id, payload));
        ClientState state = new();
        for (int length = 0; length < payload.Length; length++) Assert.False(state.Receive(id, payload.AsSpan(0, length)), $"accepted {length} of {payload.Length} bytes");
        Assert.Equal(payload.Length, state.Rejected);
        byte[] newer = [.. payload];
        newer[0]++;
        Assert.False(state.Receive(id, newer));
    }

    [Fact]
    public void RandomBytes_NeverThrow()
    {
        Random random = new(1234);
        ClientState state = new();
        byte[] bytes = new byte[600];
        for (int i = 0; i < 20_000; i++)
        {
            random.NextBytes(bytes);
            bytes[0] = SmbPackets.Version;
            state.Receive(random.Next(0, 24), bytes.AsSpan(0, random.Next(bytes.Length)));
            state.Advance(0.016f);
        }
    }

    [Fact]
    public void ABadMessage_LeavesTheLastGoodStateAlone()
    {
        ClientState state = new();
        byte[] vote = SampleMessages.Vote();
        Assert.True(state.Receive(SmbNetEvents.VoteState, vote));
        Assert.False(state.Receive(SmbNetEvents.VoteState, vote.AsSpan(0, vote.Length - 1)));
        Assert.Equal((2, "^3map ^7dm6"), (state.Vote.Yes, state.Vote.Prompt.ToString()));
    }

    [Fact]
    public void AFloatThatIsNotANumber_IsReadAsZero()
    {
        byte[] effect = SampleMessages.Encode((ref PacketWriter w) => new ParticleMessage { X = float.NaN, Y = float.PositiveInfinity, Z = 5f }.Write(ref w));
        ParticleMessage read = default;
        Assert.True(read.TryRead(effect));
        Assert.Equal((0f, 0f, 5f), (read.X, read.Y, read.Z));
    }

    [Fact]
    public void ALongShopCatalogue_GoesInSeveralMessages()
    {
        ShopStateMessage sent = new() { Open = true, Gold = 9, Total = ShopStateMessage.MaxItems }, read = new();
        for (int i = 0; i < sent.Total; i++)
        {
            sent.Items[i].Id = 1000 + i;
            sent.Items[i].Name.Set($"Item {i}");
            sent.Items[i].Description.Set(new string('d', 150));
        }
        int first = 0, messages = 0;
        while (first < sent.Total)
        {
            int start = first, count = 0;
            byte[] bytes = SampleMessages.Encode((ref PacketWriter w) => count = sent.Write(ref w, start));
            Assert.InRange(count, 1, ShopStateMessage.MaxItems);
            Assert.True(read.TryRead(bytes));
            first += count;
            messages++;
        }
        Assert.InRange(messages, 2, 5);
        Assert.Equal((64, 1063, "Item 63"), (read.Total, read.Items[63].Id, read.Items[63].Name.ToString()));

        // Gold alone does not disturb the list.
        sent.Gold = 77;
        Assert.True(read.TryRead(SampleMessages.Encode((ref PacketWriter w) => sent.Write(ref w, withItems: false))));
        Assert.Equal((77, 64), (read.Gold, read.Total));
    }

    [Fact]
    public void ClientMessages_FitTheirReaders()
    {
        Assert.True(SmbClientMessages.TryReadShopPurchase(Body((ref PacketWriter w) => SmbClientMessages.ShopPurchase(ref w, 1234), SmbNetEvents.C2S_ShopPurchase), out int item));
        Assert.Equal(1234, item);
        Assert.True(SmbClientMessages.TryReadVoteCast(Body((ref PacketWriter w) => SmbClientMessages.VoteCast(ref w, -1), SmbNetEvents.C2S_VoteCast), out int vote));
        Assert.Equal(-1, vote);
        Assert.False(SmbClientMessages.TryReadVoteCast([1], out _));
        Assert.True(SmbClientMessages.TryReadRadialSelect(Body((ref PacketWriter w) => SmbClientMessages.RadialSelect(ref w, 7, 42), SmbNetEvents.C2S_RadialSelect), out int menu, out int entry));
        Assert.Equal((7, 42), (menu, entry));
        static byte[] Body(PacketBody body, byte opcode)
        {
            byte[] bytes = SampleMessages.Encode(body);
            Assert.Equal(opcode, bytes[0]);
            return bytes[1..];
        }
    }

    [Fact]
    public void CoreMessagesFeedTheActualHudReaders()
    {
        ClientState state = new();
        byte[] buffer = new byte[2048];
        var hud = new SmbHudSnapshot { Health = 73, Mana = 68, Air = 3, TrickScore = 17, Checkpoint = 2, RunTime = 5, MoveState = SmbMoveState.Sliding };
        Assert.True(state.Receive(SmbNetEvents.HudSnapshot, buffer[..hud.Write(buffer)]));
        Assert.Equal(hud, state.Hud.Core);
        Assert.Equal(73, state.Hud.Health);
        var screen = new SmbScreenChange(1, 0, 0, 0.5f, 1);
        var music = new SmbMusicChange("level", 1, 2, 3);
        Assert.True(state.Receive(12, buffer[..screen.Write(buffer)]));
        Assert.True(state.Receive(13, buffer[..music.Write(buffer)]));
        Assert.Equal(screen, state.Screen);
        Assert.Equal(music, state.Music);
    }

    [Fact]
    public void FixedText_CutsAtItsSize_WithoutBreakingACharacter()
    {
        FixedText text = new(4);
        text.Set("abcdef");
        Assert.Equal("abcd", text.ToString());
        CenterPrintMessage message = new();
        message.Text.Set("é→x");
        CenterPrintMessage read = new();
        Assert.True(read.TryRead(SampleMessages.Encode((ref PacketWriter w) => message.Write(ref w))));
        Assert.Equal("é→x", read.Text.ToString());
    }
}
