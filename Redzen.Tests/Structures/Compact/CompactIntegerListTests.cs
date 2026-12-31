using Xunit;

namespace Redzen.Structures.Compact;

public class CompactIntegerListTests
{
    [Fact]
    public void CountMatchesDistinctEntriesAcrossChunkBoundaries()
    {
        Check([10, 10, 11]);
        Check([0, 31, 32, 32, 1023, 1024, 1024, 1025, 2048]);
    }

    [Fact]
    public void UnorderedInputIsPreserved()
    {
        Check([2, 1]);
        Check([3, 2000, 1, 3, 2000, -1, 1, 2]);
    }

    [Fact]
    public void SignedExtremesDoNotOverflowChunkBounds()
    {
        Check([int.MinValue, int.MinValue + 31, -1, 0, int.MaxValue - 1, int.MaxValue, int.MaxValue]);
    }

    [Fact]
    public void EmptyInputs()
    {
        Check([]);
        Assert.Empty(new CompactIntegerList(null));
        Assert.Empty(CompactIntegerList.EmptyList);
    }

    private static void Check(int[] input)
    {
        int[] original = input.ToArray();
        int[] expected = input.Distinct().Order().ToArray();
        var compact = new CompactIntegerList(input);
        Assert.Equal(original, input);
        Assert.Equal(expected.Length, compact.Count);
        Assert.Equal(expected, compact);

        using var reverse = compact.GetReverseEnumerator();
        for(int i=expected.Length - 1; i >= 0; i--)
        {
            Assert.True(reverse.MoveNext());
            Assert.Equal(expected[i], reverse.Current);
        }
        Assert.False(reverse.MoveNext());
    }
}
