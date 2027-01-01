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

    [Theory]
    [InlineData(63, 7)]
    [InlineData(64, 8)]
    [InlineData(65, 8)]
    [InlineData(91, 8)]
    [InlineData(92, 9)]
    [InlineData(125, 10)]
    [InlineData(1000, 20)]
    public void AutomaticBinCountRoundsDown(int length, int expected)
    {
        var values = new double[length];
        values[^1] = 1;
        using var data = HistogramData.BuildHistogramData(values);
        Assert.Equal(expected, data.BinCount);
    }

    [Fact]
    public void BinEdgesAgreeWithCountsAndLookup()
    {
        var values = new List<double> { 0, 1 };
        for(int i=1; i < 10; i++)
        {
            double edge = i / 10.0;
            values.Add(Math.BitDecrement(edge));
            values.Add(edge);
            values.Add(Math.BitIncrement(edge));
        }

        using var data = HistogramData.BuildHistogramData(values.ToArray(), 10);
        Span<HistogramBin> bins = data.GetBinSpan();
        for(int i=0; i < bins.Length; i++)
        {
            Assert.Equal(i / 10.0, bins[i].LowerBound);
            Assert.Equal((i + 1) / 10.0, bins[i].UpperBound);
            Assert.Equal(i == 0 ? 2 : 3, bins[i].Frequency);
            Assert.Equal(i, data.LookupBinIndex(bins[i].LowerBound));
            Assert.Equal(i, data.LookupBinIndex(Math.BitDecrement(bins[i].UpperBound)));
        }

        Assert.Equal(9, data.LookupBinIndex(1));
        Assert.Throws<ArgumentOutOfRangeException>(() => data.LookupBinIndex(Math.BitDecrement(0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => data.LookupBinIndex(Math.BitIncrement(1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => data.LookupBinIndex(double.NaN));
    }

    [Fact]
    public void ConstantSeriesUsesOneInclusiveBin()
    {
        using var data = HistogramData.BuildHistogramData([4, 4], 2);
        Assert.Equal(1, data.BinCount);
        Assert.Equal(0, data.LookupBinIndex(4));
        Assert.Equal(2, data.GetBinSpan()[0].Frequency);
    }

    [Theory]
    [InlineData(-2.0, 4.0, 6.0)]
    [InlineData(-1e308, 1e308, double.PositiveInfinity)]
    public void OneBinCoversTheFullRange(double min, double max, double expectedWidth)
    {
        using var data = HistogramData.BuildHistogramData([min, 0, max], 1);
        Assert.Equal(1, data.BinCount);
        Assert.Equal(expectedWidth, data.Increment);
        Assert.Equal(min, data.Min);
        Assert.Equal(max, data.Max);

        HistogramBin bin = data.GetBinSpan()[0];
        Assert.Equal(min, bin.LowerBound);
        Assert.Equal(max, bin.UpperBound);
        Assert.Equal(3, bin.Frequency);
        Assert.Equal(0, data.LookupBinIndex(min));
        Assert.Equal(0, data.LookupBinIndex(Math.BitDecrement(max)));
        Assert.Equal(0, data.LookupBinIndex(max));
    }

    [Fact]
    public void CoincidentBoundariesLeaveEmptyBins()
    {
        // No double lies strictly between these endpoints. The first two
        // internal boundaries round to 1 and the third rounds to max.
        double max = Math.BitIncrement(1.0);
        using var data = HistogramData.BuildHistogramData([1, 1, max], 4);

        Assert.Equal(2, data.LookupBinIndex(1));
        Assert.Equal(3, data.LookupBinIndex(max));
        Span<HistogramBin> bins = data.GetBinSpan();
        Assert.Equal(4, bins.Length);
        Assert.Equal(0, bins[0].Frequency);
        Assert.Equal(0, bins[1].Frequency);
        Assert.Equal(2, bins[2].Frequency);
        Assert.Equal(1, bins[3].Frequency);
    }

    [Fact]
    public void WideFiniteRange()
    {
        using var data = HistogramData.BuildHistogramData(
            [double.MinValue, -1, 0, 1, double.MaxValue], 2);
        Assert.Equal(double.MaxValue, data.Increment);
        Assert.Equal(0, data.GetBinSpan()[0].UpperBound);
        Assert.Equal(2, data.GetBinSpan()[0].Frequency);
        Assert.Equal(3, data.GetBinSpan()[1].Frequency);
        Assert.Equal(0, data.LookupBinIndex(-1));
        Assert.Equal(1, data.LookupBinIndex(0));
        Assert.Equal(1, data.LookupBinIndex(double.MaxValue));
    }

    [Fact]
    public void FourBinsWhenTheRangeOverflows()
    {
        // The range is 2^1024, but the bin width and all five edges are exactly representable.
        double width = Math.ScaleB(1.0, 1022);
        double[] edges = [-2 * width, -width, 0, width, 2 * width];
        using var data = HistogramData.BuildHistogramData(edges, 4);

        Assert.Equal(width, data.Increment);
        Span<HistogramBin> bins = data.GetBinSpan();
        Assert.Equal(4, bins.Length);
        for(int i=0; i < bins.Length; i++)
        {
            Assert.Equal(edges[i], bins[i].LowerBound);
            Assert.Equal(edges[i + 1], bins[i].UpperBound);
            Assert.Equal(i, data.LookupBinIndex(edges[i]));
            Assert.Equal(i == 3 ? 2 : 1, bins[i].Frequency);
        }
        Assert.Equal(3, data.LookupBinIndex(edges[^1]));
    }

    [Fact]
    public void RejectInvalidInputBeforeCounting()
    {
        Assert.Throws<ArgumentException>(() => HistogramData.BuildHistogramData([]));
        Assert.Throws<ArgumentException>(() => HistogramData.BuildHistogramData([1, double.NaN, 2], 2));
        Assert.Throws<ArgumentException>(() => HistogramData.BuildHistogramData([1, double.NegativeInfinity], 2));
        Assert.Throws<ArgumentException>(() => HistogramData.BuildHistogramData([double.PositiveInfinity], 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => HistogramData.BuildHistogramData([4], -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => HistogramData.BuildHistogramData([0, 1], 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => HistogramData.BuildHistogramData([0, double.Epsilon], 2));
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
