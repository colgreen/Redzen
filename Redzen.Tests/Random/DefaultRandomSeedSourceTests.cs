using Xunit;

namespace Redzen.Random;

public class DefaultRandomSeedSourceTests
{
    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void NonPositiveConcurrencyIsRejectedAtConstruction(int minConcurrencyLevel)
    {
        Assert.Throws<ArgumentException>(nameof(minConcurrencyLevel),
            () => new DefaultRandomSeedSource(minConcurrencyLevel));
    }

    [Theory]
    [InlineData(1_025)]
    [InlineData(65_537)]
    [InlineData(int.MaxValue)]
    public void ExcessiveConcurrencyIsRejectedAtConstruction(int minConcurrencyLevel)
    {
        Assert.Throws<ArgumentOutOfRangeException>(nameof(minConcurrencyLevel),
            () => new DefaultRandomSeedSource(minConcurrencyLevel));
    }

    [Fact]
    public void DefaultConstructorCanSupplySeeds()
    {
        var source = new DefaultRandomSeedSource();
        source.GetSeed();
    }

    [Theory]
    [InlineData(128)]
    [InlineData(129)]
    [InlineData(513)]
    [InlineData(1_024)]
    public void AllRoundedSlotsAreInitialised(int minConcurrencyLevel)
    {
        var source = new DefaultRandomSeedSource(minConcurrencyLevel);
        int count = MathUtils.CeilingToPowerOfTwo(minConcurrencyLevel);
        for(int i=0; i < count; i++)
            source.GetSeed();
    }

    [Fact]
    public void GetSeed()
    {
        ulong total = 0;

        // Run the code using a range of different concurrency levels.
        for(int minConcurrencyLevel=1; minConcurrencyLevel < 34; minConcurrencyLevel++)
        {
            DefaultRandomSeedSource seedSrc = new(minConcurrencyLevel);

            for(int i=0; i < 100_000; i++)
            {
                ulong seed = seedSrc.GetSeed();
                total += seed;
            }
        }
    }
}
