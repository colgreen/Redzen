// This file is part of the Redzen code library; Copyright Colin D. Green.
// See LICENSE.txt for details.
using System.Numerics;
using Redzen.Random;

namespace Redzen.Numerics.Distributions;

/// <summary>
/// Represents a distribution over a discrete set of possible states.
/// </summary>
/// <typeparam name="T">Floating point data type.</typeparam>
public sealed class DiscreteDistribution<T>
    where T : struct, IBinaryFloatingPointIeee754<T>
{
    /// <summary>
    /// A singleton instance that represents the special case of a discrete distribution with a single possible outcome with probability 1.
    /// </summary>
    public static readonly DiscreteDistribution<T> SingleOutcome = new([T.One]);

    readonly T[] _probArr;
    readonly double _probabilityTotal;
    readonly int[] _labelArr;

    /// <summary>
    /// Construct with the provided distribution probabilities.
    /// </summary>
    /// <param name="probArr">An array of discrete distribution probabilities.</param>
    /// <remarks>
    /// The array must be non-empty and contain finite weights with a clear sign bit.
    /// Negative zero is rejected. Weights are normalised in place. A total at or below
    /// approximately 1e-6 gives equal probabilities, including after removing an outcome.
    /// </remarks>
    public DiscreteDistribution(T[] probArr)
    {
        NormaliseProbabilities(probArr);
        _probabilityTotal = SumProbabilities(probArr);
        _probArr = probArr;

        // Assign labels.
        _labelArr = new int[probArr.Length];
        for(int i=0; i < _probArr.Length; i++)
            _labelArr[i] = i;
    }

    /// <summary>
    /// Construct with the provided distribution probabilities and associated labels.
    /// </summary>
    /// <param name="probArr">An array of discrete distribution probabilities.</param>
    /// <param name="labelArr">An array of integer labels to assign to each discrete item.</param>
    /// <remarks>
    /// The array must be non-empty and contain finite weights with a clear sign bit.
    /// Negative zero is rejected. Weights are normalised in place. A total at or below
    /// approximately 1e-6 gives equal probabilities, including after removing an outcome.
    /// </remarks>
    public DiscreteDistribution(T[] probArr, int[] labelArr)
    {
        if(probArr.Length != labelArr.Length) throw new ArgumentException("Array lengths are not equal.");

        NormaliseProbabilities(probArr);
        _probabilityTotal = SumProbabilities(probArr);
        _probArr = probArr;
        _labelArr = labelArr;
    }

    /// <summary>
    /// Gets the original array of normalised probabilities. The total is computed at construction.
    /// Construct a new distribution when changing weights.
    /// </summary>
    public T[] Probabilities => _probArr;

    /// <summary>
    /// Gets the array of outcome labels.
    /// </summary>
    public int[] Labels => _labelArr;

    /// <summary>
    /// Sample from the provided discrete probability distribution.
    /// </summary>
    /// <param name="rng">Random source.</param>
    /// <returns>A sample from the discrete distribution.</returns>
    public int Sample(IRandomSource rng)
    {
        // A Half draw offers only 2,048 thresholds. Use the wider grid for Half and
        // for populations larger than the 2^24 available float thresholds.
        double unit = typeof(T) == typeof(Half) || (typeof(T) == typeof(float) && _probArr.Length > (1 << 24))
            ? rng.NextDouble()
            : double.CreateChecked(rng.NextUnitInterval<T>());

        // Use the total of the rounded probabilities, accumulated in the same order.
        double threshold = unit * _probabilityTotal;
        double acc = 0;
        for(int i=0; i < _probArr.Length; i++)
        {
            acc += double.CreateChecked(_probArr[i]);
            if(acc > threshold)
                return _labelArr[i];
        }

        // Rounding at the upper endpoint belongs to the last positive outcome.
        for(int i=_probArr.Length - 1; i >= 0; i--)
        {
            if(_probArr[i] > T.Zero)
                return _labelArr[i];
        }

        throw new InvalidOperationException("No positive probabilities to select.");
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
    /// Remove the specified item from the current discrete distribution.
    /// </summary>
    /// <param name="labelId">The label ID of the item to remove from the discrete distribution.</param>
    /// <returns>A new instance of <see cref="DiscreteDistribution{T}"/> that is a copy of the current distribution, with the specified discrete item removed.</returns>
    public DiscreteDistribution<T> RemoveOutcome(int labelId)
    {
        // Find the item with specified label.
        int idx = 0;
        for(; idx < _labelArr.Length && _labelArr[idx] != labelId; idx++);

        if(idx >= _probArr.Length)
            throw new ArgumentException("Invalid labelId");

        T[] probArr = new T[_probArr.Length - 1];
        int[] labels = new int[_probArr.Length - 1];
        for(int i=0; i < idx; i++)
        {
            probArr[i] = _probArr[i];
            labels[i] = _labelArr[i];
        }

        for(int i = idx+1, j = idx; i < _probArr.Length; i++, j++)
        {
            probArr[j] = _probArr[i];
            labels[j] = _labelArr[i];
        }

        // Note. The probabilities are not normalised here, however the constructor will normalise them.
        return new DiscreteDistribution<T>(probArr, labels);
    }

    private static readonly T __nearZeroThreshold = T.CreateChecked(0.000_001);

    private static double SumProbabilities(ReadOnlySpan<T> probabilities)
    {
        double sum = 0;
        foreach(T p in probabilities)
            sum += double.CreateChecked(p);

        return sum;
    }

    private static void NormaliseProbabilities(Span<T> pSpan)
    {
        if(pSpan.Length == 0)
            throw new ArgumentException("Invalid probabilities span. Zero length span.", nameof(pSpan));

        if(!FloatUtils.AllNonNegativeReal<T>(pSpan))
            throw new ArgumentException("Invalid probabilities span. One or more elements are negative (including negative zero), NaN or infinite.", nameof(pSpan));

        // Half and float can lose small terms or overflow even for modest populations.
        double sum = SumProbabilities(pSpan);

        double threshold = double.CreateChecked(__nearZeroThreshold);
        if(sum <= threshold)
        {
            T equalWeight = T.CreateChecked(1.0 / pSpan.Length);
            if(equalWeight == T.Zero)
                throw new ArgumentException("Equal probabilities are too small to represent.", nameof(pSpan));

            pSpan.Fill(equalWeight);
            return;
        }

        if(Math.Abs(1.0 - sum) < threshold)
            return;

        // Only a double sum can still overflow. Scale by the largest weight first.
        if(double.IsPositiveInfinity(sum))
        {
            T max = MathSpan.Max<T>(pSpan);
            sum = 0;
            for(int i=0; i < pSpan.Length; i++)
            {
                pSpan[i] /= max;
                sum += double.CreateChecked(pSpan[i]);
            }
        }

        // Check the largest normalised probability before a very large Half array
        // could round entirely to zero.
        if(typeof(T) == typeof(Half) && pSpan.Length >= (1 << 25)
            && (Half)(double.CreateChecked(MathSpan.Max<T>(pSpan)) / sum) == Half.Zero)
        {
            throw new ArgumentException("Probabilities are too small to represent.", nameof(pSpan));
        }

        for(int i=0; i < pSpan.Length; i++)
            pSpan[i] = T.CreateChecked(double.CreateChecked(pSpan[i]) / sum);
    }
}
