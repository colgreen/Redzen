using Xunit;

namespace Redzen.Structures;

public class KeyedCircularBufferTests
{
    [Fact]
    public void IntegerKeysAndPositionsAfterWraparound()
    {
        var buffer = new KeyedCircularBuffer<int, int>(3);
        CircularBuffer<(int, int)> byPosition = buffer;
        buffer.Enqueue(1, 10);
        buffer.Enqueue(2, 20);
        buffer.Enqueue(3, 30);
        buffer.Enqueue(0, 40);

        // Key zero belongs to the newest item. Position zero is the oldest.
        Assert.Equal(40, buffer[0]);
        Assert.Equal((2, 20), byPosition[0]);
        Assert.Equal((0, 40), byPosition[2]);
        Assert.False(buffer.TryGetValue(1, out int value));
        Assert.Equal(0, value);

        Assert.Equal((2, 20), buffer.Dequeue());
        Assert.Equal((0, 40), buffer.Pop());
        Assert.Equal((3, 30), byPosition[0]);
        buffer.Clear();
        Assert.Equal(0, buffer.Length);
        Assert.False(buffer.ContainsKey(3));
        Assert.Throws<InvalidOperationException>(() => buffer.Dequeue());
        Assert.Throws<InvalidOperationException>(() => buffer.Pop());
    }

    [Theory]
    [InlineData(2, false)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    [InlineData(3, true)]
    public void DuplicateKeyLeavesContentsAndLookupIntact(int capacity, bool useTuple)
    {
        var buffer = new KeyedCircularBuffer<string, int>(capacity);
        CircularBuffer<(string, int)> ring = buffer;
        buffer.Enqueue("A", 1);
        buffer.Enqueue("B", 2);

        if(useTuple)
            Assert.Throws<ArgumentException>(() => ring.Enqueue(("B", 3)));
        else
            Assert.Throws<ArgumentException>(() => buffer.Enqueue("B", 3));

        Assert.Equal(2, buffer.Length);
        Assert.Equal(("A", 1), ring[0]);
        Assert.Equal(("B", 2), ring[1]);
        Assert.Equal(1, buffer["A"]);
        Assert.Equal(2, buffer["B"]);
        Assert.Equal(("B", 2), buffer.Pop());
        Assert.False(buffer.ContainsKey("B"));
        Assert.Equal(("A", 1), buffer.Dequeue());
        Assert.False(buffer.ContainsKey("A"));
    }

    [Fact]
    public void FullBufferCanReuseTheEvictedKey()
    {
        var buffer = new KeyedCircularBuffer<string, int>(2);
        buffer.Enqueue("A", 1);
        buffer.Enqueue(("B", 2));
        buffer.Enqueue("C", 3);
        buffer.Enqueue(("B", 4));
        Assert.False(buffer.ContainsKey("A"));
        Assert.Equal(4, buffer["B"]);
        Assert.Equal(("C", 3), buffer.Dequeue());
        Assert.Equal(("B", 4), buffer.Pop());
    }

    [Fact]
    public void RejectedNullKeyDoesNotAddAnEntry()
    {
        var buffer = new KeyedCircularBuffer<string, int>(1);
        Assert.Throws<ArgumentNullException>(() => buffer.Enqueue(null!, 1));
        Assert.Equal(0, buffer.Length);
        buffer.Enqueue("A", 2);
        Assert.Throws<ArgumentNullException>(() => buffer.Enqueue((null!, 3)));
        Assert.Equal(2, buffer["A"]);
        Assert.Equal(("A", 2), buffer.Dequeue());
    }
}
