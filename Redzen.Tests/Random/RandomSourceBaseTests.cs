using FluentAssertions;
using Xunit;

namespace Redzen.Random;

public class RandomSourceBaseTests
{
    // Constants.
    const double INCR_DOUBLE = 1.0 / (1UL << 53);
    const float INCR_FLOAT = 1f / (1U << 24);

    [Fact]
    public void Next_MinVal()
    {
        var rng = new ConstantRandomSource(0UL);
        int x = rng.Next();
        x.Should().Be(0);
    }

    [Fact]
    public void Next_MaxVal()
    {
        var rng = new ConstantRandomSource(0xffff_fffc_0000_0000);
        int x = rng.Next();
        x.Should().Be(int.MaxValue-1);
    }

    [Fact]
    public void NextMax_MinVal()
    {
        var rng = new ConstantRandomSource(0UL);
        int x = rng.Next(1_234_567);
        x.Should().Be(0);
    }

    [Fact]
    public void NextMax_MaxVal()
    {
        const int max = 1_234_567;
        var rng = new ConstantRandomSource(((ulong)(max-1)) << 43);
        int x = rng.Next(max);
        x.Should().Be(max-1);
    }

    [Fact]
    public void NextMinMax_MinVal()
    {
        var rng = new ConstantRandomSource(0UL);
        int x = rng.Next(123, 1_234_567);
        x.Should().Be(123);
    }

    [Fact]
    public void NextMinMax_MaxVal()
    {
        const int min = 123;
        const int max = 1_234_567;

        var rng = new ConstantRandomSource(((ulong)((max - min) - 1)) << 43);
        int x = rng.Next(min, max);
        x.Should().Be(max-1);
    }

    [Fact]
    public void NextMinMax_LongRange_MinVal()
    {
        const int maxValHalf = int.MaxValue / 2;
        const int lowerBound = -maxValHalf;
        const int upperBound = maxValHalf + 123;

        var rng = new ConstantRandomSource(0UL);
        int x = rng.Next(lowerBound, upperBound);
        x.Should().Be(lowerBound);
    }

    [Fact]
    public void NextMinMax_LongRange_MaxVal()
    {
        const int maxValHalf = int.MaxValue / 2;
        const int lowerBound = -maxValHalf;
        const int upperBound = maxValHalf + 123;

        var rng = new ConstantRandomSource(0x8000_0078UL << 32);
        int x = rng.Next(lowerBound, upperBound);
        x.Should().Be(upperBound-1);
    }

    [Fact]
    public void NextDouble_MinVal()
    {
        var rng = new ConstantRandomSource(0UL);
        double x = rng.NextDouble();
        x.Should().Be(0.0);
    }

    [Fact]
    public void NextDouble_MaxVal()
    {
        var rng = new ConstantRandomSource(ulong.MaxValue);
        double x = rng.NextDouble();
        x.Should().Be(1.0 - INCR_DOUBLE);
    }

    [Fact]
    public void NextInt_MinVal()
    {
        var rng = new ConstantRandomSource(0UL);
        int x = rng.NextInt();
        x.Should().Be(0);
    }

    [Fact]
    public void NextInt_MaxVal()
    {
        var rng = new ConstantRandomSource(ulong.MaxValue);
        int x = rng.NextInt();
        x.Should().Be(int.MaxValue);
    }

    [Fact]
    public void NextUInt_MinVal()
    {
        var rng = new ConstantRandomSource(0UL);
        uint x = rng.NextUInt();
        x.Should().Be(0u);
    }

    [Fact]
    public void NextUInt_MaxVal()
    {
        var rng = new ConstantRandomSource(ulong.MaxValue);
        uint x = rng.NextUInt();
        x.Should().Be(uint.MaxValue);
    }

    [Fact]
    public void NextULong_MinVal()
    {
        var rng = new ConstantRandomSource(0UL);
        ulong x = rng.NextULong();
        x.Should().Be(0UL);
    }

    [Fact]
    public void NextULong_MaxVal()
    {
        var rng = new ConstantRandomSource(ulong.MaxValue);
        ulong x = rng.NextULong();
        x.Should().Be(ulong.MaxValue);
    }

    [Fact]
    public void NextBool_False()
    {
        var rng = new ConstantRandomSource(0UL);
        bool x = rng.NextBool();
        x.Should().BeFalse();
    }

    [Fact]
    public void NextBool_True()
    {
        var rng = new ConstantRandomSource(0x8000_0000_0000_0000UL);
        bool x = rng.NextBool();
        x.Should().BeTrue();
    }

    [Fact]
    public void NextByte_MinVal()
    {
        var rng = new ConstantRandomSource(0UL);
        byte x = rng.NextByte();
        x.Should().Be(0);
    }

    [Fact]
    public void NextByte_MaxVal()
    {
        var rng = new ConstantRandomSource(0xFFUL << 56);
        byte x = rng.NextByte();
        x.Should().Be(255);
    }

    [Fact]
    public void NextFloat_MinVal()
    {
        var rng = new ConstantRandomSource(0UL);
        float x = rng.NextFloat();
        x.Should().Be(0f);
    }

    [Fact]
    public void NextFloat_MaxVal()
    {
        var rng = new ConstantRandomSource(ulong.MaxValue);
        float x = rng.NextFloat();
        x.Should().Be(1f - INCR_FLOAT);
    }

    [Fact]
    public void HalfEndpoints()
    {
        var min = new ConstantRandomSource(0);
        var max = new ConstantRandomSource(ulong.MaxValue);
        Assert.Equal(Half.Zero, min.NextHalf());
        Assert.Equal(Half.BitDecrement(Half.One), max.NextHalf());
        Assert.Equal((Half)(1f / 2048), min.NextHalfNonZero());
        Assert.Equal(Half.One, max.NextHalfNonZero());
    }

    [Fact]
    public void NextFloatNonZero_Min()
    {
        var rng = new ConstantRandomSource(0UL);
        float x = rng.NextFloatNonZero();
        x.Should().Be(INCR_FLOAT);
    }

    [Fact]
    public void NextFloatNonZero_Max()
    {
        var rng = new ConstantRandomSource(ulong.MaxValue);
        float x = rng.NextFloatNonZero();
        x.Should().Be(1f);
    }

    [Fact]
    public void NextDoubleNonZero_Min()
    {
        var rng = new ConstantRandomSource(0UL);
        double x = rng.NextDoubleNonZero();
        x.Should().Be(INCR_DOUBLE);
    }

    [Fact]
    public void NextDoubleNonZero_Max()
    {
        var rng = new ConstantRandomSource(ulong.MaxValue);
        double x = rng.NextDoubleNonZero();
        x.Should().Be(1.0);
    }

    [Theory]
    [InlineData(0x8000_0000_0000_03ffUL, 0.5)]
    [InlineData(0x8000_0000_0000_0400UL, 0.5000000000000001)]
    [InlineData(0x8000_0000_0000_0401UL, 0.5000000000000001)]
    [InlineData(0x8000_0000_0000_0bffUL, 0.5000000000000001)]
    public void NextDoubleHighRes_RoundsNormalOnce(ulong word, double expected)
    {
        // From 0.5 upwards, adjacent doubles are 0x800 word units apart.
        // The unread tail puts 0x400 just above the first midpoint.
        // At 0xbff we are still just below the second midpoint (0xc00).
        var rng = new ScriptedSource(0, word, 42);
        Assert.Equal(expected, rng.NextDoubleHighRes());
        Assert.Equal(42UL, rng.NextULong());
    }

    [Theory]
    [InlineData(0x7fff_ffff_ffff_fdffUL, false)]
    [InlineData(0x7fff_ffff_ffff_fe00UL, true)]
    public void NextDoubleHighRes_RoundingCanCarryIntoTheExponent(ulong word, bool roundUp)
    {
        // The midpoint just below 0.5 is 0x200 word units short of 0.5.
        // Rounding up increments the stored exponent from 1021 to 1022.
        var rng = new ScriptedSource(0, word, 0, 42);
        Assert.Equal(roundUp ? 0.5 : Math.BitDecrement(0.5), rng.NextDoubleHighRes());
        Assert.Equal(42UL, rng.NextULong());
    }

    [Fact]
    public void NextDoubleHighRes_UsesTheHighBitsOfTheNextWord()
    {
        // The two set bits straddle the word boundary at positions 64 and 65.
        var rng = new ScriptedSource(0, 1, 1UL << 63, 42);
        Assert.Equal(Math.ScaleB(1.5, -64), rng.NextDoubleHighRes());
        Assert.Equal(42UL, rng.NextULong());
    }

    [Theory]
    [InlineData(15, 12, -1012)]
    [InlineData(15, 2, -1022)]
    [InlineData(15, 1, -1023)]
    [InlineData(16, 63, -1025)]
    [InlineData(16, 14, -1074)]
    [InlineData(16, 13, -1074)] // The unread tail rounds the half-unit up.
    [InlineData(16, 12, -1076)]
    public void NextDoubleHighRes_LeadingZeroWords(int zeroWords, int bit, int expectedExponent)
    {
        var rng = new ScriptedSource(zeroWords, 1UL << bit, 0);
        Assert.Equal(Math.ScaleB(1d, expectedExponent), rng.NextDoubleHighRes());
    }

    [Fact]
    public void NextDoubleHighRes_RoundsSubnormalOnce()
    {
        // Two units and a half at 2^-1074. The unread tail breaks the tie upwards.
        var rng = new ScriptedSource(16, 5UL << 13, 0);
        Assert.Equal(3 * double.Epsilon, rng.NextDoubleHighRes());
    }

    [Theory]
    [InlineData(0xffff_ffff_ffff_dfffUL, false)]
    [InlineData(0xffff_ffff_ffff_e000UL, true)]
    public void NextDoubleHighRes_RoundsAcrossTheNormalBoundary(ulong refill, bool roundUp)
    {
        // The midpoint is 2^-1022 minus 2^-1075, i.e. 0x2000 units short
        // of the smallest normal double in the 17th word.
        var rng = new ScriptedSource(15, 3, refill, 42);
        double minNormal = Math.ScaleB(1.0, -1022);
        Assert.Equal(roundUp ? minNormal : Math.BitDecrement(minNormal), rng.NextDoubleHighRes());
        Assert.Equal(42UL, rng.NextULong());
    }

    private sealed class ScriptedSource(int zeroWords, params ulong[] words) : RandomSourceBase
    {
        int _index;

        protected override ulong NextULongInner() => zeroWords-- > 0 ? 0 : words[_index++];
        public override void NextBytes(Span<byte> span) => throw new NotSupportedException();
    }

    [Fact]
    public void NextDoubleHighRes_Min()
    {
        var rng = new ScriptedSource(17, 42);
        Assert.Equal(0.0, rng.NextDoubleHighRes());
        Assert.Equal(42UL, rng.NextULong());
    }

    [Fact]
    public void NextDoubleHighRes_Max()
    {
        var rng = new ConstantRandomSource(ulong.MaxValue);
        double x = rng.NextDoubleHighRes();
        x.Should().Be(1.0);
    }

    [Fact]
    public void NextUnitInterval_Float_MinVal()
    {
        var rng = new ConstantRandomSource(0UL);
        float x = rng.NextUnitInterval<float>();
        x.Should().Be(0f);
    }

    [Fact]
    public void NextUnitInterval_Float_MaxVal()
    {
        var rng = new ConstantRandomSource(ulong.MaxValue);
        float x = rng.NextUnitInterval<float>();
        x.Should().Be(1f - INCR_FLOAT);
    }

    [Fact]
    public void NextUnitInterval_Double_MinVal()
    {
        var rng = new ConstantRandomSource(0UL);
        double x = rng.NextUnitInterval<double>();
        x.Should().Be(0.0);
    }

    [Fact]
    public void NextUnitInterval_Double_MaxVal()
    {
        var rng = new ConstantRandomSource(ulong.MaxValue);
        double x = rng.NextUnitInterval<double>();
        x.Should().Be(1.0 - INCR_DOUBLE);
    }

    [Fact]
    public void NextUnitIntervalNonZero_Float_MinVal()
    {
        var rng = new ConstantRandomSource(0UL);
        float x = rng.NextUnitIntervalNonZero<float>();
        x.Should().Be(INCR_FLOAT);
    }

    [Fact]
    public void NextUnitIntervalNonZero_Float_MaxVal()
    {
        var rng = new ConstantRandomSource(ulong.MaxValue);
        float x = rng.NextUnitIntervalNonZero<float>();
        x.Should().Be(1f);
    }

    [Fact]
    public void NextUnitIntervalNonZero_Double_MinVal()
    {
        var rng = new ConstantRandomSource(0UL);
        double x = rng.NextUnitIntervalNonZero<double>();
        x.Should().Be(INCR_DOUBLE);
    }

    [Fact]
    public void NextUnitIntervalNonZero_Double_MaxVal()
    {
        var rng = new ConstantRandomSource(ulong.MaxValue);
        double x = rng.NextUnitIntervalNonZero<double>();
        x.Should().Be(1.0);
    }
}
