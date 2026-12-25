using SMBMod.Client.Logic;
using SMBMod.Shared;
using Xunit;

namespace SMBMod.Tests.Client;

public class LogicTests
{
    // ---- text --------------------------------------------------------------------------------------------

    private static List<(string, uint)> Runs(string text)
    {
        List<(string, uint)> result = new();
        ColorRuns runs = new(text, 0xFFFFFF80);
        while (runs.Next()) result.Add((runs.Run.ToString(), runs.Rgba));
        return result;
    }

    [Fact]
    public void ColorCodes_SplitTheText_AndKeepItsAlpha()
    {
        Assert.Equal([("a", 0xFFFFFF80), ("b", 0xFF000080), ("c", 0x00FF0080)], Runs("a^1b^x0F0c"));
        Assert.Equal([("a", 0xFFFFFF80), ("^", 0xFFFFFF80), ("1", 0xFFFFFF80)], Runs("a^^1"));
        Assert.Equal([("^x0G ^", 0xFFFFFF80)], Runs("^x0G ^")); // not codes: shown as they are
        Assert.Empty(Runs("^1^2"));
        Assert.Equal(3, ColorRuns.VisibleLength("^1a^x123bc"));
    }

    [Fact]
    public void LineBuilder_FormatsAndCutsOff()
    {
        LineBuilder line = new(stackalloc char[32]);
        line.Add("Monsters:"); line.Add(7, 3); line.Add(' '); line.AddClock(75f); line.Add(' '); line.AddTenths(6.46f);
        Assert.Equal("Monsters:  7 1:15 6.5", line.Text.ToString());
        LineBuilder small = new(stackalloc char[3]);
        small.Add(12345);
        Assert.Equal("123", small.Text.ToString());
    }

    [Fact]
    public void Tint_PacksAndFades()
    {
        Assert.Equal(0xFF8000FFu, Tint.Rgba(1f, 0.5f, 0f));
        Assert.Equal(0x12345680u, Tint.Fade(0x123456FF, 0.5f));
        Assert.Equal(0x000000FFu, Tint.Lerp(0x000000FF, 0xFFFFFFFF, 0f));
        Assert.Equal(0xFFFFFFFFu, Tint.Lerp(0x000000FF, 0xFFFFFFFF, 2f));
    }

    // ---- status bar and crosshair ------------------------------------------------------------------------

    [Theory]
    [InlineData(100, false, false, false, Face.Healthy)]
    [InlineData(250, false, false, false, Face.Healthy)]
    [InlineData(61, false, false, false, Face.Hurt2)]
    [InlineData(5, false, false, false, Face.Hurt5)]
    [InlineData(-40, false, false, false, Face.Hurt5)]
    [InlineData(100, true, true, false, Face.Quad)]
    [InlineData(100, false, true, false, Face.Invisible)]
    [InlineData(100, false, false, true, Face.Invulnerable)]
    [InlineData(100, true, true, true, Face.InvisibleInvulnerable)]
    public void Face_FollowsHealthAndPowerups(float health, bool quad, bool invisible, bool invulnerable, Face expected) =>
        Assert.Equal(expected, HudMath.FaceFor(health, quad, invisible, invulnerable));

    [Fact]
    public void StatusBarNumbers_StayInThreePlaces()
    {
        Assert.Equal("999", Digits(1200));
        Assert.Equal("-99", Digits(-500));
        Assert.Equal("7", Digits(7));

        static string Digits(int value)
        {
            Span<char> places = stackalloc char[4];
            return places[..HudMath.Digits(value, places)].ToString();
        }
    }

    [Fact]
    public void Colors_WarnWhenLow()
    {
        Assert.Equal(HudMath.LowColor, HudMath.HealthDigitsColor(25f, false, false));
        Assert.Equal(HudMath.NumberColor, HudMath.HealthDigitsColor(26f, false, false));
        Assert.Equal(HudMath.CyanColor, HudMath.ArmorDigitsColor(0f, ArmorKind.None, invulnerable: true));
        Assert.Equal(HudMath.LowColor, HudMath.AmmoDigitsColor(10));
        Assert.Equal(0xFF0000FFu, HudMath.CrosshairHealthColor(10f));
        Assert.Equal(0xFFFFFFFFu, HudMath.CrosshairHealthColor(100f));
        Assert.Equal(0x00FF00FFu, HudMath.CrosshairHealthColor(201f));
    }

    [Theory]
    [InlineData(1, "st")]
    [InlineData(2, "nd")]
    [InlineData(3, "rd")]
    [InlineData(4, "th")]
    [InlineData(11, "th")]
    [InlineData(21, "st")]
    public void Places_HaveTheirSuffix(int place, string suffix) => Assert.Equal(suffix, HudMath.PlaceSuffix(place));

    // ---- projection --------------------------------------------------------------------------------------

    private static ViewProjection Eye(float pitch = 0f, float yaw = 0f, float roll = 0f, float fov = 90f) => new(0, 0, 0, pitch, yaw, roll, fov, 800, 600);

    [Fact]
    public void Projection_PutsTheViewDirectionInTheMiddle()
    {
        Assert.True(Eye().TryProject(100, 0, 0, out ScreenPoint p));
        Assert.Equal((400f, 300f, 100f), (p.X, p.Y, p.Depth));
        Assert.True(Eye(yaw: 90f).TryProject(0, 100, 0, out p));
        Assert.Equal((400.0, 300.0), (Math.Round(p.X, 2), Math.Round(p.Y, 2)));
        Assert.True(Eye(pitch: 45f).TryProject(100, 0, -100, out p)); // positive pitch looks down
        Assert.Equal((400.0, 300.0), (Math.Round(p.X, 2), Math.Round(p.Y, 2)));
    }

    [Fact]
    public void Projection_FollowsQuakesAxesAndFov()
    {
        // 90 degrees on a 4:3 screen: a point as far to the side as ahead is exactly at the edge. y points left, z up.
        Assert.True(Eye().TryProject(100, 99.9f, 0, out ScreenPoint left));
        Assert.InRange(left.X, 0f, 1f);
        Assert.True(Eye().TryProject(100, 0, 50, out ScreenPoint up));
        Assert.Equal(100.0, Math.Round(up.Y, 2));
        Assert.True(Eye(roll: 90f).TryProject(100, 0, 50, out ScreenPoint rolled));
        Assert.Equal(300.0, Math.Round(rolled.Y, 2));
        Assert.NotEqual(400.0, Math.Round(rolled.X, 2));
    }

    [Fact]
    public void Projection_RefusesWhatIsBehindOrOffScreenOrNotANumber()
    {
        Assert.False(Eye().TryProject(-100, 0, 0, out _));
        Assert.False(Eye().TryProject(100, 200, 0, out _));
        Assert.True(Eye().TryProject(100, 110, 0, out _, margin: 50f));
        Assert.False(Eye().TryProject(float.NaN, 0, 0, out _));
        Assert.False(Eye().TryProject(100, float.NaN, 0, out _));
    }

    // ---- wheel -------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(100, 10, 4, 0)]
    [InlineData(10, 100, 4, 0)]
    [InlineData(-10, 100, 4, 1)]
    [InlineData(-100, -10, 4, 2)]
    [InlineData(100, -10, 4, 3)]
    [InlineData(20, 20, 4, -1)]
    [InlineData(100, 10, 0, -1)]
    public void Wheel_PicksTheSliceUnderThePointer(float dx, float dy, int count, int expected) => Assert.Equal(expected, RadialMath.SliceAt(dx, dy, count));

    [Fact]
    public void Wheel_MiddleOfASliceIsThatSlice()
    {
        for (int count = 1; count <= RadialMenuMessage.MaxEntries; count++)
            for (int i = 0; i < count; i++)
            {
                (float s, float c) = MathF.SinCos(RadialMath.SliceMiddle(i, count));
                Assert.Equal(i, RadialMath.SliceAt(c * 120f, s * 120f, count));
            }
    }

    // ---- centre print ------------------------------------------------------------------------------------

    private static CenterPrintMessage Print(string text, int id = 0, float duration = 0f, int count = 0, CenterPrintStyle style = CenterPrintStyle.None)
    {
        CenterPrintMessage m = new() { Id = id, Duration = duration, Count = count, Style = style };
        m.Text.Set(text);
        return m;
    }

    [Fact]
    public void CenterPrint_NewestFirst_ReplacesById_AndExpires()
    {
        CenterPrintQueue queue = new();
        queue.Add(Print("\none\n", id: 1));
        queue.Add(Print("two", id: 2));
        Assert.Equal(["two", "one"], Texts(queue));
        queue.Add(Print("ONE", id: 1));
        Assert.Equal(["two", "ONE"], Texts(queue));
        queue.Add(Print("", id: 2)); // takes it off
        queue.Advance(0.2f);
        Assert.Equal(["ONE"], Texts(queue));
        queue.Advance(2.9f);
        Assert.Equal(1, queue.Count);
        Assert.InRange(queue.Alpha(0), 0.9f, 1f); // its time is up, the fade begins
        queue.Advance(0.1f);
        Assert.InRange(queue.Alpha(0), 0f, 0.5f);
        queue.Advance(0.1f);
        Assert.Equal(0, queue.Count);
    }

    [Fact]
    public void CenterPrint_KeepsTheTenNewest_AndPermanentOnesStay()
    {
        CenterPrintQueue queue = new();
        for (int i = 0; i < 12; i++) queue.Add(Print(i.ToString(), duration: -1f));
        Assert.Equal(CenterPrintQueue.Capacity, queue.Count);
        Assert.Equal(("11", "2"), (queue[0].Text.ToString(), queue[9].Text.ToString()));
        queue.Advance(1000f);
        Assert.Equal(10, queue.Count);
        Assert.Equal(10, Enumerable.Range(0, 10).Select(i => queue[i]).Distinct().Count());
    }

    [Fact]
    public void CenterPrint_CountsDown()
    {
        CenterPrintQueue queue = new();
        queue.Add(Print("Starts in ^COUNT", duration: 1f, count: 3));
        char[] buffer = new char[64];
        Assert.Equal("Starts in 3", CenterPrintQueue.Expand(queue[0], queue[0].Text.Span, buffer).ToString());
        queue.Advance(1.01f);
        Assert.Equal("Starts in 2", CenterPrintQueue.Expand(queue[0], queue[0].Text.Span, buffer).ToString());
        queue.Advance(1f);
        queue.Advance(1f);
        queue.Advance(0.2f);
        Assert.Equal(0, queue.Count);
    }

    [Fact]
    public void CenterPrint_TypesOut_AndIsCompleteByHalfTime()
    {
        CenterPrintQueue queue = new();
        queue.Add(Print("x", duration: 2f, style: CenterPrintStyle.Typewriter));
        Assert.Equal(0, CenterPrintQueue.VisibleCharacters(queue[0], 500));
        queue.Advance(0.5f);
        Assert.Equal(250, CenterPrintQueue.VisibleCharacters(queue[0], 500));
        queue.Advance(0.5f);
        Assert.Equal(500, CenterPrintQueue.VisibleCharacters(queue[0], 500));
    }

    private static string[] Texts(CenterPrintQueue queue) => Enumerable.Range(0, queue.Count).Select(i => queue[i].Text.ToString()).ToArray();

    // ---- shop --------------------------------------------------------------------------------------------

    [Fact]
    public void Shop_ListsByCategory_AndTheSelectionWraps()
    {
        ShopStateMessage shop = SampleMessages.Shop();
        ShopModel model = new();
        model.Refresh(shop);
        Assert.Equal((2, 101), (model.RowCount, model.Current(shop)!.Id));
        model.Move(-1);
        Assert.Equal(102, model.Current(shop)!.Id);
        Assert.False(ShopModel.CanBuy(shop, model.Current(shop)!)); // 500 with 120 gold
        model.Move(1);
        Assert.True(ShopModel.CanBuy(shop, model.Current(shop)!));
        model.SelectCategory(shop, -1);
        Assert.Equal((ShopCategory.Champions, 3), (model.Category, model.Current(shop)!.Id));
        model.SelectCategory(shop, (int)ShopCategory.Powerups);
        Assert.Null(model.Current(shop));
        model.Move(1);
    }

    [Fact]
    public void Shop_StartsAtACategoryWithSomethingInIt_AndScrolls()
    {
        ShopStateMessage shop = new() { Total = 30 };
        for (int i = 0; i < 30; i++) shop.Items[i].Category = ShopCategory.Armor;
        ShopModel model = new();
        model.Refresh(shop);
        Assert.Equal((ShopCategory.Armor, 30), (model.Category, model.RowCount));
        model.Move(-1);
        Assert.Equal((29, 30 - ShopModel.VisibleRows), (model.Selected, model.Scroll));
        model.Move(1);
        Assert.Equal((0, 0), (model.Selected, model.Scroll));
        shop.Total = 3; // the catalogue shrank under the selection
        model.Select(20);
        model.Refresh(shop);
        Assert.Equal(2, model.Selected);
    }

    [Fact]
    public void KeyRepeat_ActsAtOnceThenAfterAPause()
    {
        KeyRepeat repeat = default;
        Assert.True(repeat.Fire(true, true, 0.1f));
        Assert.False(repeat.Fire(false, true, 0.2f));
        Assert.True(repeat.Fire(false, true, 0.1f));
        Assert.False(repeat.Fire(false, true, 0.05f));
        Assert.False(repeat.Fire(false, false, 1f));
    }

    // ---- effects and Game Boy ----------------------------------------------------------------------------

    [Fact]
    public void Countdowns_RunBetweenMessages_AndEndlessEffectsStay()
    {
        ClientState state = new();
        state.Receive(SmbNetEvents.StatusEffectsSync, SampleMessages.Effects((StatusEffect.Quad, 1f), (StatusEffect.JumpBoots, -1f)));
        state.Advance(0.6f);
        Assert.True(state.HasEffect(StatusEffect.Quad));
        state.Advance(0.6f);
        Assert.False(state.HasEffect(StatusEffect.Quad));
        Assert.True(state.HasEffect(StatusEffect.JumpBoots));
    }

    [Fact]
    public void EveryEffect_HasANameAndAColor()
    {
        for (int i = 1; i < (int)StatusEffect.Count; i++)
        {
            Assert.NotEmpty(EffectInfo.Of((StatusEffect)i).Name);
            Assert.NotEqual(0u, EffectInfo.Of((StatusEffect)i).Rgba);
        }
    }

    [Fact]
    public void Particles_FillUpAndRunOut()
    {
        ParticlePool pool = new();
        for (int i = 0; i < 100; i++) pool.Add(new ParticleMessage { X = i, Lifetime = 1f });
        Assert.Equal((ParticlePool.Capacity, 99f), (pool.Count, pool.Items[^1].Effect.X));
        pool.Advance(1.1f);
        Assert.Equal(0, pool.Count);
    }

    [Fact]
    public void LowHealth_DarkensTheEdges()
    {
        Assert.Equal(0f, ViewEffectMath.LowHealthVignette(80f, 1.0));
        Assert.Equal(0f, ViewEffectMath.LowHealthVignette(0f, 1.0));
        Assert.True(ViewEffectMath.LowHealthVignette(5f, 1.0) > ViewEffectMath.LowHealthVignette(30f, 1.0));
    }

    [Fact]
    public void Palette_MakesTexturePixelsInMemoryOrder()
    {
        Assert.Equal([0xFF, 0x00, 0x4D, 0xFF], BitConverter.GetBytes(Pico8Palette.TexturePixel(8)));
        Assert.Equal([0x74, 0x2F, 0x29, 0xFF], BitConverter.GetBytes(Pico8Palette.TexturePixel(132)));
    }

    [Fact]
    public void CartPreview_ShowsACartridgesPicture_AndRefusesOtherFiles()
    {
        CartPreviewConsole console = new();
        Assert.False(console.Load("x", "not a cartridge"u8));
        Assert.False(console.Error.IsEmpty);
        Assert.True(console.Load("x", "pico-8 cartridge\n__lua__\nx=1\n__gfx__\n0f\n00\n__sfx__\n12"u8));
        Assert.True(console.Step(2f, 0, 0));
        Assert.False(console.Step(0.1f, 0, 0)); // nothing moves any more
        Assert.Equal((0, 15, 0), (console.Screen[0], console.Screen[1], console.Screen[128]));
        short[] audio = new short[512];
        Assert.Equal(512, console.ReadAudio(audio));
        Assert.Contains(audio, s => s != 0);
    }
}
