# Random sources and sampling

## Seeds and integer ranges

[RandomDefaults](../Redzen/Random/RandomDefaults.cs) shares a **seed source** and a **factory**. Each `CreateRandomSource` call returns a fresh generator. The current [factory](../Redzen/Random/Xoshiro256StarStarRandomFactory.cs) uses a supplied `ulong` seed directly or asks [DefaultRandomSeedSource](../Redzen/Random/DefaultRandomSeedSource.cs) for one. That source initially fills seed material using `RandomNumberGenerator.Fill`, then rotates among individually locked generators. The power-of-two pool size permits a masked counter to cycle through slots even across wraparound. These locks protect seed generation. The returned generators have their own mutable state.

[Xoshiro256StarStarRandom.Reinitialise](../Redzen/Random/Xoshiro256StarStarRandom.cs) expands the seed into four words using [Splitmix64Rng](../Redzen/Random/Splitmix64Rng.cs) to reduce first-sample correlation and avoid all-zero state. For repeatability, record the generator, seed and order of calls. Even a partial final word in `NextBytes` advances this generator. The [common tests](../Redzen.Tests/Random/RandomSourceTests.cs) include a byte count ending in three extra bytes. They run through [generator-specific fixtures](../Redzen.Tests/Random/Xoshiro256StarStarRandomTests.cs).

Most sources, including [WyRandom](../Redzen/Random/WyRandom.cs), supply `NextULongInner` and their own byte filling to [RandomSourceBase](../Redzen/Random/RandomSourceBase.cs). [XorShiftRandom](../Redzen/Random/XorShiftRandom.cs) implements [IRandomSource](../Redzen/Random/IRandomSource.cs) independently, so shared base changes can leave it behaving differently.

- `Next()` excludes `int.MaxValue` for compatibility with `System.Random.Next()`. `NextInt()` includes it. Bounded `Next(min,max)` requires `min < max` and excludes `max`. The base computes the range in a `long` to accommodate intervals spanning most of the signed domain.
- `NextInner` takes enough bits for the range using [MathUtils.Log2Ceiling](../Redzen/MathUtils.cs) and rejects out-of-range results. The implementation explains that scaling a floating-point sample would introduce bias. [SpanUtils.Shuffle](../Redzen/SpanUtils.cs) relies on the exclusive upper bound by drawing `Next(i + 1)` to include position `i`.
- **Generator identification.** In `NextULongInner`, [Xoshiro256PlusRandom](../Redzen/Random/Xoshiro256PlusRandom.cs) (`+`) returns `s0 + s3` and [Xoshiro256PlusPlusRandom](../Redzen/Random/Xoshiro256PlusPlusRandom.cs) (`++`) returns `BitOperations.RotateLeft(s0 + s3, 23) + s0`. Switching variants changes the seeded sequence. The README at `ff13eb3` reversed the descriptions. The [current project map](../README.md#redzen-project-map) lists neither variant. Batch 4 corrected both references to the [plus](https://prng.di.unimi.it/xoshiro256plus.c) and [plus-plus](https://prng.di.unimi.it/xoshiro256plusplus.c) implementations. From seed 1, four independent SplitMix64 steps then four generator steps give the test vectors for words and a 27-byte prefix.

## From a seed to a Gaussian sample

1. [GaussianDistributionSamplerFactory](../Redzen/Numerics/Distributions/GaussianDistributionSamplerFactory.cs) routes `CreateSampler<double>(mean, stdDev, seed)` through `RandomDefaults` to the overload taking an explicit source. It constructs a [double Ziggurat sampler](../Redzen/Numerics/Distributions/Double/ZigguratGaussianSampler.cs). The [uniform factory](../Redzen/Numerics/Distributions/UniformDistributionSamplerFactory.cs) has similar overloads. Both support `float` and `double`. [Factory tests](../Redzen.Tests/Numerics/Distributions/DistributionSamplerFactoryTests.cs) compare seeded and stateless draws and confirm that both factories reject `Half`.
2. The sampler retains the parameters and source. [ZigguratGaussian.Sample](../Redzen/Numerics/Distributions/Double/ZigguratGaussian.cs) splits a word into a segment, sign and candidate. Many candidates fall inside a precomputed rectangle. Other cases can require extra draws. The algorithm scales the standard sample by the standard deviation and adds the mean.
3. `SampleTail` calls `NextDoubleNonZero()` because it takes logarithms. The ordinary unit interval is `[0,1)`, the non-zero variant `(0,1]`. [RandomSourceBaseTests](../Redzen.Tests/Random/RandomSourceBaseTests.cs) uses a [constant source](../Redzen.Tests/Random/ConstantRandomSource.cs) to hit endpoints that random testing rarely reaches.
4. [ZigguratGaussianDistributionTests](../Redzen.Tests/Numerics/Distributions/Double/ZigguratGaussianDistributionTests.cs) constructs the concrete sampler directly. [Its helper](../Redzen.Tests/Numerics/Distributions/Double/GaussianDistributionTestUtils.cs) tests scalar moments, then checks sorted span quantiles against the expected cumulative distribution. These assertions cover statistical behaviour. Factory dispatch and exact draw order are separate questions. [Benchmarks](../Redzen.Benchmarks/Numerics/Distributions/Double/ZigguratGaussianDistributionBenchmarks.cs) separate scalar and span workloads.

**High-resolution endpoints.** [NextDoubleHighRes](../Redzen/Random/IRandomSource.cs) can round to 0 or 1. Use `NextDouble` to exclude 1.

### Ziggurat review

[Issue #6](https://github.com/colgreen/Redzen/issues/6) proposes rechecking the constants and considering a different algorithm or segment count. For the current 128 segments, let `f(x) = exp(−x²/2)`. Compute `A = R f(R) + integral of f from R to 14` using Simpson's rule with 65,536 subdivisions. Start with `y = f(R)` and repeat `y += A / sqrt(−2 log y)` 127 times. Bisect R in [3.44, 3.45] for a final height of 1. This gave R ≈ 3.44261985589665 and A ≈ 0.00991256303533646. The source constants gave a final height of 0.99999999995644, inside the existing 1e−10 tolerance.

For each segment, a candidate halfway across with either sign and a zero draw for any rejection check gave finite opposite samples in [float](../Redzen/Numerics/Distributions/Float/ZigguratGaussian.cs) and [double](../Redzen/Numerics/Distributions/Double/ZigguratGaussian.cs). Scalar stateless and span factory draws agreed within each precision at seed 42, mean 10 and standard deviation 3 for lengths 0, 1, 2, 33 and 100,000. These checks found no release defect in the constants or dispatch. They do not test every rounding case.

### Range boundaries

**HighRes near zero.** After 15 zero words, `1UL << 12` and zero, `Math.Pow(2, -1075)` underflowed. Batch 4 gives 2⁻¹⁰¹². After 16 zero words read the 17th for subnormals. No seed is known to reach these extremes.

**Seeded change · 1 January 2027.** The owner accepted [correcting ordinary draws](build-and-package.md#seeded-comparisons-with-1600). On .NET 8 x64, double rounding gave 0.5 for `0x8000_0000_0000_0401UL`. [ScaleHighRes](../Redzen/Random/RandomSourceBase.cs) now rounds in integer arithmetic, giving `Math.BitIncrement(0.5)`. Apparent ties round up because the unread tail almost surely contains a one.

**Direct construction.** `BitConverter.UInt64BitsToDouble` takes the assembled bits. Add the fraction to the exponent field so rounding can carry. Using OR gave 0.25 for `0x7fff_ffff_ffff_fe00UL` followed by zero, which rounds to 0.5. For subnormals the rounded units already encode the result. Six million draws matched the corrected `Math.ScaleB` version bit for bit across six generators, 250,000 draws each at seeds 0, 1, 4 and `ulong.MaxValue`.

On .NET 8.0.34 x64, Xoshiro256StarStar took about 5.1 ns per draw versus 5.9–6.1 with `Math.ScaleB`. Alternate Release builds, seed 1, two million draws per sample, four warmups and median of 16. Gains varied by generator and runtime.

**Scaled uniforms.** All-one words previously returned 2 in [1,2). Scaling by the least positive subnormal also reached an excluded endpoint. At a unit draw of 0.5 over [−MaxValue,MaxValue), subtracting the bounds overflowed. [Double](../Redzen/Numerics/Distributions/Double/UniformDistribution.cs) and [float](../Redzen/Numerics/Distributions/Float/UniformDistribution.cs) now use the previous representable value if rounding reaches the upper bound. If the difference overflows they interpolate the finite endpoints. Equal bounds keep returning their common value. These corrections can change seeded results without changing draw order. [Tests](../Redzen.Tests/Numerics/Distributions/Double/UniformDistributionTests.cs) include signed and unsigned spans of 65 elements.

**Tests.** [Statistical checks](../Redzen.Tests/Random/RandomSourceTests.cs) [allow the maximum](../Redzen.Tests/Random/RandomTestUtils.cs) for NonZero, HighRes and `ulong` rounded to double. [Scripted draws](../Redzen.Tests/Random/RandomSourceBaseTests.cs) check midpoints, refill bits and subnormals. [XorShift seed 4](../Redzen.Tests/Random/XorShiftRandomTests.cs) checks rounding and the next word.

### Uniform bounds

**Owner decision · 2 January 2027.** Keep `Debug.Assert` on static scalar calls to avoid per-draw overhead. Check finiteness as well as ordering. Release callers must supply valid bounds. With [a constant source](../Redzen.Tests/Random/ConstantRandomSource.cs) returning `1UL << 63`, reversed bounds (5, 2) gave 3.5 and a lone positive infinity gave `MaxValue` in both precisions. These inputs violate the contract.

Both precisions use [UniformDistributionBounds](../Redzen/Numerics/Distributions/UniformDistributionBounds.cs) at sampler construction and before a direct span fill, including an empty fill. Invalid bounds throw `ArgumentOutOfRangeException` before any sample is drawn or written. A lone maximum must be finite and non-negative. Two finite bounds may both be negative, equal or so far apart that their difference overflows. Reject a maximum below the minimum. Keep both signs of zero valid here. [FloatUtils.IsNonNegativeReal](../Redzen/FloatUtils.cs) rejects negative zero.

The [factory](../Redzen/Numerics/Distributions/UniformDistributionSamplerFactory.cs) delegates to the constructors. Samplers reuse the checked maximum for span fills. The [bounds tests](../Redzen.Tests/Numerics/Distributions/UniformDistributionBoundsTests.cs) cover failure before mutation and compare 65-element fills and the next random word at seed 42 across both sampler types and direct calls.

**Verification.** Before and after validation, all six bounded scalar methods gave identical optimised disassembly on .NET 8.0.34 Windows x64 (`DOTNET_TieredCompilation=0`, `DOTNET_JitDisasmDiffable=1`). Moving the single-bound arithmetic into a separate helper changed double inlining, so it stays in `Sample`. Seeded comparisons matched bit for bit across 551,424 samples and the next word after 4,224 fills. Use the default source at seeds 0, 1, 42 and `ulong.MaxValue`, lengths 0–2, 31–33, 63–65, 128, 129 and 1,000. Include both signs of zero, the smallest subnormal, negative intervals, equal endpoints and the full finite range.

**Cost of checking.** On .NET 8.0.34 Windows x64, checking finiteness and order immediately before `Sample` took the double scalar mean from 1.57 to 1.84 ns for a maximum alone and 2.17 to 3.26 ns for two bounds. Checking once per 1,000-element range fill gave 1.625 vs 1.629 µs. Use Release, BenchmarkDotNet 0.15.8, seed 42, default source, fields 1 and 100, a separate throw helper, six warmups and 14 iterations of 150 ms. Costs depend on the caller. In alternating loops of two million draws, checking both bounds added about 0.46 ns for double and 0.24–0.45 ns for float (median paired difference over 21 rounds after seven warmups).

## Half precision on the legacy generator

[XorShiftRandom](../Redzen/Random/XorShiftRandom.cs) is marked obsolete in favour of xoshiro256**. It still implements the public source interface. Before batch 4, seed 1 gave infinity on the first `NextHalfNonZero()` and both generic unit-interval methods rejected Half. The code shifted a 64-bit word by 21, retaining 43 bits instead of 11.

**Seeded change.** Use the top 11 bits of that same 64-bit word. The result now lies in (0,1] without changing the next draw. The [legacy fixture](../Redzen.Tests/Random/XorShiftRandomTests.cs) checks 1,000 draws against the corresponding words and both generic Half methods against direct calls. Ordinary `NextHalf()` still uses one 32-bit word.

**Before batch 4, short fills could stop the generator.** For each seed 0–99, call `NextBytes` 20 times on a two-byte buffer, then call `NextUInt()` 100 times. Every word was zero. Three-byte fills gave the same result. One- and four-byte controls had no such run. With seed 1 and three-byte fills, calls 9–1,000 all wrote `[0,0,0]`. Reinitialising restored normal output. By inspection a stuck source also stops [double](../Redzen/Numerics/Distributions/Double/BoxMullerGaussian.cs) and [float](../Redzen/Numerics/Distributions/Float/BoxMullerGaussian.cs) Box-Muller sampling from terminating. Zero draws give squared radius 2 on every retry. Test the source with bounded calls.

The tail loop shifted `w` to emit bytes and saved the shifted state. For lengths 0–33 from seed 1, the bytes agreed with the prefix of whole words on Windows x64. The next word differed for every non-multiple of four. The four Xoshiro variants and WyRandom matched whole-word advancement throughout. **Seeded change.** Batch 4 emits partial words from a copy. Initial bytes are unchanged. Subsequent draws now match whole-word advancement, including after 20 consecutive short fills.

## What stateless means for Box-Muller

[ISampler](../Redzen/Numerics/Distributions/ISampler.cs) takes no source argument. [IStatelessSampler](../Redzen/Numerics/Distributions/IStatelessSampler.cs) says that each call gets its entropy from the supplied source. [Box-Muller](../Redzen/Numerics/Distributions/Double/BoxMullerGaussian.cs) produces a pair. Saving one for the next scalar call avoids discarding a sample in the [source-owning sampler](../Redzen/Numerics/Distributions/Double/BoxMullerGaussianSampler.cs).

**Seeded change in batch 4.** The [double](../Redzen/Numerics/Distributions/Double/BoxMullerGaussianStatelessSampler.cs) and [float](../Redzen/Numerics/Distributions/Float/BoxMullerGaussianStatelessSampler.cs) stateless samplers used to cache the other value. With successive sources seeded 1 then 2, both scalar samples came from seed 1. A five-element span fill followed by reinitialising the same source to 2 also left the spare intact. Checking object identity would miss this.

Scalar and `out` calls now take the first member of a fresh pair. Repeated scalar draws consume more words. Span fills still use pairs within the call. The source-owning sampler still caches. [Double](../Redzen.Tests/Numerics/Distributions/Double/BoxMullerGaussianDistributionTests.cs) and [float](../Redzen.Tests/Numerics/Distributions/Float/BoxMullerGaussianDistributionTests.cs) tests check both the returned value and advancement of the source.

**Scalar inlining.** On .NET 8.0.34 Windows x64, Release Tier 1 inlined both the instance `Sample(rng)` and the static `BoxMullerGaussian.Sample(rng, _mean, _stdDev)` into the stateless `out` overload. Tier 0 kept both calls. The call to `BoxMullerGaussian.Sample(rng)` still generates both samples. Tier 1 applied the mean and standard deviation to both for `double` and only the first for `float`. To repeat, set `DOTNET_JitDisasm=*BoxMullerGaussian*:Sample` and call both scalar overloads through `IStatelessSampler<T>` a million times each with mean 10, standard deviation 3 and `RandomDefaults.CreateRandomSource(42)`. Inspect the Tier 1 listings for `Sample(byref,...)`.

## Discrete outcomes

[DiscreteDistribution<T>](../Redzen/Numerics/Distributions/DiscreteDistribution.cs) normalises the caller's weights in place and retains the array and integer labels (defaulting to indices). Both constructors reject empty weights, non-finite values and set sign bits, including negative zero, as in [FloatUtils](../Redzen/FloatUtils.cs). A total at or below approximately `1e-6` gives equal probabilities. Keep this behaviour on re-normalisation too. For double weights [1,0,1e−7], removing label 0 gives [0.5,0.5] and both remaining labels can win.

**Batch 4.** Accumulate and divide in double precision. If even this sum overflows, scale by the largest weight first. This can change seeded choices near a cumulative boundary. Reject sets whose normalised probabilities all round to zero. A .NET 8 check with 2²⁵ Half zeroes, then ones, confirmed rejection before modifying either input. [Boundary tests](../Redzen.Tests/Numerics/Distributions/DiscreteDistributionBoundaryTests.cs) cover the cases below alongside [double](../Redzen.Tests/Numerics/Distributions/DiscreteDistributionTestsDouble.cs), [float](../Redzen.Tests/Numerics/Distributions/DiscreteDistributionTestsSingle.cs) and [Half](../Redzen.Tests/Numerics/Distributions/DiscreteDistributionTestsHalf.cs) frequency tests.

[DiscreteDistributionSampler](../Redzen/Numerics/Distributions/DiscreteDistributionSampler.cs) binds a distribution to a source. [DiscreteDistributionUtils](../Redzen/Numerics/Distributions/DiscreteDistributionUtils.cs) also offers Bernoulli trials and a partial Fisher–Yates shuffle without replacement. See [stack usage](#stack-usage-tied-to-caller-input) and [tests](../Redzen.Tests/Numerics/Distributions/DiscreteDistributionUtilsTests.cs) for both sampling overloads.

### Finite weights can produce invalid distributions

The 2026-12-31 review tested the constructor and sampling separately before batch 4. These .NET 8 examples use the default index labels.

| Weights | Result |
| --- | --- |
| Two maximum finite weights of the same type | For Half, float and double the sum overflows. Both probabilities became 0 and `Sample` threw `InvalidOperationException`. |
| Half `[0, (Half)0.00001f]` | The reciprocal overflows. Probabilities became NaN and infinity. Both extreme draws returned label 0, the zero-weight item. |
| 65,520 Half zeroes | The near-zero fallback divides by a length converted to infinity. All probabilities became zero and sampling threw. At 65,519 the fallback still assigned positive probabilities. |
| 4,096 Half ones | Summation stalls at 2,048. The stored probabilities total 2 when summed as doubles. Only labels 0–2,047 were reachable with the base source. |
| 1,000 Half ones | Label 0 received 47 of 2,048 thresholds. Rounding during cumulative addition sends the fall-through draws to the first nonzero item. |

For the last two checks, supply `i << 53` as the next word for each `ulong i` from 0 through 2,047. **Seeded change.** Batch 4 uses a double draw for all Half distributions and for float populations above 2²⁴ entries. Others retain their original draw type. Compare the running sum in double with that draw scaled to the stored total. The first label now gets three of the 2,048 thresholds, and a grid of 4,096 draws reaches every one of 4,096 equal labels. The total is computed at construction. Build a new distribution when changing weights.

### Stack usage tied to caller input

Choosing one item from a million previously requested 4 MB on the stack. Batch 4 caps `SampleUniformWithoutReplacement` at 256 stack integers. Larger populations use a single [rental](collections-and-structures.md#rented-arrays-and-random-enumeration) with the same shuffle and draw order. Empty samples skip storage and draws. Check counts before allocation. Non-empty samples still require space proportional to the population, up to `Array.MaxLength`. Tests include 256, 257 and one million choices.

**Owner decision · 1 January 2027.** [DefaultRandomSeedSource](../Redzen/Random/DefaultRandomSeedSource.cs) now [rejects requests above 1,024](../Redzen.Tests/Random/DefaultRandomSeedSourceTests.cs) before rounding. The previous 2²⁷ limit only prevented byte-count overflow. A request of 65,537 created 131,072 generators and locks, allocating about 12 MiB on .NET 8 x64. The processor-based default is capped so [RandomDefaults](../Redzen/Random/RandomDefaults.cs) can still initialise on larger machines. Eight bytes per generator means at most 8 KiB of temporary seed data. Only buffers up to 1 KiB use the stack.
