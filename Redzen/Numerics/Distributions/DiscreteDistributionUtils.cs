using System.Numerics;
using System.Runtime.CompilerServices;
using Redzen.Buffers;
using Redzen.Random;

namespace Redzen.Numerics.Distributions;

/// <summary>
/// Bernoulli trials and uniform sampling without replacement.
/// </summary>
/// <remarks>
/// Each Bernoulli trial uses one <see cref="IRandomSource.NextDouble"/> draw, even at zero and one.
/// Very small probabilities can still be limited by the resolution of the random source.
/// </remarks>
public static class DiscreteDistributionUtils
{
    /// <summary>
    /// Take one Bernoulli sample with the given probability of returning <see langword="true"/>.
    /// </summary>
    /// <typeparam name="T">The floating point type of the probability.</typeparam>
    /// <param name="probability">A finite probability in [0, 1].</param>
    /// <param name="rng">Random source.</param>
    /// <returns><see langword="true"/> if the draw is less than
    /// <paramref name="probability"/>, otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The probability is NaN or outside [0, 1].</exception>
    public static bool SampleBernoulli<T>(
        T probability,
        IRandomSource rng)
        where T : struct, IBinaryFloatingPointIeee754<T>
    {
        double threshold = GetBernoulliThreshold(probability);
        return rng.NextDouble() < threshold;
    }

    /// <summary>
    /// Fill a span with Bernoulli samples in the same order as repeated single draws.
    /// </summary>
    /// <typeparam name="T">The floating point type of the probability.</typeparam>
    /// <param name="probability">The probability of <see langword="true"/>. Must be finite and in [0, 1].</param>
    /// <param name="span">The span to fill with samples.</param>
    /// <param name="rng">Random source.</param>
    /// <exception cref="ArgumentOutOfRangeException">The probability is NaN or outside [0, 1], even for an empty span.</exception>
    public static void SampleBernoulli<T>(
        T probability,
        Span<bool> span,
        IRandomSource rng)
        where T : struct, IBinaryFloatingPointIeee754<T>
    {
        double threshold = GetBernoulliThreshold(probability);
        for(int i=0; i < span.Length; i++)
            span[i] = rng.NextDouble() < threshold;
    }

    /// <summary>
    /// Take multiple samples from a set of possible outcomes with equal probability (i.e., a uniform discrete distribution)
    /// without replacement, (i.e., any given value will only occur once at most in the set of samples).
    /// </summary>
    /// <param name="numberOfOutcomes">The non-negative population size, at most <see cref="Array.MaxLength"/> for a non-empty sample.</param>
    /// <param name="numberOfSamples">The number of samples to take, between zero and the population size inclusive.</param>
    /// <param name="rng">Random source.</param>
    /// <returns>A new integer array containing the samples.</returns>
    public static int[] SampleUniformWithoutReplacement(
        int numberOfOutcomes,
        int numberOfSamples,
        IRandomSource rng)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(numberOfSamples);
        ValidateCounts(numberOfOutcomes, numberOfSamples);

        int[] sampleArr = new int[numberOfSamples];
        SampleWithoutReplacement(numberOfOutcomes, sampleArr, rng);
        return sampleArr;
    }

    /// <summary>
    /// Take multiple samples from a set of possible outcomes with equal probability, i.e. a uniform discrete distribution,
    /// without replacement, i.e. any given value will only occur once at most in the set of samples.
    /// </summary>
    /// <param name="numberOfOutcomes">The non-negative population size, at most <see cref="Array.MaxLength"/> for a non-empty sample.</param>
    /// <param name="sampleSpan">A span to fill with samples, no longer than the population size.</param>
    /// <param name="rng">Random source.</param>
    public static void SampleUniformWithoutReplacement(
        int numberOfOutcomes,
        Span<int> sampleSpan,
        IRandomSource rng)
    {
        ValidateCounts(numberOfOutcomes, sampleSpan.Length);
        SampleWithoutReplacement(numberOfOutcomes, sampleSpan, rng);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double GetBernoulliThreshold<T>(T probability)
        where T : struct, IBinaryFloatingPointIeee754<T>
    {
        // NextHalf() has only 2,048 possible values. A probability of 1/4096 would
        // succeed 1/2048 of the time. Compare in double precision for every type.
        double threshold = double.CreateChecked(probability);
        if(!(threshold >= 0.0 && threshold <= 1.0))
            ThrowInvalidProbability(probability);

        return threshold;
    }

    private static void ThrowInvalidProbability<T>(T probability)
    {
        throw new ArgumentOutOfRangeException(nameof(probability), probability, "The probability must be in [0, 1].");
    }

    private static void ValidateCounts(int numberOfOutcomes, int numberOfSamples)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(numberOfOutcomes);
        if(numberOfSamples > numberOfOutcomes)
            throw new ArgumentException("The sample size cannot exceed the number of outcomes.");

        if(numberOfSamples > 0)
            ArgumentOutOfRangeException.ThrowIfGreaterThan(numberOfOutcomes, Array.MaxLength);
    }

    private static void SampleWithoutReplacement(
        int numberOfOutcomes,
        Span<int> sampleSpan,
        IRandomSource rng)
    {
        if(sampleSpan.IsEmpty)
            return;

        // Bound the stack buffer to 1 KiB.
        const int stackLimit = 256;
        if(numberOfOutcomes <= stackLimit)
        {
            ShuffleAndCopy(stackalloc int[numberOfOutcomes], sampleSpan, rng);
            return;
        }

        using var rental = new RentedArray<int>(numberOfOutcomes);
        ShuffleAndCopy(rental.AsSpan(), sampleSpan, rng);
    }

    private static void ShuffleAndCopy(
        Span<int> outcomes,
        Span<int> sampleSpan,
        IRandomSource rng)
    {
        // Initialise every position, including when the buffer came from the pool.
        for(int i = 0; i < outcomes.Length; i++)
            outcomes[i] = i;

        // Stop the Fisher–Yates shuffle once the requested prefix is complete.
        for(int i = 0; i < sampleSpan.Length; i++)
        {
            int idx = rng.Next(i, outcomes.Length);
            int tmp = outcomes[i];
            outcomes[i] = outcomes[idx];
            outcomes[idx] = tmp;
        }

        outcomes.Slice(0, sampleSpan.Length).CopyTo(sampleSpan);
    }
}
