using FluentAssertions;
using Redzen.Random;
using Xunit;

namespace Redzen.Numerics.Distributions;

public class DiscreteDistributionUtilsTests
{
    [Fact]
    public void RejectInvalidCountsBeforeAllocatingOrDrawing()
    {
        var rng = RandomDefaults.CreateRandomSource(1);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DiscreteDistributionUtils.SampleUniformWithoutReplacement(3, -1, rng));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DiscreteDistributionUtils.SampleUniformWithoutReplacement(-1, Span<int>.Empty, rng));
        Assert.Throws<ArgumentException>(() =>
            DiscreteDistributionUtils.SampleUniformWithoutReplacement(2, 3, rng));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DiscreteDistributionUtils.SampleUniformWithoutReplacement(int.MaxValue, 1, rng));
        int[] samples = [1, 2, 3];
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
        DiscreteDistributionUtils.SampleUniformWithoutReplacement(int.MaxValue, Span<int>.Empty, rng);
        Assert.Equal(RandomDefaults.CreateRandomSource(1).NextUInt(), rng.NextUInt());
    }

    [Theory]
    [InlineData(256)]
    [InlineData(257)]
    [InlineData(1_000_000)]
    public void BothOverloadsSampleWithoutDuplicates(int size)
    {
        int[] first = DiscreteDistributionUtils.SampleUniformWithoutReplacement(
            size, 100, RandomDefaults.CreateRandomSource(1));
        int[] second = new int[100];
        DiscreteDistributionUtils.SampleUniformWithoutReplacement(
            size, second, RandomDefaults.CreateRandomSource(1));

        Assert.Equal(first, second);
        Assert.Distinct(first);
        Assert.All(first, item => Assert.InRange(item, 0, size - 1));
    }

    [Fact]
    public void SampleUniformWithoutReplacement_SampleAllChoices()
    {
        const int size = 5;
        IRandomSource rng = RandomDefaults.CreateRandomSource();

        // Sample all of the elements.
        int[] sampleArr = new int[size];
        DiscreteDistributionUtils.SampleUniformWithoutReplacement(size, sampleArr, rng);

        // Sort the samples.
        Array.Sort(sampleArr);

        // Confirm that all of the choices were selected.
        for(int i = 0; i < size; i++)
            sampleArr[i].Should().Be(i);
    }

    [Fact]
    public void SampleUniformWithoutReplacement_SampleSubsetOfChoices()
    {
        const int numberOfOutcomes = 1000;

        IRandomSource rng = RandomDefaults.CreateRandomSource();

        // Sample all of the elements.
        int[] sampleArr = new int[100];
        DiscreteDistributionUtils.SampleUniformWithoutReplacement(numberOfOutcomes, sampleArr, rng);

        // Sort the samples.
        Array.Sort(sampleArr);

        // Confirm that the choices are in the defined range.
        sampleArr.Should().OnlyContain(x => x >= 0 && x < numberOfOutcomes);
    }
}
