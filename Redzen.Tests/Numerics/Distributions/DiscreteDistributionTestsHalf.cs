using FluentAssertions;
using Xunit;

namespace Redzen.Numerics.Distributions;

public class DiscreteDistributionTestsHalf
{
    [Fact]
    public void Sample()
    {
        Half[] weights = [(Half)688, (Half)50, (Half)50, (Half)50, (Half)50, (Half)2, (Half)10, (Half)100];
        var dist = new DiscreteDistribution<Half>(weights);
        var sampler = new DiscreteDistributionSampler<Half>(dist, 0);

        const int sampleCount = 100_000_000;
        int[] histogram = new int[weights.Length];

        for(int i=0; i < sampleCount; i++)
            histogram[sampler.Sample()]++;

        for(int i=0; i < histogram.Length; i++)
        {
            double sampleP = histogram[i] / (double)sampleCount;
            double samplePErr = sampleP - ((double)weights[i] / 1000.0);

            Math.Abs(samplePErr).Should().BeLessThan(0.0001);
        }
    }
}
