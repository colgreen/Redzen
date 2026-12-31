using System.Runtime.InteropServices;
using Xunit;

namespace Redzen.Sorting;

public class SortInputTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(2, 3)]
    [InlineData(64, 63)]
    public void RejectDifferentLengthsBeforeMovingRecords(int length, int otherLength)
    {
        int[] keys = Enumerable.Range(0, length).Reverse().ToArray();
        int[] vals = keys.Select(i => i + 100).ToArray();
        int[] other = Enumerable.Range(200, otherLength).ToArray();
        int[] originalKeys = keys.ToArray();
        int[] originalVals = vals.ToArray();
        int[] originalOther = other.ToArray();

        Assert.Throws<ArgumentException>(() => IntroSort.Sort<int, int, int>(keys, vals, other));
        Assert.Throws<ArgumentException>(() => IntroSort.Sort<int, int, int>(keys, other, vals));
        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, int>(keys, other));
        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, int, int>(keys, vals, other));
        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, int, int>(keys, other, vals));

        Assert.Equal(originalKeys, keys);
        Assert.Equal(originalVals, vals);
        Assert.Equal(originalOther, other);
    }

    [Fact]
    public void RejectOverlapBeforeAllocatingWorkspace()
    {
        string[] buffer = Enumerable.Repeat("b", 65).ToArray();
        buffer[1] = "a";
        string[] original = buffer.ToArray();
        string[] work = null;
        string[] workv = null;
        string[] workw = null;
        string[] vals = Enumerable.Repeat("B", 64).ToArray();
        Assert.Throws<ArgumentException>(() => TimSort.Sort<string, string>(
            buffer.AsSpan(0, 64), buffer.AsSpan(1, 64), ref work, ref workv));
        Assert.Throws<ArgumentException>(() => TimSort.Sort<string, string, string>(
            buffer.AsSpan(0, 64), vals, buffer.AsSpan(1, 64), ref work, ref workv, ref workw));
        Assert.Equal(original, buffer);
        Assert.Null(work);
        Assert.Null(workv);
        Assert.Null(workw);
    }

    [Fact]
    public void RejectSharedAndPartiallyOverlappingStorage()
    {
        int[] keys = [2, 1];
        int[] vals = [20, 10];
        int[] buffer = [2, 1, 0];

        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, int>(keys, keys));
        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, int, int>(keys, vals, vals));
        Assert.Throws<ArgumentException>(() => IntroSort.Sort<int, int, int>(keys, vals, vals));
        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, int>(buffer.AsSpan(0, 2), buffer.AsSpan(1, 2)));
        Assert.Throws<ArgumentException>(() => IntroSort.Sort<int, int, int>(buffer.AsSpan(1, 2), vals, buffer.AsSpan(0, 2)));
        Assert.Equal([2, 1], keys);
        Assert.Equal([20, 10], vals);
        Assert.Equal([2, 1, 0], buffer);
    }

    [Fact]
    public void RejectOverlapAcrossDifferentElementTypes()
    {
        int[] buffer = [2, 1, 0];
        int[] vals = [20, 10];
        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, short>(
            buffer.AsSpan(0, 2), MemoryMarshal.Cast<int, short>(buffer.AsSpan(1, 1))));
        Assert.Throws<ArgumentException>(() => IntroSort.Sort<short, int, int>(
            MemoryMarshal.Cast<int, short>(buffer.AsSpan(1, 1)), vals, buffer.AsSpan(0, 2)));
        Assert.Equal([2, 1, 0], buffer);
        Assert.Equal([20, 10], vals);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AdjacentSlicesAreIndependent(bool stable)
    {
        int[] buffer = [2, 1, 20, 10, 200, 100];
        if(stable)
            TimSort.Sort(buffer.AsSpan(0, 2), buffer.AsSpan(2, 2), buffer.AsSpan(4, 2));
        else
            IntroSort.Sort(buffer.AsSpan(0, 2), buffer.AsSpan(2, 2), buffer.AsSpan(4, 2));

        Assert.Equal([1, 2, 10, 20, 100, 200], buffer);
    }
}
