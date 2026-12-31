using Xunit;

namespace Redzen.Structures;

public class Int32SequenceTests
{
    [Fact]
    public void ExhaustionDoesNotReuseIds()
    {
        var sequence = new Int32Sequence(int.MaxValue - 1);
        Assert.Equal(int.MaxValue - 1, sequence.Next());
        Assert.Equal(int.MaxValue, sequence.Peek);
        Assert.Throws<InvalidOperationException>(() => sequence.Next());
        Assert.Throws<InvalidOperationException>(() => sequence.Next());
        Assert.Equal(int.MaxValue, sequence.Peek);

        sequence.Reset();
        Assert.Equal(0, sequence.Next());
        sequence.Reset(int.MaxValue);
        Assert.Throws<InvalidOperationException>(() => sequence.Next());
    }
}
