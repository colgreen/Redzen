using System.Numerics;
using System.Runtime.InteropServices;
using Xunit;

namespace Redzen;

public class MathSpanMeanSquaredDeltaTests
{
    [Fact]
    public void SinglePrecisionWidensBothHalvesOfEachVectorAndItsTail()
    {
        float x = MathF.ScaleB(1, 64);
        for(int n=3; n <= (Vector<float>.Count * 4) + 1; n++)
        {
            float[] a = new float[n + 1];
            float[] b = new float[n + 1];
            for(int i=0; i < n; i++)
            {
                a[i + 1] = x;
                b[n - 1 - i] = -x;
                double sum = (2 * i == n - 1 ? 4d : 2d) * x * x;
                Assert.Equal((float)(sum / n), MathSpan.MeanSquaredDelta<float>(a.AsSpan(1), b.AsSpan(0, n)));
                a[i + 1] = 0;
                b[n - 1 - i] = 0;
            }
        }
    }

    [Fact]
    public void IntegerIntermediatesCanExceedTheResultType()
    {
        Assert.Equal((byte)0, MathSpan.MeanSquaredDelta<byte>(new byte[256], new byte[256]));
        Assert.Equal((byte)200, MathSpan.MeanSquaredDelta<byte>([0, 0], [20, 0]));
        Assert.Equal((sbyte)112, MathSpan.MeanSquaredDelta<sbyte>([-10, 0], [5, 0]));
        Assert.Equal((short)20_000, MathSpan.MeanSquaredDelta<short>([200, 0], [0, 0]));
        Assert.Equal((char)45_000, MathSpan.MeanSquaredDelta<char>([(char)0, (char)0], [(char)300, (char)0]));
        Assert.Equal((ushort)45_000, MathSpan.MeanSquaredDelta<ushort>([0, 0], [300, 0]));
        Assert.Equal(1_600_000_000, MathSpan.MeanSquaredDelta<int>([40_000, 40_000], [0, 0]));
        Assert.Equal(1_250_000_000, MathSpan.MeanSquaredDelta<int>([-50_000, 0], [0, 0]));
        Assert.Equal(3_200_000_000u, MathSpan.MeanSquaredDelta<uint>([0, 0], [80_000, 0]));
    }

    [Fact]
    public void WideIntegersPreserveLowBitsAndTruncateOnlyAfterSumming()
    {
        Assert.Equal(4L, MathSpan.MeanSquaredDelta<long>([long.MaxValue, 0], [long.MaxValue - 3, 0]));
        Assert.Equal(1UL << 63, MathSpan.MeanSquaredDelta<ulong>([0, 0], [1UL << 32, 0]));
        Assert.Equal((nint)4, MathSpan.MeanSquaredDelta<nint>([nint.MaxValue, 0], [nint.MaxValue - 3, 0]));
        Assert.Equal((nuint)4, MathSpan.MeanSquaredDelta<nuint>([0, 0], [3, 0]));
        Assert.Equal(Int128.One << 126, MathSpan.MeanSquaredDelta<Int128>([Int128.One << 64, 0, 0, 0], [0, 0, 0, 0]));
        Assert.Equal(UInt128.One << 127, MathSpan.MeanSquaredDelta<UInt128>([0, 0], [UInt128.One << 64, 0]));
        Assert.Equal(BigInteger.One << 799, MathSpan.MeanSquaredDelta<BigInteger>([BigInteger.One << 400, 0], [0, 0]));
    }

    [Fact]
    public void UnrepresentableIntegerMeansThrow()
    {
        Assert.Throws<OverflowException>(() => MathSpan.MeanSquaredDelta<byte>([0], [16]));
        Assert.Throws<OverflowException>(() => MathSpan.MeanSquaredDelta<int>([int.MinValue], [int.MaxValue]));
        Assert.Throws<OverflowException>(() => MathSpan.MeanSquaredDelta<uint>([0], [uint.MaxValue]));
        Assert.Throws<OverflowException>(() => MathSpan.MeanSquaredDelta<long>([long.MinValue], [long.MaxValue]));
        Assert.Throws<OverflowException>(() => MathSpan.MeanSquaredDelta<UInt128>([UInt128.MaxValue], [0]));
    }

    [Fact]
    public void EmptySpansHaveZeroMeanSquaredDifference()
    {
        Assert.Equal(Half.Zero, MathSpan.MeanSquaredDelta<Half>([], []));
        Assert.Equal(0f, MathSpan.MeanSquaredDelta<float>([], []));
        Assert.Equal(0d, MathSpan.MeanSquaredDelta<double>([], []));
        Assert.Equal((NFloat)0, MathSpan.MeanSquaredDelta<NFloat>([], []));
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
    public void NFloatSquaresAndSumsCanExceedTheResultType()
    {
        // The square of x overflows, but half of that square fits.
        int exponent = Environment.Is64BitProcess ? 512 : 64;
        NFloat x = new(Math.ScaleB(1, exponent));
        NFloat expected = new(Math.ScaleB(1, (2 * exponent) - 1));
        Assert.Equal(expected, MathSpan.MeanSquaredDelta<NFloat>([x, 0], [0, 0]));
        Assert.Equal(NFloat.PositiveInfinity, MathSpan.MeanSquaredDelta<NFloat>([x], [0]));

        // Each square fits, but their sum overflows.
        NFloat y = x / 2;
        var a = Enumerable.Repeat(y, 16).ToArray();
        Assert.Equal(y * y, MathSpan.MeanSquaredDelta<NFloat>(a, new NFloat[a.Length]));
    }

    [Fact]
    public void NFloatAccumulatesSmallSquaresInDoublePrecision()
    {
        // At 4096 squared, adding one rounds away in single precision.
        Assert.Equal(new NFloat(4_194_304.75), MathSpan.MeanSquaredDelta<NFloat>([4096, 1, 1, 1], [0, 0, 0, 0]));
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
        Assert.Throws<ArgumentException>(() => MathSpan.MeanSquaredDelta<NFloat>([1], [1, 2]));
        Assert.Throws<ArgumentException>(() => MathSpan.MeanSquaredDelta<decimal>([1], [1, 2]));
    }
}
