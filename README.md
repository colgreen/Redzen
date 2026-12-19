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
