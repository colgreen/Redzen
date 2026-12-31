using Xunit;

namespace Redzen;

public class SearchUtilsTests
{
    [Fact]
    public void EverySubrangeUsesAbsoluteInsertionIndexes()
    {
        int[] values = [1, 3, 5, 7];
        var list = new List<int>(values);
        for(int start=0; start <= values.Length; start++)
        {
            for(int length=0; length <= values.Length - start; length++)
            {
                for(int key=0; key <= 8; key++)
                {
                    int expected = Array.BinarySearch(values, start, length, key);
                    Assert.Equal(expected, SearchUtils.BinarySearch(list, start, length, key, Compare));
                    Assert.Equal(expected, SearchUtils.BinarySearch<int, int>(values, start, length, key, Compare));
                }
            }
        }
    }

    [Fact]
    public void FullListAndSpanAgree()
    {
        int[] values = [1, 3, 5, 7];
        IList<int> list = values;
        for(int key=0; key <= 8; key++)
        {
            int expected = Array.BinarySearch(values, key);
            Assert.Equal(expected, SearchUtils.BinarySearch(list, key, Compare));
            Assert.Equal(expected, SearchUtils.BinarySearch(new List<int>(values), key, Compare));
            Assert.Equal(expected, SearchUtils.BinarySearch<int, int>(values.AsSpan(), key, Compare));
        }
    }

    [Fact]
    public void RejectInvalidRangeBeforeComparison()
    {
        var list = new List<int> { 1, 2 };
        Assert.Throws<ArgumentOutOfRangeException>("index", () =>
            SearchUtils.BinarySearch(list, -1, 0, 1, Compare));
        Assert.Throws<ArgumentOutOfRangeException>("length", () =>
            SearchUtils.BinarySearch(list, 1, -1, 1, Compare));
        Assert.Throws<ArgumentException>(() => SearchUtils.BinarySearch(list, 1, 2, 1, Compare));
        Assert.Throws<ArgumentException>(() => SearchUtils.BinarySearch(list, 3, 0, 1, Compare));
        Assert.Throws<ArgumentException>(() => SearchUtils.BinarySearch(list, 1, int.MaxValue, 1, Compare));
    }

    private static int Compare(int item, int key) => item.CompareTo(key);
}
