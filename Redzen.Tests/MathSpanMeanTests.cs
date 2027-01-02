using System.Numerics;
using System.Runtime.InteropServices;
using Xunit;

namespace Redzen;

public class MathSpanMeanTests
{
    [Fact]
    public void CompensationIsOptIn()
    {
        double[] values = [1e16, 3, -1e16];
        Assert.Equal(4d, MathSpan.Sum<double>(values));
        Assert.Equal(4d / 3, MathSpan.Mean<double>(values));
        Assert.Equal(3d, MathSpan.SumCompensated<double>(values));
        Assert.Equal(1d, MathSpan.MeanCompensated<double>(values));

        float[] singles = [float.MaxValue, 3, float.MinValue];
        Assert.Equal(0f, MathSpan.Sum<float>(singles));
        Assert.Equal(0f, MathSpan.Mean<float>(singles));
        Assert.Equal(3f, MathSpan.SumCompensated<float>(singles));
        Assert.Equal(1f, MathSpan.MeanCompensated<float>(singles));
    }

    [Fact]
    public void NFloatCompensationPreservesSmallContributionsAtBothPrecisions()
    {
        // At 2^24, adding one rounds back to 2^24 in single precision.
        NFloat large = 1 << 24;
        NFloat[] values = [large, 1, -large];
        NFloat ordinarySum = Environment.Is64BitProcess ? 1 : 0;

        Assert.Equal(ordinarySum, MathSpan.Sum<NFloat>(values));
        Assert.Equal(ordinarySum / 3, MathSpan.Mean<NFloat>(values));
        Assert.Equal((NFloat)1, MathSpan.SumCompensated<NFloat>(values));
        Assert.Equal(new NFloat(1d / 3), MathSpan.MeanCompensated<NFloat>(values));
    }

    [Fact]
    public void OrdinaryMeanDividesTheSumInTheElementType()
    {
        CheckOrdinaryMean<float>();
        CheckOrdinaryMean<double>();
    }

    private static void CheckOrdinaryMean<T>()
        where T : struct, IBinaryFloatingPointIeee754<T>, IMinMaxValue<T>
    {
        // Cover both vector cutoffs and all tail lengths on an offset span.
        int width = Vector<T>.Count;
        var values = new T[(width * 5) + 1];
        Array.Fill(values, T.One);
        values[1] = T.MaxValue;
        values[3] = T.MinValue;
        for(int n=3; n < values.Length; n++)
        {
            var span = values.AsSpan(1, n);
            Assert.Equal(MathSpan.Sum<T>(span) / T.CreateChecked(n), MathSpan.Mean<T>(span));
            Assert.Equal(T.CreateChecked(n - 2), MathSpan.SumCompensated<T>(span));
            Assert.Equal(T.CreateChecked((double)(n - 2) / n), MathSpan.MeanCompensated<T>(span));
        }
    }

    [Fact]
    public void WidenedFloatHalvesKeepSeparateCorrections()
    {
        int width = Vector<float>.Count;
        int half = width / 2;
        var values = new float[4 * width];

        // The first lane of the lower half needs a correction of 1. Sharing it
        // with the upper half would round that 1 away when added to 2^60.
        values[0] = MathF.ScaleB(1, 120);
        values[half] = MathF.ScaleB(1, 60);
        values[width] = 1;
        values[width + half] = -values[half];
        values[2 * width] = -values[0];

        // Cancel the largest terms immediately in scalar order too.
        values[1] = -values[0];
        values[(2 * width) + 1] = values[0];

        Assert.Equal(1f, MathSpan.SumCompensated<float>(values));
        Assert.Equal(1f / values.Length, MathSpan.MeanCompensated<float>(values));
    }

    [Fact]
    public void OverflowInOneLaneRetriesTheWholeSpanOnce()
    {
        int width = Vector<double>.Count;
        var values = new double[(4 * width) + 1];

        // The second lane overflows before cancellation. The scalar retry
        // must count both the first lane and the tail exactly once.
        values[0] = 2;
        values[1] = values[width + 1] = double.MaxValue;
        values[(2 * width) + 1] = values[(3 * width) + 1] = double.MinValue;
        values[^1] = 1;

        Assert.Equal(3d, MathSpan.SumCompensated<double>(values));
        Assert.Equal(3d / values.Length, MathSpan.MeanCompensated<double>(values));
    }

    [Fact]
    public void PreserveCorrectionsAcrossVectorLanesAndTails()
    {
        CheckLanes<float>();
        CheckLanes<double>();
    }

    private static void CheckLanes<T>()
        where T : struct, IBinaryFloatingPointIeee754<T>, IMinMaxValue<T>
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
            Assert.Equal(T.CreateChecked(length + i), MathSpan.SumCompensated<T>(values.AsSpan(0, length + i)));
            Assert.Equal(T.One, MathSpan.MeanCompensated<T>(values.AsSpan(0, length + i)));
            Array.Clear(values);

            // Now keep the small value in a different lane from the large terms.
            values[i] = T.MaxValue;
            values[i + 1] = T.CreateChecked(length + i);
            values[i + width] = T.MinValue;
            Assert.Equal(T.CreateChecked(length + i), MathSpan.SumCompensated<T>(values.AsSpan(0, length + i)));
            Assert.Equal(T.One, MathSpan.MeanCompensated<T>(values.AsSpan(0, length + i)));
            Array.Clear(values);
        }

        Array.Fill(values, T.MaxValue);
        Assert.Equal(T.PositiveInfinity, MathSpan.SumCompensated<T>(values));
        Assert.Equal(T.MaxValue, MathSpan.MeanCompensated<T>(values));
        Array.Fill(values, T.Epsilon);
        Assert.Equal(T.Epsilon, MathSpan.MeanCompensated<T>(values));
        values[width + 1] = T.PositiveInfinity;
        Assert.Equal(T.PositiveInfinity, MathSpan.SumCompensated<T>(values));
        Assert.Equal(T.PositiveInfinity, MathSpan.MeanCompensated<T>(values));
        values[width + 2] = T.NegativeInfinity;
        Assert.True(T.IsNaN(MathSpan.SumCompensated<T>(values)));
        Assert.True(T.IsNaN(MathSpan.MeanCompensated<T>(values)));
        values[width + 2] = T.NaN;
        Assert.True(T.IsNaN(MathSpan.SumCompensated<T>(values)));
        Assert.True(T.IsNaN(MathSpan.MeanCompensated<T>(values)));
    }

    [Fact]
    public void MeanOfManyHalfValues()
    {
        var values = new Half[65_536];
        Array.Fill(values, Half.One);
        var slice = values.AsSpan(0, 4096);
        Assert.Equal((Half)2048, MathSpan.Sum<Half>(slice));
        Assert.Equal((Half)0.5, MathSpan.Mean<Half>(slice));
        Assert.Equal((Half)4096, MathSpan.SumCompensated<Half>(slice));
        Assert.Equal(Half.One, MathSpan.MeanCompensated<Half>(slice));

        // Both the count and the exact sum exceed the range of Half.
        Assert.Equal(Half.Zero, MathSpan.Mean<Half>(values));
        Assert.Equal(Half.PositiveInfinity, MathSpan.SumCompensated<Half>(values));
        Assert.Equal(Half.One, MathSpan.MeanCompensated<Half>(values));
    }

    [Fact]
    public void CompensatedMeanAvoidsIntermediateOverflow()
    {
        CheckMean<Half>();
        CheckMean<float>();
        CheckMean<double>();
        CheckMean<NFloat>();
        Assert.Equal(double.MaxValue, MathSpan.MeanCompensated<double>(Enumerable.Repeat(double.MaxValue, 5).ToArray()));
    }

    private static void CheckMean<T>()
        where T : struct, IBinaryFloatingPointIeee754<T>, IMinMaxValue<T>
    {
        Assert.Equal(T.Zero, MathSpan.Mean<T>([]));
        Assert.Equal(T.Zero, MathSpan.SumCompensated<T>([]));
        Assert.Equal(T.Zero, MathSpan.MeanCompensated<T>([]));
        Assert.Equal(T.PositiveInfinity, MathSpan.Mean<T>([T.MaxValue, T.MaxValue]));
        Assert.Equal(T.PositiveInfinity, MathSpan.SumCompensated<T>([T.MaxValue, T.MaxValue]));
        Assert.Equal(T.MaxValue, MathSpan.MeanCompensated<T>([T.MaxValue, T.MaxValue]));
        Assert.Equal(T.MinValue, MathSpan.MeanCompensated<T>([T.MinValue, T.MinValue]));
        Assert.Equal(T.Zero, MathSpan.Mean<T>([T.MaxValue, T.MinValue]));
        Assert.Equal(T.Zero, MathSpan.MeanCompensated<T>([T.MaxValue, T.MinValue]));
        Assert.Equal(T.MaxValue, MathSpan.SumCompensated<T>([T.MaxValue, T.MaxValue, T.MinValue]));
    }

    [Fact]
    public void CompensatedMeanDividesTheRecoveredSumOnce()
    {
        double[] values = [63, double.MaxValue, double.MinValue, 157, 0, 0, 0];
        Assert.Equal(220d, MathSpan.SumCompensated<double>(values));
        Assert.Equal(220d / 7, MathSpan.MeanCompensated<double>(values));
        Assert.Equal(double.Epsilon, MathSpan.MeanCompensated<double>([double.Epsilon, double.Epsilon]));
    }

    [Fact]
    public void DecimalMeanAvoidsIntermediateOverflow()
    {
        Assert.Equal(0m, MathSpan.Mean<decimal>([]));
        Assert.Equal(decimal.MaxValue, MathSpan.Mean<decimal>([decimal.MaxValue, decimal.MaxValue]));
        Assert.Equal(decimal.MinValue, MathSpan.Mean<decimal>([decimal.MinValue, decimal.MinValue]));
        Assert.Equal(0m, MathSpan.Mean<decimal>([decimal.MaxValue, decimal.MinValue]));
        Assert.Equal(1m, MathSpan.Mean<decimal>([decimal.MaxValue, 3, decimal.MinValue]));
    }

    [Fact]
    public void MeanRetainsNonFiniteResults()
    {
        Assert.True(double.IsNaN(MathSpan.Mean<double>([0, double.NaN, 1])));
        Assert.Equal(double.PositiveInfinity, MathSpan.Mean<double>([double.PositiveInfinity, 1]));
        Assert.True(float.IsNaN(MathSpan.Mean<float>([float.PositiveInfinity, float.NegativeInfinity])));
        Assert.True(double.IsNaN(MathSpan.MeanCompensated<double>([0, double.NaN, 1])));
        Assert.Equal(double.PositiveInfinity, MathSpan.MeanCompensated<double>([double.PositiveInfinity, 1]));
        Assert.True(float.IsNaN(MathSpan.MeanCompensated<float>([float.PositiveInfinity, float.NegativeInfinity])));
    }
}
