using Xunit;

namespace Redzen.Sorting;

public class SortOrderTests
{
    private readonly record struct Item(int Key, int Index) : IComparable<Item>
    {
        public int CompareTo(Item other) => Key.CompareTo(other.Key);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NullAndNaNRestrictionsApplyOnlyToKeys(bool stable)
    {
        double[] keys = [double.PositiveInfinity, 0, double.NegativeInfinity];
        string[] vals = [null, "zero", "low"];
        float[] wals = [1, float.NaN, -1];

        if(stable)
            TimSort.Sort<double, string, float>(keys, vals, wals);
        else
            IntroSort.Sort<double, string, float>(keys, vals, wals);

        Assert.Equal([double.NegativeInfinity, 0, double.PositiveInfinity], keys);
        Assert.Equal(["low", "zero", null], vals);
        Assert.Equal([-1, float.NaN, 1], wals);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(23)]
    [InlineData(24)]
    [InlineData(25)]
    [InlineData(31)]
    [InlineData(32)]
    [InlineData(33)]
    [InlineData(129)]
    [InlineData(1025)]
    public void TiedKeysKeepTheirRecords(int length)
    {
        int[] indices = Enumerable.Range(0, length).ToArray();
        int[] original = indices.Select(i => ((i * 7) + (i / 11)) % 5).ToArray();
        int[] order = indices.OrderBy(i => original[i]).ToArray();
        int[] sorted = order.Select(i => original[i]).ToArray();

        // The original index distinguishes objects that compare equal.
        Item[] items = indices.Select(i => new Item(original[i], i)).ToArray();
        TimSort.Sort<Item>(items);
        Assert.Equal(order.Select(i => new Item(original[i], i)), items);

        int[] keys = original.ToArray();
        int[] ids = indices.ToArray();
        TimSort.Sort<int, int>(keys, ids);
        Assert.Equal(sorted, keys);
        Assert.Equal(order, ids);

        keys = original.ToArray();
        ids = indices.ToArray();
        long[] payload = indices.Select(i => ~(long)i).ToArray();
        TimSort.Sort<int, int, long>(keys, ids, payload);
        Assert.Equal(sorted, keys);
        Assert.Equal(order, ids);
        Assert.Equal(order.Select(i => ~(long)i), payload);

        // IntroSort may reorder ties. Each original record must still occur once.
        keys = original.ToArray();
        ids = indices.ToArray();
        payload = indices.Select(i => ~(long)i).ToArray();
        IntroSort.Sort<int, int, long>(keys, ids, payload);
        Assert.Equal(sorted, keys);
        Assert.Equal(indices, ids.Order());
        Assert.Equal(keys, ids.Select(i => original[i]));
        Assert.Equal(payload, ids.Select(i => ~(long)i));
    }
}
