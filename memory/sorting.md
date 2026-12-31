# Sorting and parallel values

## Choosing a sort

- [TimSort.Sort](../Redzen/Sorting/TimSort.cs) is the public entry point for stable sorting with a key span and zero, one or two aligned spans. Each move must preserve the complete record. With keys `[3, 1, 3]` and values `[A, B, C]`, the result should be `[1, 3, 3]` with `[B, A, C]`. Keeping A before C is the stability requirement.
- [IntroSort.Sort](../Redzen/Sorting/IntroSort.cs) handles two accompanying value spans, which its comments identify as the reason for the helper. It explicitly excludes null and NaN keys. [IntroSortOfKVW](../Redzen/Sorting/IntroSortOfKVW.cs) switches to heapsort at the depth limit and handles small partitions separately. The threshold is 24 although the adjacent comment discusses 16. No measurement justifying the current value was found during setup. See [IntroSortKVWTests](../Redzen.Tests/Sorting/IntroSortKVWTests.cs).
- [SortUtils.SortUnstable](../Redzen/Sorting/SortUtils.cs) deliberately randomises ties. It sorts first, then [shuffles](../Redzen/SpanUtils.cs) each contiguous equal group using the caller's source. The comments explain that shuffling the entire input up front would discard partial order. [SortUtilsTests](../Redzen.Tests/Sorting/SortUtilsTests.cs) covers both comparison overloads.

The [README project map](../README.md#redzen-project-map) lists the public methods `TimSort.Sort` and `IntroSort.Sort`. The [sensor example](../README.md#sort-related-arrays-together) calls `TimSort.Sort<int, string, int>(times, sensors, values)`. Commits `5d00172` and `7f618fc` moved the type parameters from the classes to the methods in July 2022. The generic classes are now internal. The refactor also matters for the [open TimSort notice question](build-and-package.md#timsort-notices).

## Following a three-span sort

[TimSortOfKVW.Sort](../Redzen/Sorting/TimSortOfKVW.cs) identifies ascending or strictly descending runs and reverses descending runs together with their values. Strict descent prevents reversal of ties. Below `MIN_MERGE` (32), insertion sort finishes the job. For larger spans it extends short runs, pushes them onto a fixed-size stack and merges adjacent runs. [TimSortUtils](../Redzen/Sorting/TimSortUtils.cs) computes minimum run length and the left and right insertion positions used for galloping. [TimSort.txt](../Redzen/Sorting/TimSort.txt) explains the original algorithm. The C# insertion sort comments record a measured preference for simple insertion over binary insertion.

The pending runs must remain adjacent. The length invariants restored by `MergeCollapse` require each older run to exceed the sum of the next two and the penultimate run to exceed the last. The code checks one triple deeper as well as the top triple. Stack sizing, the collapse conditions and `MIN_MERGE` are coupled. The constructor explains why the implementation uses the invariant fix and a bounded stack. Review the [keys-only](../Redzen/Sorting/TimSortOfK.cs) and [key/value](../Redzen/Sorting/TimSortOfKV.cs) copies alongside the three-span version.

[TimSortStackSizeTest](../Redzen.Tests/Sorting/TimSortStackSizeTest.cs) creates runs designed to trigger a historical stack overrun. [The larger test](../Redzen.Tests/Sorting/TimSortStackSizeTest2.cs) is skipped by default. [TimSortKVWTests.Sort_LongRandomArrays](../Redzen.Tests/Sorting/TimSortKVWTests.cs) checks ascending keys and each value's offset from its key. Equal keys have identical offsets, so this check cannot detect a swap of tied records. Distinct original positions would distinguish them.

## Reusing workspace

**Open allocation discrepancy.** The [public remarks](../Redzen/Sorting/TimSort.cs) say that arrays supplied by reference grow to the required size for future calls. In the multi-span overloads they must be all null or all supplied at equal lengths. Each constructor can assign initial storage through the references. Later `EnsureCapacity` calls replace private arrays without copying the new references back to the caller.

On .NET 8, sorting two ascending runs `512..1023` followed by `0..511` with `TimSort.Sort<int>(data, ref work)` and initially null work returned sorted data and a 256-element work array. Merging these runs needs temporary space for 512 elements. Repeating the operation can therefore allocate again. This affects the interpretation of [benchmarks that reuse work arrays](../Redzen.Benchmarks/Sorting/TimSortBenchmarks.cs). Whether returning the largest allocation is a required guarantee remains open.
