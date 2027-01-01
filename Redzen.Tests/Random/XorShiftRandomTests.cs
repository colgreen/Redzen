using Xunit;

namespace Redzen.Random;

public class XorShiftRandomTests : RandomSourceTests
{
    [Fact]
    public void NextDoubleHighRes_RoundsOnceAndConsumesTwoWords()
    {
        // Seed 4 starts with 0x6bf66db89a6f65f4, which has one leading zero.
        // The old conversion rounded this draw one double too high on .NET 8 x64.
        var source = CreateRandomSource();
        source.Reinitialise(4);
        Assert.Equal(0.4217289519969519, source.NextDoubleHighRes());
        Assert.Equal(0x9e86_2b86_46c5_154bUL, source.NextULong());
    }

    [Fact]
    public void NonZeroHalfUsesElevenBitsAndConsumesOneULong()
    {
        var source = CreateRandomSource();
        var control = CreateRandomSource();
        for(int i=0; i < 1000; i++)
        {
            var expected = (Half)(((control.NextULong() >> 53) + 1) / 2048f);
            Assert.Equal(expected, source.NextHalfNonZero());
        }
        Assert.Equal(control.NextUInt(), source.NextUInt());
    }

    [Fact]
    public void GenericHalfMatchesDirectCalls()
    {
        var source = CreateRandomSource();
        var control = CreateRandomSource();
        Assert.Equal(control.NextHalf(), source.NextUnitInterval<Half>());
        Assert.Equal(control.NextHalfNonZero(), source.NextUnitIntervalNonZero<Half>());
        Assert.Equal(control.NextUInt(), source.NextUInt());
    }

    [Fact]
    public void ByteFillsConsumeCompleteWords()
    {
        var source = CreateRandomSource();
        var control = CreateRandomSource();
        for(int length=0; length <= 33; length++)
        {
            source.Reinitialise(1);
            control.Reinitialise(1);
            var actual = new byte[length];
            source.NextBytes(actual);

            var expected = new byte[(length + 3) & ~3];
            control.NextBytes(expected);
            Assert.Equal(expected[..length], actual);
            Assert.Equal(control.NextUInt(), source.NextUInt());
        }
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void RepeatedPartialFillsPreserveState(int length)
    {
        var source = CreateRandomSource();
        var control = CreateRandomSource();
        var bytes = new byte[length];
        for(int i=0; i < 20; i++)
        {
            source.NextBytes(bytes);
            control.NextUInt();
        }

        for(int i=0; i < 100; i++)
            Assert.Equal(control.NextUInt(), source.NextUInt());
    }

    protected override IRandomSource CreateRandomSource()
    {
#pragma warning disable CS0618 // Type or member is obsolete
        return new XorShiftRandom(1);
#pragma warning restore CS0618
    }
}
