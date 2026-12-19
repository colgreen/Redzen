# Redzen project summary

Redzen is a general-purpose C# library extracted in part from SharpNEAT for reuse. The [README](../README.md) describes its goals of clean, well-tested, fast and memory-efficient code. The [solution](../Redzen.sln) contains the .NET 8 library, xUnit tests and a BenchmarkDotNet executable. The library project builds NuGet package version 16.0.0.

**Current position** — Lode Working was set up against `160b0ec` on 2026-12-19. No further task or change to Redzen behaviour is agreed. The [Release build and test baseline](build-and-package.md#setup-baseline) records 579 passing tests and one deliberate skip. The additional checks below were separate from that suite.

## Finding your way

Start with the [subject map](map.md) and [terminology](terminology.md). The [project instructions](../AGENTS.md) include verification commands.

- [Random sources](random-and-sampling.md) feed distribution samplers, stochastic rounding, shuffling and seeded tests. The [stream fuzzer](../Redzen.Tests/IO/MemoryStreamFuzzer.cs) uses a discrete distribution to choose which operation to try next.
- [Numerical helpers](numerics.md) operate on spans. [Collections, structures and pooled arrays](collections-and-structures.md) expose or reuse storage. [Sorting](sorting.md) permutes keys and accompanying values in place. [IO](io.md) uses blocks and pooled buffers to avoid repeated large allocations.

## Findings to know before making changes

- **Possible data loss.** [FileByteArray creation](io.md#file-creation-can-truncate-the-destination) truncated a disposable file before failing at 16,385 bytes.
- **Incorrect results.** [Histogram counts and lookup](numerics.md#histograms-and-pooled-counts) can depend on previous pool contents or return invalid indices. [Box-Muller](random-and-sampling.md#what-stateless-means-for-box-muller) can reuse a sample from a different random source. [Base64 and stream boundaries](io.md#two-base64-formats) also have gaps in test coverage.
- **Release metadata.** The package declares MIT. The [TimSort source notices and root licence](build-and-package.md#timsort-notices) differ on which files they describe. The intended package notices remain open.

## Possible follow-up

- **Proposed** — [File creation and data integrity](plans/data-integrity.md) prioritises the file and histogram findings.
- **Proposed** — [TimSort source and package notices](plans/timsort-notices.md) describes the evidence needed before a release decision.

Neither proposal is active. The findings, including smaller contract discrepancies, are recorded under their subjects independently of these drafts.
