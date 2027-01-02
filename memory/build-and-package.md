# Build, checks and package contents

The [solution](../Redzen.sln) builds three .NET 8 projects. The tests and benchmarks both reference the library. Only [Redzen.csproj](../Redzen/Redzen.csproj) produces a package. The project builds version 17.0.0. The [release checks](#redzen-1700) compare it with the last published package.

The library enables nullable annotations, unsafe code, XML documentation and recommended analysis. StyleCop is a private build dependency. The README serves both as the [source catalogue](../README.md#redzen-project-map) and as the package readme. The package omits `memory/summary.md`, so the README gives its path in plain text. In a checkout, [AGENTS.md](../AGENTS.md) links directly to the summary. Building the library creates a local package under `Redzen/bin/<configuration>/`.

## How to check a change

The [commands in AGENTS.md](../AGENTS.md#checks-from-the-solution-root) build all three projects. For a targeted test filter, use the namespace in the test file. The [xUnit project](../Redzen.Tests/Redzen.Tests.csproj) uses `Redzen` as its root namespace. FluentAssertions and MathNet.Numerics are test dependencies.

- A fixed seed makes a particular generator and call sequence repeatable. For example, the [default generator fixture](../Redzen.Tests/Random/Xoshiro256StarStarRandomTests.cs) runs the [common source tests](../Redzen.Tests/Random/RandomSourceTests.cs) with seed 1.
- Some tests take fresh samples. The [Gaussian tests](../Redzen.Tests/Numerics/Distributions/Double/ZigguratGaussianDistributionTests.cs) use [large samples and tolerances](../Redzen.Tests/Numerics/Distributions/Double/GaussianDistributionTestUtils.cs). Keep the failing parameters and measured error if one fails. A passing rerun alone cannot explain the first result.
- [TimSortStackSizeTest2](../Redzen.Tests/Sorting/TimSortStackSizeTest2.cs) explicitly skips a 4 GB allocation. The [smaller regression](../Redzen.Tests/Sorting/TimSortStackSizeTest.cs) runs normally.

[BenchmarkDotNet](../Redzen.Benchmarks/Redzen.Benchmarks.csproj) measures performance separately. `dotnet run -c Release --project Redzen.Benchmarks/Redzen.Benchmarks.csproj` runs the list in [Program.Main](../Redzen.Benchmarks/Program.cs). It passes a fixed array of types to `BenchmarkRunner.Run` and takes no command-line arguments. Check the actual workload before drawing comparisons. For example, [TimSortKVWBenchmarks](../Redzen.Benchmarks/Sorting/TimSortKVWBenchmarks.cs) restores unsorted keys before each iteration and passes work arrays by reference.

### Benchmark setup findings

The Release check invokes every benchmark once with its declared parameters and relevant global and iteration setup. All 150 workloads in 24 classes passed, including the [sortedness benchmarks](sorting.md#cost-of-default-comparisons) and the ordinary and compensated float and double reductions.

- [MathSpanBenchmarks_Single](../Redzen.Benchmarks/MathSpanBenchmarks_Single.cs) started its second slice at `1_000_0003` (10,000,003) in a buffer of 2,000,007 floats. Its constructor threw `ArgumentOutOfRangeException`. Batch 7 derives two disjoint ranges of 1,000,003 elements from one length, matching [the double setup](../Redzen.Benchmarks/MathSpanBenchmarks_Double.cs).
- [NumericsUtilsBenchmarks_Single](../Redzen.Benchmarks/NumericsUtilsBenchmarks_Single.cs) passed its float input to `StochasticRound<double>`. Batch 7 changed the type argument to float. To verify, invoke `StochasticRoundGeneric()` after setup and resolve its generic call in the compiled IL with `Module.ResolveMethod`. Before the fix both workloads called the double method. The single workload now calls `StochasticRound<float>` and the [double workload](../Redzen.Benchmarks/NumericsUtilsBenchmarks_Double.cs) still uses double.

**Cost of numerical accuracy.** Batch 8 restored SIMD for [compensated means](numerics.md#overflow-and-scalar-agreement) and widened squared differences. These historical results are nanoseconds per element in Release on .NET 8.0.34, Windows x64, 256-bit vectors.

| Operation | Published 16.0.0 | First scalar fix | Batch 8 |
| --- | ---: | ---: | ---: |
| Mean of doubles | 0.16 | 2.83 | 0.27 |
| Mean of floats | 0.08 | 3.36 | 0.24 |
| Mean squared difference of floats | 0.09 | 2.45 | 0.19 |

To repeat, use 65,536 doubles drawn from `System.Random(71).NextDouble() - 0.5` and a float copy. Compare offset slices [0,65535) and [1,65536) for squared differences. Alternate the DLLs in separate load contexts with `DOTNET_TieredCompilation=0`, 64 reductions per sample, consume results, discard four samples and take the median of seven. These checks isolate the arithmetic cost on this machine. Use BenchmarkDotNet for decisions about other workloads.

**Opt-in compensation · 1 January 2027.** On 64 elements, `Mean` took 10.6 ns for double and 5.9 ns for float in 16.0.0. Compensating by default (`d1e7ba7`) took 45.8 and 69.9 ns. Restoring ordinary arithmetic and moving decimal code into its own helper gave 9.9 and 6.0 ns. The [double buffer](collections-and-structures.md#ring-state-after-removal-or-rejection) still compensates. At capacity 64, enqueuing a value and reading the mean took 9.3 ns in 16 and 15.4 ns in 17. Use the setup above with 65,536 span reductions or 524,288 updates cycling through 64 samples. Discard three batches and take the median of eleven.

BenchmarkDotNet reported no managed allocations for the eight `Sum`, `Mean` and compensated workloads on 1,000,003 elements. Timing varied, especially for double. Use 6 warmups and 14 iterations of 140 ms with the memory diagnoser to repeat.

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

On 2026-12-31 at `e46e3d1`, the [Release commands](../AGENTS.md#checks-from-the-solution-root) succeeded with SDK 11.0.101 and .NET 8.0.34 on Windows x64. The same CA1517 suggestion appeared. There were 579 passes, one deliberate skip and no failures. The [release review](plans/archive/release-bugfixes.md) records separate observations drawn from inspection and small Release programs against that DLL. They are outside the committed suite.

The [published 16.0.0 package](https://www.nuget.org/packages/Redzen/16.0.0) and local tag `v16.0.0` provide a comparison point. In `git diff -U0 v16.0.0..e46e3d1 -- Redzen`, only blank lines and region directives disappeared. The baseline carried the framework-change release note from the move to .NET 8 in `4db637c`.

For a consumer check, use a fresh .NET 8 console project with C# 12, only the local Release directory as a package source, an isolated packages folder and an exact package version. The restored package and loaded DLL matched the local build by file hash. The packaged README matched the checkout. Its [three examples](../README.md#examples) ran separately as written, producing `Write`, `Range 39.49 to 141.15` and the ordered rows `10, 30, 30`, `B, A, C`, `21, 18, 19`. Batch 8 repeated this check for 17.0.0 with the same outputs.

## Redzen 17.0.0

**Owner decision · 31 December 2026.** Keep one .NET 8 package and mark the behavioural changes with a major version. The [NuGet version index](https://api.nuget.org/v3-flatcontainer/redzen/index.json) ended at 16.0.0 when checked. Package release notes live in [Redzen.csproj](../Redzen/Redzen.csproj). See the [upgrade guide](../README.md#upgrading-from-1600) for affected callers. The [TimSort notice review](plans/timsort-notices.md) remains deferred. No package was published.

**Verification · 1 January 2027.** Windows x64, SDK 11.0.101, .NET 8.0.34. A clean Release build had zero warnings or errors. Including the [HighRes regressions](random-and-sampling.md#range-boundaries), 858 tests passed with the deliberate 4 GB TimSort skip in each configuration (default, `DOTNET_EnableAVX2=0`, `DOTNET_EnableHWIntrinsic=0`). A sandboxed restore gave NU1900 when the NuGet index was unreachable. A fresh `dotnet restore Redzen.sln --force --no-http-cache` with network access cleared it.

**Compatibility.** The [NuGet 16.0.0 package](https://www.nuget.org/packages/Redzen/16.0.0) passed `dotnet nuget verify --all` with network access and records commit `42861e2`, the local tag. Compare using `dotnet pack Redzen/Redzen.csproj -c Release --no-build` with `EnablePackageValidation=true`, `PackageValidationBaselinePath` pointing to the downloaded package, and both `ApiCompatEnableRuleCannotChangeParameterName` and `ApiCompatEnableRuleAttributesMustMatch` set to true.

**Intentional API break · 2 January 2027.** Standard compatibility passed before the [relative weight change](random-and-sampling.md#discrete-outcomes). It now reports four CP0002 removals on `DiscreteDistribution<T>` alone. The two array constructors and array getters for `Probabilities` and `Labels` give way to span constructors and read-only `Weights` and `Labels` spans. Recompile consumers. Strict mode additionally lists the four replacements, the two compensated methods and the assembly version change (CP0003). Reflection confirmed only those four replacements since `9927983`. Release built without warnings or errors, with 932 passes and the usual 4 GB skip. All three packaged README examples produced their expected output.

When switching validation modes, check the build log for `RunPackageValidation`. The SDK can reuse the previous result after a change in command-line properties alone. With SDK 11.0.101, passing a fresh file path under ignored `tmp/` for `_ApiCompatValidatePackageSemaphoreFile` forced each comparison to run.

**[Bernoulli trials](random-and-sampling.md#discrete-utility-coverage) · 2 January 2027.** Release built without warnings or errors, with 946 passes and the usual 4 GB skip. Both packaged overloads matched 43,485,984 integer reference trials each and the next word after 7,776 fills. Compare the top 53 bits of `NextULong()` with `ceil(p × 2⁵³)` using strict less-than. For XorShift use `NextUInt()` and 2³². For each generator, type and seed (0, 1, 42, `ulong.MaxValue`), use +0, −0, `Epsilon`, 1/4096, 0.1, 0.375, 0.5, the predecessor of one and one. For each probability, fill lengths 0–2, 31–33, 63–65, 257, 1,024 and 65,536 in order. The next word also matched the former `NextUnitInterval<T>()` sequence.

**Package checks.** Inspect `Redzen/bin/Release/Redzen.17.0.0.nupkg` as a ZIP. It has one target, `lib/net8.0`, with a DLL and XML documentation, the README and standard NuGet metadata. The manifest has no runtime dependencies. The [example check](#single-package-release-baseline) used version `[17.0.0]` in a new project with a fresh restore folder. The restored package, DLL and XML matched the Release files by hash. The packaged README matched the checkout. Each of its three C# blocks ran independently and produced the baseline output.

### Behaviour compared with 16.0.0

The [packaged upgrade guide](../README.md#upgrading-from-1600) distinguishes behaviour changes from [existing restrictions](../README.md#existing-restrictions). To check a consumer compiled against 16.0.0, load the same program with each package DLL in separate `AssemblyLoadContext` instances. Selected results on .NET 8.0.34 follow.

| Input | 16.0.0 | 17.0.0 |
| --- | --- | --- |
| TimSort keys [2,1], values [20,10,55] | Values [10,20,55] | `ArgumentException` |
| Same inputs, `values.AsSpan(0, keys.Length)` | Values [10,20,55] | Values [10,20,55] |
| TimSort on two items, one null `int[]` variable passed by reference twice | Accepted | `ArgumentException` |
| One-item list, `AsSpan(1,1)` or `RemoveRange(1,1)` | `AggregateException` | `ArgumentException` |
| `LightweightList<object>.SetInternalArray(new string[3])` | Count 3 | `ArgumentException` |
| `MeanSquaredDelta<int>` on [int.MinValue] and [int.MaxValue] | 1 | `OverflowException` |
| `MeanSquaredDelta` on two empty spans | NaN for double, `DivideByZeroException` for int and decimal | 0 for each |
| `HistogramData.LookupBinIndex(1)` on [0,1] with two bins | 2 | 1 |
| Histogram of `[-1e308, 1e308]` with one or two bins | `IndexOutOfRangeException` in both cases | One bin of width `double.PositiveInfinity` with count 2, or two of width `1e308` with count 1 each |
| `new FileByteArray(path, -1)` over a two-byte file | `OverflowException`, file truncated to zero bytes | `ArgumentOutOfRangeException`, file still two bytes |
| `new DefaultRandomSeedSource(1025)` | 2,048 generators | `ArgumentOutOfRangeException` |
| Parameterless seed source and `RandomDefaults` in a fresh process with `DOTNET_PROCESSOR_COUNT=1025` | 2,048 generators each | 1,024 generators each |
| `SortUtils.IsSortedAscending<double>` on [2,NaN,1] | True without a comparer, false with the explicit default | Same |

### Seeded comparisons with 16.0.0

Use seed 1, restart the source for each workload and compare 10,000 outputs bit for bit on Windows x64 with .NET 8.0.34 unless indicated. See [random and sampling](random-and-sampling.md) and [sort ties](sorting.md#input-restrictions-and-mutation) for the reasons.

| Workload | Results that differed |
| --- | --- |
| `NextULong` on all six generators | Zero for each generator. |
| [NextDoubleHighRes](random-and-sampling.md#range-boundaries) | Xoshiro256 StarStar 1,641, Plus 1,699, PlusPlus 1,678, Xoshiro512 StarStar 1,692, WyRandom 1,701 and XorShift 1,727. Each difference was one step. |
| Next word after byte fills of lengths 0–33 | Exactly the 25 non-multiples of four on XorShift. Zero on the others. |
| Legacy XorShift `NextHalfNonZero` | 10,000. The first value changed from infinity to a finite value. |
| Stateless Box–Muller scalar calls | 9,999 for float and 9,999 for double. The first draw agreed. |
| Double Box–Muller span, source-owning Box–Muller scalar, Ziggurat scalar | Zero in each case. |
| Double uniforms | Zero over [−1,2), 5,007 between 1 and its successor, 10,000 over the full finite range. |
| Discrete draws | 9,997 for 4,096 Half ones, 42 for 1,000 float ones, zero for double weights [6,3,1] and 4,993 for [0,1e−7]. The next random word matched in all four cases. The earlier float result of 44 preceded the switch to `NextDouble()` for all draws. |
| Next word after shuffling ties | Zero differences for integers [1,2,1,2,6,5,3], doubles [1,2,−0,1,+0,2,6,5,3] and strings [c,a,b,a,c,d]. With an explicit default comparer, zero differences for two NaNs and for [null,b,null,a]. |

For an independent HighRes check, replay the words, append a nonzero tail and compare exact integer distances to adjacent doubles. All 60,000 seeded draws and 9,799 scripted cases matched on .NET 8.0.34, 9.0.23, 10.0.16 and 11.0.1. The next raw word also agreed for each seeded run.

## Setup baseline

On 2026-12-19, at source revision `160b0ec`, the Release build succeeded with SDK 11.0.101 targeting .NET 8. The suite passed 579 tests, skipped the 4 GB case and failed none. A fresh restore cleared the initial NuGet feed warning (NU1900). The initial compilation suggested a read-only span in the [Base64 fuzzer](../Redzen.Tests/IO/Base64EncodingOutputStreamFuzzerTests.cs) (CA1517). No benchmarks were timed. The subject notes distinguish separate .NET 8 checks from assertions in the suite.
