// This file is part of the Redzen code library; Copyright Colin D. Green.
// See LICENSE.txt for details.
using System.Numerics;
using Redzen.Random;

namespace Redzen.Numerics.Distributions;

/// <summary>
/// Represents a discrete distribution over integer labels with relative weights.
/// </summary>
/// <typeparam name="T">The floating point type of the weights.</typeparam>
/// <remarks>
/// The distribution copies its inputs. Each outcome is chosen in proportion to its weight.
/// If all weights are zero, all outcomes are equally likely.
/// A very small weight can be lost in the cumulative sum or fall between possible draws.
/// Construction takes O(n) time and space. Each draw takes O(log n) time.
/// </remarks>
public sealed class DiscreteDistribution<T>
    where T : struct, IBinaryFloatingPointIeee754<T>
{
    /// <summary>
    /// A distribution that always returns label zero.
    /// </summary>
    public static readonly DiscreteDistribution<T> SingleOutcome = new([T.One]);

    readonly T[] _weights;
    readonly int[] _labels;
    readonly double[] _cumulativeWeights;

    /// <summary>
    /// Construct a distribution using the zero-based index of each weight as its label.
    /// </summary>
    /// <param name="weights">One or more finite, non-negative weights. Negative zero is rejected.</param>
    /// <exception cref="ArgumentException">The weights are empty or contain an invalid value.</exception>
    public DiscreteDistribution(ReadOnlySpan<T> weights)
        : this(weights.ToArray(), new int[weights.Length])
    {
        for(int i=0; i < _labels.Length; i++)
            _labels[i] = i;
    }

    /// <summary>
    /// Construct a distribution with a label for each weight.
    /// </summary>
    /// <param name="weights">One or more finite, non-negative weights. Negative zero is rejected.</param>
    /// <param name="labels">The outcome labels, in the same order as the weights.</param>
    /// <exception cref="ArgumentException">
    /// The weights are empty, contain an invalid value or differ in length from the labels.
    /// </exception>
    public DiscreteDistribution(ReadOnlySpan<T> weights, ReadOnlySpan<int> labels)
        : this(weights.ToArray(), labels.ToArray())
    {
    }

    // Take ownership of the copies made by the public constructors or RemoveOutcome().
    private DiscreteDistribution(T[] weights, int[] labels)
    {
        if(weights.Length == 0)
            throw new ArgumentException("At least one weight is required.", nameof(weights));
        if(weights.Length != labels.Length)
            throw new ArgumentException("Each weight must have a label.", nameof(labels));
        if(!FloatUtils.AllNonNegativeReal<T>(weights))
            throw new ArgumentException("Weights must be finite and non-negative, excluding negative zero.", nameof(weights));

        _weights = weights;
        _labels = labels;
        _cumulativeWeights = BuildCumulativeWeights(weights);
    }

    /// <summary>
    /// Gets the relative weights as supplied, without normalisation.
    /// </summary>
    public ReadOnlySpan<T> Weights => _weights;

    /// <summary>
    /// Gets the outcome labels in weight order.
    /// </summary>
    public ReadOnlySpan<int> Labels => _labels;

    /// <summary>
    /// Sample an outcome from the distribution.
    /// </summary>
    /// <param name="rng">Random source.</param>
    /// <returns>The label of the selected outcome.</returns>
    public int Sample(IRandomSource rng)
    {
        // Redzen's NextHalf() uses 11 random bits, giving 2,048 evenly spaced values in [0, 1).
        // With 4,096 equal weights it would skip every other outcome. Even the 2^24 possible
        // NextFloat() values can miss a narrow interval. Draw a double directly for every type.
        double threshold = rng.NextDouble() * _cumulativeWeights[^1];

        // Find the first cumulative weight strictly above the threshold. A draw exactly
        // on a boundary must skip any zero-weight outcomes there.
        int lo = 0, hi = _cumulativeWeights.Length - 1;
        while(lo < hi)
        {
            int mid = lo + ((hi - lo) >> 1);
            if(threshold < _cumulativeWeights[mid])
                hi = mid;
            else
                lo = mid + 1;
        }

        return _labels[lo];
    }

    /// <summary>
    /// Fill a span with samples from the discrete probability distribution.
    /// </summary>
    /// <param name="span">The span to fill with samples.</param>
    /// <param name="rng">Random source.</param>
    public void Sample(
        Span<int> span,
        IRandomSource rng)
    {
        for(int i = 0; i < span.Length; i++)
            span[i] = Sample(rng);
    }

    /// <summary>
    /// Create a distribution without the first outcome with the specified label.
    /// </summary>
    /// <param name="labelId">The label of the outcome to remove.</param>
    /// <returns>A new distribution retaining the other weights and labels in order.</returns>
    /// <exception cref="ArgumentException">The label was not found or it is the only outcome.</exception>
    public DiscreteDistribution<T> RemoveOutcome(int labelId)
    {
        int idx = Array.IndexOf(_labels, labelId);
        if(idx < 0)
            throw new ArgumentException("The label was not found.", nameof(labelId));
        if(_labels.Length == 1)
            throw new ArgumentException("Cannot remove the only outcome.", nameof(labelId));

        return new DiscreteDistribution<T>(RemoveAt(_weights, idx), RemoveAt(_labels, idx));
    }

    private static TValue[] RemoveAt<TValue>(TValue[] source, int index)
    {
        var result = new TValue[source.Length - 1];
        source.AsSpan(0, index).CopyTo(result);
        source.AsSpan(index + 1).CopyTo(result.AsSpan(index));
        return result;
    }

    private static double[] BuildCumulativeWeights(ReadOnlySpan<T> weights)
    {
        var cumulative = new double[weights.Length];
        double max = double.CreateChecked(MathSpan.Max(weights));
        if(max == 0.0)
        {
            // Give each outcome a unit interval while preserving the supplied zero weights.
            for(int i=0; i < cumulative.Length; i++)
                cumulative[i] = i + 1;
            return cumulative;
        }

        // Divide by a power of two to put the largest weight in [1, 2). This prevents
        // overflow in the sum and loss of resolution when all weights are subnormal.
        double divisor = Math.ScaleB(1.0, Math.ILogB(max));
        double sum = 0.0;
        for(int i=0; i < weights.Length; i++)
        {
            sum += double.CreateChecked(weights[i]) / divisor;
            cumulative[i] = sum;
        }

        return cumulative;
    }
}
