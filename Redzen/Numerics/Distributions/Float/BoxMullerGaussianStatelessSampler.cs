// This file is part of the Redzen code library; Copyright Colin D. Green.
// See LICENSE.txt for details.
using Redzen.Random;

namespace Redzen.Numerics.Distributions.Float;

/// <summary>
/// A stateless Gaussian distribution sampler based on the Box-Muller transform,
/// which generates samples in pairs. A call for a single sample returns the first
/// and discards the second. When filling a span, the sampler uses both samples
/// from each pair unless only one element remains.
/// </summary>
public class BoxMullerGaussianStatelessSampler : IStatelessSampler<float>
{
    readonly float _mean;
    readonly float _stdDev;

    /// <summary>
    /// Construct with the default distribution parameters.
    /// </summary>
    public BoxMullerGaussianStatelessSampler()
    {
        _mean = 0f;
        _stdDev = 1f;
    }

    /// <summary>
    /// Construct with the given distribution parameters.
    /// </summary>
    /// <param name="mean">Distribution mean.</param>
    /// <param name="stdDev">Distribution standard deviation.</param>
    public BoxMullerGaussianStatelessSampler(float mean, float stdDev)
    {
        _mean = mean;
        _stdDev = stdDev;
    }

    /// <inheritdoc/>
    public void Sample(out float x, IRandomSource rng)
    {
        x = Sample(rng);
    }

    /// <inheritdoc/>
    public float Sample(IRandomSource rng)
    {
        return BoxMullerGaussian.Sample(rng, _mean, _stdDev).Item1;
    }

    /// <inheritdoc/>
    public void Sample(Span<float> span, IRandomSource rng)
    {
        BoxMullerGaussian.Sample(rng, _mean, _stdDev, span);
    }
}
