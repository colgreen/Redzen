# Numerics and shared maths

## Histograms and pooled counts

[HistogramData.BuildHistogramData](../Redzen/Numerics/HistogramData.cs) takes a non-empty span of doubles. One overload chooses a bin count using the Rice rule. The other takes a count. [MathSpan.MinMax](../Redzen/MathSpan.cs) establishes the range. The usual bins have an inclusive lower bound and exclusive upper bound, except that the last includes the maximum. A constant series gets one bin with increment zero.

Each [HistogramBin](../Redzen/Numerics/HistogramBin.cs) records bounds and a frequency. The builder returns a temporary integer array to the pool in `finally`. The result retains a separate rented bin array. Its `GetBinSpan()` covers only `BinCount` entries. Dispose the result once the span is no longer in use. Commit `0ca782f` records the allocation rationale for pooling.

**Open findings from .NET 8 checks**

| Check | Observed result | Why it matters |
| --- | --- | --- |
| Rent two integers from `ArrayPool<int>.Shared`, set the first two to 7 and 11, return without clearing, then immediately build two bins from `[0.0, 1.0]` on the same thread. | Frequencies were 8 and 12 for two observations. | The builder increments rented counters without initialising them. Pool reuse varies, so a fresh array can hide the error. Frequencies should total the number of samples. |
| On that histogram, call `LookupBinIndex(1.0)`. | Returned 2 for a span of length 2. | Construction moves an index of `binCount` back into the last bin. Lookup accepts `Max` but omits that adjustment. |
| Build from `[4.0, 4.0]` with two requested bins, then look up 4. | One bin, lookup returned `int.MinValue` in this run. | Lookup divides zero by the zero increment. The particular conversion result should not be relied upon. |

[HistogramDataTests](../Redzen.Tests/Numerics/HistogramDataTests.cs) checks approximate bounds and a lower limit on each frequency for 10,000 seeded samples. Excess counts can pass those checks. It does not assert the total or call lookup. The in-range lookup rule for a constant series needs to be made explicit. No correction is recorded as agreed.

## How the numerical helpers fit together

- [MathSpan](../Redzen/MathSpan.cs) implements operations over contiguous data. For example, `MinMax` uses `Vector<T>` when accelerated, supported and at least two vectors long, then handles remaining elements individually. Otherwise it scans the entire span. Exercise lengths around the vector boundary, including a remainder. Compare [double](../Redzen.Tests/MathSpanDoubleTests.cs), [single](../Redzen.Tests/MathSpanSingleTests.cs) and [integer](../Redzen.Tests/MathSpanInt32Tests.cs) tests with a [benchmark workload](../Redzen.Benchmarks/MathSpanBenchmarks_Double.cs).
- [FloatUtils](../Redzen/FloatUtils.cs) checks sign and exponent bits for `Half`, `float` and `double`. This distinction matters for signed zero and non-finite inputs. [FloatUtilsTestsDouble](../Redzen.Tests/FloatUtilsTestsDouble.cs) and the [discrete distribution constructor](../Redzen/Numerics/Distributions/DiscreteDistribution.cs) show the predicate and a caller.
- [NumericsUtils.StochasticRound](../Redzen/Numerics/NumericsUtils.cs) rounds to the floor plus one with probability equal to the fractional part. This preserves the expected value when summing many rounded samples. The comments attribute the separate double overload to .NET 7 measurements. Check [tests](../Redzen.Tests/Numerics/NumericsUtilsTests.cs) and [benchmarks](../Redzen.Benchmarks/NumericsUtilsBenchmarks_Double.cs) before assuming the performance difference persists.
- [MathUtils](../Redzen/MathUtils.cs) provides powers of two and ceiling logarithms. [Random source construction and range selection](random-and-sampling.md#seeds-and-integer-ranges) depend on them. See [MathUtilsTests](../Redzen.Tests/MathUtilsTests.cs).

## Prime helper boundaries

[PrimeUtils](../Redzen/PrimeUtils.cs) advertises the smallest prime at or above a non-negative input. The table starts with 1, ends at 709 and is used below 719. The search above the table starts only at 719. In setup, `IsPrime(1)` returned true and `CeilingPrime(710)` threw `InvalidOperationException`. By inspection, 0 and 1 both map to 1 and inputs 710 through 718 exhaust the table. The reason for including 1 is unclear. No dedicated prime fixture was found in [the test project](../Redzen.Tests/).
