using Xunit;

namespace Redzen.Random;

public class XorShiftRandomTests : RandomSourceTests
{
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
