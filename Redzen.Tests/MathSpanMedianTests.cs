using System.Numerics;
using System.Runtime.InteropServices;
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
        CheckFloatingPoint<NFloat>();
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
    }

    [Fact]
    public void FloatingPointMediansUseOnlyTheMiddleValues()
    {
        CheckMiddleValues<Half>();
        CheckMiddleValues<float>();
        CheckMiddleValues<double>();
        CheckMiddleValues<NFloat>();
    }

    private static void CheckMiddleValues<T>()
        where T : struct, IBinaryFloatingPointIeee754<T>, IMinMaxValue<T>
    {
        Assert.Throws<ArgumentException>(() => MathSpan.MedianOfSorted<T>([]));
        Assert.True(T.IsNaN(MathSpan.MedianOfSorted<T>([T.NaN])));

        T three = T.CreateChecked(3);
        CheckBothOrders([T.NaN, T.One, three], T.One);
        CheckBothOrders([T.NaN, T.One, three, T.PositiveInfinity], T.CreateChecked(2));
        CheckBothOrders([T.NaN, T.NaN, three], T.NaN);
        CheckBothOrders([T.NaN, T.One], T.NaN);
        CheckBothOrders([T.NaN, T.PositiveInfinity], T.NaN);

        CheckBothOrders([T.NegativeInfinity, T.One, T.PositiveInfinity], T.One);
        CheckBothOrders([T.One, T.PositiveInfinity, T.PositiveInfinity], T.PositiveInfinity);
        CheckBothOrders([T.MaxValue, T.PositiveInfinity], T.PositiveInfinity);
        CheckBothOrders([T.NegativeInfinity, T.MinValue], T.NegativeInfinity);
        CheckBothOrders([T.PositiveInfinity, T.PositiveInfinity], T.PositiveInfinity);
        CheckBothOrders([T.NegativeInfinity, T.NegativeInfinity], T.NegativeInfinity);
        CheckBothOrders([T.NegativeInfinity, T.PositiveInfinity], T.NaN);

        static void CheckBothOrders(T[] values, T expected)
        {
            Assert.Equal(expected, MathSpan.MedianOfSorted<T>(values));
            Array.Reverse(values);
            Assert.Equal(expected, MathSpan.MedianOfSorted<T>(values));
        }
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
    public void IntegerSumsOutsideInt64RangeRoundOnlyOnce()
    {
        // At 2^62 adjacent doubles are 1024 apart. The mean is 512.5 above x.
        const long x = 1L << 62;
        double next = Math.BitIncrement(x);
        Assert.Equal(next, MathSpan.MedianOfSortedIntegers<long>([x, x + 1025]));
        Assert.Equal(-next, MathSpan.MedianOfSortedIntegers<long>([-x - 1025, -x]));
        Assert.Equal(next, MathSpan.MedianOfSortedIntegers<ulong>([0, (1UL << 63) + 1025]));
    }

    [Fact]
    public void SingleAndRepeatedMiddleIntegersRoundTheSameWay()
    {
        const ulong x = (1UL << 63) + 1025;
        double expected = Math.BitIncrement(Math.ScaleB(1, 63));
        Check(x, expected);
        Check((Int128)x, expected);
        Check(-(Int128)x, -expected);
        Check((UInt128)x, expected);
        Check((BigInteger)x, expected);
        Check(-(BigInteger)x, -expected);
        Check(long.MinValue, -Math.ScaleB(1, 63));
        Check((1L << 53) + 3, (1L << 53) + 4);
        Check((BigInteger.One << 53) + 3, (1L << 53) + 4);
        if(Environment.Is64BitProcess)
            Check(nuint.CreateChecked(x), expected);

        static void Check<T>(T value, double expected)
            where T : struct, IBinaryInteger<T>
        {
            Assert.Equal(expected, MathSpan.MedianOfSortedIntegers<T>([value]));
            Assert.Equal(expected, MathSpan.MedianOfSortedIntegers<T>([T.Zero, value, value]));
            Assert.Equal(expected, MathSpan.MedianOfSortedIntegers<T>([value, value]));
        }
    }

    [Fact]
    public void WideIntegerMediansDistinguishExactTiesFromDiscardedLowBits()
    {
        // At 2^63 adjacent doubles are 2048 apart. Changing the sum by one
        // moves the mean half a unit to either side of the exact midpoint.
        BigInteger x = BigInteger.One << 64;
        double lower = Math.ScaleB(1, 63);
        double upper = Math.BitIncrement(lower);
        Assert.Equal(lower, MathSpan.MedianOfSortedIntegers<BigInteger>([0, x + 2047]));
        Assert.Equal(lower, MathSpan.MedianOfSortedIntegers<BigInteger>([0, x + 2048]));
        Assert.Equal(upper, MathSpan.MedianOfSortedIntegers<BigInteger>([0, x + 2049]));
        Assert.Equal(-upper, MathSpan.MedianOfSortedIntegers<BigInteger>([-x - 2049, 0]));
        Assert.Equal(Math.BitIncrement(upper), MathSpan.MedianOfSortedIntegers<BigInteger>([0, x + 6144]));
    }

    [Fact]
    public void BigIntegerMediansRoundAtTheOverflowBoundary()
    {
        // Twice the midpoint between double.MaxValue and 2^1024.
        BigInteger boundary = (BigInteger.One << 1025) - (BigInteger.One << 971);
        Assert.Equal(double.MaxValue, MathSpan.MedianOfSortedIntegers<BigInteger>([0, boundary - 1]));
        Assert.Equal(double.PositiveInfinity, MathSpan.MedianOfSortedIntegers<BigInteger>([0, boundary]));
        Assert.Equal(double.MinValue, MathSpan.MedianOfSortedIntegers<BigInteger>([1 - boundary, 0]));
        Assert.Equal(double.NegativeInfinity, MathSpan.MedianOfSortedIntegers<BigInteger>([-boundary, 0]));

        BigInteger huge = BigInteger.One << 2048;
        Assert.Equal(double.PositiveInfinity, MathSpan.MedianOfSortedIntegers<BigInteger>([huge]));
        Assert.Equal(double.NegativeInfinity, MathSpan.MedianOfSortedIntegers<BigInteger>([-huge, 0]));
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
