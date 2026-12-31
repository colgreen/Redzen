# Random sources and sampling

## Seeds and integer ranges

[RandomDefaults](../Redzen/Random/RandomDefaults.cs) shares a **seed source** and a **factory**. Each `CreateRandomSource` call returns a fresh generator. The current [factory](../Redzen/Random/Xoshiro256StarStarRandomFactory.cs) uses a supplied `ulong` seed directly or asks [DefaultRandomSeedSource](../Redzen/Random/DefaultRandomSeedSource.cs) for one. That source initially fills seed material using `RandomNumberGenerator.Fill`, then rotates among individually locked generators. The power-of-two pool size permits a masked counter to cycle through slots even across wraparound. These locks protect seed generation. The returned generators have their own mutable state.

[Xoshiro256StarStarRandom.Reinitialise](../Redzen/Random/Xoshiro256StarStarRandom.cs) expands the seed into four words using [Splitmix64Rng](../Redzen/Random/Splitmix64Rng.cs) to reduce first-sample correlation and avoid all-zero state. For repeatability, record the generator, seed and order of calls. Even a partial final word in `NextBytes` advances this generator. The [common tests](../Redzen.Tests/Random/RandomSourceTests.cs) include a byte count ending in three extra bytes. They run through [generator-specific fixtures](../Redzen.Tests/Random/Xoshiro256StarStarRandomTests.cs).

Most sources, including [WyRandom](../Redzen/Random/WyRandom.cs), supply `NextULongInner` and their own byte filling to [RandomSourceBase](../Redzen/Random/RandomSourceBase.cs). [XorShiftRandom](../Redzen/Random/XorShiftRandom.cs) implements [IRandomSource](../Redzen/Random/IRandomSource.cs) independently, so shared base changes can leave it behaving differently.

- `Next()` excludes `int.MaxValue` for compatibility with `System.Random.Next()`. `NextInt()` includes it. Bounded `Next(min,max)` requires `min < max` and excludes `max`. The base computes the range in a `long` to accommodate intervals spanning most of the signed domain.
- `NextInner` takes enough bits for the range using [MathUtils.Log2Ceiling](../Redzen/MathUtils.cs) and rejects out-of-range results. The implementation explains that scaling a floating-point sample would introduce bias. [SpanUtils.Shuffle](../Redzen/SpanUtils.cs) relies on the exclusive upper bound by drawing `Next(i + 1)` to include position `i`.
- **Generator identification.** In `NextULongInner`, [Xoshiro256PlusRandom](../Redzen/Random/Xoshiro256PlusRandom.cs) (`+`) returns `s0 + s3` and [Xoshiro256PlusPlusRandom](../Redzen/Random/Xoshiro256PlusPlusRandom.cs) (`++`) returns `BitOperations.RotateLeft(s0 + s3, 23) + s0`. Switching variants changes the seeded sequence. The README at `ff13eb3` reversed the descriptions. The [current project map](../README.md#redzen-project-map) lists neither variant. Both source headers still cite `xoshiro256starstar.c`. The intended source references remain unverified.

## From a seed to a Gaussian sample

1. [GaussianDistributionSamplerFactory](../Redzen/Numerics/Distributions/GaussianDistributionSamplerFactory.cs) routes `CreateSampler<double>(mean, stdDev, seed)` through `RandomDefaults` to the overload taking an explicit source. It constructs a [double Ziggurat sampler](../Redzen/Numerics/Distributions/Double/ZigguratGaussianSampler.cs). The [uniform factory](../Redzen/Numerics/Distributions/UniformDistributionSamplerFactory.cs) has similar overloads. Both dispatch to `float` or `double` and reject other types, even though the generic constraint admits `Half`.
2. The sampler retains the parameters and source. [ZigguratGaussian.Sample](../Redzen/Numerics/Distributions/Double/ZigguratGaussian.cs) splits a word into a segment, sign and candidate. Many candidates fall inside a precomputed rectangle. Other cases can require extra draws. The algorithm scales the standard sample by the standard deviation and adds the mean.
3. `SampleTail` calls `NextDoubleNonZero()` because it takes logarithms. The ordinary unit interval is `[0,1)`, the non-zero variant `(0,1]`. [RandomSourceBaseTests](../Redzen.Tests/Random/RandomSourceBaseTests.cs) uses a [constant source](../Redzen.Tests/Random/ConstantRandomSource.cs) to hit endpoints that random testing rarely reaches.
4. [ZigguratGaussianDistributionTests](../Redzen.Tests/Numerics/Distributions/Double/ZigguratGaussianDistributionTests.cs) constructs the concrete sampler directly. [Its helper](../Redzen.Tests/Numerics/Distributions/Double/GaussianDistributionTestUtils.cs) tests scalar moments, then checks sorted span quantiles against the expected cumulative distribution. These assertions cover statistical behaviour. Factory dispatch and exact draw order are separate questions. [Benchmarks](../Redzen.Benchmarks/Numerics/Distributions/Double/ZigguratGaussianDistributionBenchmarks.cs) separate scalar and span workloads.

**Open endpoint discrepancy.** The `NextDoubleHighRes` summaries in [the interface](../Redzen/Random/IRandomSource.cs) and [base](../Redzen/Random/RandomSourceBase.cs) exclude 1. Their remarks include it. The base converts and rounds the significand, and `NextDoubleHighRes_Max` expects exactly 1 from all-one bits. A caller scaling this result to an index could reach the upper bound. The intended guarantee needs clarification independently of the ordinary `NextDouble` contract.

### Ziggurat review

[Issue #6](https://github.com/colgreen/Redzen/issues/6) proposes rechecking the constants and considering a different algorithm or segment count. For the current 128 segments, let `f(x) = exp(−x²/2)`. Compute `A = R f(R) + integral of f from R to 14` using Simpson's rule with 65,536 subdivisions. Start with `y = f(R)` and repeat `y += A / sqrt(−2 log y)` 127 times. Bisect R in [3.44, 3.45] for a final height of 1. This gave R ≈ 3.44261985589665 and A ≈ 0.00991256303533646. The source constants gave a final height of 0.99999999995644, inside the existing 1e−10 tolerance.

For each segment, a candidate halfway across with either sign and a zero draw for any rejection check gave finite opposite samples in [float](../Redzen/Numerics/Distributions/Float/ZigguratGaussian.cs) and [double](../Redzen/Numerics/Distributions/Double/ZigguratGaussian.cs). Scalar stateless and span factory draws agreed within each precision at seed 42, mean 10 and standard deviation 3 for lengths 0, 1, 2, 33 and 100,000. These checks found no release defect in the constants or dispatch. They do not test every rounding case.

### Range boundaries

**High-resolution lower end.** In a `RandomSourceBase` test double, return 15 zero words, then `1UL << 12`, then zero. In the binary fraction described by the method the first set bit is at 1,012, so the result should be 2⁻¹⁰¹². On .NET 8 it was zero. The normalised significand is multiplied by `Math.Pow(2, -1075)`, which underflows on its own. Also, 16 zero words cause an immediate return before reading a possible bit at position 1,025. [XorShiftRandom](../Redzen/Random/XorShiftRandom.cs) duplicates both branches. This is a scripted boundary test, with no claim about reaching such a run with a particular seed.

**Scaled uniforms.** Using all-one words gives ordinary unit samples just below 1. Both [double](../Redzen/Numerics/Distributions/Double/UniformDistribution.cs) and [float](../Redzen/Numerics/Distributions/Float/UniformDistribution.cs) returned the excluded 2 from `Sample(rng, 1, 2)`, including one-element span fills. Addition rounds up. With bounds `[-MaxValue, MaxValue)` and a unit sample of 0.5, subtracting the bounds overflows and both return infinity. Scaling to the smallest positive subnormal can hit the excluded endpoint even with only a maximum supplied. Cover signed, scalar and span forms. The [uniform tests](../Redzen.Tests/Numerics/Distributions/Double/UniformDistributionTests.cs) mainly compare statistics.

**Test discrepancies.** The [common tests](../Redzen.Tests/Random/RandomSourceTests.cs) use a [strict upper bound](../Redzen.Tests/Random/RandomTestUtils.cs) even for `NextDoubleNonZero`, which explicitly includes 1, and for HighRes. [Base tests](../Redzen.Tests/Random/RandomSourceBaseTests.cs) accept 1 for both. Their `NextInt_MinVal` invokes `Next()`. The base `NextHalf` comment describes the non-zero interval while the implementation and interface use `[0,1)`.

## Half precision on the legacy generator

[XorShiftRandom](../Redzen/Random/XorShiftRandom.cs) is marked obsolete in favour of xoshiro256**. It still implements the public source interface. On .NET 8 the first `NextHalfNonZero()` call with seed 1 returned positive infinity, outside the documented `(0,1]`. It shifts a 64-bit word by 21, where `NextHalf()` shifts a 32-bit word by 21. Both scale by the same factor. Its two generic unit-interval methods also omit `Half` from their dispatch. `NextUnitInterval<Half>()` threw `ArgumentException` in setup.

The [legacy fixture](../Redzen.Tests/Random/XorShiftRandomTests.cs) inherits a test of ordinary `NextHalf()`. The [Half distribution test](../Redzen.Tests/Numerics/Distributions/DiscreteDistributionTestsHalf.cs) uses the default source, which handles that type. Neither settles what compatibility is intended for the obsolete implementation.

**Before batch 4, short fills could stop the generator.** For each seed 0–99, call `NextBytes` 20 times on a two-byte buffer, then call `NextUInt()` 100 times. Every word was zero. Three-byte fills gave the same result. One- and four-byte controls had no such run. With seed 1 and three-byte fills, calls 9–1,000 all wrote `[0,0,0]`. Reinitialising restored normal output. By inspection a stuck source also stops [double](../Redzen/Numerics/Distributions/Double/BoxMullerGaussian.cs) and [float](../Redzen/Numerics/Distributions/Float/BoxMullerGaussian.cs) Box-Muller sampling from terminating. Zero draws give squared radius 2 on every retry. Test the source with bounded calls.

The tail loop shifted `w` to emit bytes and saved the shifted state. For lengths 0–33 from seed 1, the bytes agreed with the prefix of whole words on Windows x64. The next word differed for every non-multiple of four. The four Xoshiro variants and WyRandom matched whole-word advancement throughout. **Seeded change.** Batch 4 emits partial words from a copy. Initial bytes are unchanged. Subsequent draws now match whole-word advancement, including after 20 consecutive short fills.

## What stateless means for Box-Muller

[ISampler](../Redzen/Numerics/Distributions/ISampler.cs) takes no source argument. [IStatelessSampler](../Redzen/Numerics/Distributions/IStatelessSampler.cs) says that each call gets its entropy from the supplied source. [Box-Muller](../Redzen/Numerics/Distributions/Double/BoxMullerGaussian.cs) produces a pair. Saving one for the next scalar call avoids discarding a sample in the [source-owning sampler](../Redzen/Numerics/Distributions/Double/BoxMullerGaussianSampler.cs).

**Open discrepancy.** Both the [double](../Redzen/Numerics/Distributions/Double/BoxMullerGaussianStatelessSampler.cs) and [float](../Redzen/Numerics/Distributions/Float/BoxMullerGaussianStatelessSampler.cs) stateless classes also keep a spare in `_sample`. Their span overloads bypass the cache. In setup, two scalar calls on one double instance with sources seeded 1 then 2 returned both members of the pair generated from seed 1. The next word from the second source matched a fresh seed-2 source. Switching sources can therefore mix streams. [Existing tests](../Redzen.Tests/Numerics/Distributions/Double/BoxMullerGaussianDistributionTests.cs) exercise the source-owning class. The intended behaviour across source changes and the cost of changing existing sequences are unresolved.

The review reproduced this for both types, including `out`. After a scalar draw at seed 1, an optional five-element span fill and reinitialisation to seed 2, the next scalar draw still returned the spare from seed 1 without advancing the reset source. Checking object identity alone would miss that case.

## Discrete outcomes

[DiscreteDistribution<T>](../Redzen/Numerics/Distributions/DiscreteDistribution.cs) normalises weights in the caller's array and retains it along with the integer labels (defaulting to indices). [MathSpan](../Redzen/MathSpan.cs) sums weights and scales them. Totals at or below the threshold of approximately `1e-6` give equal probabilities. Sampling returns the first label whose cumulative probability exceeds the draw. Rounding fall-through selects the first non-zero weight. `RemoveOutcome` constructs a fresh distribution and so normalises again.

**Open validation discrepancy.** Both constructors say negative weights go unchecked. `NormaliseProbabilities` calls [FloatUtils.AllNonNegativeReal](../Redzen/FloatUtils.cs) and throws for invalid weights. Tests for [double](../Redzen.Tests/Numerics/Distributions/DiscreteDistributionTestsDouble.cs), [float](../Redzen.Tests/Numerics/Distributions/DiscreteDistributionTestsSingle.cs) and [Half](../Redzen.Tests/Numerics/Distributions/DiscreteDistributionTestsHalf.cs) exercise sampling frequencies. They leave the intended rejection contract open.

Two edge policies affect callers. The sign-bit check rejects `[-0.0,1.0]` with `ArgumentException`. For double weights `[1,0,1e-7]`, `RemoveOutcome(0)` produced `[0.5,0.5]`, making a zero-weight label selectable. This follows the near-zero rule after re-normalisation. Decide how to treat signed zero and whether the rule should also apply after removal.

[DiscreteDistributionSampler](../Redzen/Numerics/Distributions/DiscreteDistributionSampler.cs) binds a distribution to a source. [DiscreteDistributionUtils](../Redzen/Numerics/Distributions/DiscreteDistributionUtils.cs) also offers Bernoulli trials and a partial Fisher–Yates shuffle without replacement. See [stack usage](#stack-usage-tied-to-caller-input) and [tests](../Redzen.Tests/Numerics/Distributions/DiscreteDistributionUtilsTests.cs) for both sampling overloads.

### Finite weights can produce invalid distributions

The 2026-12-31 review tested the constructor and sampling separately. These .NET 8 examples use the default index labels.

| Weights | Result |
| --- | --- |
| Two maximum finite weights of the same type | For Half, float and double the sum overflows. Both probabilities became 0 and `Sample` threw `InvalidOperationException`. |
| Half `[0, (Half)0.00001f]` | The reciprocal overflows. Probabilities became NaN and infinity. Both extreme draws returned label 0, the zero-weight item. |
| 65,520 Half zeroes | The near-zero fallback divides by a length converted to infinity. All probabilities became zero and sampling threw. At 65,519 the fallback still assigned positive probabilities. |
| 4,096 Half ones | Summation stalls at 2,048. The stored probabilities total 2 when summed as doubles. Only labels 0–2,047 were reachable with the base source. |
| 1,000 Half ones | Label 0 received 47 of 2,048 thresholds. Rounding during cumulative addition sends the fall-through draws to the first nonzero item. |

For the last two checks, supply `i << 53` as the next word for each `ulong i` from 0 through 2,047. A wider accumulator still leaves only 2,048 distinct Half draws. Decide which population sizes to support and how to draw for them.

### Stack usage tied to caller input

Choosing one item from a million previously requested 4 MB on the stack. Batch 4 caps `SampleUniformWithoutReplacement` at 256 stack integers. Larger populations use a single [rental](collections-and-structures.md#rented-arrays-and-random-enumeration) with the same shuffle and draw order. Empty samples skip storage and draws. Check counts before allocation. Non-empty samples still require space proportional to the population, up to `Array.MaxLength`. Tests include 256, 257 and one million choices.

[DefaultRandomSeedSource](../Redzen/Random/DefaultRandomSeedSource.cs) used eight stack bytes per rounded concurrency slot, including 1 MiB for a request of 65,537. Batch 4 caps stack use at 1 KiB and uses a byte array above that. A request above 2²⁷ rounds to at least 2²⁸ slots, overflowing the signed byte count, and now fails before allocation. Check all rounded slots at 128, 129 and 65,537. No stack overflow was induced.
