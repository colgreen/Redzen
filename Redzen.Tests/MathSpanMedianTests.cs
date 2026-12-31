using System.Numerics;
using Xunit;

namespace Redzen;

public class MathSpanMedianTests
{
    [Fact]
    public void FloatingPointMediansAvoidOverflowAndUnderflow()
    {
        CheckFloatingPoint<Half>();
        CheckFloatingPoint<float>();
        CheckFloatingPoint<double>();
    }

    private static void CheckFloatingPoint<T>()
        where T : struct, IBinaryFloatingPointIeee754<T>, IMinMaxValue<T>
    {
        T half = T.CreateChecked(0.5);
        Assert.Equal(T.MaxValue, MathSpan.MedianOfSorted<T>([T.MaxValue, T.MaxValue]));
        Assert.Equal(T.MinValue, MathSpan.MedianOfSorted<T>([T.MinValue, T.MinValue]));
        T smaller = T.MaxValue * half;
        Assert.Equal(smaller + (smaller * half), MathSpan.MedianOfSorted<T>([smaller, T.MaxValue]));
        Assert.Equal(T.Zero, MathSpan.MedianOfSorted<T>([T.MaxValue, T.MinValue]));
        Assert.Equal(T.Epsilon, MathSpan.MedianOfSorted<T>([T.Epsilon, T.Epsilon]));
        Assert.Equal(T.PositiveInfinity, MathSpan.MedianOfSorted<T>([T.MaxValue, T.PositiveInfinity]));
        Assert.True(T.IsNaN(MathSpan.MedianOfSorted<T>([T.NegativeInfinity, T.PositiveInfinity])));
    }

    [Fact]
    public void DecimalMediansAvoidIntermediateOverflow()
    {
        decimal max = decimal.MaxValue;
        Assert.Equal(max, MathSpan.MedianOfSorted<decimal>([max, max]));
        Assert.Equal(-max, MathSpan.MedianOfSorted<decimal>([-max, -max]));
        Assert.Equal(max - 1, MathSpan.MedianOfSorted<decimal>([max, max - 2]));
        Assert.Equal(0, MathSpan.MedianOfSorted<decimal>([-max, max]));
        Assert.Equal(0.0000000000000000000000000002m, MathSpan.MedianOfSorted<decimal>(
            [0.0000000000000000000000000001m, 0.0000000000000000000000000002m]));
    }

    [Fact]
    public void IntegerMediansAvoidIntermediateOverflow()
    {
        Assert.Equal(int.MaxValue, MathSpan.MedianOfSortedIntegers<int>([int.MaxValue, int.MaxValue]));
        Assert.Equal(int.MinValue, MathSpan.MedianOfSortedIntegers<int>([int.MinValue, int.MinValue]));
        Assert.Equal(210, MathSpan.MedianOfSortedIntegers<byte>([200, 220]));
        Assert.Equal(-127.5, MathSpan.MedianOfSortedIntegers<sbyte>([-127, -128]));
        Assert.Equal(0.5, MathSpan.MedianOfSortedIntegers<uint>([1, 0]));
        Assert.Equal((double)ulong.MaxValue, MathSpan.MedianOfSortedIntegers<ulong>([ulong.MaxValue, ulong.MaxValue]));
        Assert.Equal((double)UInt128.MaxValue, MathSpan.MedianOfSortedIntegers<UInt128>([UInt128.MaxValue, UInt128.MaxValue]));
    }

    [Fact]
    public void LargeOddSumsRoundOnlyOnce()
    {
        const long x = 1L << 53;
        Assert.Equal(x + 2, MathSpan.MedianOfSortedIntegers<long>([x, x + 3]));
        Assert.Equal(-x - 2, MathSpan.MedianOfSortedIntegers<Int128>([-x - 3, -x]));
        BigInteger large = BigInteger.One << 1023;
        Assert.Equal(Math.ScaleB(1, 1023), MathSpan.MedianOfSortedIntegers<BigInteger>([large, large]));
    }

    [Fact]
    public void IntegerMediansPreserveCancellation()
    {
        Assert.Equal(-0.5, MathSpan.MedianOfSortedIntegers<long>([long.MinValue, long.MaxValue]));
        Assert.Equal(-0.5, MathSpan.MedianOfSortedIntegers<Int128>([Int128.MaxValue, Int128.MinValue]));
        Assert.Equal(1, MathSpan.MedianOfSortedIntegers<long>([long.MinValue + 3, long.MaxValue]));
        BigInteger large = BigInteger.One << 1024;
        Assert.Equal(1.5, MathSpan.MedianOfSortedIntegers<BigInteger>([-large, large + 3]));
    }
}
