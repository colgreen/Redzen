// This file is part of the Redzen code library; Copyright Colin D. Green.
// See LICENSE.txt for details.
using Redzen.Random;

namespace Redzen.Numerics.Distributions.Float;

/// <summary>
/// A stateless uniform distribution sampler.
/// </summary>
public class UniformDistributionStatelessSampler : IStatelessSampler<float>
{
    readonly float _max;
    readonly bool _signed;
    readonly Func<IRandomSource, float> _sampleFn;

    /// <summary>
    /// Construct with the given distribution parameters.
    /// </summary>
    /// <param name="max">Finite, non-negative upper bound on the absolute value. A maximum of zero gives only zeros.</param>
    /// <param name="signed">If true then the distribution interval is (-max, max), otherwise it is [0, max).</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="max"/> is negative, NaN or infinite.</exception>
    public UniformDistributionStatelessSampler(float max, bool signed)
    {
        UniformDistributionBounds.Validate(max);

        _max = max;
        _signed = signed;

        // Note. We predetermine which of these two function variants to use at construction time,
        // thus avoiding a branch on each invocation of Sample() (i.e. this is a micro-optimization).
        if(signed)
            _sampleFn = (rng) => UniformDistribution.SampleSigned(rng, _max);
        else
            _sampleFn = (rng) => UniformDistribution.Sample(rng, _max);
    }

    /// <inheritdoc/>
    public void Sample(out float x, IRandomSource rng)
    {
        x = _sampleFn(rng);
    }

    /// <inheritdoc/>
    public float Sample(IRandomSource rng)
    {
        return _sampleFn(rng);
    }

    /// <inheritdoc/>
    public void Sample(Span<float> span, IRandomSource rng)
    {
        if(_signed)
            UniformDistribution.SampleSignedUnchecked(rng, _max, span);
        else
            UniformDistribution.SampleUnchecked(rng, _max, span);
    }
}
