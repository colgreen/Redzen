# Compensated sums and means

Compensation is [optional for spans](numerics.md#overflow-and-scalar-agreement) and [standard for the rolling buffer](collections-and-structures.md#ring-state-after-removal-or-rejection). On 1 January 2027 the owner agreed to keep Neumaier summation, correct the overflow case in `Mean` and test the accumulator directly. Measurements below used Windows x64, .NET 8.0.34 Release.

[CompensatedSum](../Redzen/Numerics/CompensatedSum.cs) keeps a rounded sum and a running total of the errors in individual additions. `AdditionError` subtracts the rounded sum from the larger operand in absolute value first. The order matters for recovering the error of a finite addition. See [Ogita, Rump and Oishi, Algorithm 1.1](https://www.tuhh.de/ti3/paper/rump/OgRuOi05.pdf#page=2). The correction can itself lose precision.

**Accuracy and cost.** Fill 10,000 arrays of 64 doubles from one `System.Random(20270101)` using `NextDouble() - 0.5`. Sum exactly in `BigInteger` multiples of 2⁻¹⁰⁷⁴ and round once to nearest, ties to even. On 256-bit vectors, [MathSpan](../Redzen/MathSpan.cs) matched that result 3,126 times for `Sum` and 10,000 for `SumCompensated`. The largest ordinary difference was 1.78 × 10⁻¹⁵. In two timing runs the 64-element sums took 11–13 ns and 42–43 ns respectively. Use the [seed 71 setup](build-and-package.md#benchmark-setup-findings) with tiered compilation disabled, 262,144 calls per batch, four warmups and the median of eleven batches.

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
