# Numerics and shared maths

## Histograms and pooled counts

[HistogramData.BuildHistogramData](../Redzen/Numerics/HistogramData.cs) takes a non-empty span of doubles. One overload chooses a bin count using the Rice rule. The other takes a count. [MathSpan.MinMax](../Redzen/MathSpan.cs) establishes the range. The usual bins have an inclusive lower bound and exclusive upper bound, except that the last includes the maximum. A constant series gets one bin with increment zero.

Each [HistogramBin](../Redzen/Numerics/HistogramBin.cs) records bounds and a frequency. The builder returns temporary [rented counters](../Redzen/Buffers/RentedArray.cs) to the pool on leaving the method. The result retains a separate rented bin array. Its `GetBinSpan()` covers only `BinCount` entries. Dispose the result once the span is no longer in use. Commit `0ca782f` records the allocation rationale for pooling.

**.NET 8 checks before batch 3**

| Check | Observed result | Why it matters |
| --- | --- | --- |
| Rent two integers from `ArrayPool<int>.Shared`, set the first two to 7 and 11, return without clearing, then immediately build two bins from `[0.0, 1.0]` on the same thread. | Frequencies were 8 and 12 for two observations. | The builder incremented rented counters without initialising them. Pool reuse varies, so a fresh array can hide the error. Frequencies should total the number of samples. |
| On that histogram, call `LookupBinIndex(1.0)`. | Returned 2 for a span of length 2. | Construction moved an index of `binCount` back into the last bin. Lookup accepted `Max` but omitted that adjustment. |
| Build from `[4.0, 4.0]` with two requested bins, then look up 4. | One bin, lookup returned `int.MinValue` in this run. | Lookup divided zero by the zero increment. The particular conversion result should not be relied upon. |

**Batch 3.** Clear the active counters before counting. [HistogramDataTests](../Redzen.Tests/Numerics/HistogramDataTests.cs) seeds two counters with 7 and 11 and checks three successive builds. In the same process, the seeded 10,000-sample test reported 10,023 observations before the fix and 10,000 afterwards.

### Bin boundaries and lifetime

The 2026-12-31 review reproduced all three cases above. Further .NET 8 checks found the following problems before the fixes.

- In a fresh process, construct and dispose a two-bin histogram for `[0,1]` three times on the same thread. The counts were `[1,1]`, `[2,2]` and `[3,3]`. No explicit pool manipulation was needed. Fully enumerating [RangeRandomOrder](collections-and-structures.md#rented-arrays-and-random-enumeration) with start 10, count 2 and seed 42 just before the next construction gave `[12,12]`. Start −10 led to `ArgumentOutOfRangeException` for a negative frequency. Both methods use the same pool. The regression controls the counter state and exercises repeated calls.
- For the automatic bin count, try one 1 and otherwise zeroes, with clean counters. At lengths 64, 125 and 1,000 the counts were 7, 9 and 19. The intended expression `2 × ∛n` is exactly 8, 10 and 20 respectively. The cast truncated a slightly low `Math.Pow` result. Batch 3 preserves rounding down for other sizes. It takes the cube root of `8L * n` and checks the next integer cubed exactly before returning the count. The regression also checks lengths 63, 65, 91 and 92.
- After clearing the counters, build ten bins from `[0, 0.6, 1]`. Both counting and lookup put 0.6 in bin **5**, whose exclusive upper bound is 0.6. Bin **6** starts at 0.6. The last upper bound is 0.9999999999999999. Bounds use repeated addition while indexing uses division. Clamping the maximum alone leaves this mismatch. Check each published boundary and its representable neighbours.
- Two bins from `[0, double.Epsilon]` or `[-double.MaxValue, double.MaxValue]` throw `IndexOutOfRangeException`. The increment underflows to zero or the range overflows. A count of zero also fails inside indexing for `[1,2]`, while constant input accepts even a negative count. The builder now checks these cases before indexing.
- Previously `Dispose` returned the same array on every call. In an isolated process, build a one-bin histogram for 1 and dispose it twice. Build two more for 2 then 3, keeping both live. The first still had `Min == 2` but its bin lower bound changed to 3. The spans overlapped. Batch 3 now detaches the array with `Interlocked.Exchange` and returns it once. A later `GetBinSpan()` throws. Callers must stop using any existing span before disposal. See also [rental ownership](collections-and-structures.md#rented-arrays-and-random-enumeration). Reuse depends on pool state.

**Batch 3 boundaries.** Counting and lookup share the edges. If rounding or overflow invalidates the calculated index, search for the first upper bound above the sample. The maximum goes in the final bin. Ten bins over [0,1] now put 0.6 in bin 6. The builder rejects empty or non-finite samples, non-positive counts and widths that underflow to zero on non-constant data. Rounded boundaries can coincide. Lookup and span access require a live histogram.

**Owner decision · 1 January 2027.** Accept finite samples when `Max - Min` overflows. Divide before subtracting for two or more bins and interpolate between endpoints for internal edges. A single bin has infinite width, finite bounds and valid lookups.

**Range check.** Windows x64, .NET 8.0.34 Tier 1 inlined `double.IsFinite(range)` as an integer comparison and branch per internal edge. Caching kept the branch. For 10,000 draws of `2 * rng.NextDouble() - 1` from `System.Random(337)`, BenchmarkDotNet means in µs (current, cached, unchanged copy) were 15.94, 15.53, 15.58 with 43 automatic bins and 16.23, 16.53, 16.42 with 256. Neither caching nor a separate trial rejecting overflow before the loop gave a consistent speedup.

**Bin search · 1 January 2027.** `FindBin` checks the estimate and calls `FindBinByUpperBound` only when it misses. A one-bin correction would fail the four-bin example below, which needs a correction from 0 to 2. For the same draws with 43 and 256 explicit bins, no sample needed the fallback. BenchmarkDotNet mean build times in µs were 15.80/17.49 with the separate helper, 16.37/16.36 before extraction and 214.57/324.71 with binary search alone. Substituting the version 16 counting formula in both paths took 11.87/14.17 µs but failed six tests.

### Histogram test coverage

**1 January 2027, Windows x64, .NET 8.0.34.** The 18 [histogram tests](../Redzen.Tests/Numerics/HistogramDataTests.cs) covered every reported branch of the explicit-count builder, `FindBin` and `FindBinByUpperBound` with `--collect:"Code Coverage;Format=cobertura"`. A separate check of 90 histograms and 9,876 samples at and around bin edges matched a linear scan and the pre-extraction code for both counts and lookups.

Exception cleanup and the automatic count increment did not run. All positive Int32 lengths matched the integer thresholds (bin count reaches k at ⌈k³ / 8⌉) without the increment on this runtime. Substituting `Math.BitDecrement(8d)` for the cube root at length 64 in isolation passed with the correction and failed without it.

**Boundary regressions.** The new tests caught an incorrect width and swapped interpolation weights in temporary copies that passed the original 14 tests.

- One bin over [−2,0,4] or [−1e308,0,1e308] has frequency 3 and width 6 or positive infinity respectively. Lookup includes both endpoints and the value just below the maximum.
- Four bins over [1,1,`Math.BitIncrement(1d)`] have frequencies [0,0,2,1]. The first two upper bounds round to 1.
- With w = 2¹⁰²², four bins over [−2w,−w,0,w,2w] have those exact edges and frequencies [1,1,1,2]. Two bins alone cannot detect swapped weights at the midpoint.

## How the numerical helpers fit together

- [MathSpan](../Redzen/MathSpan.cs) implements operations over contiguous data. For example, `MinMax` uses `Vector<T>` when accelerated, supported and at least two vectors long, then handles remaining elements individually. Otherwise it scans the entire span. Exercise lengths around the vector boundary, including a remainder. Compare [double](../Redzen.Tests/MathSpanDoubleTests.cs), [single](../Redzen.Tests/MathSpanSingleTests.cs) and [integer](../Redzen.Tests/MathSpanInt32Tests.cs) tests with a [benchmark workload](../Redzen.Benchmarks/MathSpanBenchmarks_Double.cs).
- [FloatUtils](../Redzen/FloatUtils.cs) checks sign and exponent bits for `Half`, `float` and `double`. This distinction matters for signed zero and non-finite inputs. [FloatUtilsTestsDouble](../Redzen.Tests/FloatUtilsTestsDouble.cs) and the [discrete distribution constructor](../Redzen/Numerics/Distributions/DiscreteDistribution.cs) show the predicate and a caller.
- [NumericsUtils.StochasticRound](../Redzen/Numerics/NumericsUtils.cs) rounds to the floor plus one with probability equal to the fractional part. This preserves the expected value when summing many rounded samples. The comments attribute the separate double overload to .NET 7 measurements. Check [tests](../Redzen.Tests/Numerics/NumericsUtilsTests.cs) and [benchmarks](../Redzen.Benchmarks/NumericsUtilsBenchmarks_Double.cs) before assuming the performance difference persists.
- [MathUtils](../Redzen/MathUtils.cs) provides powers of two and ceiling logarithms. [Random source construction and range selection](random-and-sampling.md#seeds-and-integer-ranges) depend on them. See [MathUtilsTests](../Redzen.Tests/MathUtilsTests.cs).

### Overflow and scalar agreement

The original [MathSpan](../Redzen/MathSpan.cs) median tests used small central values. Before batch 6 the middle pair was added in the element type before averaging. The exact middle value can be representable even if the sum is not.

| .NET 8 Release input | Observed | Mathematical result |
| --- | --- | --- |
| `MedianOfSortedIntegers<int>` of two `int.MaxValue` values | −1 | 2,147,483,647 |
| `MedianOfSortedIntegers<byte>([200,220])` | 82 | 210 |
| `MedianOfSorted` of two identical maximum finite values | Positive infinity for Half, float and double. Overflow for decimal. | The input value |
| `MeanSquaredDelta<int>([40000,40000], [0,0])` | −547,483,648 | 1,600,000,000 |
| `Mean<Half>` of 4,096 ones | 0.5 in 16 and 17 | 1 with `MeanCompensated` |

**Integer medians · 2 January 2027.** Batch 6 widened the sum before division. A check against a widened sum divided by two agreed for 60,000 long pairs around 2⁵¹ through 2⁶², but missed [double rounding on .NET 8](integer-medians.md#why-a-direct-conversion-failed). Both odd and even medians now round once, with ties to even. See the [calculation and independent check](integer-medians.md#how-the-rounding-works) and [regressions](../Redzen.Tests/MathSpanMedianTests.cs).

**Floating-point medians.** Add first to retain tiny values, then halve. For overflowing finite binary pairs, halve the terms before adding. For large decimals of the same sign, add half the difference to the first term to avoid an exception. Tests cover both signs, subnormals, infinities and decimal rounding.

**Owner decision · 1 January 2027.** Keep version 16 arithmetic and speed for `MathSpan.Sum` and `Mean` on Half, float and double. Both use the element type. For [1e16,3,−1e16] the double sum is 4 and mean 4/3. The new `SumCompensated` and `MeanCompensated` give 3 and 1 using the [rolling buffer's compensated double sum](../Redzen/Numerics/CompensatedSum.cs). All four return zero for empty spans. Decimal means retain the quotient and remainder calculation to avoid overflow.

**Division.** Call `MeanCompensated` directly. A sum of maximum doubles overflows but their mean fits. For five such values, dividing the rounded total alone gave one representable value too low. Only apply the residual after combining the sum and correction. Reusing the correction changed `220d / 7` for [63, MaxValue, MinValue, 157, 0, 0, 0]. If combining the two parts overflows, [halve both before calculating the mean](compensated-sums.md#mean-when-the-correction-causes-overflow). See the [direct and integration tests](compensated-sums.md#test-coverage).

**Vector compensation.** For float and double spans of at least four vectors, accumulate per double lane. Fold sums and corrections separately. On non-finite lanes restart with scalar scaling and infinity handling. Using `System.Random(1524)`, test 24 offset spans per length 1–512 with integers in [−1000,1000] (`x % 5` for Half). From length three replace two entries with opposite extremes or large powers of two. At both vector widths and with intrinsics disabled, all 12,288 cases per type matched 16 for ordinary results and exact totals for compensated results. See [measurements](build-and-package.md#benchmark-setup-findings).

**Mean squared differences.** Previously `MeanSquaredDelta` accumulated and converted the length in `T`. Even two zero-filled byte spans of length 256 threw during length conversion. The [regressions](../Redzen.Tests/MathSpanMeanSquaredDeltaTests.cs) include 65,536 Half ones against zeroes, and overflow in both individual squares and their sum. Compute Half and float differences in double precision. Batch 8 restored vector processing for float by widening both halves before subtraction. The tests move an overflowing square through every position in offset spans and check the scalar tail. A local Release check on 65,536 values reduced time per element from about 2.45 ns for the scalar fix to 0.19 ns. The old float-only path took about 0.09 ns and could overflow. For double and decimal keep the normal calculation unless it overflows. Then divide differences by 2¹⁶ or 10⁵ before squaring, and restore the scale after division by the length. Each squared scale exceeds every possible span length. The public `SumSquaredDelta` still calculates in the element type.

**Integer squared differences.** Accumulate up to 32-bit operands in UInt128, with a signed long subtraction and an unsigned 64-bit square. For native or wider integers use BigInteger throughout. Divide before narrowing so the integer result still truncates towards zero, even when the length or a square exceeds the element range. By owner decision, throw `OverflowException` if the final integer cannot be represented. The tests cover byte through UInt128, native integers, char and BigInteger.

**NaN propagation.** With doubles `[0,-42,2,3,4,NaN,6,7]`, `Min` and the minimum from `MinMax` were 0 with 128- or 256-bit vectors and −42 with `DOTNET_EnableHWIntrinsic=0`. The owner chose to propagate any NaN. Check each vector before it can discard an earlier value in the same lane. [Extrema tests](../Redzen.Tests/MathSpanExtremaTests.cs) check every position across the vector cutoff and scalar tail. All three extrema APIs now return NaN, including both outputs of `MinMax`. Histograms can rely on that single scan to reject non-finite inputs.

**Input policies.** By owner decision, two empty spans now return zero in `MeanSquaredDelta` for every type, matching `Mean`. Previously integers and decimals threw `DivideByZeroException` and binary floating-point types returned NaN. Lengths must still match. With reversed limits 1 and −1, `Clip<int>` on nine zeroes wrote eight −1s and a final 1 on the 256-bit path. Batch 6 rejects reversed or NaN limits before writing and leaves NaN elements intact. [Order checks](../Redzen.Tests/MathSpanClipTests.cs) exercise lengths around vector boundaries. Batch 6 also corrects XML for `Max`, `Mean`, `SumOfSquares` and the real-value predicates. Negative zero fails both sign-bit checks in all three precisions.

All 230 MathSpan, FloatUtils, HistogramData, CircularBufferWithStats and PrimeUtils tests passed in [three configurations](build-and-package.md#redzen-1700). The three `Clip_Inner` helpers used `BeEquivalentTo`, which accepted reversed two-element int, float and double arrays. They now check order. See also [sorting](sorting.md#following-a-three-span-sort).

### MathSpan and non-finite values in .NET

**Owner decision · 2 January 2027.** Keep ordinary floating-point arithmetic in `Sum`, `Mean`, `Multiply`, `SumOfSquares` and `SumSquaredDelta`. The [XML comments](../Redzen/MathSpan.cs) and [non-finite tests](../Redzen.Tests/MathSpanNonFiniteTests.cs) describe the existing results without adding checks to the loops.

**Examples.** For [−∞, +∞], the sum and mean are NaN but the sum of squares is +∞. Subtracting two infinities of the same sign gives NaN, as does multiplying an infinity by zero. A span of 65,536 Half values with one +∞ and otherwise zeros has a NaN mean because the length also converts to infinity. On .NET 8.0.34 all 59 MathSpan tests passed with 256-bit vectors, 128-bit vectors and hardware intrinsics disabled. The 22 compiled MathSpan method bodies matched the pre-edit Release build byte for byte.

**Clipping · 2 January 2027.** The owner kept the existing `Clip` behaviour. Check the bounds once before writing, even for an empty span. Reject NaN or reversed bounds. Equal and infinite bounds are valid. Clipping [NaN, −∞, −1, 2, +∞] to [0, +∞] gives [NaN, 0, 0, 2, +∞]. The [tests](../Redzen.Tests/MathSpanClipTests.cs) compare valid intervals with scalar `T.Clamp` for Half, float and double. The Release method bodies match `f4cde65`.

**Zero signs.** The clipping tests check numerical equality. On Windows x64, fill `Vector<double>.Count + 1` elements with −0 and clip to [+0, +∞]. With 256-bit vectors .NET 8.0.34 retained all negative zeros. On .NET 9.0.23, 10.0.16 and 11.0.1 the vector became positive zeros and the scalar tail retained −0. No guarantee about the sign of a zero tie was added.

**Compensated arithmetic · 2 January 2027.** Ordinary and compensated sums and means share the [same rules for non-finite inputs](compensated-sums.md#non-finite-inputs-and-intermediate-overflow). Intermediate overflow can still make the results differ.

**Mean squared differences · 2 January 2027.** `MeanSquaredDelta` shares the [non-finite tests](../Redzen.Tests/MathSpanNonFiniteTests.cs) with `SumSquaredDelta`. NaN in either span or equal-sign infinities at the same index give NaN. Otherwise an infinite difference gives +∞. This follows from the arithmetic without a separate scan.

**Owner decision.** Keep [NFloat](compensated-sums.md#non-finite-inputs-and-intermediate-overflow) scalar and protect against intermediate overflow. At `cf7d492` the [two-element cases](../Redzen.Tests/MathSpanMeanSquaredDeltaTests.cs) against [0, 0] returned +∞. On x86, [2⁶⁴, 0] now gives 2¹²⁷. On x64, [2⁵¹², 0] now gives 2¹⁰²³. The [32-bit implementation](../Redzen/MathSpan.cs) uses the float tail loop for the entire span, widening before subtraction. For [4096, 1, 1, 1] against zeroes this changes 4,194,304 to 4,194,305 after rounding the exact mean 4,194,304.75. On 64-bit processes the normal scalar sum stands unless it is infinite, when the double scaling rule applies. See [timings and implementation choices](mathspan-performance.md#scalar-nfloat-mean-squared-differences).

**Checks.** All 65 MathSpan tests passed in the [six .NET 8 configurations](compensated-sums.md#non-finite-inputs-and-intermediate-overflow). For an additional check move each pair through zeroed spans of lengths 1–65 in both argument orders. Include NaN or either infinity against 1, both signs of equal infinities and opposite infinities. Repeat with NaN or +∞ at the next index, wrapping if needed. Including empty spans, all 38,599 cases per type passed for Half, float, double and NFloat in each configuration.

**Floating-point median · 2 January 2027.** The owner kept the positional rule in [MedianOfSorted](../Redzen/MathSpan.cs). The caller chooses the order. Read only the middle value or average the middle pair. This takes constant time without checking the order. NaNs count towards the length. For [NaN, 1, 3] the result is 1. Filtering out the NaN first would give 2. A central NaN or opposite central infinities give NaN.

The [median tests](../Redzen.Tests/MathSpanMedianTests.cs) cover both sort directions for Half, float, double and NFloat. For example, [NaN, 1, 3, +∞] gives 2, [NaN, NaN, 3] gives NaN and [−∞, 1, +∞] gives 1.

**Extrema · 2 January 2027.** The owner kept the existing loops. Any NaN gives NaN for `Min`, `Max` and both outputs of `MinMax`. Infinities compare normally. Either sign can win a zero tie. The [extrema tests](../Redzen.Tests/MathSpanExtremaTests.cs) include a NaN after both infinities. An early exit on seeing both extremes would miss that NaN. [HistogramData](../Redzen/Numerics/HistogramData.cs) checks both outputs for finiteness, which also catches a single NaN among otherwise finite samples. See the [zero signs and finite-input timings](mathspan-performance.md#what-a-caller-can-rely-on).

**Verification.** The seeded [float](../Redzen.Tests/MathSpanSingleTests.cs) and [double](../Redzen.Tests/MathSpanDoubleTests.cs) `MinMax` tests now require exact numerical equality with a scalar scan. The former absolute tolerance of 10 could accept an incorrect element. All 72 MathSpan tests passed in the [six .NET 8 configurations](compensated-sums.md#non-finite-inputs-and-intermediate-overflow). After resolving metadata tokens, all 20 methods outside the [integer median and its helper](integer-medians.md) had the same IL as the Release build at `b47a65c`.

**Design discussion · 2 January 2027.** On Windows x64, reducing `[3, NaN, 1]` with [scalar generic maths](https://learn.microsoft.com/en-us/dotnet/standard/floating-point#minimum-and-maximum) gave (NaN, NaN) for `T.Min` and `T.Max`, and (1, 3) for `T.MinNumber` and `T.MaxNumber`. LINQ gave (NaN, 3) because it orders NaN below every number. This held for Half, float and double on .NET 8.0.34, 9.0.23, 10.0.16 and 11.0.1. Ignoring NaNs still includes infinities.

**Span comparison.** With System.Numerics.Tensors 10.0.0 on .NET 8 and 10, and 11.0.0 on .NET 11, move one NaN through spans of ones of lengths 2–65 with hardware intrinsics on and off. [TensorPrimitives.Min](https://learn.microsoft.com/en-us/dotnet/api/system.numerics.tensors.tensorprimitives.min?view=net-10.0-pp), `Max`, `Sum`, `Average` and `SumOfSquares` always returned NaN. The span `MinNumber` and `MaxNumber` also returned NaN for `[3, NaN, 1]` in all three precisions. See [runtime issue 133346](https://github.com/dotnet/runtime/issues/133346). On .NET 8 with SIMD, `TensorPrimitives.Clamp<double>` with bounds (NaN, 0) mapped ones to zero at length 1 and NaN at length 65. Rejecting NaN bounds before writing avoids this ambiguity.

## Prime helper boundaries

[PrimeUtils](../Redzen/PrimeUtils.cs) advertises the smallest prime at or above a non-negative input. The old table started with 1, ended at 709 and was used below 719. Against a sieve, 0 and 1 mapped to 1 and ceilings 710–718 threw. `IsPrime` returned true for 1 and for −1, −3 and −9, which skipped the divisor loop.

**Batch 6.** No internal caller relied on 1. Start the table at 2 and switch to testing odd candidates immediately after the table's final entry. Inputs below 2 are never prime. Negative ceilings still throw. [Tests](../Redzen.Tests/PrimeUtilsTests.cs) compare both functions with a sieve through 100,003 and check signed limits and the 709–719 boundary.
