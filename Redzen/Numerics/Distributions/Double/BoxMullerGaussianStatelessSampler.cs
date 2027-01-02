// This file is part of the Redzen code library; Copyright Colin D. Green.
// See LICENSE.txt for details.
using Redzen.Random;

namespace Redzen.Numerics.Distributions.Double;

/// <summary>
/// A stateless Gaussian distribution sampler based on the Box-Muller transform,
/// which generates samples in pairs. A call for a single sample returns the first
/// and discards the second. When filling a span, the sampler uses both samples
/// from each pair unless only one element remains.
/// </summary>
public class BoxMullerGaussianStatelessSampler : IStatelessSampler<double>
{
    readonly double _mean;
    readonly double _stdDev;

    /// <summary>
    /// Construct with the default distribution parameters.
    /// </summary>
    public BoxMullerGaussianStatelessSampler()
    {
        _mean = 0.0;
        _stdDev = 1.0;
    }

    /// <summary>
    /// Construct with the given distribution parameters.
    /// </summary>
    /// <param name="mean">Distribution mean.</param>
    /// <param name="stdDev">Distribution standard deviation.</param>
    public BoxMullerGaussianStatelessSampler(double mean, double stdDev)
    {
        _mean = mean;
        _stdDev = stdDev;
    }

    /// <inheritdoc/>
    public void Sample(out double x, IRandomSource rng)
    {
        x = Sample(rng);
    }

    /// <inheritdoc/>
    public double Sample(IRandomSource rng)
    {
        return BoxMullerGaussian.Sample(rng, _mean, _stdDev).Item1;
    }

    /// <inheritdoc/>
    public void Sample(Span<double> span, IRandomSource rng)
    {
        BoxMullerGaussian.Sample(rng, _mean, _stdDev, span);
    }
}
