using Xunit;

namespace Redzen.Numerics;

public class CompensatedSumTests
{
    [Fact]
    public void SmallContributionsAccumulateAcrossReads()
    {
        CompensatedSum sum = default;
        Assert.Equal(0d, sum.Value);
        Assert.False(sum.IsScaled);

        // At 2^53 the next larger double is two units away.
        const double large = 1L << 53;
        sum.Add(large);
        sum.Add(1);
        Assert.Equal(large, sum.Value);
        sum.Add(1);
        Assert.Equal(large + 2, sum.Value);

        sum.Add(-large);
        Assert.Equal(2d, sum.Value);
        Assert.Equal(0.5, sum.Mean(4));
    }

    [Theory]
    [InlineData(1e16, 3)]
    [InlineData(3, 1e16)]
    public void CancellationRecoversTheSmallerOperandInEitherOrder(double first, double second)
    {
        CompensatedSum sum = default;
        sum.Add(first);
        sum.Add(second);
        sum.Add(-1e16);

        Assert.Equal(3d, sum.Value);
        Assert.Equal(1d, sum.Mean(3));
    }

    [Fact]
    public void SubnormalValuesSurviveWithoutScaling()
    {
        CompensatedSum sum = default;
        sum.Add(double.Epsilon);
        sum.Add(double.Epsilon);

        Assert.Equal(2 * double.Epsilon, sum.Value);
        Assert.Equal(double.Epsilon, sum.Mean(2));
    }

    [Fact]
    public void ScalingPreservesTheExistingCorrection()
    {
        CompensatedSum sum = default;
        sum.Add(double.MaxValue);
        sum.Add(1);
        Assert.False(sum.IsScaled);

        sum.Add(double.MaxValue);
        Assert.True(sum.IsScaled);
        Assert.Equal(double.PositiveInfinity, sum.Value);

        sum.Add(double.MinValue);
        sum.Add(double.MinValue);
        Assert.Equal(1d, sum.Value);
        Assert.Equal(0.2, sum.Mean(5));
    }

    [Fact]
    public void OverflowingAdditionRetainsItsRoundingError()
    {
        // Half the spacing at MaxValue rounds the sum up to infinity.
        double halfSpacing = Math.ScaleB(1d, 970);
        CompensatedSum sum = default;
        sum.Add(double.MaxValue);
        sum.Add(halfSpacing);
        Assert.True(sum.IsScaled);

        sum.Add(double.MinValue);
        Assert.Equal(halfSpacing, sum.Value);
    }

    [Theory]
    [InlineData(double.MaxValue, 2)]
    [InlineData(double.MaxValue, 3)]
    [InlineData(double.MinValue, -3)]
    public void MeanWhenOnlyTheCorrectedTotalOverflows(double large, int eighths)
    {
        // The spacing at either extreme is 2^971. Each addition rounds back
        // to the extreme, but the two corrections together cause overflow.
        double small = Math.ScaleB(eighths, 968);
        CompensatedSum sum = default;
        sum.Add(large);
        sum.Add(small);
        sum.Add(small);
        Assert.False(sum.IsScaled);
        Assert.Equal(Math.CopySign(double.PositiveInfinity, large), sum.Value);

        // Rounding each part separately can move the quotient one step too far.
        Assert.Equal(large / 3, sum.Mean(3));

        // With four terms the correction changes the rounded mean from
        // large / 4 to the adjacent power of two.
        sum.Add(0);
        Assert.Equal(Math.CopySign(Math.ScaleB(1d, 1022), large), sum.Mean(4));

        sum.Add(0);
        Assert.Equal(large / 5, sum.Mean(5));
        Assert.False(sum.IsScaled);
    }

    [Fact]
    public void MeanUsesBothTheAdditionErrorAndTheDivisionRemainder()
    {
        CompensatedSum sum = default;
        sum.Add(1);
        sum.Add(Math.ScaleB(1d, -54));
        sum.Add(0);

        // The total rounds to 1, but its discarded part moves the exact
        // quotient past the midpoint between 1d / 3 and the next double.
        Assert.Equal(1d, sum.Value);
        Assert.Equal(Math.BitIncrement(1d / 3), sum.Mean(3));
    }

    [Fact]
    public void DivideAnExactlyRecoveredSumOnce()
    {
        double[] values = [63, double.MaxValue, double.MinValue, 157, 0, 0, 0];
        CompensatedSum sum = default;
        foreach(double value in values)
            sum.Add(value);

        Assert.Equal(220d, sum.Value);
        Assert.Equal(220d / 7, sum.Mean(values.Length));
    }

    [Theory]
    [InlineData(double.MaxValue)]
    [InlineData(double.MinValue)]
    public void ConstantExtremeRetainsItsMean(double value)
    {
        CompensatedSum sum = default;
        for(int count=1; count <= 5; count++)
        {
            sum.Add(value);
            Assert.Equal(value, sum.Mean(count));
        }
    }

    [Theory]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(double.NaN)]
    public void NonFiniteInputsPropagateWithoutScaling(double value)
    {
        CompensatedSum sum = default;
        sum.Add(1e16);
        sum.Add(1);
        sum.Add(value);
        sum.Add(2);
        Assert.False(sum.IsScaled);
        Assert.Equal(value, sum.Value);
        Assert.Equal(value, sum.Mean(4));

        sum.Add(-value);
        Assert.True(double.IsNaN(sum.Value));
        Assert.True(double.IsNaN(sum.Mean(5)));
    }
}
