# Collections, buffers and structures

## Views of existing storage

[LightweightList](../Redzen/Collections/LightweightList.cs) exposes both a writable view of the live elements (`AsSpan`) and the entire backing array (`GetInternalArray`). That makes direct [sorting](sorting.md) and [searching](../Redzen/SearchUtils.cs) possible without copying. The class remarks explain why it remains after `CollectionsMarshal.AsSpan` became available for standard lists. It keeps a smaller API and the caller can supply or take the backing array.

A span still points to its original storage if the list resizes. Reacquire it after structural changes. `AddRange` delegates to `InsertRange`, which rejects a source overlapping the backing array. [IntStack](../Redzen/Collections/IntStack.cs) and [LightweightStack](../Redzen/Collections/LightweightStack.cs) expose live items from bottom to top. `Poke` replaces the top without changing depth. `TryPoke` returns false on an empty stack. Their error messages come from [resources](../Redzen/ExceptionMessages.resx).

**Count boundary.** Batch 5 accepts `count == items.Length` as documented by `SetInternalArray`. Previously both length 2 with count 2 and length zero with count zero threw. [LightweightListTests](../Redzen.Tests/Collections/LightweightListTests.cs) checks full and partial backing arrays, growth and unchanged storage after rejection of negative or excessive counts.

**Owner decision · 31 December 2026.** Both setters now reject covariant reference arrays with `ArgumentException` before changing the list. Previously a `string[]` backing a `LightweightList<object>` allowed reads but `AsSpan()` failed. `Add(2)` increased the count before throwing. With ["a","b","c"] and count 2, `Insert(0, 3)` left ["a","a"] live. Early rejection preserves the supplied storage and avoids a type check on every insertion.

**Owner decision · 31 December 2026.** On a one-item list, `AsSpan(1, 1)` and `RemoveRange(1, 1)` now throw `ArgumentException` for the combined range. Callers catching the previous `AggregateException` need to adapt. Negative arguments still give `ArgumentOutOfRangeException`. An empty two-argument range at the end remains valid. The single-argument `AsSpan(0)` on an empty list still throws, as tested.

[SearchUtils.BinarySearch](../Redzen/SearchUtils.cs) on a subrange returns the complement of the end of the **range** for a high miss. Searching `[1,2,3,4]` at index 1, length 1 for 10 returned `~2`. The XML incorrectly described `~list.Count`. Length −1 at index 1 returned `~1`. Batch 5 now checks the range before calculating the last index. [SearchUtilsTests](../Redzen.Tests/SearchUtilsTests.cs) compares every subrange of [1,3,5,7] with `Array.BinarySearch` and checks whole-list and span overloads.

## Rented arrays and random enumeration

[RentedArray<T>](../Redzen/Buffers/RentedArray.cs) is a disposable value type. It rents storage from the shared pool and exposes exactly the requested length. Copying the struct copies its reference to the same array. Keep one owner, initialise the elements you need and dispose once after the last use of the span. The [tests](../Redzen.Tests/Buffers/RentedArrayTests.cs) cover length, negative requests and the default value. [Histogram counts](numerics.md#histograms-and-pooled-counts) and [integer decoding](io.md#two-base64-formats) rent directly and illustrate why both initialisation and logical length matter.

**Decision · 31 December 2026.** The owner chose to retain the lightweight struct and document single ownership. A shared owner would add overhead to each rental. Disposing `default(RentedArray<int>)` now does nothing and the default span is empty. Previously disposal threw `ArgumentNullException`.

**Overlapping rentals observed.** In a separate .NET 8 process, copy a three-element rental of a fresh struct type, dispose both copies, then rent two more of that size and type. Their spans overlapped. Writing 123 to one was visible through the other. Guarding only one struct copy cannot protect other copies. [HistogramData](numerics.md#bin-boundaries-and-lifetime) guards against repeated disposal on a reference type. Isolate tests that return an array twice so the shared pool cannot affect other tests.

[EnumerableUtils.RangeRandomOrder](../Redzen/Linq/EnumerableUtils.cs) rents a range of integers when enumeration starts. It picks a remaining index via [IRandomSource](../Redzen/Random/IRandomSource.cs), fills that slot with the last remaining value and yields the picked value. This omits half of a Fisher–Yates swap because the yielded item is no longer needed. The iterator returns the array in `finally` on completion or disposal.

**Empty range.** At count zero the final `yield return arr[0]` previously threw. Batch 5 returns before renting. [EnumerableUtilsTests](../Redzen.Tests/Linq/EnumerableUtilsTests.cs) checks that empty and singleton ranges consume no draws at 10 and both integer extremes. The shared check skips `Min` and `Max` for empty results, which the random tests can also generate. Negative counts and overflowing ranges still throw during enumeration.

## Fixed capacity and IDs

[CircularBuffer](../Redzen/Structures/CircularBuffer.cs) overwrites the oldest entry on overflow. The tail is the oldest entry (index zero, removed by `Dequeue`), and the head is the newest (removed by `Pop`). [Tests](../Redzen.Tests/Structures/CircularBufferTests.cs) cover length, wraparound and removal at each end. Two variants have additional bookkeeping.

- [KeyedCircularBuffer](../Redzen/Structures/KeyedCircularBuffer.cs) also indexes entries by key. Batch 5 checks for a duplicate before eviction and updates the lookup before changing the ring. A full buffer can reuse the evicted key. [Tests](../Redzen.Tests/Structures/KeyedCircularBufferTests.cs) cover both enqueue forms, rejection of duplicate and null keys, eviction and removal.
- [`CircularBufferWithStats<T>`](../Redzen/Structures/CircularBufferWithStats.cs) maintains a running sum and recomputes it on head wraparound to limit rounding drift. The [README project map](../README.md#redzen-project-map) shows the generic type introduced in `ef0d688`. The declaration uses `where T : struct, IBinaryFloatingPointIeee754<T>`. The XML now describes the generic buffer.

**Indexing.** Batch 5 requires positive capacity for both the base and keyed buffer. The getter checks live bounds before wrapping and reports an empty buffer separately. Earlier, capacity 3 with just 42 enqueued returned 0 at index 1. The XML has been corrected to describe a getter.

**ID exhaustion.** [Int32Sequence.Next](../Redzen/Structures/Int32Sequence.cs) throws `InvalidOperationException` when `Peek` reaches `int.MaxValue`. Batch 5 corrects the XML that promised a wrap to zero. Keep the existing implementation to avoid silently issuing IDs twice. [Tests](../Redzen.Tests/Structures/Int32SequenceTests.cs) require repeated failure until explicitly reset.

### Ring state after removal or rejection

- With capacity 3 enqueue 42 and 47, then pop. Reading index 1 still returned 47. With capacity 1 and one item, index 1 returned the live item again. Capacity 0 was accepted, the first enqueue threw and `Length` became 1. The [regressions](../Redzen.Tests/Structures/CircularBufferTests.cs) also check a partial wrapped buffer after dequeue.
- With keyed capacity 2, enqueue `(A,1)`, `(B,2)`, then `(B,3)`. The last call threw `ArgumentException` after evicting A. The base view contained `[(B,2),(B,3)]` and lookup returned 2. Popping removed the lookup for the remaining B. Capacity 3 also retained the rejected item. A null key on the first enqueue also left length 1. These failures were reproduced before the batch 5 correction.
- With stats capacity 3, enqueue `1e16` and 1, then dequeue. The remaining value was 1 but sum and mean were 0. With NaN instead of `1e16` both stayed NaN. Subtracting cannot recover lost precision or remove NaN. Batch 5 uses a [compensated double sum](../Redzen/Numerics/CompensatedSum.cs) and scales by a power of two on intermediate overflow. Recompute on wrap and after removing a non-finite value or removing from a scaled sum. A single remaining value is read again. This limits drift without promising exact real arithmetic. [Regressions](../Redzen.Tests/Structures/CircularBufferWithStatsTests.cs) cover both ends, overwrite, 65,536 Half ones, two maximum doubles and recovery of subnormals. Before and after the change, 150,000 small integer operations with distinct keys across capacities 2–16 agreed with a list model for live data, length, sum and mean.

## Compact representations

- [BoolArray](../Redzen/Structures/BoolArray.cs) stores 32 bits per integer. Its public length includes rounded-up bits, which can be indexed. See [BoolArrayTests](../Redzen.Tests/Structures/BoolArrayTests.cs).
- [CompactIntegerList](../Redzen/Structures/Compact/CompactIntegerList.cs) groups sequential IDs into 1,024-bit chunks. Its stated use is storing search results. Each bit represents one distinct ID. Batch 5 counts distinct values during construction. Ordered input uses the supplied list directly. Unordered input is sorted on a copy. This preserves the bitmap's ascending enumeration while accepting non-sequential input without changing caller storage.
- [FixedPointDecimal](../Redzen/Structures/Compact/FixedPointDecimal.cs) packs presence, sign and magnitude into 32 bits. The constructor and `Value` support six decimal places and a maximum magnitude of 1073.741823. The summary also mentions four places, as does the rescaling comment.

**Integer list checks.** `[10,10,11]` reported count 3 but yielded `[10,11]` and `[11,10]` in reverse. `[2,1]` threw `IndexOutOfRangeException` and `[1,3,2]` was reordered. The previous chunk limit could also overflow near `int.MaxValue`, allowing duplicates to occupy separate chunks. Use a 64-bit end position. [Tests](../Redzen.Tests/Structures/Compact/CompactIntegerListTests.cs) cover these cases, both signed extremes and offsets 31/32 and 1,023/1,024 in both directions.

**Bit length.** Batch 5 rejects `BoolArray` requests above 2,147,483,616 bits before rounding or allocating. In a separate .NET 8 process, wrapping 2²⁶ words gave length −2,147,483,648 before the change and now throws `ArgumentOutOfRangeException` for `dataArray`. The routine tests check invalid bit counts without supplying a large array. Both bit flip loops now test lengths 0–257 instead of repeating length 123.

### Fixed-point ordering and parsing

On .NET 8, `FixedPointDecimal.Compare(new(-2m), new(-1m))` returned **1**. All four relational operators use this comparison. Moving the stored sign bit into the high bit of an integer keeps negative magnitudes in ascending order. Batch 5 negates the magnitude before comparing. [FixedPointDecimalTests](../Redzen.Tests/Structures/Compact/FixedPointDecimalTests.cs) compares all six operators and the comparison sign with nullable decimal order for 81 pairs, including null, signed extremes and the smallest non-zero magnitudes.

Both `TryParse` and `TryParseTruncate` threw `IndexOutOfRangeException` on `"."` and `".5"` because they index the empty integer part. Both accepted `"+"` as zero and `"-+1"` as −1. The truncating method accepted `"1.123456junk"` as 1.123456, clamped `"4294"` to 1073.741823 but returned false for `"4295"` and `"-5000"`. It drops the extra suffix before checking digits and parses the scaled integer as `uint` before clamping. Its XML promises clamping and four fractional places, while `"1.1234567"` retained six. Decide the grammar and scale explicitly.
