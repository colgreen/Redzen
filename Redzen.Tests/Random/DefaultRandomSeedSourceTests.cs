using Xunit;

namespace Redzen.Random;

public class DefaultRandomSeedSourceTests
{
    [Fact]
    public void ExcessiveConcurrencyIsRejectedAtConstruction()
    {
        Assert.Throws<ArgumentOutOfRangeException>("minConcurrencyLevel",
            () => new DefaultRandomSeedSource((1 << 27) + 1));
        Assert.Throws<ArgumentOutOfRangeException>("minConcurrencyLevel",
            () => new DefaultRandomSeedSource(int.MaxValue));
    }

    [Theory]
    [InlineData(128)]
    [InlineData(129)]
    [InlineData(65_537)]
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
