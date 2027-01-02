# Rounding integer medians

**Owner decision · 2 January 2027.** [MathSpan.MedianOfSortedIntegers](../Redzen/MathSpan.cs) rounds the exact middle value or mean of the middle pair to the nearest double, with ties to even. This applies to every integer type and either sort direction. See the [regression tests](../Redzen.Tests/MathSpanMedianTests.cs) and [upgrade notes](../README.md#results-that-can-change).

## Why a direct conversion failed

At `b47a65c`, try [0, 2⁶⁴ + 2049] with BigInteger. The exact median is 2⁶³ + 1024.5. The two nearest doubles are 2⁶³ and 2⁶³ + 2048. The upper one is closer by 1.

The former `HalfIntegerSum` kept a 64-bit unsigned word with a sticky bit. For this pair the word was 2⁶³ + 1025. On Windows x64 .NET 8.0.34, the JIT converted it as a signed integer, rounding −2⁶³ + 1025 to −2⁶³ + 1024. Adding 2⁶⁴ then produced a tie and rounded down to 2⁶³. Inspect the Release build with `DOTNET_TieredCompilation=0` and `DOTNET_JitDisasm=*HalfIntegerSum*`. The same wrong result occurred on x86. The pair rounded correctly on .NET 9.0.23, 10.0.16 and 11.0.1 x64.

The same problem affected `ulong` spans [x] and [0, x] with x = 2⁶³ + 1025, and signed pairs [2⁶², 2⁶² + 1025]. A separate issue affects odd lengths. The [.NET 8 BigInteger conversion](https://github.com/dotnet/runtime/blob/v8.0.0/src/libraries/System.Runtime.Numerics/src/System/Numerics/BigInteger.cs#L1677-L1709) [shifts away low bits](https://github.com/dotnet/runtime/blob/v8.0.0/src/libraries/System.Runtime.Numerics/src/System/Numerics/NumericsHelpers.cs#L37-L86). A single 2⁵³ + 3 became 2⁵³ + 2 instead of 2⁵³ + 4.

## How the rounding works

For a middle pair with each value up to eight bytes, add in Int128. Split the sum into a signed high part and unsigned low 32 bits. Both convert exactly to double. For example, −1 splits into −1 × 2³² + (2³² − 1). Only the addition rounds. Halving the result is exact in this range.

`ScaleIntegerToDouble` takes the middle value for every odd length, or the exact BigInteger sum for a wider pair. Up to 63 bits, convert via a signed long and halve only for a pair. A sum of 3 must give 1.5, while a sum of 2¹⁰²⁴ must give the finite 2¹⁰²³. Integer division loses the half in the first example. Converting the sum to double before halving overflows in the second.

When a right shift is needed, preserve up to 63 bits in a signed long. The shift leaves more than 53 significant bits, so the midpoints between doubles in this range are even integers. If a discarded bit was set, choosing the odd neighbour prevents a false tie. For example, 2⁶⁴ + 2049 shifted right by two gives 2⁶² + 512, an exact midpoint. The discarded 1 means we must round up. Setting the low bit gives 2⁶² + 513. For negative inputs the arithmetic shift rounds down and the odd neighbour rule still works. [Math.ScaleB](https://learn.microsoft.com/en-us/dotnet/api/system.math.scaleb) restores the shift and applies the factor of one half together.

## Independent check

Represent twice the desired median as an integer. For magnitudes above 2⁵³, use `BigInteger.DivRem` with a unit of 2 raised to the bit count minus 53. Compare the remainder with its distance to the next unit. On a tie increment an odd quotient. Encode the resulting significand and exponent directly as double bits, accounting for halving. Cross-check with an exact decimal string formed from five times the integer followed by `E-1`.

Test both signs around powers of two through 2¹⁰²⁵. Include a unit either side of ties, cancellation against 2²⁰⁴⁸, the overflow boundary 2¹⁰²⁵ − 2⁹⁷¹ for the sum, fixed-width extremes and random pairs with seed 1524. Compare singletons, both pair orders and spans of three and four elements. On .NET 8.0.34 x64 and x86 the original code disagreed on 142,804 of 972,615 and 141,621 of 951,665 comparisons respectively. These inputs deliberately concentrate on rounding boundaries. The corrected code agreed throughout, including with intrinsics disabled. The x64 checks also passed on .NET 9.0.23, 10.0.16 and 11.0.1.

## Cost of rounding

Compare `b47a65c` with the correction on Windows .NET 8.0.34 Release, with tiered compilation off. Take the first three or all four elements of [x − 1, x, x + 1, x + 1]. Alternate delegates, warm up for three rounds, then take the median of 11 rounds. Measure per-thread allocation inside each round. These short timings include the delegate call.

For int and uint with x = 12345, and long and ulong with x = MaxValue − 64, neither version allocated on x64 or x86 (75,000 calls per round). Using the same sum for odd and even lengths cost about 25 ns for three longs on x86. Converting the single value via long reduced that to 14 ns, close to the original 13 ns. A single large ulong cost 32 ns, up from 13 ns on x86, and 7 ns, up from 5 ns on x64. All four types were faster for pairs in this check.

For BigInteger with x = 2⁶⁵ or 2¹⁰²³ (4,500 calls per round), shifting a single middle value allocated 32 bytes on x64 and 20 on x86. The original conversion allocated nothing. For x = 2¹⁰²³ on x64, the odd case took about 93 ns, up from 9 ns. The even case fell from 416 to 165 ns and from 496 to 192 bytes per call.
