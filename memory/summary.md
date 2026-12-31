# Redzen project summary

Redzen is a general-purpose C# library extracted in part from SharpNEAT for reuse. The [README](../README.md) describes its goals of clean, well-tested, fast and memory-efficient code. The [solution](../Redzen.sln) contains the .NET 8 library, xUnit tests and a BenchmarkDotNet executable. The library project builds NuGet package version 16.0.0.

**Current focus** — [Bug fixes for the next Redzen release](plans/release-bugfixes.md#batches). The owner asked to start the eight batches, keeping Redzen as one package before considering a split. Batches 1 and 2 passed, most recently with 622 tests and one skip. Next are histograms and rentals. Publication remains a separate decision.

The [release baseline](build-and-package.md#single-package-release-baseline) at `e46e3d1` records 579 passing tests, one deliberate skip and three working README examples against the local package. The review used separate .NET 8 checks to examine cases outside the suite.

## Finding your way

Start with the [subject map](map.md) and [terminology](terminology.md). The [project instructions](../AGENTS.md) include verification commands.

- [Random sources](random-and-sampling.md) feed distribution samplers, stochastic rounding, shuffling and seeded tests. The [stream fuzzer](../Redzen.Tests/IO/MemoryStreamFuzzer.cs) uses a discrete distribution to choose which operation to try next.
- [Numerical helpers](numerics.md) operate on spans. [Collections, structures and pooled arrays](collections-and-structures.md) expose or reuse storage. [Sorting](sorting.md) permutes keys and accompanying values in place. [IO](io.md) uses blocks and pooled buffers to avoid repeated large allocations.

## Findings to know before making changes

- **File preservation and stale bytes.** [FileByteArray](io.md#file-creation-and-replacement) now replaces a destination only after initialisation. [MemoryBlockStream](io.md#truncated-bytes-can-reappear) now zeroes gaps after truncation. [Base64 integer decoding](io.md#two-base64-formats) now rejects incomplete inputs without reading stale bytes.
- **Pool ownership.** [Histogram counters](numerics.md#histograms-and-pooled-counts) are cleared on each build. Histogram disposal now returns the bins once. [RentedArray](collections-and-structures.md#rented-arrays-and-random-enumeration) remains a single-owner struct. Disposing two copies can give two live callers the same storage.
- **Possible hang.** Repeated short byte fills can leave the [obsolete XorShift generator](random-and-sampling.md#half-precision-on-the-legacy-generator) producing only zeroes. Box-Muller would keep retrying with that source.
- **Incorrect results.** [Box-Muller](random-and-sampling.md#what-stateless-means-for-box-muller) can reuse a sample from a different source. [Finite weights](random-and-sampling.md#finite-weights-can-produce-invalid-distributions) can produce invalid probabilities. [Even medians](numerics.md#overflow-and-scalar-agreement) can overflow and [fixed-point comparisons](collections-and-structures.md#fixed-point-ordering-and-parsing) reverse negative pairs.
- **Release metadata.** The package declares MIT. The [TimSort source notices and root licence](build-and-package.md#timsort-notices) differ on which files they describe. The owner deferred this question to a later release.

## Related plans

- **In progress** — [File creation and data integrity](plans/data-integrity.md) covers the file decision and checks for batches 1–3.
- **Deferred** — [TimSort source and package notices](plans/timsort-notices.md) retains the evidence and next steps for a later release.
