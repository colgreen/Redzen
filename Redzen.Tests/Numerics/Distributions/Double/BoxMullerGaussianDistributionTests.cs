using Redzen.Random;
using Xunit;

namespace Redzen.Numerics.Distributions.Double;

public class BoxMullerGaussianDistributionTests
{
    [Fact]
    public void StatelessSamplerUsesTheSuppliedSource()
    {
        var sampler = new BoxMullerGaussianStatelessSampler(10, 3);
        var source = RandomDefaults.CreateRandomSource(2);
        var control = RandomDefaults.CreateRandomSource(2);
        sampler.Sample(RandomDefaults.CreateRandomSource(1));

        sampler.Sample(out double x, source);
        Assert.Equal(BoxMullerGaussian.Sample(control, 10, 3).Item1, x);
        Assert.Equal(control.NextULong(), source.NextULong());
    }

    [Fact]
    public void StatelessSamplerRespectsReinitialisationAfterSpanFill()
    {
        var sampler = new BoxMullerGaussianStatelessSampler();
        var source = RandomDefaults.CreateRandomSource(1);
        var control = RandomDefaults.CreateRandomSource(1);

        sampler.Sample(out double first, source);
        Assert.Equal(BoxMullerGaussian.Sample(control).Item1, first);
        var actual = new double[5];
        var expected = new double[5];
        sampler.Sample(actual, source);
        BoxMullerGaussian.Sample(control, expected);
        Assert.Equal(expected, actual);

        source.Reinitialise(2);
        control.Reinitialise(2);
        Assert.Equal(BoxMullerGaussian.Sample(control).Item1, sampler.Sample(source));
        Assert.Equal(control.NextULong(), source.NextULong());
    }

    [Fact]
    public void SimpleStats()
    {
        var dist = new BoxMullerGaussianSampler(0, 1.0);
        GaussianDistributionTestUtils.TestSimpleStats(dist);
    }

    [Theory]
    [InlineData(0.0, 1.0)]      // Standard normal.
    [InlineData(10.0, 1.0)]     // Non-zero mean tests.
    [InlineData(-100.0, 1.0)]   //
    [InlineData(0.0, 0.2)]      // Non-1.0 standard deviations
    [InlineData(0.0, 5.0)]      //
    [InlineData(10.0, 2.0)]     // Non-zero mean and non-1.0 standard deviation.
    [InlineData(-10.0, 3.0)]
    public void TestCumulativeDistribution(double mean, double stdDev)
    {
        var sampler = new BoxMullerGaussianSampler(mean, stdDev);
        GaussianDistributionTestUtils.TestDistribution(sampler, mean, stdDev);
    }
}
