using Xunit;

namespace Redzen.Structures;

public class CircularBufferWithStatsTests
{
    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void CapacityMustBePositive(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(nameof(capacity), () => new CircularBufferWithStats<double>(capacity));
    }

    [Theory]
    [InlineData(10d)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void CapacityOneCountsTheReplacementOnce(double previous)
    {
        var buffer = new CircularBufferWithStats<double>(1);
        buffer.Enqueue(previous);
        buffer.Enqueue(20);

        Assert.Equal(1, buffer.Length);
        Assert.Equal(20, buffer.Sum);
        Assert.Equal(20, buffer.Mean);
        Assert.Equal(20, buffer.Dequeue());
        Assert.Equal(0, buffer.Length);
        Assert.Equal(0, buffer.Sum);
        Assert.Equal(0, buffer.Mean);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RemovingLastItemAfterWraparoundResetsStatistics(bool pop)
    {
        var buffer = new CircularBufferWithStats<double>(3);
        for(int i=1; i <= 7; i++)
            buffer.Enqueue(i);

        // The buffer holds 5, 6 and 7, with the newest item at array index zero.
        Assert.Equal(3, buffer.Length);
        Assert.Equal(18, buffer.Sum);
        Assert.Equal(6, buffer.Mean);

        Assert.Equal(7, buffer.Pop());
        Assert.Equal(5, buffer.Dequeue());
        Assert.Equal(1, buffer.Length);
        Assert.Equal(6, buffer.Sum);
        Assert.Equal(6, buffer.Mean);

        Assert.Equal(6, pop ? buffer.Pop() : buffer.Dequeue());
        Assert.Equal(0, buffer.Length);
        Assert.Equal(0, buffer.Sum);
        Assert.Equal(0, buffer.Mean);
        Assert.Throws<InvalidOperationException>(() => buffer.Dequeue());
        Assert.Throws<InvalidOperationException>(() => buffer.Pop());

        buffer.Enqueue(8);
        Assert.Equal(8, buffer.Sum);
        Assert.Equal(8, buffer.Mean);
    }

    [Fact]
    public void OverwritingAfterSumOverflowRestoresSubnormal()
    {
        var buffer = new CircularBufferWithStats<double>(3);
        buffer.Enqueue(0);
        buffer.Enqueue(double.MaxValue);
        buffer.Enqueue(double.Epsilon);
        buffer.Enqueue(double.MaxValue);
        Assert.Equal(double.PositiveInfinity, buffer.Sum);

        // The two large values now cancel, leaving the smallest positive double.
        buffer.Enqueue(double.MinValue);
        Assert.Equal(double.Epsilon, buffer.Sum);
        Assert.Equal(double.Epsilon, buffer.Dequeue());
        Assert.Equal(0, buffer.Sum);
        Assert.Equal(double.MaxValue, buffer.Dequeue());
        Assert.Equal(double.MinValue, buffer.Pop());
    }

    [Theory]
    [InlineData(1e16)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void RemovingOldestRestoresSum(double large)
    {
        var buffer = new CircularBufferWithStats<double>(3);
        buffer.Enqueue(large);
        buffer.Enqueue(1);
        buffer.Enqueue(2);
        Assert.Equal(large, buffer.Dequeue());
        Assert.Equal(3, buffer.Sum);
        Assert.Equal(1.5, buffer.Mean);
        Assert.Equal(2, buffer.Pop());
        Assert.Equal(1, buffer.Sum);
    }

    [Theory]
    [InlineData(1e16)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void RemovingNewestRestoresSum(double large)
    {
        var buffer = new CircularBufferWithStats<double>(3);
        buffer.Enqueue(1);
        buffer.Enqueue(2);
        buffer.Enqueue(large);
        Assert.Equal(large, buffer.Pop());
        Assert.Equal(3, buffer.Sum);
        Assert.Equal(1.5, buffer.Mean);
    }

    [Theory]
    [InlineData(1e16)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void OverwritingAfterWrapRestoresSum(double large)
    {
        var buffer = new CircularBufferWithStats<double>(3);
        buffer.Enqueue(0);
        buffer.Enqueue(large);
        buffer.Enqueue(1);
        buffer.Enqueue(2);
        buffer.Enqueue(4);
        Assert.Equal(7, buffer.Sum);
        Assert.Equal(7.0 / 3, buffer.Mean);
        buffer.Clear();
        Assert.Equal(0, buffer.Sum);
        Assert.Equal(0, buffer.Mean);
    }

    [Fact]
    public void DivideAnExactlyRecoveredSumOnce()
    {
        double[] values = [63, double.MaxValue, double.MinValue, 157, 0, 0, 0];
        var buffer = new CircularBufferWithStats<double>(values.Length);
        foreach(double value in values)
            buffer.Enqueue(value);

        Assert.Equal(220d, buffer.Sum);
        Assert.Equal(220d / 7, buffer.Mean);
    }

    [Fact]
    public void MeanIsRepresentableWhenSumOverflows()
    {
        var buffer = new CircularBufferWithStats<double>(3);
        buffer.Enqueue(double.MaxValue);
        buffer.Enqueue(double.MaxValue);
        Assert.Equal(double.PositiveInfinity, buffer.Sum);
        Assert.Equal(double.MaxValue, buffer.Mean);
        buffer.Enqueue(double.MinValue);
        Assert.Equal(double.MaxValue, buffer.Sum);
        buffer.Dequeue();
        Assert.Equal(0, buffer.Sum);
    }

    [Fact]
    public void ConstantMaximumRetainsItsMean()
    {
        var buffer = new CircularBufferWithStats<double>(5);
        for(int i=0; i < 5; i++)
            buffer.Enqueue(double.MaxValue);
        Assert.Equal(double.MaxValue, buffer.Mean);
    }

    [Fact]
    public void RemovingOverflowingValuesRestoresSubnormals()
    {
        var buffer = new CircularBufferWithStats<double>(4);
        buffer.Enqueue(double.MaxValue);
        buffer.Enqueue(double.MaxValue);
        buffer.Enqueue(double.Epsilon);
        buffer.Enqueue(double.Epsilon);
        buffer.Dequeue();
        buffer.Dequeue();
        Assert.Equal(2 * double.Epsilon, buffer.Sum);
        Assert.Equal(double.Epsilon, buffer.Mean);
    }

    [Fact]
    public void SmallerTypesRetainContributions()
    {
        var halves = new CircularBufferWithStats<Half>(65_536);
        for(int i=0; i < 65_536; i++)
            halves.Enqueue(Half.One);
        Assert.Equal(Half.One, halves.Mean);

        var singles = new CircularBufferWithStats<float>(3);
        singles.Enqueue(float.MaxValue);
        singles.Enqueue(1);
        singles.Enqueue(float.MinValue);
        Assert.Equal(1, singles.Sum);
    }
}
