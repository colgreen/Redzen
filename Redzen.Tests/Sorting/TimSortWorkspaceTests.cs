using Xunit;

namespace Redzen.Sorting;

public class TimSortWorkspaceTests
{
    [Fact]
    public void RejectWorkspaceReferenceInsideAnotherWorkArray()
    {
        int[] keys = [2, 1];
        int[][] vals = [[20], [10]];
        int[] wals = [200, 100];
        int[] work = new int[2];
        int[][] workv = [new int[2], new int[2]];
        int[] original = workv[0];

        // Check both orders of the jagged array and the variable inside it.
        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, int[]>(keys, vals, ref workv[0], ref workv));
        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, int[], int>(
            keys, vals, wals, ref work, ref workv, ref workv[0]));
        Assert.Equal([2, 1], keys);
        Assert.Same(original, workv[0]);
    }

    [Fact]
    public void RejectWorkspaceReferenceInsideAnInput()
    {
        int[] keys = Enumerable.Range(0, 32).Reverse().ToArray();
        int[][] vals = new int[32][];
        int[][] workv = null;

        // Returning the new key workspace via vals[0] would overwrite a payload.
        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, int[]>(keys, vals, ref vals[0], ref workv));
        Assert.Equal(Enumerable.Range(0, 32).Reverse(), keys);
        Assert.All(vals, Assert.Null);
        Assert.Null(workv);
    }

    [Fact]
    public void RequireSeparateVariablesForTheReturnedArrays()
    {
        int[] keys = [2, 1];
        int[] vals = [20, 10];
        int[] work = null;
        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, int>(keys, vals, ref work, ref work));
        Assert.Null(work);
        Assert.Equal([2, 1], keys);
        Assert.Equal([20, 10], vals);
    }

    [Fact]
    public void ValidateWritableWorkArrayTypesBeforeChangingRuns()
    {
        int[] keys = [.. Enumerable.Range(16, 16).Reverse(), .. Enumerable.Range(0, 16)];
        int[] original = keys.ToArray();
        object[] vals = keys.Cast<object>().ToArray();
        int[] work = new int[16];
        object[] workv = new string[16];

        Assert.Throws<ArrayTypeMismatchException>(() => TimSort.Sort<int, object>(keys, vals, ref work, ref workv));
        Assert.Equal(original, keys);
        Assert.Equal(original, vals.Cast<int>());
    }

    [Fact]
    public void RejectWorkspaceOverlappingAnyInput()
    {
        int[] keys = [.. Enumerable.Range(16, 16), .. Enumerable.Range(0, 16)];
        int[] original = keys.ToArray();
        int[] vals = Enumerable.Range(100, 32).ToArray();
        int[] wals = Enumerable.Range(200, 32).ToArray();
        int[] work = keys;
        int[] workv = new int[32];
        int[] workw = new int[32];
        Assert.Throws<ArgumentException>(() => TimSort.Sort<int>(keys.AsSpan(1), ref work));
        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, int>(keys, vals, ref workv, ref work));
        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, int, int>(keys, vals, wals, ref workv, ref workw, ref work));

        work = wals;
        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, int, int>(keys, vals, wals, ref work, ref workv, ref workw));
        Assert.Same(wals, work);
        Assert.Equal(original, keys);
        Assert.Equal(Enumerable.Range(100, 32), vals);
        Assert.Equal(Enumerable.Range(200, 32), wals);
    }

    [Fact]
    public void RejectSharedWorkspaceBeforeMerging()
    {
        int[] keys = [.. Enumerable.Range(16, 16), .. Enumerable.Range(0, 16)];
        int[] original = keys.ToArray();
        int[] vals = Enumerable.Range(100, 32).ToArray();
        int[] wals = Enumerable.Range(200, 32).ToArray();
        int[] work = new int[16];
        int[] other = new int[16];
        int[] shared = work;

        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, int>(keys, vals, ref work, ref shared));
        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, int, int>(keys, vals, wals, ref work, ref shared, ref other));
        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, int, int>(keys, vals, wals, ref work, ref other, ref shared));
        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, int, int>(keys, vals, wals, ref other, ref work, ref shared));
        Assert.Equal(original, keys);
        Assert.Equal(Enumerable.Range(100, 32), vals);
        Assert.Equal(Enumerable.Range(200, 32), wals);
        Assert.Same(shared, work);
        Assert.Equal(new int[16], work);
    }

    [Fact]
    public void RequireAllWorkArraysOrNoneAndEqualLengths()
    {
        int[] keys = [2, 1];
        int[] vals = [20, 10];
        int[] wals = [200, 100];
        int[] empty = [];
        int[] missing = null;
        int[] one = [1];
        int[] two = [1, 2];
        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, int>(keys, vals, ref empty, ref missing));
        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, int>(keys, vals, ref missing, ref one));
        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, int>(keys, vals, ref one, ref two));
        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, int, int>(keys, vals, wals, ref one, ref two, ref missing));
        int[] other = [2];
        Assert.Throws<ArgumentException>(() => TimSort.Sort<int, int, int>(keys, vals, wals, ref one, ref other, ref two));
        Assert.Equal([2, 1], keys);
        Assert.Equal([20, 10], vals);
        Assert.Equal([200, 100], wals);
        Assert.Null(missing);
    }

    [Fact]
    public void EmptyArraysDoNotOverlap()
    {
        int[] keys = [2, 1];
        int[] vals = [20, 10];
        int[] a = Array.Empty<int>();
        int[] b = a;
        TimSort.Sort<int, int>(keys, vals, ref a, ref b);
        Assert.Equal([1, 2], keys);
        Assert.Equal([10, 20], vals);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void ReturnAndReuseArraysGrownDuringMerge(int spanCount)
    {
        int[] work = null;
        long[] workv = null;
        short[] workw = null;

        SortTwoRuns();
        Assert.True(work?.Length >= 512);
        if(spanCount >= 2)
            Assert.Equal(work.Length, workv?.Length);
        if(spanCount == 3)
            Assert.Equal(work.Length, workw?.Length);

        var keysBuffer = work;
        var valsBuffer = workv;
        var walsBuffer = workw;
        SortTwoRuns();
        Assert.Same(keysBuffer, work);
        Assert.Same(valsBuffer, workv);
        Assert.Same(walsBuffer, workw);

        void SortTwoRuns()
        {
            int[] keys = [.. Enumerable.Range(512, 512), .. Enumerable.Range(0, 512)];
            long[] vals = keys.Select(k => 1000L + k).ToArray();
            short[] wals = keys.Select(k => (short)~k).ToArray();

            if(spanCount == 1)
                TimSort.Sort<int>(keys, ref work);
            else if(spanCount == 2)
                TimSort.Sort<int, long>(keys, vals, ref work, ref workv);
            else
                TimSort.Sort<int, long, short>(keys, vals, wals, ref work, ref workv, ref workw);

            Assert.Equal(Enumerable.Range(0, keys.Length), keys);
            if(spanCount >= 2)
                Assert.Equal(keys.Select(k => 1000L + k), vals);
            if(spanCount == 3)
                Assert.Equal(keys.Select(k => (short)~k), wals);
        }
    }
}
