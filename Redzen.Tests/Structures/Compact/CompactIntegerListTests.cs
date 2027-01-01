using System.Collections;
using System.Reflection;
using Xunit;

namespace Redzen.Structures.Compact;

public class CompactIntegerListTests
{
    const int ChunkSize = 1024;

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
    public void DenseRangeSpansMultipleChunks()
    {
        Check(Enumerable.Range(-25_000, 50_000).ToArray());
    }

    [Fact]
    public void SparseChunksCoverEveryBitPosition()
    {
        // Each chunk contains its base value and one offset, from 0 through 1023.
        int[] input = new int[2 * ChunkSize];
        for(int offset=0; offset < ChunkSize; offset++)
        {
            int baseValue = offset * ChunkSize;
            input[2 * offset] = baseValue;
            input[2 * offset + 1] = baseValue + offset;
        }

        Check(input);
    }

    [Fact]
    public void RandomisedInputsMatchSortedSet()
    {
        var rng = new System.Random(20270101);
        for(int i=0; i < 256; i++)
        {
            int[] input = new int[rng.Next(1, 257)];
            for(int j=0; j < input.Length; j++)
            {
                input[j] = rng.Next(5) switch
                {
                    0 => int.MinValue + rng.Next(2 * ChunkSize),
                    1 => int.MaxValue - rng.Next(2 * ChunkSize),
                    2 => (int)rng.NextInt64(int.MinValue, (long)int.MaxValue + 1),
                    3 when j > 0 => input[rng.Next(j)],
                    _ => rng.Next(-ChunkSize, ChunkSize)
                };
            }

            Check(input);
        }
    }

    [Fact]
    public void NonGenericEnumerationReturnsDistinctValuesInOrder()
    {
        IEnumerable compact = new CompactIntegerList([2048, 0, -1, 0, 32, 2048]);
        var actual = new List<int>();
        foreach(int value in compact)
            actual.Add(value);

        Assert.Equal(new int[] { -1, 0, 32, 2048 }, actual);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ValuesEndingAtIntMaxValueFitInOneChunk(bool duplicates)
    {
        int[] input = duplicates
            ? Enumerable.Repeat(int.MaxValue, ChunkSize).ToArray()
            : Enumerable.Range(int.MaxValue - ChunkSize + 1, ChunkSize).ToArray();
        var compact = Check(input);

        // An overflowing chunk bound can allocate a chunk per input value while
        // still returning the correct count and sequence. Check the storage directly.
        var field = typeof(CompactIntegerList).GetField(
            "_bitmapChunks", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field);
        var chunks = Assert.IsAssignableFrom<Array>(field.GetValue(compact));
        Assert.Single(chunks);
    }

    [Fact]
    public void EmptyInputs()
    {
        Check([]);
        Assert.Empty(new CompactIntegerList(null));
        Assert.Empty(CompactIntegerList.EmptyList);
    }

    private static CompactIntegerList Check(int[] input)
    {
        int[] original = input.ToArray();
        int[] expected = new SortedSet<int>(input).ToArray();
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
        return compact;
    }
}
