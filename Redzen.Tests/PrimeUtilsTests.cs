using Xunit;

namespace Redzen;

public class PrimeUtilsTests
{
    [Theory]
    [InlineData(int.MinValue)]
    [InlineData(-9)]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    public void ValuesBelowTwoAreNotPrime(int value)
    {
        Assert.False(PrimeUtils.IsPrime(value));
        if(value < 0)
            Assert.Throws<ArgumentException>(() => PrimeUtils.CeilingPrime(value));
        else
            Assert.Equal(2, PrimeUtils.CeilingPrime(value));
    }

    [Fact]
    public void CeilingCrossesTheTableBoundary()
    {
        Assert.Equal(709, PrimeUtils.CeilingPrime(709));
        for(int i=710; i <= 719; i++)
            Assert.Equal(719, PrimeUtils.CeilingPrime(i));

        Assert.True(PrimeUtils.IsPrime(int.MaxValue));
        Assert.Equal(int.MaxValue, PrimeUtils.CeilingPrime(int.MaxValue - 1));
        Assert.Equal(int.MaxValue, PrimeUtils.CeilingPrime(int.MaxValue));
    }

    [Fact]
    public void MatchesSieveThroughOneHundredThousand()
    {
        const int limit = 100_003;
        bool[] composite = new bool[limit + 1];
        for(int factor=2; factor * factor <= limit; factor++)
        {
            if(!composite[factor])
            {
                for(int i=factor * factor; i <= limit; i += factor)
                    composite[i] = true;
            }
        }

        int next = limit;
        for(int i=limit; i >= 0; i--)
        {
            bool prime = i >= 2 && !composite[i];
            if(prime)
                next = i;

            Assert.Equal(prime, PrimeUtils.IsPrime(i));
            Assert.Equal(next, PrimeUtils.CeilingPrime(i));
        }
    }
}
