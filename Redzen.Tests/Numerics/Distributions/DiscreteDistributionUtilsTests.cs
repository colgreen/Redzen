using System.Numerics;
using Redzen.Random;
using Xunit;

namespace Redzen.Numerics.Distributions;

public class DiscreteDistributionUtilsTests
{
    [Fact]
    public void BernoulliUsesAStrictThreshold()
    {
        CheckThresholds<Half>();
        CheckThresholds<float>();
        CheckThresholds<double>();
    }

    private static void CheckThresholds<T>()
        where T : struct, IBinaryFloatingPointIeee754<T>
    {
        CheckTrial(T.Zero, 0, false);
        CheckTrial(T.NegativeZero, 0, false);
        CheckTrial(T.One, ulong.MaxValue, true);
        CheckBoundary(T.CreateChecked(0.5), 1UL << 63);
        CheckTrial(T.BitDecrement(T.One), ulong.MaxValue, false);
    }

    [Fact]
    public void BernoulliResolvesSmallHalfProbabilities()
    {
        CheckBoundary((Half)(1.0 / 4096), 1UL << 52);
        CheckBoundary(Half.Epsilon, 1UL << 40);
    }

    [Fact]
    public void BernoulliResolvesSmallFloatProbabilities()
    {
        CheckBoundary(1f / (1 << 25), 1UL << 39);
    }

    [Fact]
    public void BernoulliPreservesDoublePrecision()
    {
        // The default source takes the top 53 bits of each word.
        CheckBoundary(1.0 / (1UL << 53), 1UL << 11);
        CheckBoundary(Math.BitIncrement(0.5), (1UL << 63) + (1UL << 11));
    }

    private static void CheckBoundary<T>(T probability, ulong boundary)
        where T : struct, IBinaryFloatingPointIeee754<T>
    {
        // The two words produce double draws just below and exactly at the probability.
        CheckTrial(probability, boundary - 1, true);
        CheckTrial(probability, boundary, false);
    }

    private static void CheckTrial<T>(T probability, ulong word, bool expected)
        where T : struct, IBinaryFloatingPointIeee754<T>
    {
        var rng = new ConstantRandomSource(word);
        Assert.Equal(expected, DiscreteDistributionUtils.SampleBernoulli(probability, rng));

        bool[] values = [true, !expected, false];
        DiscreteDistributionUtils.SampleBernoulli(probability, values.AsSpan(1, 1), rng);
        Assert.Equal([true, expected, false], values);
    }

    [Fact]
    public void BernoulliUsesOneDoubleDrawPerSample()
    {
        CheckDraws<Half>();
        CheckDraws<float>();
        CheckDraws<double>();
    }

    private static void CheckDraws<T>()
        where T : struct, IBinaryFloatingPointIeee754<T>
    {
        var control = RandomDefaults.CreateRandomSource(42);
        var scalar = RandomDefaults.CreateRandomSource(42);
        var span = RandomDefaults.CreateRandomSource(42);
        var samples = new bool[65];
        foreach(T probability in new[] { T.Zero, T.NegativeZero, T.CreateChecked(0.375), T.One })
        {
            DiscreteDistributionUtils.SampleBernoulli(probability, Span<bool>.Empty, span);
            DiscreteDistributionUtils.SampleBernoulli(probability, samples, span);
            foreach(bool sample in samples)
            {
                bool expected = control.NextDouble() < double.CreateChecked(probability);
                Assert.Equal(expected, DiscreteDistributionUtils.SampleBernoulli(probability, scalar));
                Assert.Equal(expected, sample);
            }

            ulong next = control.NextULong();
            Assert.Equal(next, scalar.NextULong());
            Assert.Equal(next, span.NextULong());
        }
    }

    [Fact]
    public void BernoulliRejectsInvalidProbabilitiesBeforeDrawingOrWriting()
    {
        CheckInvalidProbabilities<Half>();
        CheckInvalidProbabilities<float>();
        CheckInvalidProbabilities<double>();
    }

    private static void CheckInvalidProbabilities<T>()
        where T : struct, IBinaryFloatingPointIeee754<T>
    {
        var rng = RandomDefaults.CreateRandomSource(42);
        bool[] samples = [true, false];
        T[] invalid = [T.BitDecrement(T.Zero), T.BitIncrement(T.One), T.NaN, T.NegativeInfinity, T.PositiveInfinity];
        foreach(T probability in invalid)
        {
            Assert.Throws<ArgumentOutOfRangeException>(nameof(probability), () =>
                DiscreteDistributionUtils.SampleBernoulli(probability, rng));
            Assert.Throws<ArgumentOutOfRangeException>(nameof(probability), () =>
                DiscreteDistributionUtils.SampleBernoulli(probability, samples, rng));
            Assert.Throws<ArgumentOutOfRangeException>(nameof(probability), () =>
                DiscreteDistributionUtils.SampleBernoulli(probability, Span<bool>.Empty, rng));
            Assert.Equal([true, false], samples);
        }

        Assert.Equal(RandomDefaults.CreateRandomSource(42).NextULong(), rng.NextULong());
    }

    [Fact]
    public void RejectInvalidCountsBeforeAllocatingOrDrawing()
    {
        var rng = RandomDefaults.CreateRandomSource(1);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DiscreteDistributionUtils.SampleUniformWithoutReplacement(3, -1, rng));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DiscreteDistributionUtils.SampleUniformWithoutReplacement(-1, 0, rng));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DiscreteDistributionUtils.SampleUniformWithoutReplacement(-1, Span<int>.Empty, rng));
        Assert.Throws<ArgumentException>(() =>
            DiscreteDistributionUtils.SampleUniformWithoutReplacement(2, 3, rng));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DiscreteDistributionUtils.SampleUniformWithoutReplacement(int.MaxValue, 1, rng));
        int[] samples = [1, 2, 3];
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DiscreteDistributionUtils.SampleUniformWithoutReplacement(int.MaxValue, samples, rng));
        Assert.Throws<ArgumentException>(() =>
            DiscreteDistributionUtils.SampleUniformWithoutReplacement(2, samples, rng));
        Assert.Equal([1, 2, 3], samples);
        Assert.Equal(RandomDefaults.CreateRandomSource(1).NextUInt(), rng.NextUInt());
    }

    [Fact]
    public void EmptySamplesRequireNoBufferOrDraw()
    {
        var rng = RandomDefaults.CreateRandomSource(1);
        Assert.Empty(DiscreteDistributionUtils.SampleUniformWithoutReplacement(0, 0, rng));
        Assert.Empty(DiscreteDistributionUtils.SampleUniformWithoutReplacement(int.MaxValue, 0, rng));
        DiscreteDistributionUtils.SampleUniformWithoutReplacement(int.MaxValue, Span<int>.Empty, rng);
        Assert.Equal(RandomDefaults.CreateRandomSource(1).NextUInt(), rng.NextUInt());
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(5, 5)]
    [InlineData(256, 100)]
    [InlineData(257, 100)]
    [InlineData(257, 257)]
    [InlineData(1_000, 100)]
    [InlineData(1_000_000, 100)]
    public void BothOverloadsSampleWithoutDuplicates(int size, int count)
    {
        var rng1 = RandomDefaults.CreateRandomSource(1);
        var rng2 = RandomDefaults.CreateRandomSource(1);
        int[] first = DiscreteDistributionUtils.SampleUniformWithoutReplacement(size, count, rng1);
        int[] second = new int[count];
        DiscreteDistributionUtils.SampleUniformWithoutReplacement(size, second, rng2);

        Assert.Equal(first, second);
        Assert.Distinct(first);
        Assert.All(first, item => Assert.InRange(item, 0, size - 1));

        var control = RandomDefaults.CreateRandomSource(1);
        for(int i=0; i < count; i++)
            control.Next(i, size);

        ulong next = control.NextULong();
        Assert.Equal(next, rng1.NextULong());
        Assert.Equal(next, rng2.NextULong());
    }

    [Theory]
    [InlineData(0, 1, 0, 1)]
    [InlineData(0, 2, 0, 2)]
    [InlineData(1, 1, 1, 0)]
    [InlineData(1, 2, 1, 2)]
    [InlineData(2, 1, 2, 1)]
    [InlineData(2, 2, 2, 0)]
    public void EachOrderedPairOccursOnce(int firstIndex, int secondIndex, int first, int second)
    {
        // Each of the three first indices can be followed by either of the two remaining indices.
        var rng = new PairSource(firstIndex, secondIndex);
        int[] samples = DiscreteDistributionUtils.SampleUniformWithoutReplacement(3, 2, rng);
        Assert.Equal([first, second], samples);
        Assert.Equal(2, rng.Draws);

        rng = new PairSource(firstIndex, secondIndex);
        int[] buffer = [-1, -1, -1, -1];
        DiscreteDistributionUtils.SampleUniformWithoutReplacement(3, buffer.AsSpan(1, 2), rng);
        Assert.Equal([-1, first, second, -1], buffer);
        Assert.Equal(2, rng.Draws);
    }

    private sealed class PairSource(int first, int second) : ConstantRandomSource(0), IRandomSource
    {
        public int Draws { get; private set; }

        int IRandomSource.Next(int minValue, int maxValue)
        {
            Assert.Equal(Draws, minValue);
            Assert.Equal(3, maxValue);
            return Draws++ == 0 ? first : second;
        }
    }
}
