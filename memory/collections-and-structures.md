# Collections, buffers and structures

## Views of existing storage

[LightweightList](../Redzen/Collections/LightweightList.cs) exposes both a writable view of the live elements (`AsSpan`) and the entire backing array (`GetInternalArray`). That makes direct [sorting](sorting.md) and [searching](../Redzen/SearchUtils.cs) possible without copying. The class remarks explain why it remains after `CollectionsMarshal.AsSpan` became available for standard lists. It keeps a smaller API and the caller can supply or take the backing array.

A span still points to its original storage if the list resizes. Reacquire it after structural changes. `AddRange` delegates to `InsertRange`, which rejects a source overlapping the backing array. [IntStack](../Redzen/Collections/IntStack.cs) and [LightweightStack](../Redzen/Collections/LightweightStack.cs) expose live items from bottom to top. `Poke` replaces the top without changing depth. `TryPoke` returns false on an empty stack. Their error messages come from [resources](../Redzen/ExceptionMessages.resx).

**Open count boundary.** The two-argument `SetInternalArray` comments allow `count == items.Length`. The unsigned comparison rejects equality. Passing a two-element array and count 2 threw `ArgumentOutOfRangeException` during setup. The single-argument overload uses the full array. [LightweightListTests](../Redzen.Tests/Collections/LightweightListTests.cs) checks the full array via that overload and 7 of 10 via the other, leaving equality undecided.

**Other .NET 8 boundaries.** `SetInternalArray([], 0)` also throws. On a `LightweightList<object>`, `SetInternalArray(new string[] { "a", "b" }, 1)` succeeds through array covariance. `AsSpan()` then throws `ArrayTypeMismatchException`, as does `Add(2)`, which leaves `Count` at 2. Rejecting incompatible backing arrays up front would prevent publishing a count for a failed write. Check both setters. The separate test expecting `AsSpan(0)` to throw on an empty list is explicit.

There is also a loss of live data. With a three-string backing array `["a","b","c"]` and count 2, `Insert(0, 3)` on the object list shifted the entries before throwing. The list now held `["a","a"]`. Check both contents and count after rejection. On a separate one-item list, `AsSpan(1, 1)` and `RemoveRange(1, 1)` threw `AggregateException` for an invalid range. Review exception compatibility before standardising these checks.

[SearchUtils.BinarySearch](../Redzen/SearchUtils.cs) on a subrange returns the complement of the end of the **range** for a high miss. Searching `[1,2,3,4]` at index 1, length 1 for 10 returned `~2`. Its XML describes `~list.Count`. Invalid ranges lack consistent validation, for example length −1 at index 1 returned `~1`. Preserve the distinction between whole-list and subrange insertion positions.

## Rented arrays and random enumeration

[RentedArray<T>](../Redzen/Buffers/RentedArray.cs) is a disposable value type. It rents storage from the shared pool and exposes exactly the requested length. Copying the struct copies its reference to the same array. Keep one owner, initialise the elements you need and dispose once after the last use of the span. The [tests](../Redzen.Tests/Buffers/RentedArrayTests.cs) cover length, negative requests and the default value. [Histogram counts](numerics.md#histograms-and-pooled-counts) and [integer decoding](io.md#two-base64-formats) rent directly and illustrate why both initialisation and logical length matter.

**Decision · 31 December 2026.** The owner chose to retain the lightweight struct and document single ownership. A shared owner would add overhead to each rental. Disposing `default(RentedArray<int>)` now does nothing and the default span is empty. Previously disposal threw `ArgumentNullException`.

**Overlapping rentals observed.** In a separate .NET 8 process, copy a three-element rental of a fresh struct type, dispose both copies, then rent two more of that size and type. Their spans overlapped. Writing 123 to one was visible through the other. Guarding only one struct copy cannot protect other copies. [HistogramData](numerics.md#bin-boundaries-and-lifetime) guards against repeated disposal on a reference type. Isolate tests that return an array twice so the shared pool cannot affect other tests.

[EnumerableUtils.RangeRandomOrder](../Redzen/Linq/EnumerableUtils.cs) rents a range of integers when enumeration starts. It picks a remaining index via [IRandomSource](../Redzen/Random/IRandomSource.cs), fills that slot with the last remaining value and yields the picked value. This omits half of a Fisher–Yates swap because the yielded item is no longer needed. The iterator returns the array in `finally` on completion or disposal.

**Open empty range.** The guard accepts count zero. The final `yield return arr[0]` is unconditional. Enumerating `RangeRandomOrder(10, 0, RandomDefaults.CreateRandomSource(0))` threw `IndexOutOfRangeException` on .NET 8. [EnumerableUtilsTests](../Redzen.Tests/Linq/EnumerableUtilsTests.cs) uses random counts that can include zero, but its helper calls `Min` and `Max` even for an empty result. There is no explicit expectation for zero. A random test can therefore fail intermittently.

## Fixed capacity and IDs

[CircularBuffer](../Redzen/Structures/CircularBuffer.cs) overwrites the oldest entry on overflow. The tail is the oldest entry (index zero, removed by `Dequeue`), and the head is the newest (removed by `Pop`). [Tests](../Redzen.Tests/Structures/CircularBufferTests.cs) cover length, wraparound and removal at each end. Two variants have additional bookkeeping.

- [KeyedCircularBuffer](../Redzen/Structures/KeyedCircularBuffer.cs) also indexes entries by key. Batch 5 checks for a duplicate before eviction and updates the lookup before changing the ring. A full buffer can reuse the evicted key. [Tests](../Redzen.Tests/Structures/KeyedCircularBufferTests.cs) cover both enqueue forms, rejection of duplicate and null keys, eviction and removal.
- [`CircularBufferWithStats<T>`](../Redzen/Structures/CircularBufferWithStats.cs) maintains a running sum and recomputes it on head wraparound to limit rounding drift. The [README project map](../README.md#redzen-project-map) shows the generic type introduced in `ef0d688`. The declaration uses `where T : struct, IBinaryFloatingPointIeee754<T>`. The XML now describes the generic buffer.

**Indexing.** Batch 5 requires positive capacity for both the base and keyed buffer. The getter checks live bounds before wrapping and reports an empty buffer separately. Earlier, capacity 3 with just 42 enqueued returned 0 at index 1. The XML has been corrected to describe a getter.

**ID exhaustion.** [Int32Sequence.Next](../Redzen/Structures/Int32Sequence.cs) documents wrapping to zero at `int.MaxValue`. Its guard throws `InvalidOperationException` before returning that value. This matters for callers relying on ID continuity or uniqueness.

### Ring state after removal or rejection

- With capacity 3 enqueue 42 and 47, then pop. Reading index 1 still returned 47. With capacity 1 and one item, index 1 returned the live item again. Capacity 0 was accepted, the first enqueue threw and `Length` became 1. The [regressions](../Redzen.Tests/Structures/CircularBufferTests.cs) also check a partial wrapped buffer after dequeue.
- With keyed capacity 2, enqueue `(A,1)`, `(B,2)`, then `(B,3)`. The last call threw `ArgumentException` after evicting A. The base view contained `[(B,2),(B,3)]` and lookup returned 2. Popping removed the lookup for the remaining B. Capacity 3 also retained the rejected item. A null key on the first enqueue also left length 1. These failures were reproduced before the batch 5 correction.
- With stats capacity 3, enqueue `1e16` and 1, then dequeue. The remaining value was 1 but sum and mean were 0. With NaN instead of `1e16` both stayed NaN. Subtracting cannot recover lost precision or remove NaN. Batch 5 uses a [compensated double sum](../Redzen/Numerics/CompensatedSum.cs) and scales by a power of two on intermediate overflow. Recompute on wrap and after removing a non-finite value or removing from a scaled sum. A single remaining value is read again. This limits drift without promising exact real arithmetic. [Regressions](../Redzen.Tests/Structures/CircularBufferWithStatsTests.cs) cover both ends, overwrite, 65,536 Half ones, two maximum doubles and recovery of subnormals. Before and after the change, 150,000 small integer operations with distinct keys across capacities 2–16 agreed with a list model for live data, length, sum and mean.

## Compact representations

- [BoolArray](../Redzen/Structures/BoolArray.cs) stores 32 bits per integer. Its public length includes rounded-up bits, which can be indexed. See [BoolArrayTests](../Redzen.Tests/Structures/BoolArrayTests.cs).
- [CompactIntegerList](../Redzen/Structures/Compact/CompactIntegerList.cs) groups sequential IDs into 1,024-bit chunks. Its stated use is storing search results. Ordered, distinct input appears to be assumed. Repeated IDs in one chunk set one bit while `Count` retains the input count. The constructor does not specify a duplicate policy.
- [FixedPointDecimal](../Redzen/Structures/Compact/FixedPointDecimal.cs) packs presence, sign and magnitude into 32 bits. The constructor and `Value` support six decimal places and a maximum magnitude of 1073.741823. The summary also mentions four places, as does the rescaling comment. No dedicated tests were found for either compact type.

**Integer list checks.** `[10,10,11]` reported count 3 but yielded `[10,11]` and `[11,10]` in reverse. `[2,1]` threw `IndexOutOfRangeException` and `[1,3,2]` was reordered. Require ordered distinct inputs or define how to handle the others. Check the 31/32 and 1,023/1,024 offsets in both directions. Separately, by inspection, rounding a `BoolArray` request above 2,147,483,616 bits up to the next word makes `Length` overflow an `int`. Check the word-array overload too. No large allocation was required to identify the limit.

### Fixed-point ordering and parsing

On .NET 8, `FixedPointDecimal.Compare(new(-2m), new(-1m))` returned **1**. All four relational operators use this comparison. Moving the stored sign bit into the high bit of an integer keeps negative magnitudes in ascending order. Compare with native decimals across negative pairs, mixed signs, zero and the endpoints. Keep the current null ordering distinct from comparisons of present values.

Both `TryParse` and `TryParseTruncate` threw `IndexOutOfRangeException` on `"."` and `".5"` because they index the empty integer part. Both accepted `"+"` as zero and `"-+1"` as −1. The truncating method accepted `"1.123456junk"` as 1.123456, clamped `"4294"` to 1073.741823 but returned false for `"4295"` and `"-5000"`. It drops the extra suffix before checking digits and parses the scaled integer as `uint` before clamping. Its XML promises clamping and four fractional places, while `"1.1234567"` retained six. Decide the grammar and scale explicitly.
