# Redzen project summary

Redzen is a general-purpose C# library extracted in part from SharpNEAT for reuse. The [README](../README.md) describes its goals of clean, well-tested, fast and memory-efficient code. The [solution](../Redzen.sln) contains the .NET 8 library, xUnit tests and a BenchmarkDotNet executable. The library project builds NuGet package version 17.0.0.

**Selective review** — The owner is bringing agreed changes across manually to `fixes-reviewed`, a separate worktree branched from `main`. Use `fixes-20261231` as the reference for [all eight batches](plans/archive/release-bugfixes.md#batches), the [histogram regressions](numerics.md#histogram-test-coverage), [opt-in compensation](numerics.md#overflow-and-scalar-agreement) and the [1,024-generator limit](random-and-sampling.md#stack-usage-tied-to-caller-input). The [direct accumulator tests](compensated-sums.md#test-coverage) need the matching `InternalsVisibleTo` entry in the library project. Both precisions of the [uniform sampler](random-and-sampling.md#uniform-bounds) need [UniformDistributionBounds.cs](../Redzen/Numerics/Distributions/UniformDistributionBounds.cs). The [release checks](build-and-package.md#redzen-1700) describe this reference branch. Consider a package split only after the single-package release.

**API break.** Recompile callers of [DiscreteDistribution<T>](random-and-sampling.md#discrete-outcomes). The constructors copy relative weights and labels from read-only spans. `Weights` replaces `Probabilities`. Only all-zero weights trigger the uniform fallback. The [upgrade guide](../README.md#upgrading-from-1600) also covers [compensated arithmetic](../README.md#compensated-sums-and-means), [migration](../README.md#breaking-changes-and-migration) and [seeded replay](../README.md#replaying-a-seed). See the [package comparison](build-and-package.md#redzen-1700).

**MathSpan review.** [Ordinary arithmetic, clipping and mean squared differences](numerics.md#mathspan-and-non-finite-values-in-net) have tests for non-finite values. `MeanSquaredDelta` keeps NFloat scalar with protection against intermediate overflow. [Compensated sums and means](compensated-sums.md#non-finite-inputs-and-intermediate-overflow) share the ordinary methods' input rules. The [separate float and double loops](compensated-sums.md#complexity-of-accumulatevectors) need [CompensatedVectorSum.cs](../Redzen/Numerics/CompensatedVectorSum.cs). Extrema and the floating-point median remain open.

## Finding your way

Start with the [subject map](map.md) and [terminology](terminology.md). The [project instructions](../AGENTS.md) include verification commands.

- [Random sources](random-and-sampling.md) feed distribution samplers, stochastic rounding, shuffling and seeded tests. The [stream fuzzer](../Redzen.Tests/IO/MemoryStreamFuzzer.cs) uses a discrete distribution to choose which operation to try next.
- [Numerical helpers](numerics.md) operate on spans. [Collections, structures and pooled arrays](collections-and-structures.md) expose or reuse storage. [Sorting](sorting.md) permutes keys and accompanying values in place. [IO](io.md) uses blocks and pooled buffers to avoid repeated large allocations.

## Findings to know before making changes

- **High-resolution sampling.** [NextDoubleHighRes](random-and-sampling.md#range-boundaries) now rounds once. On .NET 8 x64 even ordinary seeded draws can change by one representable value. See the [six-generator comparison](build-and-package.md#seeded-comparisons-with-1600).
- **File preservation and stale bytes.** [FileByteArray](io.md#file-creation-and-replacement) now replaces a destination only after initialisation. [MemoryBlockStream](io.md#truncated-bytes-can-reappear) now zeroes gaps after truncation. [Base64 integer decoding](io.md#two-base64-formats) now rejects incomplete inputs without reading stale bytes.
- **Pool ownership.** [Histogram counters](numerics.md#histograms-and-pooled-counts) are cleared on each build. Histogram disposal now returns the bins once. [RentedArray](collections-and-structures.md#rented-arrays-and-random-enumeration) remains a single-owner struct. Disposing two copies can give two live callers the same storage.
- **Seeded change.** The [obsolete XorShift generator](random-and-sampling.md#half-precision-on-the-legacy-generator) now preserves state on short byte fills. This prevents all-zero output and a possible Box-Muller hang. Subsequent draws change for lengths not divisible by four. [Stateless Box-Muller](random-and-sampling.md#what-stateless-means-for-box-muller) now draws a fresh pair for each scalar call. [Discrete draws](random-and-sampling.md#discrete-outcomes) use `NextDouble()` for every weight type.
- **Bernoulli precision.** Both [Bernoulli overloads](random-and-sampling.md#discrete-utility-coverage) now validate the probability and take one `NextDouble()` draw per trial. This corrects small probabilities such as 1/4096 for Half and can change seeded Half and float results.
- **Sorting.** The fast [SortUtils overloads](sorting.md#input-restrictions-and-mutation) assume non-null elements without NaNs. Pass `Comparer<T>.Default` explicitly for either. See [comparison costs](sorting.md#cost-of-default-comparisons) for the reason.
- **Numerical changes.** [Binary floating-point sums and means](numerics.md#overflow-and-scalar-agreement) keep version 16 arithmetic by default. Decimal means and even medians avoid intermediate overflow. Rolling statistics use compensation. Extrema propagate NaN. Empty squared differences average zero and unrepresentable integer results throw. [Fixed-point comparisons](collections-and-structures.md#fixed-point-ordering-and-parsing) now order negative pairs correctly.
- **Release metadata.** The package declares MIT. The [TimSort source notices and root licence](build-and-package.md#timsort-notices) differ on which files they describe. The owner deferred this question to a later release.

## Deferred work

- **Deferred** — [TimSort source and package notices](plans/timsort-notices.md) retains the evidence and next steps for a later release.
