using System.Numerics;
using Redzen.Random;
using Xunit;

namespace Redzen.Numerics.Distributions;

public class DiscreteDistributionBoundaryTests
{
    [Fact]
    public void HalfDrawsCanReachEveryOneOf4096EqualOutcomes()
    {
        var dist = new DiscreteDistribution<Half>(new Half[4096]);
        var rng = new ConstantRandomSource(0);
        for(int i=0; i < 4096; i++)
        {
            rng.Reinitialise((ulong)i << 52);
            Assert.Equal(i, dist.Sample(rng));
        }
    }

    [Fact]
    public void HalfThresholdsAreEvenlyDistributed()
    {
        var dist = new DiscreteDistribution<Half>(new Half[1000]);
        var counts = new int[1000];
        var rng = new ConstantRandomSource(0);
        for(ulong i=0; i < 2048; i++)
        {
            rng.Reinitialise(i << 53);
            counts[dist.Sample(rng)]++;
        }

        foreach(int count in counts)
            Assert.InRange(count, 2, 3);
    }

    [Fact]
    public void LastPositiveWeightCanWinDespiteRounding()
    {
        var rng = new ConstantRandomSource(ulong.MaxValue);
        var halves = new DiscreteDistribution<Half>(new Half[65_520]);
        Assert.Equal(65_519, halves.Sample(rng));

        var singles = new DiscreteDistribution<float>(new float[100_000]);
        Assert.Equal(99_999, singles.Sample(rng));

        var doubles = new DiscreteDistribution<double>([0.5, 0.4999999, 0], [3, 5, 7]);
        var samples = new int[2];
        doubles.Sample(samples, rng);
        Assert.Equal([5, 5], samples);
    }

    [Fact]
    public void MaximumFiniteWeightsAreNormalised()
    {
        CheckMaximumWeights<Half>();
        CheckMaximumWeights<float>();
        CheckMaximumWeights<double>();
    }

    private static void CheckMaximumWeights<T>()
        where T : struct, IBinaryFloatingPointIeee754<T>, IMinMaxValue<T>
    {
        T[] weights = [T.MaxValue, T.MaxValue, T.Zero];
        var dist = new DiscreteDistribution<T>(weights, [9, 6, 11]);
        T half = T.CreateChecked(0.5);
        Assert.Same(weights, dist.Probabilities);
        Assert.Equal([half, half, T.Zero], weights);
        Assert.Equal(9, dist.Sample(new ConstantRandomSource(0)));
        Assert.Equal(6, dist.Sample(new ConstantRandomSource(ulong.MaxValue)));

        var reduced = dist.RemoveOutcome(9);
        Assert.Equal([6, 11], reduced.Labels);
        Assert.Equal([T.One, T.Zero], reduced.Probabilities);
        Assert.Equal([half, half, T.Zero], weights);
    }

    [Fact]
    public void SmallPositiveHalfWeightDoesNotOverflowTheReciprocal()
    {
        var dist = new DiscreteDistribution<Half>([Half.Zero, (Half)0.00001f]);
        Assert.Equal([Half.Zero, Half.One], dist.Probabilities);
        Assert.Equal(1, dist.Sample(new ConstantRandomSource(0)));
        Assert.Equal(1, dist.Sample(new ConstantRandomSource(ulong.MaxValue)));
    }

    [Theory]
    [InlineData(4096, 1)]
    [InlineData(65520, 0)]
    public void LongHalfDistributionsHavePositiveNormalisedWeights(int count, int weight)
    {
        var weights = new Half[count];
        Array.Fill(weights, (Half)weight);
        var dist = new DiscreteDistribution<Half>(weights);
        foreach(Half p in dist.Probabilities)
            Assert.Equal((Half)(1.0 / count), p);
        Assert.InRange(weights.Sum(p => (double)p), 0.9995, 1.0005);
    }

    [Fact]
    public void InvalidWeightsAreRejectedBeforeNormalising()
    {
        foreach(double value in new[] { -0.0, -1, double.NaN, double.PositiveInfinity })
        {
            double[] weights = [3, value];
            Assert.Throws<ArgumentException>(() => new DiscreteDistribution<double>(weights));
            Assert.Throws<ArgumentException>(() => new DiscreteDistribution<double>(weights, [1, 2]));
            Assert.Equal(3, weights[0]);
        }
    }

    [Fact]
    public void NearZeroTotalRetainsUniformFallbackAfterRemoval()
    {
        var dist = new DiscreteDistribution<double>([1, 0, 1e-7]);
        var reduced = dist.RemoveOutcome(0);
        Assert.Equal([1, 2], reduced.Labels);
        Assert.Equal([0.5, 0.5], reduced.Probabilities);
    }
}
