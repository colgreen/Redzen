using FluentAssertions;
using Xunit;

namespace Redzen.Structures;

public class CircularBufferTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CapacityMustBePositive(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(nameof(capacity), () => new CircularBuffer<int>(capacity));
        Assert.Throws<ArgumentOutOfRangeException>(nameof(capacity), () => new KeyedCircularBuffer<int, string>(capacity));
    }

    [Fact]
    public void CapacityOneHasOnlyOneLiveIndex()
    {
        var buffer = new CircularBuffer<int>(1);
        Assert.Throws<InvalidOperationException>(() => buffer[0]);
        buffer.Enqueue(42);
        buffer.Enqueue(43);
        Assert.Equal(43, buffer[0]);
        Assert.Throws<IndexOutOfRangeException>(() => buffer[1]);
        Assert.Throws<IndexOutOfRangeException>(() => buffer[-1]);
        Assert.Throws<IndexOutOfRangeException>(() => buffer[int.MaxValue]);
    }

    [Fact]
    public void IndexerChecksLogicalLengthBeforeWrapping()
    {
        var buffer = new CircularBuffer<int>(3);
        buffer.Enqueue(42);
        buffer.Enqueue(47);
        Assert.Equal(47, buffer.Pop());
        Assert.Throws<IndexOutOfRangeException>(() => buffer[1]);

        buffer.Enqueue(48);
        buffer.Enqueue(49);
        buffer.Enqueue(50);
        Assert.Equal(48, buffer.Dequeue());
        Assert.Equal(49, buffer[0]);
        Assert.Equal(50, buffer[1]);
        Assert.Throws<IndexOutOfRangeException>(() => buffer[2]);
        buffer.Clear();
        Assert.Throws<InvalidOperationException>(() => buffer[0]);
    }

    [Fact]
    public void LengthTests()
    {
        int size = 10;
        var buff = new CircularBuffer<int>(size);
        buff.Length.Should().Be(0);

        for(int i=0; i < 10; i++)
        {
            buff.Enqueue(i);
            buff.Length.Should().Be(i+1);
        }

        for(int i=0; i < 10_000; i++)
        {
            buff.Enqueue(i);
            buff.Length.Should().Be(10);
        }
    }

    [Fact]
    public void EnqueueDequeue()
    {
        const int size = 10;
        var buff = new CircularBuffer<int>(size);

        for(int i=0; i < size; i++)
        {
            buff.Enqueue(i);
            buff.Length.Should().Be(i+1);
        }

        for(int i=size; i < 10_000; i++)
        {
            int dequeued = buff.Dequeue();
            dequeued.Should().Be(i-size);
            buff.Length.Should().Be(size-1);

            buff.Enqueue(i);
            buff.Length.Should().Be(size);
        }
    }

    [Fact]
    public void Pop()
    {
        const int size = 10;
        var buff = new CircularBuffer<int>(size);

        for(int i=0; i < size; i++)
        {
            buff.Enqueue(i);
            buff.Length.Should().Be(i+1);
        }

        int popped;
        for(int i=size; i < 10_000; i++)
        {
            popped = buff.Pop();
            popped.Should().Be(i-1);
            buff.Length.Should().Be(size-1);

            buff.Enqueue(i);
            buff.Length.Should().Be(size);
        }

        popped = buff.Pop();
        Assert.Equal(9_999, popped);

        for(int i=8; i >= 0; i--)
        {
            popped = buff.Pop();
            popped.Should().Be(i);
            buff.Length.Should().Be(i);
        }
    }
}
