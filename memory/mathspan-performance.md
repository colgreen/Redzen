# MathSpan on finite data

**Discussion · 2 January 2027.** The owner explained that these routines originated in SharpNEAT, where non-finite values indicated an upstream error. The question is what [NaN propagation](numerics.md#mathspan-and-non-finite-values-in-net) costs callers with valid data. These are local experiments. No new extrema API or implementation was agreed.

## Where checks run

In [MathSpan](../Redzen/MathSpan.cs) at `2fc47b3`, `Min`, `Max` and `MinMax` check each float or double input vector and each scalar element for NaN. Infinities compare normally. [HistogramData](../Redzen/Numerics/HistogramData.cs) relies on propagation to reject non-finite samples by checking both outputs once. [DiscreteDistribution](../Redzen/Numerics/Distributions/DiscreteDistribution.cs) already validates weights before calling `Max`.

`Clip` validates its bounds once. Ordinary binary sums, means, products and squared sums need no scan for special values. The [extra cost of MeanSquaredDelta for float](build-and-package.md#benchmark-setup-findings) comes from widening to double before subtraction and squaring. Even finite inputs can overflow a float square while the mean fits. For example, compare [2⁶⁴, 0] with [0, 0]. The mean is 2¹²⁷.

## Scalar NFloat mean squared differences

**Owner decision · 2 January 2027.** Keep `MeanSquaredDelta<NFloat>` scalar, as for [compensated sums](compensated-sums.md#non-finite-inputs-and-intermediate-overflow). Preserve finite means when an intermediate square or sum overflows. See the [examples and non-finite rules](numerics.md#mathspan-and-non-finite-values-in-net).

On x86, reusing the Half loop with `double.CreateChecked` left two conversion calls per pair and took about 3.6 ns per pair on long spans. The [.NET 8 NFloat layout](https://github.com/dotnet/runtime/blob/v8.0.0/src/libraries/System.Private.CoreLib/src/System/Runtime/InteropServices/NFloat.cs) allows the 32-bit span to be read as floats without copying. Use the scalar tail of `MeanSquaredDeltaSingle` for the entire span. The JIT emits two scalar widening instructions and no calls inside that loop. On x64 keep the existing scalar sum and use the double retry when the total is infinite.

| Windows .NET 8.0.34 | `cf7d492` | Scalar with overflow protection |
| --- | ---: | ---: |
| x86, 4 pairs | 7.4 ns/call | 9.9 ns/call |
| x64, 4 pairs | 6.6 ns/call | 19.9 ns/call |
| x86, 65,536 pairs | 0.65 ns/pair | 0.78 ns/pair |
| x64, 65,536 pairs | 0.66 ns/pair | 0.66 ns/pair |

**Reproduction.** Build Release, disable tiered compilation and compare the previous source under a different class name with the built library. Fill lengths 4, 17, 257 and 65,536 with `i % 24` against `i % 17`. Call directly for `2_000_000 / length` iterations, accumulating results and keeping the total alive. Alternate order for four warmups and 15 timed rounds. Take the median within each of three processes, then the median across processes. For the generated instructions set `DOTNET_JitDisasm=*SquaredDelta*`. These short timings are sensitive to code layout.

**Scalar agreement.** For lengths 1–257 try 24 pairs of NFloat spans with offsets 3 and 1. Use alternating draws from `new Random(1524)` mapped with `2 * NextDouble() - 1`. Cycle through unmodified pairs, replacing a random left value with x, filling the left span with x/2 and replacing the first left value with 2²⁷. Use x = 2⁶⁴ for x86 or 2⁵¹² for x64. Sum squared differences of `NFloat.Value` in order in double precision. On infinity retry with differences divided by 65,536 and multiply the mean by 2³² before converting back. All 6,168 cases agreed in both orders in the [six configurations](compensated-sums.md#non-finite-inputs-and-intermediate-overflow).

## MinMax timings

Windows x64, Ryzen 7 PRO 5750GE, 256-bit vectors, Release. Each entry is the median time per call over five processes. The spans contained only finite values. The last two columns are experiments with the same two independent pairs of vector accumulators.

| .NET 8.0.34 | v16.0.0 | Current | Two pairs with NaN mask | Two pairs without NaN checks |
| --- | ---: | ---: | ---: | ---: |
| 64 floats | 11.0 ns | 12.1 ns | 15.1 ns | 10.5 ns |
| 64 doubles | 10.0 ns | 10.2 ns | 9.6 ns | 8.0 ns |
| 65,536 floats | 3.66 µs | 3.79 µs | 3.50 µs | 2.78 µs |
| 65,536 doubles | 7.43 µs | 7.59 µs | 6.54 µs | 5.61 µs |

For the mask, start with `Vector.Equals(first, first)`. AND in `Vector.Equals(x, x)` for every new input vector. A NaN clears a lane permanently. Test once after the loop by reinterpreting the mask as integers and checking that all bits are set. Keep the usual scalar tail checks. This gives up early exit on a NaN in the vector loop. The trial seeded both pairs from the first vector, processed two vectors per iteration when at least four more remained, combined the pairs and handled a leftover vector separately.

**Runtime matters.** In a separate comparison, change only the vector min/max calls in the current extrema methods to [Vector.MinNative](https://learn.microsoft.com/en-us/dotnet/api/system.numerics.vector.minnative?view=net-10.0) and [Vector.MaxNative](https://learn.microsoft.com/en-us/dotnet/api/system.numerics.vector.maxnative?view=net-10.0). Keep every NaN check. For 65,536 floats this reduced the time from 12.87 to 4.70 µs on .NET 10.0.16 and 12.83 to 3.90 µs on .NET 11.0.1. For doubles the corresponding times were 25.72 to 8.24 µs and 25.66 to 7.63 µs.

The .NET 8 JIT here emitted `vminps` and `vmaxps` for ordinary float vector operations. The newer runtimes used a sequence of comparisons and blends for the ordinary operations and emitted those two instructions for the native ones. The native APIs require a .NET 9 or later target and leave NaN and signed-zero behaviour to the platform. Redzen targets .NET 8. Running the same `net8.0` benchmark assembly on .NET 11 also produced the longer sequence. A stricter signed-zero guarantee would need separate work.

## What a caller can rely on

**Zero ties · 2 January 2027.** The owner accepted either sign when both signs of zero tie. With eight +0 values followed by eight −0 values, `Min` and `Max` agreed with the two outputs of `MinMax`. For float and double on Windows x64 with 128-bit or 256-bit vectors, .NET 8.0.34 gave (−0, −0). On .NET 9.0.23, 10.0.16 and 11.0.1 the same assembly gave (−0, +0). Disabling intrinsics gave (+0, +0) throughout. Half and NFloat gave (+0, +0) in every configuration. The x86 .NET 8 results matched x64.

**Numerical check.** For each type and configuration above, compare all four results with a scalar scan that propagates NaN. For offsets 0, 1 and 3 and lengths 1–65, surround each span with NaNs. Fill with `new Random(1524)` draws from `Next(-1000, 1001)`. At each position try NaN, +∞ and −∞ separately. For lengths of at least three, follow −∞ with +∞, then add a NaN after both, wrapping the indices. Also check constant spans of each special value and a span of maximum finite values ending with the minimum finite value. All 33,132 cases per type and configuration agreed.

The owner raised portability across unknown runtimes and instruction sets. Even on one machine the reduction order matters. Try the v16 double `Min` loop using `Vector.MinNative` on .NET 10 and 11, or the original `Vector.Min` on .NET 8. For `[0, -42, 2, 3, 4, NaN, 6]` and the same span with 7 appended, the unchecked results on this x64 machine were −42 then 0 with 256-bit vectors, 0 then 0 with 128-bit vectors and −42 both times with intrinsics disabled. At eight elements the 256-bit path starts and NaN replaces −42 in its lane. Keeping Redzen's input checks gave NaN throughout, including with native instructions.

An unchecked extrema API could require NaN-free input, accept infinities and leave the sign of a zero tie unspecified. This is different from ignoring NaNs, which would require −42 in both examples. The choice of instructions can remain internal. No public name or contract has been agreed for such a variant.

## Reproducing the comparison

Compile the source of each version under a separate namespace for the runtime being measured. Use SDK 11.0.101, `DOTNET_TieredCompilation=0`, and seeds 71, 131, 499, 2309 and 9017 in separate processes. Fill 65,538 values with `new Random(seed)` draws of `NextDouble() - 0.5`, casting for float. Use slices starting at index 1. Time repeated direct calls to each variant, accumulating each output separately and consuming both totals. Rotate the order each round and shuffle it after a full rotation.

For the table, use nine warmups and 21 timed rounds, targeting 2.3 ms per batch for the masked pair. Include single-pair trials with a mask and with per-vector branches. For the two-way native comparison, use eight warmups and 17 rounds targeting 1.8 ms for the native version. Take the median within each process, then across processes. Inspect with `DOTNET_JitDisasm=*MathSpan:MinMax*`.

Short timings varied with input, code layout and warmup. In a separate .NET 8 check with tiered compilation enabled, cycling through 256 spans of 4,096 values, the median paired increase from v16 to current was 2.8% for float and 2.2% for double. These measurements do not establish an end-to-end SharpNEAT impact.

**Correctness check.** Compare the NaN-aware trials and current methods to a scalar scan on .NET 8, 10 and 11 with 256-bit vectors, 128-bit vectors and intrinsics disabled. All agreed numerically for Half, float and double. Move a NaN through each position of lengths 1–129 at offsets 0, 1 and 3. Also check longer spans, all NaNs, infinities, both zeros and finite extremes. The comparison treats the two zero signs as equal and ignores NaN payloads.
