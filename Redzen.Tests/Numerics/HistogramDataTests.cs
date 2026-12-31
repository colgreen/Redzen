using FluentAssertions;
using Redzen.Random;
using Xunit;

namespace Redzen.Numerics;

public class HistogramDataTests
{
    [Fact]
    public void DisposeReturnsBinsOnlyOnce()
    {
        var data = HistogramData.BuildHistogramData([1d]);
        data.Dispose();
        Assert.Throws<ObjectDisposedException>(() => data.GetBinSpan());
        data.Dispose();

        using var first = HistogramData.BuildHistogramData([2d]);
        using var second = HistogramData.BuildHistogramData([3d]);
        Assert.False(first.GetBinSpan().Overlaps(second.GetBinSpan()));
        Assert.Equal(2d, first.GetBinSpan()[0].LowerBound);
    }

    [Fact]
    public void EachBuildStartsWithEmptyCounters()
    {
        double[] values = [0, 0.25, 0.5, 0.75, 1];
        int[] counters = System.Buffers.ArrayPool<int>.Shared.Rent(2);
        counters[0] = 7;
        counters[1] = 11;
        System.Buffers.ArrayPool<int>.Shared.Return(counters);

        for(int i=0; i < 3; i++)
        {
            using var data = HistogramData.BuildHistogramData(values, 2);
            Span<HistogramBin> bins = data.GetBinSpan();
            Assert.Equal(2, bins[0].Frequency);
            Assert.Equal(3, bins[1].Frequency);
        }
    }

    [Fact]
    public void BuildHistogramData()
    {
        IRandomSource rng = RandomDefaults.CreateRandomSource(0);

        const int iters = 10_000;
        double[] vals = new double[iters];
        for(int i = 0; i < iters; i++)
            vals[i] = 1000.0 + (rng.NextDouble() * 2.0) - 1.0;

        // Construct a histogram on the array of values.
        using HistogramData hd = HistogramData.BuildHistogramData(vals, 8);
        Span<HistogramBin> binSpan = hd.GetBinSpan();

        // We expect samples to be approximately evenly distributed over the histogram bins.
        Assert.Equal(iters, binSpan.ToArray().Sum(bin => bin.Frequency));
        for(int i = 0; i < binSpan.Length; i++)
            binSpan[i].Frequency.Should().BeGreaterThan((int)Math.Ceiling((iters / 8) * 0.8));

        // We expect min and max to be close to 999 and 1001 respectively.
        hd.Max.Should().BeInRange(1000.9, 1001.0);
        hd.Min.Should().BeInRange(999.0, 999.1);
    }
}
