# Bug review for Redzen 17.0.0

**Completed locally · 31 December 2026.** The [review at `e46e3d1`](../../build-and-package.md#single-package-release-baseline) led to eight batches. The owner selected 17.0.0 for one .NET 8 package. [Release verification](../../build-and-package.md#redzen-1700) is complete. Publication remains a separate decision.

## Batches

The owner approved batches with separate commits for each tested fix. Compatible fixes were delegated. Decisions on breaking behaviour and seeded changes are recorded below and in the [upgrade guide](../../../README.md#upgrading-from-1600).

| Batch | Scope | Status |
| --- | --- | --- |
| 1. File creation | `FileByteArray` lengths, initialisation, replacement and handle lifetime | Done · 592 passed, 1 skipped |
| 2. Streams and Base64 | `MemoryBlockStream`, stream fuzzer, integer decoding and encoder disposal | Done · 622 passed, 1 skipped |
| 3. Histograms and rentals | Counts, bounds, lookup, automatic bins and pool ownership | Done · 636 passed, 1 skipped |
| 4. Random sources and sampling | XorShift, stack limits, Box-Muller, discrete and uniform draws, HighRes and endpoint tests | Done · 682 passed, 1 skipped |
| 5. Collections and structures | Circular buffers, lists, random ranges, search, IDs, compact storage and fixed-point decimals | Done · 761 passed, 1 skipped |
| 6. Numerical helpers | `MathSpan`, scalar and vector agreement, `FloatUtils` and primes | Done · 795 passed, 1 skipped |
| 7. Sorting and benchmarks | Span overlap, workspace, ordering and stability tests, single-precision workloads | Done · 832 passed, 1 skipped |
| 8. Release verification | Full suite, compatibility review, package contents and consumer examples | Done · 835 passed, 1 skipped |

Each batch concluded with a [Release build and full suite](../../../AGENTS.md#checks-from-the-solution-root). The single skip is the deliberate 4 GB allocation. See the subject notes for reproductions, regressions and decisions.

The following tables preserve baseline findings and the acceptance checks used to guide the fixes. The current behaviour is described in the linked subject notes.

**Known** marks earlier project findings. **New** marks additional bugs or newly demonstrated consequences. The links give the reproductions, source and tests. Stack and very large allocation risks come from inspection.

## Protect data and prevent hangs and crashes

| Area | What goes wrong | Acceptance check |
| --- | --- | --- |
| [FileByteArray](../../io.md#file-creation-and-replacement) | **Known** — Length 16,385 truncated the file then threw. **New** — So did −1. Failed constructors held exclusive handles. | **Fixed in batch 1.** Check exact length, zero fill, preservation after failure, immediate reopening and the 32-bit limit. |
| [MemoryBlockStream](../../io.md#truncated-bytes-can-reappear) | **Known** — An empty write after a seek can leave missing storage. **New** — Truncate `[1,2,3,4]` to one byte, seek to 3 and write 9. Old bytes 2 and 3 reappear. | Require `[1,0,0,9]`. Compare reads, copies, position and length with `MemoryStream` across blocks, with and without `Trim`, for byte, array, span and empty writes. |
| [Base64 integer decoding](../../io.md#two-base64-formats) | **Known** — Reads can exceed the decoded prefix. **New** — The same truncated `AQ==` returned 7 or 42 from a previous rental. The count drives allocation before validation. | Restrict reads to `bytesWritten`. Reject invalid counts before allocating and reject incomplete integers. Preserve valid round trips, including negative integers. |
| [Base64 output](../../io.md#two-base64-formats) | **Known** — Repeated disposal can emit padding twice. **New** — A failed final write leaves an owned destination open. | Finalise each partial group once. Check intermediate flush, both `leaveOpen` values, repeated disposal and a failed final write. |
| [Histogram counts and lookup](../../numerics.md#histograms-and-pooled-counts) | **Known** — Stale counters and invalid maximum and constant lookups. **New** — Three builds for `[0,1]` gave totals 2, 4 and 6. A preceding random range can even cause a negative frequency. | Start counters at zero. Assert each count and the total regardless of pool contents. Maximum belongs in the final bin, a constant in bin 0. Check [bounds and automatic bin counts](../../numerics.md#bin-boundaries-and-lifetime) as well. |
| [Pool ownership](../../collections-and-structures.md#rented-arrays-and-random-enumeration) | **New** — Disposing a histogram twice or disposing two copies of `RentedArray<T>` can give independent live callers the same storage. | Test in an isolated process. Histogram disposal is now idempotent. Live results have independent storage. **Agreed and implemented for the struct.** Document single ownership and make default disposal safe. |
| [KeyedCircularBuffer](../../collections-and-structures.md#ring-state-after-removal-or-rejection) | **Known** — Enqueue mutates the ring before detecting a duplicate. **New** — With A and B present, rejecting a second B evicted A and left two Bs. | Check both enqueue forms at partial and full capacity, including reuse of the key due for eviction. Rejection must leave contents, length and lookup intact. |
| [LightweightList](../../collections-and-structures.md#views-of-existing-storage) | **New** — With a `string[]` backing an object list, a failed insert replaced `[a,b]` with `[a,a]`. A failed add can increase the count. | Reject incompatible backing storage before mutation. Check both setters, add and insert. Verify count and contents after rejection. |
| [Caller-sized stack allocations](../../random-and-sampling.md#stack-usage-tied-to-caller-input) | **Known by inspection** — Sampling one of a million requests 4 MB on the stack. **New by inspection** — Seed-source allocation grows with rounded concurrency and its byte count can overflow. | Bound stack use and check sizes before allocation. Cover both sampling overloads, empty and large populations, uniqueness and concurrency limits. No stack overflow was induced. |
| [XorShiftRandom.NextBytes](../../random-and-sampling.md#half-precision-on-the-legacy-generator) | **New** — On the obsolete generator, 20 two-byte or three-byte fills led to all-zero draws for seeds 0–99. By inspection this can hang Box-Muller. | Preserve the full state word after partial writes. Compare byte prefixes and subsequent draws with whole-word controls, including after reset. Record the seeded output change. |

## Correct results for ordinary and boundary inputs

| Area | What goes wrong | Acceptance check |
| --- | --- | --- |
| [DiscreteDistribution](../../random-and-sampling.md#finite-weights-can-produce-invalid-distributions) | **New** — Two finite maximum weights become two zeroes. With `Half`, a zero-weight item can win and 2,048 of 4,096 equally weighted labels are unreachable. | Test Half, float and double, extreme sums, labels and removal. Keep probabilities finite and normalised. Check cumulative rounding and every Half threshold. Use wider thresholds for Half and large float populations. |
| [Stateless Box-Muller](../../random-and-sampling.md#what-stateless-means-for-box-muller) | **Known** — A spare draw from the previous source is returned. **New** — Reinitialising the same source also leaves the spare intact. | Use only the supplied source across scalar, `out` and span calls for both precisions. Test source changes and resets. Keep the source-owning sampler's caching decision separate. |
| [Scaled uniforms and HighRes](../../random-and-sampling.md#range-boundaries) | **New** — Sampling in `[1,2)` can return 2. Wide finite intervals can return infinity. A scripted HighRes fraction of 2⁻¹⁰¹² becomes zero. | Check signed and unsigned ranges, subnormals, scalar and span paths for float and double. Test the low end independently of the disputed HighRes upper endpoint. |
| [MathSpan](../../numerics.md#overflow-and-scalar-agreement) | **New** — Median of two `int.MaxValue` values is −1. Floating medians overflow, squared error can be negative and the mean of 4,096 Half ones is 0.5. | Test representable results across numeric types. Retain −0.5 for the two signed long extremes. Check odd lengths, opposite signs, vector cutoffs and tails. Widen or compensate intermediate arithmetic. |
| [FixedPointDecimal](../../collections-and-structures.md#fixed-point-ordering-and-parsing) | **New** — −2 compares greater than −1. Both parsers throw for `"."`. The truncating parser accepts junk and clamps 4294 but rejects 4295. | Match decimal order in all four operators, preserve null ordering and test signed limits. Specify malformed input and confirm six places given the **known** four-place comments. |
| [Histogram boundaries](../../numerics.md#bin-boundaries-and-lifetime) | **New** — With ten bins, 0.6 lands in bin 5 even though bin 6 starts at 0.6. Automatic sizing gives seven bins for 64 points. Extreme finite ranges can throw inside indexing. | Make bounds, counts and lookup agree at each boundary and its neighbours. Handle perfect cubes exactly. Define invalid counts and unrepresentable intervals. |
| [PrimeUtils](../../numerics.md#prime-helper-boundaries) | **Known** — 1 counts as prime and ceilings 710–718 throw. **New** — Negative odd values also pass. | Reject all values below 2 as primes. Return 2 for ceilings of 0 and 1 and 719 throughout the gap. No internal caller required 1 as a prime. |
| [SetInternalArray](../../collections-and-structures.md#views-of-existing-storage) | **Known** — An explicit count equal to the array length throws, including zero. | Accept full and empty arrays consistently with the one-argument setter. Reject negative and excessive counts. |
| [RangeRandomOrder](../../collections-and-structures.md#rented-arrays-and-random-enumeration) | **Known** — Enumerating an empty range throws. | Expect no items and no draw at count zero. Check count 1, negative counts and overflow. |
| [Circular buffer](../../collections-and-structures.md#ring-state-after-removal-or-rejection) | **Known** — The indexer reads outside the live range. **New** — It can return a popped entry. A failed enqueue at capacity zero leaves length 1. | Check logical bounds before wrapping. Cover capacities 0 and 1, partial and wrapped rings and both removal directions. |

## Agreed contracts

- **Sorting.** The owner chose [equal lengths and disjoint storage](../../sorting.md#input-restrictions-and-mutation) and retained the null and NaN key restrictions on both sorts. Batch 7 validates inputs and workspace before mutation and returns [grown work arrays](../../sorting.md#reusing-workspace). The initial `SortUtils` fix applied default ordering for nulls and NaNs. A [performance review](../../sorting.md#cost-of-default-comparisons) before publication restored direct comparisons. Use the explicit comparer overloads for these inputs.
- **Random compatibility.** Batch 4 repaired [legacy XorShift](../../random-and-sampling.md#half-precision-on-the-legacy-generator), aligned [HighRes and factory documentation](../../random-and-sampling.md#from-a-seed-to-a-gaussian-sample), verified [variant references](../../random-and-sampling.md#seeds-and-integer-ranges) and retained [weight validation and near-zero fallback](../../random-and-sampling.md#discrete-outcomes). The upgrade guide flags seeded changes in XorShift, stateless Box-Muller, scaled uniforms and discrete draws. HighRes low-end changes were observed only on scripted inputs.
- **Numerical policies.** Batch 6 made [extrema and clipping](../../numerics.md#overflow-and-scalar-agreement) consistent across scalar and SIMD paths. By owner decision, propagate NaN in all extrema, return zero for two empty inputs to `MeanSquaredDelta` and throw on an unrepresentable integer result. Batch 5 addressed [rolling sum accuracy](../../collections-and-structures.md#ring-state-after-removal-or-rejection).
- **Stream limits.** [Fixed in batch 2](../../io.md#truncated-bytes-can-reappear). Validate positive block sizes, check seeks before narrowing and reject resizing after disposal.
- **Collection contracts.** Batch 5 kept [ID exhaustion](../../collections-and-structures.md#fixed-capacity-and-ids), corrected rolling statistics and made [compact counts and bit lengths](../../collections-and-structures.md#compact-representations) consistent. The owner agreed to reject covariant reference storage and change combined list range failures to `ArgumentException`. See [list and search boundaries](../../collections-and-structures.md#views-of-existing-storage).

## Verification results

- Kept the [expanded stream fuzzer](../../io.md#block-storage-and-stream-semantics) and fixed [empty ranges](../../collections-and-structures.md#rented-arrays-and-random-enumeration), [endpoint assertions](../../random-and-sampling.md#range-boundaries), and ordered comparisons for [clipping](../../numerics.md#overflow-and-scalar-agreement) and [sorting](../../sorting.md#following-a-three-span-sort). All four sorts passed 31,728 additional cases each.
- Checked all [142 benchmark workloads](../../build-and-package.md#benchmark-setup-findings). A comparison with 16.0.0 revealed costly scalar arithmetic. Restored vector processing for compensated means and widened float squared differences. Corrected a rounding error of one unit in the last place when dividing an exactly recovered sum.
- Compared with the [baseline](../../build-and-package.md#single-package-release-baseline) of 579 passed and one skip. The final 835 tests passed in each of three hardware configurations. The [package checks](../../build-and-package.md#redzen-1700) cover assembly and API differences, exceptions, seeded sequences, metadata and all three README examples in an isolated consumer.

## Tracker scope

**Decision · 31 December 2026.** The owner deferred the [TimSort licence question, issue #13](https://github.com/colgreen/Redzen/issues/13), to a later release. Keep the [notice review](../timsort-notices.md) separate from this release's sorting fixes and checks.

[Issue #6](https://github.com/colgreen/Redzen/issues/6) prompted [independent Ziggurat checks](../../random-and-sampling.md#ziggurat-review). They found no defect in the current constants. Leave alternative algorithms and the performance proposals for [SIMD](https://github.com/colgreen/Redzen/issues/21) and [bounded random draws](https://github.com/colgreen/Redzen/issues/22) outside this bug plan. Revisit [separate packages](https://github.com/colgreen/Redzen/issues/8) only after this release.
