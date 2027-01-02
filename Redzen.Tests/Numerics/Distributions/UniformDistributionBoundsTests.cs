using System.Numerics;
using Redzen.Random;
using Xunit;

namespace Redzen.Numerics.Distributions;

public class UniformDistributionBoundsTests
{
    [Theory]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(double.PositiveInfinity)]
    public void InvalidMaximumIsRejectedBeforeSampling(double max)
    {
        var rng = RandomDefaults.CreateRandomSource(42);
        double[] doubles = [1, 2, 3];
        float[] singles = [1, 2, 3];

        Assert.Throws<ArgumentOutOfRangeException>(nameof(max),
            () => Double.UniformDistribution.Sample(rng, max, doubles));
        Assert.Throws<ArgumentOutOfRangeException>(nameof(max),
            () => Double.UniformDistribution.SampleSigned(rng, max, doubles));
        Assert.Throws<ArgumentOutOfRangeException>(nameof(max),
            () => Float.UniformDistribution.Sample(rng, (float)max, singles));
        Assert.Throws<ArgumentOutOfRangeException>(nameof(max),
            () => Float.UniformDistribution.SampleSigned(rng, (float)max, singles));

        Assert.Equal([1d, 2d, 3d], doubles);
        Assert.Equal([1f, 2f, 3f], singles);
        Assert.Equal(RandomDefaults.CreateRandomSource(42).NextULong(), rng.NextULong());
    }

    [Theory]
    [InlineData(double.NaN, 1.0, "min")]
    [InlineData(double.NegativeInfinity, 1.0, "min")]
    [InlineData(double.PositiveInfinity, 1.0, "min")]
    [InlineData(1.0, double.NaN, "max")]
    [InlineData(1.0, double.NegativeInfinity, "max")]
    [InlineData(1.0, double.PositiveInfinity, "max")]
    [InlineData(5.0, 2.0, "max")]
    public void InvalidRangeIsRejectedBeforeSampling(double min, double max, string paramName)
    {
        var rng = RandomDefaults.CreateRandomSource(42);
        double[] doubles = [1, 2, 3];
        float[] singles = [1, 2, 3];

        Assert.Throws<ArgumentOutOfRangeException>(paramName,
            () => Double.UniformDistribution.Sample(rng, min, max, doubles));
        Assert.Throws<ArgumentOutOfRangeException>(paramName,
            () => Float.UniformDistribution.Sample(rng, (float)min, (float)max, singles));

        Assert.Equal([1d, 2d, 3d], doubles);
        Assert.Equal([1f, 2f, 3f], singles);
        Assert.Equal(RandomDefaults.CreateRandomSource(42).NextULong(), rng.NextULong());
    }

    [Fact]
    public void EmptySpansStillRequireValidBounds()
    {
        var rng = RandomDefaults.CreateRandomSource(42);
        Assert.Throws<ArgumentOutOfRangeException>(() => Double.UniformDistribution.Sample(rng, -1, Span<double>.Empty));
        Assert.Throws<ArgumentOutOfRangeException>(() => Double.UniformDistribution.SampleSigned(rng, -1, Span<double>.Empty));
        Assert.Throws<ArgumentOutOfRangeException>(() => Double.UniformDistribution.Sample(rng, 2, 1, Span<double>.Empty));
        Assert.Throws<ArgumentOutOfRangeException>(() => Float.UniformDistribution.Sample(rng, -1, Span<float>.Empty));
        Assert.Throws<ArgumentOutOfRangeException>(() => Float.UniformDistribution.SampleSigned(rng, -1, Span<float>.Empty));
        Assert.Throws<ArgumentOutOfRangeException>(() => Float.UniformDistribution.Sample(rng, 2, 1, Span<float>.Empty));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SamplersRejectInvalidMaximaAtConstruction(bool signed)
    {
        foreach(double max in new[] { -1.0, double.NaN, double.NegativeInfinity, double.PositiveInfinity })
        {
            Assert.Throws<ArgumentOutOfRangeException>(nameof(max),
                () => new Double.UniformDistributionSampler(max, signed));
            Assert.Throws<ArgumentOutOfRangeException>(nameof(max),
                () => new Double.UniformDistributionStatelessSampler(max, signed));
            Assert.Throws<ArgumentOutOfRangeException>(nameof(max),
                () => new Float.UniformDistributionSampler((float)max, signed));
            Assert.Throws<ArgumentOutOfRangeException>(nameof(max),
                () => new Float.UniformDistributionStatelessSampler((float)max, signed));

            Assert.Throws<ArgumentOutOfRangeException>(nameof(max),
                () => UniformDistributionSamplerFactory.CreateSampler(max, signed, 42));
            Assert.Throws<ArgumentOutOfRangeException>(nameof(max),
                () => UniformDistributionSamplerFactory.CreateStatelessSampler(max, signed));
            Assert.Throws<ArgumentOutOfRangeException>(nameof(max),
                () => UniformDistributionSamplerFactory.CreateSampler((float)max, signed, 42));
            Assert.Throws<ArgumentOutOfRangeException>(nameof(max),
                () => UniformDistributionSamplerFactory.CreateStatelessSampler((float)max, signed));
        }
    }

    [Fact]
    public void NegativeAndEqualBoundsAreValid()
    {
        var rng = new ConstantRandomSource(1UL << 63);
        var doubles = new double[3];
        var singles = new float[3];
        Double.UniformDistribution.Sample(rng, -10, -5, doubles);
        Float.UniformDistribution.Sample(rng, -10, -5, singles);
        Assert.All(doubles, x => Assert.Equal(-7.5, x));
        Assert.All(singles, x => Assert.Equal(-7.5f, x));

        Double.UniformDistribution.Sample(rng, -5, -5, doubles);
        Float.UniformDistribution.Sample(rng, -5, -5, singles);
        Assert.All(doubles, x => Assert.Equal(-5, x));
        Assert.All(singles, x => Assert.Equal(-5, x));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SamplersAcceptZeroMaximum(bool signed)
    {
        CheckZeroMaximum<double>(signed);
        CheckZeroMaximum<float>(signed);
    }

    private static void CheckZeroMaximum<T>(bool signed)
        where T : struct, IBinaryFloatingPointIeee754<T>
    {
        var rng = RandomDefaults.CreateRandomSource(42);
        var samples = new T[65];
        foreach(T max in new[] { T.Zero, T.NegativeZero })
        {
            var sampler = UniformDistributionSamplerFactory.CreateSampler(max, signed, rng);
            Assert.Equal(T.Zero, sampler.Sample());
            Array.Fill(samples, T.One);
            sampler.Sample(samples);
            Assert.All(samples, x => Assert.Equal(T.Zero, x));

            var stateless = UniformDistributionSamplerFactory.CreateStatelessSampler(max, signed);
            Assert.Equal(T.Zero, stateless.Sample(rng));
            Array.Fill(samples, T.One);
            stateless.Sample(samples, rng);
            Assert.All(samples, x => Assert.Equal(T.Zero, x));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SamplerFillsMatchDirectCalls(bool signed)
    {
        // Cross a full block of sign bits and include a partial block for both precisions.
        var rng = RandomDefaults.CreateRandomSource(42);
        var doubles = new double[65];
        if(signed)
            Double.UniformDistribution.SampleSigned(rng, 10, doubles);
        else
            Double.UniformDistribution.Sample(rng, 10, doubles);
        CheckSamplerFills(10.0, signed, doubles, rng.NextULong());

        rng.Reinitialise(42);
        var singles = new float[65];
        if(signed)
            Float.UniformDistribution.SampleSigned(rng, 10, singles);
        else
            Float.UniformDistribution.Sample(rng, 10, singles);
        CheckSamplerFills(10f, signed, singles, rng.NextULong());
    }

    private static void CheckSamplerFills<T>(T max, bool signed, T[] expected, ulong next)
        where T : struct, IBinaryFloatingPointIeee754<T>
    {
        var rng = RandomDefaults.CreateRandomSource(42);
        var actual = new T[expected.Length];
        UniformDistributionSamplerFactory.CreateSampler(max, signed, rng).Sample(actual);
        Assert.Equal(expected, actual);
        Assert.Equal(next, rng.NextULong());

        rng.Reinitialise(42);
        Array.Clear(actual);
        UniformDistributionSamplerFactory.CreateStatelessSampler(max, signed).Sample(actual, rng);
        Assert.Equal(expected, actual);
        Assert.Equal(next, rng.NextULong());
    }
}
