using System.Numerics;
using System.Runtime.InteropServices;
using Xunit;

namespace Redzen;

public class MathSpanNonFiniteTests
{
    [Fact]
    public void SumsAndMeansPropagateNonFiniteValues()
    {
        CheckSums<Half>();
        CheckSums<float>();
        CheckSums<double>();
        CheckSums<NFloat>();
    }

    private static void CheckSums<T>()
        where T : struct, IBinaryFloatingPointIeee754<T>
    {
        AssertSumsAndMeans([], T.Zero);

        // Compensated summation starts vectorising at four vectors.
        var values = new T[TestLength<T>(vectorCount: 4)];
        Array.Fill(values, T.One);
        foreach(T x in new[] { T.NaN, T.PositiveInfinity, T.NegativeInfinity })
        {
            for(int i=0; i < values.Length; i++)
            {
                values[i] = x;
                AssertSumsAndMeans(values, x);
                Assert.Equal(T.IsNaN(x) ? T.NaN : T.PositiveInfinity, MathSpan.SumOfSquares<T>(values));
                values[i] = T.One;
            }
        }

        foreach(T infinity in new[] { T.PositiveInfinity, T.NegativeInfinity })
        {
            values[0] = values[^1] = infinity;
            AssertSumsAndMeans(values, infinity);

            values[^1] = -infinity;
            AssertSumsAndMeans(values, T.NaN);
            Assert.Equal(T.PositiveInfinity, MathSpan.SumOfSquares<T>(values));

            values[^1] = T.NaN;
            AssertSumsAndMeans(values, T.NaN);
            Assert.True(T.IsNaN(MathSpan.SumOfSquares<T>(values)));
        }

        static void AssertSumsAndMeans(ReadOnlySpan<T> input, T expected)
        {
            Assert.Equal(expected, MathSpan.Sum(input));
            Assert.Equal(expected, MathSpan.SumCompensated(input));
            Assert.Equal(expected, MathSpan.Mean(input));
            Assert.Equal(expected, MathSpan.MeanCompensated(input));
        }
    }

    [Fact]
    public void CompensationPreservesInfinityAfterIntermediateOverflow()
    {
        CheckOverflow<Half>();
        CheckOverflow<float>();
        CheckOverflow<double>();
        CheckOverflow<NFloat>();
    }

    private static void CheckOverflow<T>()
        where T : struct, IBinaryFloatingPointIeee754<T>, IMinMaxValue<T>
    {
        Check(T.MaxValue, T.NegativeInfinity);
        Check(T.MinValue, T.PositiveInfinity);

        static void Check(T finite, T infinity)
        {
            ReadOnlySpan<T> values = [finite, finite, infinity];
            Assert.True(T.IsNaN(MathSpan.Sum(values)));
            Assert.True(T.IsNaN(MathSpan.Mean(values)));
            Assert.Equal(infinity, MathSpan.SumCompensated(values));
            Assert.Equal(infinity, MathSpan.MeanCompensated(values));
        }
    }

    [Fact]
    public void CompensatedMeanKeepsTheLengthFiniteForLongHalfSpans()
    {
        var values = new Half[65_536];
        values[0] = Half.PositiveInfinity;
        Assert.True(Half.IsNaN(MathSpan.Mean<Half>(values)));
        Assert.Equal(Half.PositiveInfinity, MathSpan.MeanCompensated<Half>(values));
    }

    [Fact]
    public void SquaredDifferencesDistinguishEqualAndOppositeInfinities()
    {
        CheckSquaredDeltas<Half>();
        CheckSquaredDeltas<float>();
        CheckSquaredDeltas<double>();
        CheckSquaredDeltas<NFloat>();
    }

    private static void CheckSquaredDeltas<T>()
        where T : struct, IFloatingPointIeee754<T>
    {
        var a = new T[TestLength<T>()];
        var b = new T[a.Length];
        CheckPair(T.NaN, T.One, T.NaN);
        CheckPair(T.PositiveInfinity, T.One, T.PositiveInfinity);
        CheckPair(T.NegativeInfinity, T.One, T.PositiveInfinity);
        CheckPair(T.PositiveInfinity, T.NegativeInfinity, T.PositiveInfinity);
        CheckPair(T.PositiveInfinity, T.PositiveInfinity, T.NaN);
        CheckPair(T.NegativeInfinity, T.NegativeInfinity, T.NaN);

        a[0] = T.PositiveInfinity;
        b[^1] = T.NaN;
        AssertSumAndMean(a, b, T.NaN);

        void CheckPair(T x, T y, T expected)
        {
            for(int i=0; i < a.Length; i++)
            {
                a[i] = x;
                b[i] = y;
                AssertSumAndMean(a, b, expected);
                AssertSumAndMean(b, a, expected);
                a[i] = b[i] = T.Zero;
            }
        }

        static void AssertSumAndMean(ReadOnlySpan<T> left, ReadOnlySpan<T> right, T expected)
        {
            Assert.Equal(expected, MathSpan.SumSquaredDelta(left, right));
            Assert.Equal(expected, MathSpan.MeanSquaredDelta(left, right));
        }
    }

    [Fact]
    public void MultiplyMatchesScalarMultiplicationForEachElement()
    {
        CheckMultiply<Half>();
        CheckMultiply<float>();
        CheckMultiply<double>();
        CheckMultiply<NFloat>();
    }

    private static void CheckMultiply<T>()
        where T : struct, IFloatingPointIeee754<T>
    {
        T[] pattern = [T.NaN, T.NegativeInfinity, -T.One, T.Zero, T.One, T.PositiveInfinity];
        int length = TestLength<T>() + pattern.Length;
        foreach(T factor in pattern)
        {
            var values = Enumerable.Range(0, length).Select(i => pattern[i % pattern.Length]).ToArray();
            var expected = Array.ConvertAll(values, x => x * factor);
            MathSpan.Multiply(values, factor);
            Assert.Equal(expected, values);
        }
    }

    // Exercise complete vectors and a scalar tail where supported.
    private static int TestLength<T>(int vectorCount = 2) where T : struct
        => Vector<T>.IsSupported ? (vectorCount * Vector<T>.Count) + 1 : 3;
}
