# Build, checks and package contents

The [solution](../Redzen.sln) builds three .NET 8 projects. The tests and benchmarks both reference the library. Only [Redzen.csproj](../Redzen/Redzen.csproj) produces a package. Its version is 16.0.0. Commit `4db637c` records the move to a new major version because the target framework changed. This describes the checkout, without assuming a particular release is live on NuGet.

The library enables nullable annotations, unsafe code, XML documentation and recommended analysis. StyleCop is a private build dependency. The README serves both as the [source catalogue](../README.md#redzen-project-map) and as the package readme. The package omits `memory/summary.md`, so the README gives its path in plain text. In a checkout, [AGENTS.md](../AGENTS.md) links directly to the summary. Building the library creates a local package under `Redzen/bin/<configuration>/`.

## How to check a change

The [commands in AGENTS.md](../AGENTS.md#checks-from-the-solution-root) build all three projects. For a targeted test filter, use the namespace in the test file. The [xUnit project](../Redzen.Tests/Redzen.Tests.csproj) uses `Redzen` as its root namespace. FluentAssertions and MathNet.Numerics are test dependencies.

- A fixed seed makes a particular generator and call sequence repeatable. For example, the [default generator fixture](../Redzen.Tests/Random/Xoshiro256StarStarRandomTests.cs) runs the [common source tests](../Redzen.Tests/Random/RandomSourceTests.cs) with seed 1.
- Some tests take fresh samples. The [Gaussian tests](../Redzen.Tests/Numerics/Distributions/Double/ZigguratGaussianDistributionTests.cs) use [large samples and tolerances](../Redzen.Tests/Numerics/Distributions/Double/GaussianDistributionTestUtils.cs). Keep the failing parameters and measured error if one fails. A passing rerun alone cannot explain the first result.
- [TimSortStackSizeTest2](../Redzen.Tests/Sorting/TimSortStackSizeTest2.cs) explicitly skips a 4 GB allocation. The [smaller regression](../Redzen.Tests/Sorting/TimSortStackSizeTest.cs) runs normally.

[BenchmarkDotNet](../Redzen.Benchmarks/Redzen.Benchmarks.csproj) measures performance separately. `dotnet run -c Release --project Redzen.Benchmarks/Redzen.Benchmarks.csproj` runs the list in [Program.Main](../Redzen.Benchmarks/Program.cs). It passes a fixed array of types to `BenchmarkRunner.Run` and takes no command-line arguments. Check the actual workload before drawing comparisons. For example, [TimSortKVWBenchmarks](../Redzen.Benchmarks/Sorting/TimSortKVWBenchmarks.cs) restores unsorted keys before each iteration and passes work arrays by reference.

### Benchmark setup findings

The release review constructed the 24 listed classes and called their setup methods where present, using smaller sorting parameters. No workloads were timed. Two issues affected the single-precision measurements. After both fixes all 24 classes initialised successfully.

- [MathSpanBenchmarks_Single](../Redzen.Benchmarks/MathSpanBenchmarks_Single.cs) was the only class that failed to initialise. Its second slice started at `1_000_0003` (10,000,003) in a buffer of 2,000,007 floats. Its constructor threw `ArgumentOutOfRangeException`. Batch 7 derives both slices and the allocation from one length. The slices match [the double setup](../Redzen.Benchmarks/MathSpanBenchmarks_Double.cs). A Release check confirmed two disjoint ranges of 1,000,003 elements and invoked all eight workloads after setup.
- [NumericsUtilsBenchmarks_Single](../Redzen.Benchmarks/NumericsUtilsBenchmarks_Single.cs) passed its float input to `StochasticRound<double>`. Batch 7 changed the type argument to float. To verify, invoke `StochasticRoundGeneric()` after setup and resolve its generic call in the compiled IL with `Module.ResolveMethod`. Before the fix both workloads called the double method. The single workload now calls `StochasticRound<float>` and the [double workload](../Redzen.Benchmarks/NumericsUtilsBenchmarks_Double.cs) still uses double.

## TimSort notices

**Deferred to a later release.** On 31 December 2026 the owner deferred the [notice review](plans/timsort-notices.md) beyond the current bugfix release. The package and source still give readers different licence descriptions.

| Where to check | What it says |
| --- | --- |
| [Library project](../Redzen/Redzen.csproj) | `PackageLicenseExpression` is `MIT`. |
| [Root licence](../LICENSE.txt) | MIT, with a final paragraph identifying `TimSort.cs` as GPL version 2 only and referring to its header. |
| [TimSort.cs](../Redzen/Sorting/TimSort.cs) | The public entry points refer back to `LICENSE.txt`. |
| [Keys](../Redzen/Sorting/TimSortOfK.cs), [one value span](../Redzen/Sorting/TimSortOfKV.cs) and [two value spans](../Redzen/Sorting/TimSortOfKVW.cs) | All three implementations carry Oracle and Google notices, GPL version 2 only language and the Classpath exception. |
| [Shared helper](../Redzen/Sorting/TimSortUtils.cs) | No file header. [Commit 021bc9b](https://github.com/colgreen/Redzen/commit/021bc9b6f75e16483c9547e7aed2e840a628b806) moved minimum-run and galloping methods out of the earlier implementation that carried the notices. Include this file in the provenance review. |

The filename matters. On 2022-07-09, commit `7f618fc` moved generic parameters to the public methods. Compare `git show 7f618fc^:Redzen/Sorting/TimSort.cs` with today's wrapper. The earlier file had the implementation header. This helps explain the stale pointer. The refactor describes an API decision and does not establish the intended package terms.

During setup, inspecting the local Release `.nupkg` as a ZIP showed an MIT expression in `Redzen.nuspec`, the README, DLL and XML documentation, with no standalone licence or exception text. To recheck, build locally and compare the manifest and archive entries with the files above. The intended notices for each file and the shipped assembly remain unresolved. The separate [Lode Working licence](../lode-working.LICENSE) covers the shared instructions.

[Issue #13](https://github.com/colgreen/Redzen/issues/13) raises the same question. The [maintainer's reply](https://github.com/colgreen/Redzen/issues/13#issuecomment-816221875) discusses the Classpath exception and possible package changes. It predates the wrapper refactor.

## Single-package release baseline

On 2026-12-31 at `e46e3d1`, the [Release commands](../AGENTS.md#checks-from-the-solution-root) succeeded with SDK 11.0.101 and .NET 8.0.34 on Windows x64. The same CA1517 suggestion appeared. There were 579 passes, one deliberate skip and no failures. The [release review](plans/release-bugfixes.md) records separate observations drawn from inspection and small Release programs against that DLL. They are outside the committed suite.

The [published 16.0.0 package](https://www.nuget.org/packages/Redzen/16.0.0) and local tag `v16.0.0` provide a comparison point. In `git diff -U0 v16.0.0..e46e3d1 -- Redzen`, only blank lines and region directives disappeared. The local package still has version 16.0.0, the old framework-change release note and the notices described above. Choose a new version and update the notes once the behaviour changes are agreed.

For a consumer check, use a fresh .NET 8 console project with C# 12, only the local Release directory as a package source, an isolated packages folder and an exact package version. The restored package and loaded DLL matched the local build by file hash. The packaged README matched the checkout. Its [three examples](../README.md#examples) ran separately as written, producing `Write`, `Range 39.49 to 141.15` and the ordered rows `10, 30, 30`, `B, A, C`, `21, 18, 19`. Recheck the examples against the eventual candidate, especially if draw order changes.

## Setup baseline

On 2026-12-19, at source revision `160b0ec`, the Release build succeeded with SDK 11.0.101 targeting .NET 8. The suite passed 579 tests, skipped the 4 GB case and failed none. A fresh restore cleared the initial NuGet feed warning (NU1900). The initial compilation suggested a read-only span in the [Base64 fuzzer](../Redzen.Tests/IO/Base64EncodingOutputStreamFuzzerTests.cs) (CA1517). No benchmarks were timed. The subject notes distinguish separate .NET 8 checks from assertions in the suite.
