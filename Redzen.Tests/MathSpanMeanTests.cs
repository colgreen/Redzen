using System.Numerics;
using Xunit;

namespace Redzen;

public class MathSpanMeanTests
{
    [Fact]
    public void MeanOfManyHalfValues()
    {
        var values = new Half[65_536];
        Array.Fill(values, Half.One);
        Assert.Equal(Half.One, MathSpan.Mean<Half>(values.AsSpan(0, 4096)));
        Assert.Equal(Half.One, MathSpan.Mean<Half>(values));
    }

    [Fact]
    public void MeanAvoidsIntermediateOverflow()
    {
        CheckMean<Half>();
        CheckMean<float>();
        CheckMean<double>();
        CheckMean<decimal>();
        Assert.Equal(double.MaxValue, MathSpan.Mean<double>(Enumerable.Repeat(double.MaxValue, 5).ToArray()));
    }

    private static void CheckMean<T>()
        where T : struct, IFloatingPoint<T>, IMinMaxValue<T>
    {
        Assert.Equal(T.Zero, MathSpan.Mean<T>([]));
        Assert.Equal(T.MaxValue, MathSpan.Mean<T>([T.MaxValue, T.MaxValue]));
        Assert.Equal(T.MinValue, MathSpan.Mean<T>([T.MinValue, T.MinValue]));
        Assert.Equal(T.Zero, MathSpan.Mean<T>([T.MaxValue, T.MinValue]));
    }

    [Fact]
    public void MeanPreservesSmallContributions()
    {
        Assert.Equal(1d, MathSpan.Mean<double>([1e16, 3, -1e16]));
        Assert.Equal(1f, MathSpan.Mean<float>([float.MaxValue, 3, float.MinValue]));
        Assert.Equal(double.Epsilon, MathSpan.Mean<double>([double.Epsilon, double.Epsilon]));
        Assert.Equal(1m, MathSpan.Mean<decimal>([decimal.MaxValue, 3, decimal.MinValue]));
    }

    [Fact]
    public void MeanRetainsNonFiniteResults()
    {
        Assert.True(double.IsNaN(MathSpan.Mean<double>([0, double.NaN, 1])));
        Assert.Equal(double.PositiveInfinity, MathSpan.Mean<double>([double.PositiveInfinity, 1]));
        Assert.True(float.IsNaN(MathSpan.Mean<float>([float.PositiveInfinity, float.NegativeInfinity])));
    }
}
