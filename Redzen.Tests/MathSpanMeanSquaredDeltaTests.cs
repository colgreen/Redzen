using Xunit;

namespace Redzen;

public class MathSpanMeanSquaredDeltaTests
{
    [Fact]
    public void EmptySpansHaveZeroMeanSquaredDifference()
    {
        Assert.Equal(Half.Zero, MathSpan.MeanSquaredDelta<Half>([], []));
        Assert.Equal(0f, MathSpan.MeanSquaredDelta<float>([], []));
        Assert.Equal(0d, MathSpan.MeanSquaredDelta<double>([], []));
        Assert.Equal(0m, MathSpan.MeanSquaredDelta<decimal>([], []));
        Assert.Equal(0, MathSpan.MeanSquaredDelta<int>([], []));
        Assert.Equal(0u, MathSpan.MeanSquaredDelta<uint>([], []));
    }

    [Fact]
    public void LargeHalfPopulation()
    {
        Half[] a = new Half[65_536];
        Array.Fill(a, Half.One);
        Assert.Equal(Half.One, MathSpan.MeanSquaredDelta<Half>(a, new Half[a.Length]));
    }

    [Fact]
    public void SinglePrecisionSquaresCanExceedTheResultType()
    {
        float x = MathF.ScaleB(1, 64);
        Assert.Equal(MathF.ScaleB(1, 127), MathSpan.MeanSquaredDelta<float>([x, 0], [0, 0]));
        Assert.Equal(4, MathSpan.MeanSquaredDelta<float>([1, 3], [3, 1]));
    }

    [Fact]
    public void DoublePrecisionSquaresAndSumsCanExceedTheResultType()
    {
        double x = Math.ScaleB(1, 512);
        Assert.Equal(Math.ScaleB(1, 1023), MathSpan.MeanSquaredDelta<double>([x, 0], [0, 0]));
        double y = Math.ScaleB(1, 511);
        var a = Enumerable.Repeat(y, 16).ToArray();
        Assert.Equal(Math.ScaleB(1, 1022), MathSpan.MeanSquaredDelta<double>(a, new double[a.Length]));
        Assert.True(double.IsPositiveInfinity(MathSpan.MeanSquaredDelta<double>([x], [0])));
        Assert.True(double.IsNaN(MathSpan.MeanSquaredDelta<double>([x, double.NaN], [0, 0])));
    }

    [Fact]
    public void DecimalSquaresAndSumsCanExceedTheResultType()
    {
        const decimal x = 300_000_000_000_000m;
        Assert.Equal(45_000_000_000_000_000_000_000_000_000m, MathSpan.MeanSquaredDelta<decimal>([x, 0], [0, 0]));
        const decimal y = 200_000_000_000_000m;
        Assert.Equal(y * y, MathSpan.MeanSquaredDelta<decimal>([y, y], [0, 0]));
        Assert.Throws<OverflowException>(() => MathSpan.MeanSquaredDelta<decimal>([x], [0]));
    }

    [Fact]
    public void RejectMismatchedLengths()
    {
        Assert.Throws<ArgumentException>(() => MathSpan.MeanSquaredDelta<Half>([], [Half.One]));
        Assert.Throws<ArgumentException>(() => MathSpan.MeanSquaredDelta<float>([1], []));
        Assert.Throws<ArgumentException>(() => MathSpan.MeanSquaredDelta<double>([1], [1, 2]));
        Assert.Throws<ArgumentException>(() => MathSpan.MeanSquaredDelta<decimal>([1], [1, 2]));
    }
}
