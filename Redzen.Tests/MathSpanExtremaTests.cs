using System.Numerics;
using Xunit;

namespace Redzen;

public class MathSpanExtremaTests
{
    [Fact]
    public void PropagateNaNAtEveryPosition()
    {
        CheckNaNs<Half>();
        CheckNaNs<float>();
        CheckNaNs<double>();
    }

    private static void CheckNaNs<T>()
        where T : struct, IFloatingPointIeee754<T>
    {
        int width = Vector<T>.IsSupported ? Vector<T>.Count : 1;
        for(int n=1; n <= (width * 3) + 1; n++)
        {
            var values = new T[n];
            Array.Fill(values, T.One);
            for(int i=0; i < n; i++)
            {
                values[i] = T.NaN;
                Assert.True(T.IsNaN(MathSpan.Min<T>(values)));
                Assert.True(T.IsNaN(MathSpan.Max<T>(values)));
                MathSpan.MinMax<T>(values, out T min, out T max);
                Assert.True(T.IsNaN(min));
                Assert.True(T.IsNaN(max));
                values[i] = T.One;
            }
        }
    }

    [Fact]
    public void NaNInLaterVectorDoesNotDiscardAnEarlierExtreme()
    {
        double[] values = [0, -42, 2, 3, 4, double.NaN, 6, 7];
        MathSpan.MinMax<double>(values, out double min, out double max);
        Assert.True(double.IsNaN(min));
        Assert.True(double.IsNaN(max));
    }

    [Fact]
    public void InfinitiesRemainOrdered()
    {
        float[] values = new float[(Vector<float>.Count * 3) + 1];
        values[1] = float.PositiveInfinity;
        values[^1] = float.NegativeInfinity;
        Assert.Equal(float.NegativeInfinity, MathSpan.Min<float>(values));
        Assert.Equal(float.PositiveInfinity, MathSpan.Max<float>(values));
        MathSpan.MinMax<float>(values, out float min, out float max);
        Assert.Equal(float.NegativeInfinity, min);
        Assert.Equal(float.PositiveInfinity, max);
    }
}
