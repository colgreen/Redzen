using Redzen.Random;
using Xunit;

namespace Redzen.Numerics.Distributions.Float;

public class BoxMullerGaussianDistributionTests
{
    [Fact]
    public void StatelessSamplerUsesTheSuppliedSource()
    {
        var sampler = new BoxMullerGaussianStatelessSampler(10, 3);
        var source = RandomDefaults.CreateRandomSource(2);
        var control = RandomDefaults.CreateRandomSource(2);
        sampler.Sample(RandomDefaults.CreateRandomSource(1));

        sampler.Sample(out float x, source);
        Assert.Equal(BoxMullerGaussian.Sample(control, 10, 3).Item1, x);
        Assert.Equal(control.NextULong(), source.NextULong());
    }

    [Fact]
    public void StatelessSamplerRespectsReinitialisationAfterSpanFill()
    {
        var sampler = new BoxMullerGaussianStatelessSampler();
        var source = RandomDefaults.CreateRandomSource(1);
        var control = RandomDefaults.CreateRandomSource(1);

        sampler.Sample(out float first, source);
        Assert.Equal(BoxMullerGaussian.Sample(control).Item1, first);
        var actual = new float[5];
        var expected = new float[5];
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
        var dist = new BoxMullerGaussianSampler(0f, 1f);
        GaussianDistributionTestUtils.TestSimpleStats(dist);
    }

    [Theory]
    [InlineData(0f, 1f)]      // Standard normal.
    [InlineData(10f, 1f)]     // Non-zero mean tests.
    [InlineData(-100f, 1f)]   //
    [InlineData(0f, 0.2f)]    // Non-1.0 standard deviations
    [InlineData(0f, 5f)]      //
    [InlineData(10f, 2f)]     // Non-zero mean and non-1.0 standard deviation.
    [InlineData(-10f, 3f)]
    public void TestCumulativeDistribution(float mean, float stdDev)
    {
        var sampler = new BoxMullerGaussianSampler(mean, stdDev);
        GaussianDistributionTestUtils.TestDistribution(sampler, mean, stdDev);
    }
}
