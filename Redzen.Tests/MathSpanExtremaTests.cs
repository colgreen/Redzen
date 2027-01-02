using System.Numerics;
using System.Runtime.InteropServices;
using Xunit;

namespace Redzen;

public class MathSpanExtremaTests
{
    [Fact]
    public void EmptySpansHaveNoExtrema()
    {
        Assert.Throws<ArgumentException>(() => MathSpan.Min<double>([]));
        Assert.Throws<ArgumentException>(() => MathSpan.Max<double>([]));
        Assert.Throws<ArgumentException>(() => MathSpan.MinMax<double>([], out _, out _));
    }

    [Fact]
    public void PropagateNaNAtEveryPosition()
    {
        CheckNaNs<Half>();
        CheckNaNs<float>();
        CheckNaNs<double>();
        CheckNaNs<NFloat>();
    }

    private static void CheckNaNs<T>()
        where T : struct, IFloatingPointIeee754<T>
    {
        int length = (VectorWidth<T>() * 3) + 1;
        for(int n=1; n <= length; n++)
        {
            var values = new T[n];
            Array.Fill(values, T.One);
            for(int i=0; i < n; i++)
            {
                values[i] = T.NaN;
                AssertExtrema(values, T.NaN, T.NaN);
                values[i] = T.One;
            }
        }
    }

    [Fact]
    public void NaNInLaterVectorTakesPrecedenceOverEarlierExtreme()
    {
        double[] values = [0, -42, 2, 3, 4, double.NaN, 6, 7];
        AssertExtrema(values, double.NaN, double.NaN);
    }

    [Fact]
    public void InfinitiesRemainOrdered()
    {
        CheckInfinities<Half>();
        CheckInfinities<float>();
        CheckInfinities<double>();
        CheckInfinities<NFloat>();
    }

    private static void CheckInfinities<T>()
        where T : struct, IFloatingPointIeee754<T>
    {
        AssertExtrema([T.PositiveInfinity], T.PositiveInfinity, T.PositiveInfinity);
        AssertExtrema([T.NegativeInfinity], T.NegativeInfinity, T.NegativeInfinity);

        var values = new T[(VectorWidth<T>() * 3) + 1];
        values[1] = T.PositiveInfinity;
        AssertExtrema(values, T.Zero, T.PositiveInfinity);
        values[^1] = T.NegativeInfinity;
        AssertExtrema(values, T.NegativeInfinity, T.PositiveInfinity);
        values[1] = T.Zero;
        AssertExtrema(values, T.NegativeInfinity, T.Zero);

        // Finding both infinities still leaves a possible NaN in the tail.
        values[0] = T.NegativeInfinity;
        values[1] = T.PositiveInfinity;
        values[^1] = T.NaN;
        AssertExtrema(values, T.NaN, T.NaN);
    }

    [Fact]
    public void BothSignsOfZeroCompareEqual()
    {
        CheckZeroTies<Half>();
        CheckZeroTies<float>();
        CheckZeroTies<double>();
        CheckZeroTies<NFloat>();
    }

    private static void CheckZeroTies<T>()
        where T : struct, IFloatingPointIeee754<T>
    {
        int width = VectorWidth<T>();
        var values = new T[width * 2];
        Array.Fill(values, T.NegativeZero, width, width);
        AssertExtrema(values, T.Zero, T.Zero);
        Array.Reverse(values);
        AssertExtrema(values, T.Zero, T.Zero);
    }

    private static void AssertExtrema<T>(ReadOnlySpan<T> values, T expectedMin, T expectedMax)
        where T : struct, INumber<T>
    {
        Assert.Equal(expectedMin, MathSpan.Min(values));
        Assert.Equal(expectedMax, MathSpan.Max(values));
        MathSpan.MinMax(values, out T min, out T max);
        Assert.Equal(expectedMin, min);
        Assert.Equal(expectedMax, max);
    }

    private static int VectorWidth<T>() where T : struct
        => Vector<T>.IsSupported ? Vector<T>.Count : 1;
}
