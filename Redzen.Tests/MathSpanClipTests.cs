using System.Numerics;
using System.Runtime.InteropServices;
using Xunit;

namespace Redzen;

public class MathSpanClipTests
{
    [Fact]
    public void InvalidBoundsAreRejectedBeforeWriting()
    {
        int[] values = new int[Vector<int>.Count + 1];
        Assert.Throws<ArgumentException>(() => MathSpan.Clip(values, 1, -1));
        Assert.Equal(new int[values.Length], values);

        CheckInvalidBounds<Half>();
        CheckInvalidBounds<float>();
        CheckInvalidBounds<double>();
        CheckInvalidBounds<NFloat>();
    }

    private static void CheckInvalidBounds<T>()
        where T : struct, IFloatingPointIeee754<T>
    {
        int width = Vector<T>.IsSupported ? Vector<T>.Count : 1;
        var original = Enumerable.Repeat(T.One, width + 1).ToArray();
        original[0] = -T.One;

        Check(T.NaN, T.Zero);
        Check(T.Zero, T.NaN);
        Check(T.NaN, T.NaN);
        Check(T.One, -T.One);
        Check(T.PositiveInfinity, T.NegativeInfinity);

        void Check(T min, T max)
        {
            var samples = (T[])original.Clone();
            Assert.Throws<ArgumentException>(() => MathSpan.Clip(samples, min, max));
            Assert.Equal(original, samples);
            Assert.Throws<ArgumentException>(() => MathSpan.Clip(Span<T>.Empty, min, max));
        }
    }

    [Fact]
    public void ClipPreservesNaNsAndOrderAcrossTheVectorBoundary()
    {
        CheckClipping<Half>();
        CheckClipping<float>();
        CheckClipping<double>();
        CheckClipping<NFloat>();
    }

    private static void CheckClipping<T>()
        where T : struct, IFloatingPointIeee754<T>
    {
        // Repeat an odd-length pattern so non-finite values also land in the scalar tail.
        T[] pattern = [T.NaN, T.NegativeInfinity, T.CreateChecked(-3), T.Zero,
                       T.One, T.CreateChecked(4), T.PositiveInfinity];
        int width = Vector<T>.IsSupported ? Vector<T>.Count : 1;
        int maxLength = (Math.Max(width, pattern.Length) * 3) + 1;

        Check(T.CreateChecked(-2), T.CreateChecked(2));
        Check(T.NegativeInfinity, T.Zero);
        Check(T.Zero, T.PositiveInfinity);
        Check(T.NegativeInfinity, T.PositiveInfinity);
        Check(T.NegativeInfinity, T.NegativeInfinity);
        Check(T.PositiveInfinity, T.PositiveInfinity);
        Check(T.One, T.One);

        void Check(T min, T max)
        {
            for(int n=0; n <= maxLength; n++)
            {
                var values = Enumerable.Range(0, n).Select(i => pattern[i % pattern.Length]).ToArray();
                var expected = Array.ConvertAll(values, x => T.Clamp(x, min, max));
                MathSpan.Clip(values, min, max);
                Assert.Equal(expected, values);
            }
        }
    }
}
