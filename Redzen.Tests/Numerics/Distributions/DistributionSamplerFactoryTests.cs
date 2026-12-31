using System.Numerics;
using Redzen.Random;
using Xunit;

namespace Redzen.Numerics.Distributions;

public class DistributionSamplerFactoryTests
{
    [Fact]
    public void BothFactoriesSupportFloatAndDouble()
    {
        CheckFactories<float>();
        CheckFactories<double>();
    }

    private static void CheckFactories<T>()
        where T : struct, IBinaryFloatingPointIeee754<T>
    {
        var rng = RandomDefaults.CreateRandomSource(42);
        var gaussian = GaussianDistributionSamplerFactory.CreateSampler<T>(42);
        var statelessGaussian = GaussianDistributionSamplerFactory.CreateStatelessSampler<T>();
        Assert.Equal(gaussian.Sample(), statelessGaussian.Sample(rng));

        rng.Reinitialise(42);
        var uniform = UniformDistributionSamplerFactory.CreateSampler<T>(42);
        var statelessUniform = UniformDistributionSamplerFactory.CreateStatelessSampler<T>();
        Assert.Equal(uniform.Sample(), statelessUniform.Sample(rng));
    }

    [Fact]
    public void HalfIsUnsupportedByBothFactories()
    {
        Assert.Throws<ArgumentException>(() => GaussianDistributionSamplerFactory.CreateSampler<Half>(42));
        Assert.Throws<ArgumentException>(() => GaussianDistributionSamplerFactory.CreateStatelessSampler<Half>());
        Assert.Throws<ArgumentException>(() => UniformDistributionSamplerFactory.CreateSampler<Half>(42));
        Assert.Throws<ArgumentException>(() => UniformDistributionSamplerFactory.CreateStatelessSampler<Half>());
    }
}
