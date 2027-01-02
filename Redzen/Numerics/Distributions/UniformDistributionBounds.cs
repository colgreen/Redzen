// This file is part of the Redzen code library; Copyright Colin D. Green.
// See LICENSE.txt for details.
using System.Numerics;

namespace Redzen.Numerics.Distributions;

internal static class UniformDistributionBounds
{
    public static void Validate<T>(T max)
        where T : struct, IBinaryFloatingPointIeee754<T>
    {
        if(!T.IsFinite(max) || max < T.Zero)
            throw new ArgumentOutOfRangeException(nameof(max), max, "The maximum must be finite and non-negative.");
    }

    public static void Validate<T>(T min, T max)
        where T : struct, IBinaryFloatingPointIeee754<T>
    {
        if(!T.IsFinite(min))
            throw new ArgumentOutOfRangeException(nameof(min), min, "The minimum must be finite.");
        if(!T.IsFinite(max))
            throw new ArgumentOutOfRangeException(nameof(max), max, "The maximum must be finite.");

        ArgumentOutOfRangeException.ThrowIfLessThan(max, min);
    }
}
