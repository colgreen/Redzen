# Redzen

Redzen is a general-purpose .NET library written in C#. It includes pseudo-random number generators, distribution samplers, numerical routines, sorting algorithms, collections and streams. Many APIs work on `Span<T>`, so you can reuse buffers and process slices of an array without copying the data.

Much of the code started life in [SharpNEAT](https://github.com/colgreen/sharpneat) and other projects. Redzen brings it together for reuse, with an emphasis on clarity, testing, speed and memory efficiency.

## Install

Redzen currently targets .NET 8 (`net8.0`). To install [Redzen from NuGet](https://www.nuget.org/packages/Redzen), run this command in your project directory.

```sh
dotnet add package Redzen
```

## Examples

Each example runs on its own as `Program.cs` in a console project using C# 12 or later.

### Choose an operation by weight

Redzen's stream tests use a discrete distribution to choose the next operation. In this simplified example, a write is twice as likely as a read and six times as likely as a seek.

```csharp
using System;
using Redzen.Numerics.Distributions;
using Redzen.Random;

var rng = RandomDefaults.CreateRandomSource(seed: 42);
string[] operations = ["Write", "Read", "Seek"];
var choices = new DiscreteDistribution<double>([6, 3, 1]);

int index = choices.Sample(rng);
Console.WriteLine(operations[index]); // Write
```

The constructor normalises the weights in place to give probabilities of 60%, 30% and 10%. By default, `Sample` returns a zero-based index. You can also supply your own integer labels when you construct the distribution.

### Fill a buffer with Gaussian samples

Use `sampler.Sample()` for a single draw or pass a span to fill it in one call.

```csharp
using System;
using Redzen;
using Redzen.Buffers;
using Redzen.Numerics.Distributions;

var sampler = GaussianDistributionSamplerFactory.CreateSampler<double>(
    mean: 100, stdDev: 15, seed: 42);

using var buffer = new RentedArray<double>(1_000);
Span<double> samples = buffer.AsSpan();
sampler.Sample(samples);

MathSpan.MinMax(samples, out double min, out double max);
Console.WriteLine($"Range {min:F2} to {max:F2}");
```

`MathSpan.MinMax` reads directly from the same buffer. The `using` declaration returns the array to the pool at the end of the scope.

### Sort related arrays together

Each reading has a time, a sensor ID and a value. `TimSort.Sort` sorts the times in place and moves the corresponding IDs and values with them.

```csharp
using System;
using Redzen.Sorting;

int[] times = [30, 10, 30];
string[] sensors = ["A", "B", "C"];
int[] values = [18, 21, 19];

TimSort.Sort<int, string, int>(times, sensors, values);

Console.WriteLine(string.Join(", ", times));   // 10, 30, 30
Console.WriteLine(string.Join(", ", sensors)); // B, A, C
Console.WriteLine(string.Join(", ", values));  // 21, 18, 19
```

The sort is stable. A and C both reported at time 30, so their readings keep their original order.

## Upgrading from 16.0.0

Redzen 17.0.0 keeps a single .NET 8 package. Review these behaviour changes before upgrading.

- **Replaying a seed.** The obsolete `XorShiftRandom` now retains its full state after partial byte fills and corrects its non-zero Half draws. Stateless Box–Muller scalar calls draw a fresh pair each time. The source-owning sampler still caches the second value. Scaled uniform endpoints, very small `NextDoubleHighRes` results and discrete sampling can also change. Rebuild a discrete distribution when changing its weights.
- **Sorting.** Pass equal-length, non-overlapping spans to `TimSort` and `IntroSort`. Slice longer arrays to the active length. Exclude null and NaN keys before sorting. Both are fine as payloads. For TimSort workspace, pass separate variables containing either all nulls or equally sized, disjoint arrays that do not overlap the inputs.
- **Sorting helpers.** The `SortUtils.IsSortedAscending` and `SortUtils.SortUnstable` overloads without a comparer assume non-null elements without NaNs. If the span can contain either, pass `Comparer<T>.Default` explicitly to put them first and treat them as ties, or supply your own comparer.
- **Lists and buffers.** `LightweightList<T>` rejects incompatible backing arrays. If you catch `AggregateException` around `AsSpan(start, length)` or `RemoveRange`, catch `ArgumentException` for a combined range past the count. `CircularBuffer<T>` requires positive capacity and valid live indices. Treat each `RentedArray<T>` as a single-owner rental. Dispose only the owner, once.
- **Numbers.** `MathSpan.Min`, `Max` and both outputs of `MinMax` propagate NaN. `Clip` rejects reversed or NaN bounds. `MeanSquaredDelta` returns zero for two empty spans and throws `OverflowException` if an integer result cannot fit. Statistics and medians can differ due to wider arithmetic. Histograms require finite samples and a positive bin count. `PrimeUtils` treats 2 as the first prime.
- **Compact storage.** `CompactIntegerList` counts distinct integers and enumerates them in order. `FixedPointDecimal.TryParse` accepts up to six fractional digits. Use `TryParseTruncate` to discard extra digits and clamp out-of-range magnitudes. Both reject malformed text.
- **Files and streams.** `FileByteArray(path, length)` initialises a sibling file before replacing the destination. Allow space for both files and permission to create and rename files. File identity and metadata may change. `MemoryBlockStream` zeroes gaps after truncation. Incomplete Base64 integer sequences now throw `ArgumentException`.

## Redzen project map

| Namespace | What you can do |
| --- | --- |
| `Redzen.Random` | Choose an `IRandomSource` such as `Xoshiro256StarStarRandom` (the default) or `WyRandom`. |
| `Redzen.Numerics.Distributions` | Draw weighted outcomes or create uniform and Gaussian samplers. The `.Float` and `.Double` namespaces include Ziggurat and Box–Muller Gaussian samplers. |
| `Redzen.Sorting` | Sort keys with up to two value spans using `TimSort.Sort`. `IntroSort.Sort` takes two value spans. |
| `Redzen` | Sum values with `MathSpan.Sum`, shuffle with `SpanUtils.Shuffle` or search with `SearchUtils.BinarySearch`. |
| `Redzen.Numerics` | Round up with a probability equal to the fractional part. For example, `NumericsUtils.StochasticRound` rounds 2.25 up 25% of the time. |
| `Redzen.Buffers` | Rent an array and access a span of the requested length with `RentedArray<T>`. |
| `Redzen.Collections` | Edit list items via `LightweightList<T>.AsSpan()` or replace the top item with `LightweightStack<T>.Poke`. |
| `Redzen.Structures` | Keep the latest items in a `CircularBuffer<T>` or track a rolling mean with `CircularBufferWithStats<T>`. |
| `Redzen.Structures.Compact` | Store consecutive integers as bitmaps with `CompactIntegerList`. |
| `Redzen.Linq` | Visit an integer range in random order with `EnumerableUtils.RangeRandomOrder`. |
| `Redzen.IO` | Grow a stream in blocks with `MemoryBlockStream` or keep an underlying stream open with `NonClosingStream`. |

## Build and test

With an SDK that targets .NET 8 and the .NET 8 runtime installed, run these commands from the [repository root](https://github.com/colgreen/Redzen).

```sh
dotnet build Redzen.sln -c Release
dotnet test Redzen.Tests/Redzen.Tests.csproj -c Release --no-build
```

For design notes, tests and open questions, start with `memory/summary.md` in the source checkout.
