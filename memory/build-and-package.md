# Build, checks and package contents

The [solution](../Redzen.sln) builds three .NET 8 projects. The tests and benchmarks both reference the library. Only [Redzen.csproj](../Redzen/Redzen.csproj) produces a package. Its version is 16.0.0. Commit `4db637c` records the move to a new major version because the target framework changed. This describes the checkout, without assuming a particular release is live on NuGet.

The library enables nullable annotations, unsafe code, XML documentation and recommended analysis. StyleCop is a private build dependency. The README serves both as the [source catalogue](../README.md#redzen-project-map) and as the package readme. The package omits `memory/summary.md`, so the README gives its path in plain text. In a checkout, [AGENTS.md](../AGENTS.md) links directly to the summary. Building the library creates a local package under `Redzen/bin/<configuration>/`.

## How to check a change

The [commands in AGENTS.md](../AGENTS.md#checks-from-the-solution-root) build all three projects. For a targeted test filter, use the namespace in the test file. The [xUnit project](../Redzen.Tests/Redzen.Tests.csproj) uses `Redzen` as its root namespace. FluentAssertions and MathNet.Numerics are test dependencies.

- A fixed seed makes a particular generator and call sequence repeatable. For example, the [default generator fixture](../Redzen.Tests/Random/Xoshiro256StarStarRandomTests.cs) runs the [common source tests](../Redzen.Tests/Random/RandomSourceTests.cs) with seed 1.
- Some tests take fresh samples. The [Gaussian tests](../Redzen.Tests/Numerics/Distributions/Double/ZigguratGaussianDistributionTests.cs) use [large samples and tolerances](../Redzen.Tests/Numerics/Distributions/Double/GaussianDistributionTestUtils.cs). Keep the failing parameters and measured error if one fails. A passing rerun alone cannot explain the first result.
- [TimSortStackSizeTest2](../Redzen.Tests/Sorting/TimSortStackSizeTest2.cs) explicitly skips a 4 GB allocation. The [smaller regression](../Redzen.Tests/Sorting/TimSortStackSizeTest.cs) runs normally.

[BenchmarkDotNet](../Redzen.Benchmarks/Redzen.Benchmarks.csproj) measures performance separately. `dotnet run -c Release --project Redzen.Benchmarks/Redzen.Benchmarks.csproj` runs the list in [Program.Main](../Redzen.Benchmarks/Program.cs). It passes a fixed array of types to `BenchmarkRunner.Run` and takes no command-line arguments. Check the actual workload before drawing comparisons. For example, [TimSortKVWBenchmarks](../Redzen.Benchmarks/Sorting/TimSortKVWBenchmarks.cs) restores unsorted keys before each iteration and passes work arrays by reference.

## TimSort notices

**Open release question.** A package consumer and a reader of the source encounter different licence descriptions.

| Where to check | What it says |
| --- | --- |
| [Library project](../Redzen/Redzen.csproj) | `PackageLicenseExpression` is `MIT`. |
| [Root licence](../LICENSE.txt) | MIT, with a final paragraph identifying `TimSort.cs` as GPL version 2 only and referring to its header. |
| [TimSort.cs](../Redzen/Sorting/TimSort.cs) | The public entry points refer back to `LICENSE.txt`. |
| [Keys](../Redzen/Sorting/TimSortOfK.cs), [one value span](../Redzen/Sorting/TimSortOfKV.cs) and [two value spans](../Redzen/Sorting/TimSortOfKVW.cs) | All three implementations carry Oracle and Google notices, GPL version 2 only language and the Classpath exception. |

The filename matters. On 2022-07-09, commit `7f618fc` moved generic parameters to the public methods. Compare `git show 7f618fc^:Redzen/Sorting/TimSort.cs` with today's wrapper. The earlier file had the implementation header. This helps explain the stale pointer. The refactor describes an API decision and does not establish the intended package terms.

During setup, inspecting the local Release `.nupkg` as a ZIP showed an MIT expression in `Redzen.nuspec`, the README, DLL and XML documentation, with no standalone licence or exception text. To recheck, build locally and compare the manifest and archive entries with the files above. The intended notices for each file and the shipped assembly remain unresolved. The separate [Lode Working licence](../lode-working.LICENSE) covers the shared instructions.

## Setup baseline

On 2026-12-19, at source revision `160b0ec`, the Release build succeeded with SDK 11.0.101 targeting .NET 8. The suite passed 579 tests, skipped the 4 GB case and failed none. A fresh restore cleared the initial NuGet feed warning (NU1900). The initial compilation suggested a read-only span in the [Base64 fuzzer](../Redzen.Tests/IO/Base64EncodingOutputStreamFuzzerTests.cs) (CA1517). No benchmarks were timed. The subject notes distinguish separate .NET 8 checks from assertions in the suite.
