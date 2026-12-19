At the start of each session, read and follow [Lode Working](lode-working.md).
Then read the [project summary](memory/summary.md) for context and any work in progress.
Project-specific rules in this file take precedence.

## Working on Redzen

- Find the owning public API, its XML comments and callers in [Redzen](Redzen/). Check the corresponding [tests](Redzen.Tests/) and the [subject map](memory/map.md). Keep examples and decisions with their subject when updating the Lode.
- Follow [.editorconfig](.editorconfig) and the surrounding C# style. Keep the reason for explicit `Slice` calls in mind before applying automated simplifications. Check related overloads, numeric types and scalar and vector paths where they share a contract.
- Use the repository root's ignored `tmp/` for disposable work. Keep reproducible inputs and observations in the project record. The [shared instructions](lode-working.md) and [their licence](lode-working.LICENSE) travel together unchanged.

## Checks from the solution root

Use an SDK that targets .NET 8 and the .NET 8 runtime for tests. After a code change, run the relevant tests. For example, use `dotnet test Redzen.Tests/Redzen.Tests.csproj -c Release --filter "FullyQualifiedName~Redzen.Sorting"` for sorting. For cross-cutting changes, build the solution and run the suite.

```powershell
dotnet build Redzen.sln -c Release
dotnet test Redzen.Tests/Redzen.Tests.csproj -c Release --no-build
```

The second command uses the preceding build. See [build and verification notes](memory/build-and-package.md) for statistical tests, the skipped large allocation and benchmark selection. For documentation changes, follow the relative links from here and the [README](README.md), then check the diff for whitespace errors.
