using Xunit;

namespace Redzen.Sorting;

public class TimSortWorkspaceTests
{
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
