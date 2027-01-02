# Compensated sums and means

Compensation is [optional for spans](numerics.md#overflow-and-scalar-agreement) and [standard for the rolling buffer](collections-and-structures.md#ring-state-after-removal-or-rejection). On 1 January 2027 the owner agreed to keep Neumaier summation, correct the overflow case in `Mean` and test the accumulator directly. Measurements below used Windows x64, .NET 8.0.34 Release.

[CompensatedSum](../Redzen/Numerics/CompensatedSum.cs) keeps a rounded sum and a running total of the errors in individual additions. `AdditionError` subtracts the rounded sum from the larger operand in absolute value first. The order matters for recovering the error of a finite addition. See [Ogita, Rump and Oishi, Algorithm 1.1](https://www.tuhh.de/ti3/paper/rump/OgRuOi05.pdf#page=2). The correction can itself lose precision.

**Accuracy and cost.** Fill 10,000 arrays of 64 doubles from one `System.Random(20270101)` using `NextDouble() - 0.5`. Sum exactly in `BigInteger` multiples of 2⁻¹⁰⁷⁴ and round once to nearest, ties to even. On 256-bit vectors, [MathSpan](../Redzen/MathSpan.cs) matched that result 3,126 times for `Sum` and 10,000 for `SumCompensated`. The largest ordinary difference was 1.78 × 10⁻¹⁵. In two timing runs the 64-element sums took 11–13 ns and 42–43 ns respectively. Use the [seed 71 setup](build-and-package.md#benchmark-setup-findings) with tiered compilation disabled, 262,144 calls per batch, four warmups and the median of eleven batches.

## Non-finite inputs and intermediate overflow

**Owner decision · 2 January 2027.** Callers switching from [ordinary sums and means](numerics.md#mathspan-and-non-finite-values-in-net) to compensation should get the same rules for non-finite inputs. All four methods return zero for an empty span and NaN for any NaN or infinities of both signs. With infinities of just one sign and no NaNs, they return that infinity unless an intermediate operation overflows. Keep each method's arithmetic so compensation can still avoid overflow.

For [M, M, −∞], where M is the largest finite value of the element type, ordinary addition overflows to +∞ before adding −∞. Both ordinary methods return NaN. The compensated methods avoid the intermediate overflow and return −∞. For 65,536 Half values with one +∞ and otherwise zeros, the ordinary mean divides +∞ by +∞ and gives NaN. The compensated mean divides by 65,536 in double precision and gives +∞.

**Comparison at `698d790`.** On .NET 8.0.34 x64 with 256-bit vectors, 128-bit vectors and intrinsics disabled, the first example held for Half, float and double. For each type move NaN, +∞ or −∞ through every position in spans of ones of lengths 1–65. For lengths above one, also set the preceding position, wrapping at the start, first to the negated value and then to +∞. All four methods agreed in these cases and on empty spans.

The [shared tests](../Redzen.Tests/MathSpanNonFiniteTests.cs) use four vectors and one extra element for float and double. This reaches the compensated vector loop, the scalar retry for non-finite lanes and the scalar tail. Half and NFloat use scalar arithmetic. The [XML remarks](../Redzen/MathSpan.cs) describe the overflow differences.

**Other input types.** [NFloat](https://learn.microsoft.com/en-us/dotnet/api/system.runtime.interopservices.nfloat?view=net-8.0) matches the process's native pointer size. It uses float precision in a 32-bit process and double precision in a 64-bit process. Check `NFloat.Size` in bytes or [Environment.Is64BitProcess](https://learn.microsoft.com/en-us/dotnet/api/system.environment.is64bitprocess?view=net-8.0). For [Half](https://learn.microsoft.com/en-us/dotnet/api/system.half?view=net-8.0) and NFloat, compensation converts each input to double and converts the final result back to the element type. Custom structs implementing `IBinaryFloatingPointIeee754<T>` need to support these conversions.

**Platform check · 2 January 2027.** The [NFloat regression](../Redzen.Tests/MathSpanMeanTests.cs) sums [2²⁴, 1, −2²⁴]. In a 32-bit process the first addition rounds to 2²⁴, giving an ordinary sum of 0. In a 64-bit process the ordinary sum is 1. Compensation gives 1 on both. The non-finite and [clipping tests](../Redzen.Tests/MathSpanClipTests.cs) include NFloat too.

On Windows with .NET 8.0.34 installed for both architectures, run the same Release build with `dotnet test Redzen.Tests/Redzen.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~Redzen.MathSpan" -- RunConfiguration.TargetPlatform=x86`, then repeat with `x64`. All 63 tests passed on both with default settings, `DOTNET_EnableAVX2=0` and intrinsics disabled. The default test host here was x64. A separate probe measured `NFloat.Size` as 4 in x86 and 8 in x64.

## Complexity of AccumulateVectors

**Owner decision · 2 January 2027.** Separate the double and float loops in [MathSpan](../Redzen/MathSpan.cs) so each overload handles just one input type. Both use [CompensatedVectorSum](../Redzen/Numerics/CompensatedVectorSum.cs). Include this new file when transferring the change to `fixes-reviewed`. The struct keeps a running sum and a correction in each double lane.

**Why two accumulators for float?** A 256-bit vector holds eight floats or four doubles. Widening lanes 0–3 and 4–7 produces two double vectors. Keep their corrections independent. To preserve addition order, merge lane 0 of the lower half, lane 0 of the upper half, then lane 1 of each and so on. Add each sum and its correction separately so the correction can survive cancellation. Double inputs already have the required precision and use one accumulator.

**Retry.** Check all running sums before updating the scalar total. If a lane overflows or contains a non-finite input, return zero elements consumed so the scalar accumulator retries the original span. Otherwise the scalar loop processes only the tail. The [regressions](../Redzen.Tests/MathSpanMeanTests.cs) check an overflow in the second double lane and a float case where sharing a correction between halves loses 1 when adding it to 2⁶⁰. The single-accumulator experiment returned 0 on both vector widths. The separate accumulators and the scalar path returned 1.

**Verification.** On .NET 8.0.34 x64, both compensated results matched the pre-refactor DLL on 87,644 inputs per configuration, including signed zeros and treating all NaNs as equal. Compare the two DLLs in separate load contexts with 256-bit vectors, 128-bit vectors and intrinsics disabled. Use seed 71, offset spans of lengths 0–129 with non-finite values at every position, repeated extremes, subnormals, mixed exponents and spans up to 1,000,003 elements. With tiering disabled, `DOTNET_JitDisasm=Redzen.MathSpan:AccumulateVectors*` showed identical instructions in both 256-bit overloads and the 128-bit double overload. The 128-bit float finite checks differed.

**Local timings.** With 256-bit vectors, 65,536 doubles took about 17.7 µs for `SumCompensated` before and after the split. Floats took 15.6 µs. A separate scalar-only trial took 183 and 200 µs respectively. Use Release with tiering disabled, seeds 71, 131, 499, 2309 and 9017 in separate processes, `Random(seed).NextDouble() - 0.5` and a float copy, skipping the first element. Alternate the DLLs, consume results, discard six batches of 64 calls and take the median of fifteen, then the median across seeds. No managed allocations were measured. For eight elements a roughly 2 ns difference reversed with the starting order, including when comparing two copies of the same DLL.

## Mean when the correction causes overflow

Both parts can be finite even when their sum overflows. Let M be `double.MaxValue` and x = 3 × 2⁹⁶⁸. For [M, x, x], the running sum stays at M while the correction reaches 2x. The exact mean rounds to the same double as `M / 3`. Dividing the parts separately gave the next double up.

Halve both parts locally, calculate the mean and double the result. This leaves the accumulator unchanged for later additions. Only the rounding error from combining the parts is still missing from the rounded total. Combine that error with the division remainder, calculated as `total - mean * count` with a fused multiply-add, before dividing the remainder by the count.

**Verification.** Try [M, i × 2⁹⁶⁵, j × 2⁹⁶⁵] for i and j from 1 through 31 with i + j ≥ 32. Pad with zeros to each length from 3 through 7 and repeat with all signs reversed. In units of 2⁹⁶⁵ the exact magnitude of the sum is (2⁵³ − 1) × 64 + i + j. Divide by the length and round once to 53 significant bits, ties to even. At `9bcb16e` the mean differed by one representable value in 1,018 of the 4,960 cases. Both `MeanCompensated` and the buffer's `Mean` now match the reference in every case with 256-bit vectors, 128-bit vectors and intrinsics disabled.

## Test coverage

**Selective review.** Bring across the `InternalsVisibleTo` entry for `Redzen.Tests` in [Redzen.csproj](../Redzen/Redzen.csproj) with [CompensatedSumTests](../Redzen.Tests/Numerics/CompensatedSumTests.cs). The tests exercise the compiled internal struct directly. The [span](../Redzen.Tests/MathSpanMeanTests.cs) and [buffer](../Redzen.Tests/Structures/CircularBufferWithStatsTests.cs) tests still check the public callers.

The 16 dedicated cases alone covered all 36 reported lines and 20 branches in the accumulator with `--collect:"Code Coverage;Format=cobertura"`. All 47 cases across the three classes passed in each configuration. The direct tests caught eleven faults introduced individually in temporary copies, including the five below that passed the original 31 cases.

| Input | Expected result | Change detected |
| --- | --- | --- |
| [M, 2⁹⁶⁹, 2⁹⁶⁹] | Infinite sum, finite mean equal to `M / 3` after rounding | Returning the overflowing total divided by three |
| [M, 1, M, −M, −M] | Sum 1, mean 0.2 | Dropping the existing correction or leaving it unscaled |
| [M, 2⁹⁷⁰, −M] | Sum 2⁹⁷⁰ | Omitting the correction on the addition that triggered scaling |
| [1, 2⁻⁵⁴, 0] | Sum 1, mean `Math.BitIncrement(1d / 3)` | Adding only `residual / count` without the division remainder |

For [M, x, x] above, adding a fourth term of zero moves the correctly rounded mean one step above `M / 4`. This catches a fallback that ignores the correction. Adding another zero catches a fallback that halves both parts but discards the residual. The test with five copies of M alone misses omission of the fused multiply-add.

## Limits and possible changes

- **Rolling statistics.** Enqueue [1e100, 1e16, 1, 1] into a [capacity-four buffer](../Redzen/Structures/CircularBufferWithStats.cs) and dequeue twice. Both ones were lost in the correction. The live sum and mean should be 2 and 1 but both read zero. Recomputing from the remaining items recovers them. More frequent rescans would cost time proportional to the live length.
- **Order and scaling.** Pad [1e100, −1e100, 1e16, 1, −1e16] with eleven zeros. The compensated sum was 0 with 256-bit vectors and 1 with 128-bit vectors or scalar arithmetic. After intermediate overflow, dividing by 2³¹ can erase subnormals. For [M, M, −M, −M, 5 × `double.Epsilon`] the sum and mean were both zero.
