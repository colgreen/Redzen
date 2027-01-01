using System.Globalization;
using Xunit;

namespace Redzen.Structures.Compact;

public class FixedPointDecimalTests
{
    [Theory]
    [InlineData(0, 1_073)]
    [InlineData(1, 10_737)]
    [InlineData(2, 107_374)]
    [InlineData(3, 1_073_741)]
    [InlineData(4, 10_737_418)]
    [InlineData(5, 107_374_182)]
    [InlineData(6, 1_073_741_823)]
    public void ConstructorChecksRangeAtEachScale(byte scale, int maxSignificand)
    {
        foreach(bool isNegative in new[] { false, true })
        {
            decimal limit = new(maxSignificand, 0, 0, isNegative, scale);
            Assert.Equal(limit, new FixedPointDecimal(limit).Value);

            decimal outside = new(maxSignificand + 1, 0, 0, isNegative, scale);
            Assert.Throws<ArgumentOutOfRangeException>("val", () => new FixedPointDecimal(outside));
        }
    }

    [Fact]
    public void ConstructorRejectsExcessScaleEvenWithTrailingZeros()
    {
        Assert.Throws<ArgumentOutOfRangeException>("val", () => new FixedPointDecimal(0.0000001m));
        Assert.Throws<ArgumentOutOfRangeException>("val", () => new FixedPointDecimal(1.0000000m));
    }

    [Fact]
    public void ConstructorRejectsLargeSignificands()
    {
        // Multiplying 4295 by 1,000,000 in a uint would wrap to 32,704.
        Assert.Throws<ArgumentOutOfRangeException>("val", () => new FixedPointDecimal(4295m));

        // A nonzero middle or high word is out of range even when the low word is zero.
        decimal middle = new(0, 1, 0, false, 0);
        decimal high = new(0, 0, 1, false, 0);
        Assert.Throws<ArgumentOutOfRangeException>("val", () => new FixedPointDecimal(middle));
        Assert.Throws<ArgumentOutOfRangeException>("val", () => new FixedPointDecimal(high));
    }

    [Fact]
    public void ConstructorNormalisesNegativeZero()
    {
        decimal negativeZero = new(0, 0, 0, true, 6);
        Assert.Equal(new FixedPointDecimal(0m), new FixedPointDecimal(negativeZero));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(".")]
    [InlineData("-.")]
    [InlineData("+")]
    [InlineData("-")]
    [InlineData("-+1")]
    [InlineData("1.2.3")]
    [InlineData("1.123456junk")]
    [InlineData("5000.1234567x")]
    [InlineData("1 2")]
    [InlineData("1e3")]
    [InlineData("1,000")]
    [InlineData("1.\u0662")] // Arabic-Indic digit two.
    public void InvalidInputReturnsFalseAndNull(string text)
    {
        Assert.False(FixedPointDecimal.TryParse(text, out var exact));
        Assert.False(exact.HasValue);
        Assert.False(FixedPointDecimal.TryParseTruncate(text, out var truncated));
        Assert.False(truncated.HasValue);
    }

    [Theory]
    [InlineData(".5", 500000)]
    [InlineData("-.5", -500000)]
    [InlineData("  +1.  ", 1000000)]
    [InlineData("-0.000000", 0)]
    [InlineData("000000000000000000000000000000000000000000001.2", 1200000)]
    [InlineData("0.000001", 1)]
    [InlineData("1073.741823", 1073741823)]
    [InlineData("-1073.741823", -1073741823)]
    public void AcceptSignedValuesWithSixPlaces(string text, int millionths)
    {
        var expected = new FixedPointDecimal(millionths / 1_000_000m);
        Assert.True(FixedPointDecimal.TryParse(text, out var exact));
        Assert.Equal(expected, exact);
        Assert.True(FixedPointDecimal.TryParseTruncate(text, out var truncated));
        Assert.Equal(expected, truncated);
    }

    [Theory]
    [InlineData("1.0000000", 1000000)]
    [InlineData("1.1234567", 1123456)]
    [InlineData("-1.1234569", -1123456)]
    [InlineData("1073.741824", 1073741823)]
    [InlineData("-1073.741824", -1073741823)]
    [InlineData("4294", 1073741823)]
    [InlineData("4295", 1073741823)]
    [InlineData("-5000", -1073741823)]
    [InlineData("18446744073709551616", 1073741823)] // 2^64 would wrap to zero in a ulong.
    [InlineData("999999999999999999999999999999999999999999", 1073741823)]
    public void TruncateExcessDigitsAndClampMagnitude(string text, int millionths)
    {
        Assert.False(FixedPointDecimal.TryParse(text, out var exact));
        Assert.False(exact.HasValue);
        Assert.True(FixedPointDecimal.TryParseTruncate(text, out var truncated));
        Assert.Equal(millionths / 1_000_000m, truncated.Value);
    }

    [Fact]
    public void ParsersUsePeriodAsDecimalSeparatorInFrenchCulture()
    {
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");

            Assert.True(FixedPointDecimal.TryParse("1.25", out var exact));
            Assert.Equal(1.25m, exact.Value);
            Assert.True(FixedPointDecimal.TryParseTruncate("1.25", out var truncated));
            Assert.Equal(1.25m, truncated.Value);

            Assert.False(FixedPointDecimal.TryParse("1,25", out exact));
            Assert.False(exact.HasValue);
            Assert.False(FixedPointDecimal.TryParseTruncate("1,25", out truncated));
            Assert.False(truncated.HasValue);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void ComparisonsFollowNullableDecimalOrder()
    {
        decimal?[] values = [null, -1073.741823m, -2, -1, -0.000001m, 0, 0.000001m, 1, 1073.741823m];
        foreach(decimal? left in values)
        {
            foreach(decimal? right in values)
            {
                var a = new FixedPointDecimal(left);
                var b = new FixedPointDecimal(right);
                int expected = Nullable.Compare(left, right);
                Assert.Equal(Math.Sign(expected), Math.Sign(FixedPointDecimal.Compare(a, b)));
                Assert.Equal(expected < 0, a < b);
                Assert.Equal(expected <= 0, a <= b);
                Assert.Equal(expected > 0, a > b);
                Assert.Equal(expected >= 0, a >= b);
                Assert.Equal(expected == 0, a == b);
                Assert.Equal(expected != 0, a != b);
            }
        }
    }
}
