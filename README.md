# Redzen

Redzen is a general-purpose .NET library written in C#. It includes pseudo-random number generators, distribution samplers, numerical routines, sorting algorithms, collections and streams. Many APIs work on `Span<T>`, so you can reuse buffers and process slices of an array without copying the data.

Much of the code started life in [SharpNEAT](https://github.com/colgreen/sharpneat) and other projects. Redzen brings it together for reuse, with an emphasis on clarity, testing, speed and memory efficiency.

## Install

Redzen currently targets .NET 8 (`net8.0`). To install [Redzen from NuGet](https://www.nuget.org/packages/Redzen), run this command in your project directory.

```sh
dotnet add package Redzen
```

If you use 16.0.0, [review the breaking changes](#upgrading-from-1600) before upgrading.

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

The weights 6, 3 and 1 give probabilities of 60%, 30% and 10%. The distribution copies the weights and keeps their original values. If all weights are zero, every outcome has the same chance. By default, `Sample` returns a zero-based index. You can also supply your own integer labels when you construct the distribution.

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

**Recompile callers of `DiscreteDistribution<T>`.** Its constructors and properties have changed. See [breaking changes and migration](#breaking-changes-and-migration). Redzen also adds two [compensated arithmetic methods](#compensated-sums-and-means) and still ships as one `net8.0` package. If you check the exact assembly version, update it from `16.0.0.0` to `17.0.0.0`.

Other changes can cause existing calls to throw new exceptions, produce different results or consume a different number of random draws.

### Compensated sums and means

For `Half`, `float` and `double`, `MathSpan.Sum` and `MathSpan.Mean` keep the fast arithmetic of 16.0.0. Use `MathSpan.SumCompensated` and `MathSpan.MeanCompensated` when accuracy matters more than speed. They track rounding errors in double precision and return the original element type.

For example, given `double[] values = [1e16, 3, -1e16];`, ordinary addition rounds the middle contribution to 4. `MathSpan.SumCompensated<double>(values)` returns 3 and `MathSpan.MeanCompensated<double>(values)` returns 1. Call the mean method directly when the sum might overflow. It can still return a finite mean.

The correction itself can lose precision. Results can vary with the order of addition and the hardware vector width. If an intermediate double sum overflows, rescaling can round very small terms to zero. In `CircularBufferWithStats<T>`, removing large values can leave a running sum that differs from summing the remaining values afresh.

### Breaking changes and migration

| API | What changes in 17.0.0 | What to do |
| --- | --- | --- |
| `TimSort.Sort`, `IntroSort.Sort` | Unequal or overlapping spans now throw `ArgumentException` before sorting. In 16 a longer value span could work. | Pass disjoint spans of equal length. For a longer array, pass `values.AsSpan(0, keys.Length)`. |
| `TimSort.Sort` with workspace | Mixing null and non-null work arrays, passing unequal lengths or overlapping storage (including `ref` arguments) throws `ArgumentException`. A covariant work array can throw `ArrayTypeMismatchException`. | Start with separate variables set to null and reuse the arrays returned by reference. If supplying arrays, use the exact element types, equal lengths and storage separate from each other and the inputs. |
| `LightweightList<T>.SetInternalArray` | Both overloads reject covariant arrays with `ArgumentException`. The count may now equal the array length, including zero. | For `LightweightList<object>`, copy a `string[]` into an `object[]`. A cast alone keeps the original array type. |
| `LightweightList<T>.AsSpan(start, length)` and `RemoveRange(index, count)` | A combined range past `Count` now throws `ArgumentException` instead of `AggregateException`. | Update exception handlers. Negative arguments still throw `ArgumentOutOfRangeException`. |
| `MathSpan.MeanSquaredDelta` | Two empty spans return zero for all types. In 16 they produced NaN for binary floating point or `DivideByZeroException` for integers and decimal. An out-of-range integer result now throws `OverflowException`. | Check for empty spans before calling if you must distinguish missing data from zero. Widen integer inputs when necessary. |
| `FileByteArray(filePath, length)` | A new zero-filled file replaces the destination only after initialisation succeeds. Previously the constructor truncated the existing file in place. Identity and metadata can change. | Allow space for both files and permission to create and rename in the directory. On Windows the new handle permits deletion and renaming. |
| `DiscreteDistribution<T>` | Constructors take read-only spans and copy their inputs. `Weights` replaces `Probabilities` and exposes the original relative weights. Both `Weights` and `Labels` are read-only spans. | Arrays still work as positional arguments after recompiling. For named arguments, change `probArr` to `weights` and `labelArr` to `labels`. Construct a new distribution to change either input. |

For [weighted outcomes](#choose-an-operation-by-weight), the constructor no longer normalises the caller's array in place. The old cutoff near `1e-6` is gone. For example, `[0, 1e-7]` always selects the second outcome. The uniform fallback applies only when all weights are zero, including after `RemoveOutcome()`.

### Input validation and resource lifetimes

- `SearchUtils.BinarySearch` on a list range throws `ArgumentOutOfRangeException` for a negative index or length and `ArgumentException` for a range beyond `Count`. A miss still returns the complement of the insertion index within that range.
- `CircularBuffer<T>` and `KeyedCircularBuffer<K,V>` throw `ArgumentOutOfRangeException` for non-positive capacity. In a non-empty buffer, positional indices outside `[0, Length)` throw `IndexOutOfRangeException`. Rejecting a duplicate key leaves the buffer intact.
- `CircularBufferWithStats<T>` now accepts a capacity of one. With a single slot, both `Sum` and `Mean` equal the latest value after each enqueue. For zero and negative capacities, the exception type changes from `ArgumentException` to `ArgumentOutOfRangeException`.
- `MathSpan.Clip` throws `ArgumentException` before writing if either bound is NaN or the minimum exceeds the maximum.
- `HistogramData.BuildHistogramData` throws `ArgumentException` for empty or non-finite input. A non-positive bin count or a bin width that rounds to zero throws `ArgumentOutOfRangeException`, as does passing NaN to `LookupBinIndex`. Copy bins before disposal. Afterwards, `GetBinSpan` and in-range lookups throw `ObjectDisposedException`.
- `MemoryBlockStream` throws `ArgumentOutOfRangeException` for a non-positive block size. Seeks before zero or past `int.MaxValue` fail without moving the position. `SetLength` on a closed stream throws `ObjectDisposedException`. Extending a truncated stream fills gaps with zeroes.
- `FileByteArray(filePath)` throws `IOException` for files larger than `int.MaxValue` bytes. The creation overload throws `ArgumentOutOfRangeException` for a negative length before touching the destination.
- `Base64Utils.FromBase64String` throws `ArgumentException` for invalid or incomplete encoded integers and `ArgumentNullException` for null. `Base64EncodingOutputStream` finalises once and closes the underlying stream even if the final write fails, unless you pass `leaveOpen: true`.
- `BoolArray` throws `ArgumentNullException` for a null backing array and `ArgumentOutOfRangeException` if the bit count rounded up to a multiple of 32 exceeds `int.MaxValue`.
- `DefaultRandomSeedSource(minConcurrencyLevel)` throws `ArgumentOutOfRangeException` above 1,024. The parameterless constructor caps its processor-based default at 1,024 generators. More callers can share the pool.
- Uniform sampler constructors, factories and `UniformDistribution` span fills throw `ArgumentOutOfRangeException` for non-finite bounds, a negative `max` supplied alone or `min > max`. Equal bounds are valid. Static single-sample methods check bounds only in Debug builds.
- Both `DiscreteDistributionUtils.SampleBernoulli` overloads throw `ArgumentOutOfRangeException` for NaN or a probability outside [0, 1]. The check runs before any draw or write, even for an empty span.
- `DiscreteDistributionUtils.SampleUniformWithoutReplacement` throws `ArgumentOutOfRangeException` for negative counts or more than `Array.MaxLength` outcomes with a non-empty sample.

### Results that can change

- `MathSpan.Min`, `Max` and both outputs of `MinMax` propagate NaN. Filter NaNs first to ignore them.
- `MathSpan.MedianOfSortedIntegers` rounds the exact median once to the nearest `double`, with ties to even. Results can change even for a single large middle value. Recheck exact results for even-length floating-point medians and `MeanSquaredDelta` after changes to precision and overflow handling.
- `MathSpan.Mean<decimal>` avoids overflow of the intermediate sum. `CircularBufferWithStats<T>` now maintains a compensated running sum and recalculates it after removing a non-finite value.
- Histogram counts and lookups now agree at bin boundaries. The maximum belongs to the last bin. Automatic sizing can produce an extra bin at perfect cubes, for example eight bins for 64 non-constant samples, up from seven.
- Histograms now accept finite samples even when `Max - Min` overflows. If you request a single bin in this case, `Increment` is `double.PositiveInfinity`. Use `Min` and `Max` for the finite bounds.
- `CompactIntegerList` stores distinct values in order. Input `[1, 1, 2]` now has `Count == 2`. `EnumerableUtils.RangeRandomOrder` with count zero returns an empty sequence.
- `FixedPointDecimal` orders negative values numerically. Re-sort stored values if they relied on the old order. Both parsers now accept `.5` and reject malformed text such as `+` or `1.123456junk`. `TryParse` allows up to six fractional digits. `TryParseTruncate` discards additional digits towards zero and clamps out-of-range values.
- `PrimeUtils.IsPrime` returns false below 2. `CeilingPrime(0)` and `CeilingPrime(1)` return 2, and inputs 710–718 now return 719.

### Replaying a seed

Keep the Redzen version with any seed used for exact replay. Check saved sequences before regenerating expected results.

- With the obsolete `XorShiftRandom`, `NextBytes` can change subsequent draws when the byte count is not a multiple of four. `NextHalfNonZero` now stays in (0, 1], and both generic unit-interval methods accept `Half`.
- Scalar `BoxMullerGaussianStatelessSampler` calls for float and double draw a fresh pair each time. Span fills can still use both values within one call. The source-owning sampler still caches its spare value.
- Scaled uniform samples can differ near an excluded upper endpoint or when subtracting finite bounds overflows.
- `NextDoubleHighRes` now rounds once in integer arithmetic before assembling the bits of the `double`. On .NET 8 x64, ordinary samples can differ by one representable value. Very small samples that previously became zero can now be nonzero. After 16 consecutive zero words the method now reads another word, which can change subsequent draws.
- `DiscreteDistribution<T>` takes one `NextDouble()` draw for every sample, for all weight types. It compares the draw against cumulative weights in double precision. Seeded results can change, especially for `Half` and `float`.
- `DiscreteDistributionUtils.SampleBernoulli` also takes one `NextDouble()` draw per trial, including at probabilities zero and one. Seeded `Half` and `float` results can change. With the default source, a `Half` probability of 1 in 4,096 previously gave 1 in 2,048.

### Existing restrictions

`TimSort` and `IntroSort` assume non-null keys without NaNs. Either is fine in accompanying values. The `SortUtils.IsSortedAscending` and `SortUtils.SortUnstable` overloads without a comparer make the same assumption about their elements. Pass `Comparer<T>.Default` explicitly to those helpers to order nulls and NaNs first and group ties.

`RentedArray<T>` remains a single-owner struct. Disposing a default instance is now safe. Dispose the owner once and avoid disposing copies.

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
