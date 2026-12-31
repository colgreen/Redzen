using System.Numerics;
using Xunit;

namespace Redzen;

public class MathSpanMeanTests
{
    [Fact]
    public void PreserveCorrectionsAcrossVectorLanesAndTails()
    {
        CheckLanes<float>();
        CheckLanes<double>();
    }

    private static void CheckLanes<T>()
        where T : struct, IFloatingPointIeee754<T>, IMinMaxValue<T>
    {
        int width = Vector<T>.Count;
        int length = width * 16;
        T[] values = new T[length + width];
        for(int i=0; i < width; i++)
        {
            // A small value between cancelling large terms, all in the same lane.
            values[i] = T.MaxValue;
            values[i + width] = T.CreateChecked(length + i);
            values[i + (2 * width)] = T.MinValue;
            Assert.Equal(T.One, MathSpan.Mean<T>(values.AsSpan(0, length + i)));
            Array.Clear(values);

            // Now keep the small value in a different lane from the large terms.
            values[i] = T.MaxValue;
            values[i + 1] = T.CreateChecked(length + i);
            values[i + width] = T.MinValue;
            Assert.Equal(T.One, MathSpan.Mean<T>(values.AsSpan(0, length + i)));
            Array.Clear(values);
        }

        Array.Fill(values, T.MaxValue);
        Assert.Equal(T.MaxValue, MathSpan.Mean<T>(values));
        Array.Fill(values, T.Epsilon);
        Assert.Equal(T.Epsilon, MathSpan.Mean<T>(values));
        values[width + 1] = T.PositiveInfinity;
        Assert.Equal(T.PositiveInfinity, MathSpan.Mean<T>(values));
        values[width + 2] = T.NegativeInfinity;
        Assert.True(T.IsNaN(MathSpan.Mean<T>(values)));
        values[width + 2] = T.NaN;
        Assert.True(T.IsNaN(MathSpan.Mean<T>(values)));
    }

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
        Assert.Equal(220d / 7, MathSpan.Mean<double>([63, double.MaxValue, double.MinValue, 157, 0, 0, 0]));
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
