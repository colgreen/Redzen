using System.Numerics;
using Redzen.Random;
using Xunit;

namespace Redzen.Numerics.Distributions;

public class DiscreteDistributionBoundaryTests
{
    [Fact]
    public void HalfDrawsCanReachEveryOneOf4096EqualOutcomes()
    {
        var weights = new Half[4096];
        Array.Fill(weights, Half.One);
        var dist = new DiscreteDistribution<Half>(weights);
        var rng = new ConstantRandomSource(0);
        for(int i=0; i < 4096; i++)
        {
            rng.Reinitialise((ulong)i << 52);
            Assert.Equal(i, dist.Sample(rng));
        }
    }

    [Fact]
    public void AllZeroWeightsGiveEqualChances()
    {
        var dist = new DiscreteDistribution<Half>(new Half[1000]);
        Assert.Equal(new Half[1000], dist.Weights);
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
    public void MaximumFiniteWeightsRetainTheirRatio()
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
        Assert.Equal([T.MaxValue, T.MaxValue, T.Zero], weights);
        Assert.Equal(weights, dist.Weights);
        Assert.Equal(9, dist.Sample(new ConstantRandomSource(0)));
        Assert.Equal(9, dist.Sample(new ConstantRandomSource((1UL << 63) - 1)));
        Assert.Equal(6, dist.Sample(new ConstantRandomSource(1UL << 63)));
        Assert.Equal(6, dist.Sample(new ConstantRandomSource(ulong.MaxValue)));

        var reduced = dist.RemoveOutcome(9);
        Assert.Equal([6, 11], reduced.Labels);
        Assert.Equal([T.MaxValue, T.Zero], reduced.Weights);
        Assert.Equal(6, reduced.Sample(new ConstantRandomSource(ulong.MaxValue)));
        Assert.Equal(weights, dist.Weights);
    }

    [Fact]
    public void SmallWeightsRemainReachableWithAWideDraw()
    {
        // The last probability would round to zero in Half or fall beyond the last float draw.
        var halves = new DiscreteDistribution<Half>([Half.MaxValue, Half.Epsilon]);
        var singles = new DiscreteDistribution<float>([1, 1f / (1 << 25)]);
        var rng = new ConstantRandomSource(ulong.MaxValue);
        Assert.Equal(1, halves.Sample(rng));
        Assert.Equal(1, singles.Sample(rng));
    }

    [Fact]
    public void ChangingScalePreservesRatiosAndSkipsZeroWeights()
    {
        foreach(double unit in new[] { double.Epsilon, 1e-9, 1.0, double.MaxValue / 4 })
        {
            var dist = new DiscreteDistribution<double>([0, unit, 0, 0, 3 * unit, 0]);
            Assert.Equal(1, dist.Sample(new ConstantRandomSource(0)));
            Assert.Equal(1, dist.Sample(new ConstantRandomSource((1UL << 62) - 1)));
            Assert.Equal(4, dist.Sample(new ConstantRandomSource(1UL << 62)));
            Assert.Equal(4, dist.Sample(new ConstantRandomSource(ulong.MaxValue)));
        }
    }

    [Fact]
    public void ConstructionCopiesWeightsAndLabels()
    {
        double[] weights = [6, 3, 1];
        int[] labels = [10, 20, 30];
        var dist = new DiscreteDistribution<double>(weights, labels);
        var indexed = new DiscreteDistribution<double>(weights);
        Assert.Equal([6, 3, 1], weights);

        weights[0] = 0;
        labels[0] = -1;
        Assert.Equal([6, 3, 1], dist.Weights);
        Assert.Equal([10, 20, 30], dist.Labels);
        Assert.Equal([6, 3, 1], indexed.Weights);
        Assert.Equal([0, 1, 2], indexed.Labels);
        Assert.Equal(10, dist.Sample(new ConstantRandomSource(0)));
        Assert.Equal(0, indexed.Sample(new ConstantRandomSource(0)));
    }

    [Fact]
    public void SpanAndSamplerUseOneDoubleDrawPerOutcome()
    {
        CheckDraws<Half>();
        CheckDraws<float>();
        CheckDraws<double>();
    }

    private static void CheckDraws<T>()
        where T : struct, IBinaryFloatingPointIeee754<T>
    {
        var dist = new DiscreteDistribution<T>([T.Zero, T.One, T.Zero, T.CreateChecked(3)], [1, 2, 3, 4]);
        var rng = RandomDefaults.CreateRandomSource(42);
        var sampler = new DiscreteDistributionSampler<T>(dist, rng);
        var control = RandomDefaults.CreateRandomSource(42);
        var samples = new int[65];
        sampler.Sample(Span<int>.Empty);
        sampler.Sample(samples);
        foreach(int sample in samples)
            Assert.Equal(control.NextDouble() < 0.25 ? 2 : 4, sample);

        sampler.Sample(out int next);
        Assert.Equal(control.NextDouble() < 0.25 ? 2 : 4, next);
        Assert.Equal(control.NextULong(), rng.NextULong());
    }

    [Fact]
    public void InvalidInputsAreRejected()
    {
        Assert.Throws<ArgumentException>(() => new DiscreteDistribution<double>([]));
        Assert.Throws<ArgumentException>(() => new DiscreteDistribution<double>([], []));
        Assert.Throws<ArgumentException>(() => new DiscreteDistribution<double>([1, 2], [1]));

        foreach(double value in new[] { -0.0, -1, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        {
            double[] weights = [3, value];
            Assert.Throws<ArgumentException>(() => new DiscreteDistribution<double>(weights));
            Assert.Throws<ArgumentException>(() => new DiscreteDistribution<double>(weights, [1, 2]));
            Assert.Equal(3, weights[0]);
        }
    }

    [Fact]
    public void RemovingAnOutcomePreservesSmallPositiveWeights()
    {
        var dist = new DiscreteDistribution<double>([1, 0, 1e-7]);
        var reduced = dist.RemoveOutcome(0);
        Assert.Equal([1, 2], reduced.Labels);
        Assert.Equal([0, 1e-7], reduced.Weights);
        Assert.Equal(2, reduced.Sample(new ConstantRandomSource(0)));
        Assert.Equal(2, reduced.Sample(new ConstantRandomSource(ulong.MaxValue)));

        // Both surviving weights were too small to affect the original cumulative sum.
        var extreme = new DiscreteDistribution<double>([double.MaxValue, double.Epsilon, double.Epsilon]);
        var tiny = extreme.RemoveOutcome(0);
        Assert.Equal(1, tiny.Sample(new ConstantRandomSource(0)));
        Assert.Equal(2, tiny.Sample(new ConstantRandomSource(1UL << 63)));
    }

    [Fact]
    public void RemovingTheOnlyPositiveWeightGivesEqualChances()
    {
        var dist = new DiscreteDistribution<double>([0, 1, 0], [2, 7, 9]);
        var reduced = dist.RemoveOutcome(7);
        Assert.Equal([0, 0], reduced.Weights);
        Assert.Equal(2, reduced.Sample(new ConstantRandomSource((1UL << 63) - 1)));
        Assert.Equal(9, reduced.Sample(new ConstantRandomSource(1UL << 63)));
        Assert.Equal(7, dist.Sample(new ConstantRandomSource(0)));
    }

    [Fact]
    public void RemoveOutcomeRemovesFirstMatchAndKeepsAtLeastOneOutcome()
    {
        var dist = new DiscreteDistribution<double>([2, 3, 4], [5, 5, 6]);
        var reduced = dist.RemoveOutcome(5);
        Assert.Equal([3, 4], reduced.Weights);
        Assert.Equal([5, 6], reduced.Labels);
        Assert.Equal([3], reduced.RemoveOutcome(6).Weights);
        Assert.Throws<ArgumentException>(() => dist.RemoveOutcome(42));
        Assert.Throws<ArgumentException>(() => DiscreteDistribution<double>.SingleOutcome.RemoveOutcome(0));
    }
}
