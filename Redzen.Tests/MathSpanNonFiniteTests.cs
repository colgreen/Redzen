using System.Numerics;
using Xunit;

namespace Redzen;

public class MathSpanNonFiniteTests
{
    [Fact]
    public void SumMeanAndSumOfSquaresPropagateNonFiniteValues()
    {
        CheckSums<Half>();
        CheckSums<float>();
        CheckSums<double>();
    }

    private static void CheckSums<T>()
        where T : struct, IFloatingPointIeee754<T>
    {
        var values = new T[TestLength<T>()];
        Array.Fill(values, T.One);
        foreach(T x in new[] { T.NaN, T.PositiveInfinity, T.NegativeInfinity })
        {
            for(int i=0; i < values.Length; i++)
            {
                values[i] = x;
                Assert.Equal(x, MathSpan.Sum<T>(values));
                Assert.Equal(x, MathSpan.Mean<T>(values));
                Assert.Equal(T.IsNaN(x) ? T.NaN : T.PositiveInfinity, MathSpan.SumOfSquares<T>(values));
                values[i] = T.One;
            }
        }

        values[0] = T.PositiveInfinity;
        values[^1] = T.NegativeInfinity;
        Assert.True(T.IsNaN(MathSpan.Sum<T>(values)));
        Assert.True(T.IsNaN(MathSpan.Mean<T>(values)));
        Assert.Equal(T.PositiveInfinity, MathSpan.SumOfSquares<T>(values));

        values[^1] = T.NaN;
        Assert.True(T.IsNaN(MathSpan.Sum<T>(values)));
        Assert.True(T.IsNaN(MathSpan.Mean<T>(values)));
        Assert.True(T.IsNaN(MathSpan.SumOfSquares<T>(values)));
    }

    [Fact]
    public void HalfMeanIsNaNWhenBothSumAndLengthAreInfinite()
    {
        var values = new Half[65_536];
        values[0] = Half.PositiveInfinity;
        Assert.True(Half.IsNaN(MathSpan.Mean<Half>(values)));
    }

    [Fact]
    public void SumSquaredDeltaDistinguishesEqualAndOppositeInfinities()
    {
        CheckSquaredDeltas<Half>();
        CheckSquaredDeltas<float>();
        CheckSquaredDeltas<double>();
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
        Assert.True(T.IsNaN(MathSpan.SumSquaredDelta<T>(a, b)));

        void CheckPair(T x, T y, T expected)
        {
            for(int i=0; i < a.Length; i++)
            {
                a[i] = x;
                b[i] = y;
                Assert.Equal(expected, MathSpan.SumSquaredDelta<T>(a, b));
                Assert.Equal(expected, MathSpan.SumSquaredDelta<T>(b, a));
                a[i] = b[i] = T.Zero;
            }
        }
    }

    [Fact]
    public void MultiplyMatchesScalarMultiplicationForEachElement()
    {
        CheckMultiply<Half>();
        CheckMultiply<float>();
        CheckMultiply<double>();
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

    // Exercise the first vector, another vector and the scalar tail where supported.
    private static int TestLength<T>() where T : struct
        => Vector<T>.IsSupported ? (2 * Vector<T>.Count) + 1 : 3;
}
