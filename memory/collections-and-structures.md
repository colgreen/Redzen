# Collections, buffers and structures

## Views of existing storage

[LightweightList](../Redzen/Collections/LightweightList.cs) exposes both a writable view of the live elements (`AsSpan`) and the entire backing array (`GetInternalArray`). That makes direct [sorting](sorting.md) and [searching](../Redzen/SearchUtils.cs) possible without copying. The class remarks explain why it remains after `CollectionsMarshal.AsSpan` became available for standard lists. It keeps a smaller API and the caller can supply or take the backing array.

A span still points to its original storage if the list resizes. Reacquire it after structural changes. `AddRange` delegates to `InsertRange`, which rejects a source overlapping the backing array. [IntStack](../Redzen/Collections/IntStack.cs) and [LightweightStack](../Redzen/Collections/LightweightStack.cs) expose live items from bottom to top. `Poke` replaces the top without changing depth. `TryPoke` returns false on an empty stack. Their error messages come from [resources](../Redzen/ExceptionMessages.resx).

**Open count boundary.** The two-argument `SetInternalArray` comments allow `count == items.Length`. The unsigned comparison rejects equality. Passing a two-element array and count 2 threw `ArgumentOutOfRangeException` during setup. The single-argument overload uses the full array. [LightweightListTests](../Redzen.Tests/Collections/LightweightListTests.cs) checks the full array via that overload and 7 of 10 via the other, leaving equality undecided.

## Rented arrays and random enumeration

[RentedArray<T>](../Redzen/Buffers/RentedArray.cs) is a disposable value type. It rents storage from the shared pool and exposes exactly the requested length. Copying the struct copies its reference to the same array. Keep one owner, initialise the elements you need and dispose once after the last use of the span. The [tests](../Redzen.Tests/Buffers/RentedArrayTests.cs) cover length and negative requests. [Histogram counts](numerics.md#histograms-and-pooled-counts) and [integer decoding](io.md#two-base64-formats) rent directly and illustrate why both initialisation and logical length matter.

[EnumerableUtils.RangeRandomOrder](../Redzen/Linq/EnumerableUtils.cs) rents a range of integers when enumeration starts. It picks a remaining index via [IRandomSource](../Redzen/Random/IRandomSource.cs), fills that slot with the last remaining value and yields the picked value. This omits half of a Fisher–Yates swap because the yielded item is no longer needed. The iterator returns the array in `finally` on completion or disposal.

**Open empty range.** The guard accepts count zero. The final `yield return arr[0]` is unconditional. Enumerating `RangeRandomOrder(10, 0, RandomDefaults.CreateRandomSource(0))` threw `IndexOutOfRangeException` on .NET 8. [EnumerableUtilsTests](../Redzen.Tests/Linq/EnumerableUtilsTests.cs) uses random counts that can include zero, but its helper calls `Min` and `Max` even for an empty result. There is no explicit expectation for zero. A random test can therefore fail intermittently.

## Fixed capacity and IDs

[CircularBuffer](../Redzen/Structures/CircularBuffer.cs) overwrites the oldest entry on overflow. The tail is the oldest entry (index zero, removed by `Dequeue`), and the head is the newest (removed by `Pop`). [Tests](../Redzen.Tests/Structures/CircularBufferTests.cs) cover length, wraparound and removal at each end. Two variants have additional bookkeeping.

- [KeyedCircularBuffer](../Redzen/Structures/KeyedCircularBuffer.cs) also indexes entries by key. Enqueue changes the ring before calling `Dictionary.Add`. A duplicate key still present in the dictionary can throw after that mutation. Duplicate handling and the state after rejection lack a dedicated test.
- [`CircularBufferWithStats<T>`](../Redzen/Structures/CircularBufferWithStats.cs) maintains a running sum and recomputes it on head wraparound to limit rounding drift. The [README project map](../README.md#redzen-project-map) shows the generic type introduced in `ef0d688`. The declaration uses `where T : struct, IBinaryFloatingPointIeee754<T>`. The XML summary still describes a non-generic buffer of `double` values.

**Open indexing and exhaustion rules.** The base indexer documentation describes a setter, but the declaration only has a getter. It checks the head only when the physical index wraps. With capacity 3 and only 42 enqueued, index 1 returned 0 at length 1 during setup. No second live item existed. Separately, [Int32Sequence.Next](../Redzen/Structures/Int32Sequence.cs) documents wrapping to zero at `int.MaxValue`. Its guard throws `InvalidOperationException` before returning that value. This matters for callers relying on ID continuity or uniqueness.

## Compact representations

- [BoolArray](../Redzen/Structures/BoolArray.cs) stores 32 bits per integer. Its public length includes rounded-up bits, which can be indexed. See [BoolArrayTests](../Redzen.Tests/Structures/BoolArrayTests.cs).
- [CompactIntegerList](../Redzen/Structures/Compact/CompactIntegerList.cs) groups sequential IDs into 1,024-bit chunks. Its stated use is storing search results. Ordered, distinct input appears to be assumed. Repeated IDs in one chunk set one bit while `Count` retains the input count. The constructor does not specify a duplicate policy.
- [FixedPointDecimal](../Redzen/Structures/Compact/FixedPointDecimal.cs) packs presence, sign and magnitude into 32 bits. The constructor and `Value` support six decimal places and a maximum magnitude of 1073.741823. The summary also mentions four places, as does the rescaling comment. No dedicated tests were found for either compact type.
