using FluentAssertions;
using Xunit;

namespace Redzen.Numerics.Distributions;

public class DiscreteDistributionTestsSingle
{
    [Fact]
    public void Sample()
    {
        float[] weights = [688, 50, 50, 50, 50, 2, 10, 100];
        var dist = new DiscreteDistribution<float>(weights);
        var sampler = new DiscreteDistributionSampler<float>(dist, 0);

        const int sampleCount = 100_000_000;
        int[] histogram = new int[weights.Length];

        for(int i = 0; i < sampleCount; i++)
            histogram[sampler.Sample()]++;

        for(int i = 0; i < histogram.Length; i++)
        {
            double sampleP = histogram[i] / (double)sampleCount;
            double samplePErr = sampleP - (weights[i] / 1000.0);

            Math.Abs(samplePErr).Should().BeLessThan(0.0001);
        }
    }
}
