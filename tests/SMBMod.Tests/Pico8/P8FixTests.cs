using System.Text;
using SMBMod.Pico8;
using Xunit;

namespace SMBMod.Tests.Pico8;

public class P8FixTests
{
    private static int F(double value) => P8Fix.FromDouble(value);

    private static string Text(int raw)
    {
        Span<byte> text = stackalloc byte[P8Fix.MaxTextLength];
        return Encoding.ASCII.GetString(text[..P8Fix.Format(raw, text)]);
    }

    [Fact]
    public void Arithmetic_wraps_at_16_bits()
    {
        Assert.Equal(F(-32768), P8Fix.Add(F(32767), F(1)));
        Assert.Equal(F(3.75), P8Fix.Mul(F(1.5), F(2.5)));
        Assert.Equal(F(-3.75), P8Fix.Mul(F(-1.5), F(2.5)));
        Assert.Equal(F(0.25), P8Fix.Div(F(1), F(4)));
    }

    [Fact]
    public void Division_by_zero_saturates()
    {
        Assert.Equal(P8Fix.MaxRaw, P8Fix.Div(F(1), 0));
        Assert.Equal(P8Fix.NegativeInfinity, P8Fix.Div(F(-1), 0));
    }

    [Theory]
    [InlineData(7, 3, 1, 2)]
    [InlineData(-7, 3, 2, -3)]
    [InlineData(5.5, 2, 1.5, 2)]
    public void Modulo_and_integer_division_round_down(double a, double b, double mod, double quotient)
    {
        Assert.Equal(F(mod), P8Fix.Mod(F(a), F(b)));
        Assert.Equal(F(quotient), P8Fix.IDiv(F(a), F(b)));
    }

    [Theory]
    [InlineData(0, 0, 1)]
    [InlineData(0.25, -1, 0)]
    [InlineData(0.5, 0, -1)]
    [InlineData(0.75, 1, 0)]
    [InlineData(1, 0, 1)]
    [InlineData(-0.25, 1, 0)]
    public void Sine_is_upside_down_and_exact_at_quarter_turns(double angle, double sin, double cos)
    {
        Assert.Equal(F(sin), P8Fix.Sin(F(angle)));
        Assert.Equal(F(cos), P8Fix.Cos(F(angle)));
    }

    [Fact]
    public void Trigonometry_is_close_to_the_real_one_everywhere()
    {
        for (int raw = 0; raw < P8Fix.One; raw += 7)
        {
            double turn = raw / 65536.0 * 2 * Math.PI;
            Assert.InRange(P8Fix.ToDouble(P8Fix.Sin(raw)) + Math.Sin(turn), -0.0005, 0.0005);
            Assert.InRange(P8Fix.ToDouble(P8Fix.Cos(raw)) - Math.Cos(turn), -0.0005, 0.0005);
        }
    }

    [Theory]
    [InlineData(1, 0, 0)]
    [InlineData(0, -1, 0.25)]
    [InlineData(-1, 0, 0.5)]
    [InlineData(0, 1, 0.75)]
    [InlineData(1, 1, 0.875)]
    [InlineData(0, 0, 0.25)]
    public void Atan2_gives_turns(double x, double y, double turns) =>
        Assert.InRange(P8Fix.ToDouble(P8Fix.Atan2(F(x), F(y))), turns - 0.0002, turns + 0.0002);

    [Fact]
    public void Roots_and_rounding()
    {
        Assert.Equal(F(3), P8Fix.Sqrt(F(9)));
        Assert.Equal(0, P8Fix.Sqrt(F(-4)));
        Assert.Equal(F(-2), P8Fix.Flr(F(-1.5)));
        Assert.Equal(F(-1), P8Fix.Ceil(F(-1.5)));
        Assert.Equal(F(2), P8Fix.Mid(F(1), F(3), F(2)));
        Assert.Equal(P8Fix.One, P8Fix.Sgn(0));
        Assert.Equal(P8Fix.MaxRaw, P8Fix.Abs(P8Fix.MinRaw));
    }

    [Fact]
    public void Shifts_and_rotation()
    {
        Assert.Equal(F(8), P8Fix.Shl(F(1), F(3)));
        Assert.Equal(F(-1), P8Fix.Shr(F(-4), F(2)));
        Assert.Equal(0x3fff0000 >> 0 | 0, P8Fix.Lshr(unchecked((int)0xfffc0000), F(2)));
        Assert.Equal(0x00000001, P8Fix.Rotl(unchecked((int)0x80000000), F(1)));
        Assert.Equal(unchecked((int)0x80000000), P8Fix.Rotr(1, F(1)));
    }

    [Theory]
    [InlineData(0, "0")]
    [InlineData(1, "1")]
    [InlineData(-1.5, "-1.5")]
    [InlineData(0.1, "0.1")]
    [InlineData(3.14159, "3.1416")]
    [InlineData(-32768, "-32768")]
    public void Numbers_print_with_four_decimals(double value, string text) => Assert.Equal(text, Text(F(value)));

    [Theory]
    [InlineData("12", 12)]
    [InlineData("0x10.8", 16.5)]
    [InlineData("0b101.1", 5.5)]
    [InlineData(".5", 0.5)]
    [InlineData("65535", -1)]
    public void Numbers_parse(string text, double value)
    {
        Assert.True(P8Fix.TryParse(Encoding.ASCII.GetBytes(text), out int raw));
        Assert.Equal(F(value), raw);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("1.2.3")]
    [InlineData("0x")]
    public void Text_that_is_no_number_does_not_parse(string text) =>
        Assert.False(P8Fix.TryParse(Encoding.ASCII.GetBytes(text), out _));
}
