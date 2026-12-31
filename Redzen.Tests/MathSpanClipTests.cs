using System.Numerics;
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

        double[] samples = [-1, 1];
        Assert.Throws<ArgumentException>(() => MathSpan.Clip(samples, double.NaN, 0d));
        Assert.Throws<ArgumentException>(() => MathSpan.Clip(samples, 0d, double.NaN));
        Assert.Equal([-1d, 1d], samples);
    }

    [Fact]
    public void ClipPreservesNaNsAndOrderAcrossTheVectorBoundary()
    {
        double[] pattern = [double.NaN, double.NegativeInfinity, -3, 0, 1, 4, double.PositiveInfinity];
        for(int n=0; n <= (Vector<double>.Count * 3) + 1; n++)
        {
            var values = Enumerable.Range(0, n).Select(i => pattern[i % pattern.Length]).ToArray();
            var expected = values.Select(x => Math.Clamp(x, -2, 2)).ToArray();
            MathSpan.Clip(values, -2d, 2d);
            Assert.Equal(expected, values);
        }
    }
}
