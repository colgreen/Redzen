// This file is part of the Redzen code library; Copyright Colin D. Green.
// See LICENSE.txt for details.
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Redzen.Random;

namespace Redzen.Numerics.Distributions.Float;

/// <summary>
/// Static methods for taking samples from uniform distributions.
/// Use finite, ordered bounds. Equal bounds return their common value.
/// </summary>
public static class UniformDistribution
{
    /// <summary>
    /// Take a sample from the uniform distribution with interval [0, 1).
    /// </summary>
    /// <param name="rng">Random source.</param>
    /// <returns>A random sample.</returns>
    public static float Sample(IRandomSource rng)
    {
        return rng.NextFloat();
    }

    /// <summary>
    /// Take a sample from the uniform distribution with interval (-1, 1).
    /// </summary>
    /// <param name="rng">Random source.</param>
    /// <returns>A random sample.</returns>
    public static float SampleSigned(IRandomSource rng)
    {
        float sample = rng.NextFloat();

        uint signBit = rng.NextUInt() & 0x8000_0000U;
        SetSignBit(ref sample, ref signBit);

        return sample;
    }

    /// <summary>
    /// Take a sample from the uniform distribution with interval [0, max).
    /// </summary>
    /// <param name="rng">Random source.</param>
    /// <param name="max">Maximum value (exclusive).</param>
    /// <returns>A random sample.</returns>
    public static float Sample(IRandomSource rng, float max)
    {
        Debug.Assert(max >= 0.0);
        float sample = rng.NextFloat() * max;

        // Rounding can reach a subnormal maximum even though the unit draw is below one.
        return sample == max && max > 0 ? float.BitDecrement(max) : sample;
    }

    /// <summary>
    /// Take a sample from the uniform distribution with interval (-max, max).
    /// </summary>
    /// <param name="rng">Random source.</param>
    /// <param name="max">Maximum absolute value (exclusive).</param>
    /// <returns>A random sample.</returns>
    public static float SampleSigned(IRandomSource rng, float max)
    {
        Debug.Assert(max >= 0.0);

        float sample = Sample(rng, max);

        uint signBit = rng.NextUInt() & 0x8000_0000U;
        SetSignBit(ref sample, ref signBit);

        return sample;
    }

    /// <summary>
    /// Take a sample from the uniform distribution with interval [min, max).
    /// </summary>
    /// <param name="rng">Random source.</param>
    /// <param name="min">Minimum value (inclusive).</param>
    /// <param name="max">Maximum value (exclusive).</param>
    /// <returns>A random sample.</returns>
    public static float Sample(IRandomSource rng, float min, float max)
    {
        Debug.Assert(max >= min);

        return Scale(rng.NextFloat(), min, max, max - min);
    }

    /// <summary>
    /// Fill a span with samples from the uniform distribution with interval [0, 1).
    /// </summary>
    /// <param name="rng">Random source.</param>
    /// <param name="span">The span to fill with samples.</param>
    public static void Sample(IRandomSource rng, Span<float> span)
    {
        for(int i=0; i < span.Length; i++)
            span[i] = rng.NextFloat();
    }

    /// <summary>
    /// Fill a span with samples from the uniform distribution with interval [0, max).
    /// </summary>
    /// <param name="rng">Random source.</param>
    /// <param name="max">Maximum value (exclusive).</param>
    /// <param name="span">The span to fill with samples.</param>
    public static void Sample(IRandomSource rng, float max, Span<float> span)
    {
        Debug.Assert(max >= 0.0);

        for(int i=0; i < span.Length; i++)
            span[i] = Sample(rng, max);
    }

    /// <summary>
    /// Fill a span with samples from the uniform distribution with interval (-max, max).
    /// </summary>
    /// <param name="rng">Random source.</param>
    /// <param name="max">Maximum absolute value (exclusive).</param>
    /// <param name="span">The span to fill with samples.</param>
    public static void SampleSigned(IRandomSource rng, float max, Span<float> span)
    {
        Debug.Assert(max >= 0.0);

        const int sliceSize = 32;
        uint signBits;
        uint signBit;
        float sample;

        // Generate blocks of 32 samples; this allows generation of the 32 sign bits in a single call to NextUInt().
        while(span.Length >= sliceSize)
        {
            // Generate 32 sign bits.
            signBits = rng.NextUInt();

            // Produce 32 samples.
            for(int i=0; i < sliceSize; i++)
            {
                sample = Sample(rng, max);

                signBit = signBits & 0x8000_0000U;
                SetSignBit(ref sample, ref signBit);
                signBits <<= 1;

                span[i] = sample;
            }

            // Move the span forward by 32 elements.
            span = span.Slice(sliceSize);
        }

        // Handle tail elements when span length is not a multiple of sliceSize.
        if(span.Length != 0)
        {
            // Generate 32 sign bits.
            signBits = rng.NextUInt();

            for(int i=0; i < span.Length; i++)
            {
                sample = Sample(rng, max);

                signBit = signBits & 0x8000_0000U;
                SetSignBit(ref sample, ref signBit);
                signBits <<= 1;

                span[i] = sample;
            }
        }
    }

    /// <summary>
    /// Fill a span with samples from the uniform distribution with interval [min, max).
    /// </summary>
    /// <param name="rng">Random source.</param>
    /// <param name="min">Minimum value (inclusive).</param>
    /// <param name="max">Maximum value (exclusive).</param>
    /// <param name="span">The span to fill with samples.</param>
    public static void Sample(IRandomSource rng, float min, float max, Span<float> span)
    {
        Debug.Assert(max >= min);

        float delta = max - min;

        for(int i=0; i < span.Length; i++)
            span[i] = Scale(rng.NextFloat(), min, max, delta);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float Scale(float unit, float min, float max, float delta)
    {
        // Finite bounds of opposite signs can have a difference too large to represent.
        float sample = float.IsFinite(delta)
            ? (unit * delta) + min
            : ((1 - unit) * min) + (unit * max);

        return sample >= max && min < max ? float.BitDecrement(max) : sample;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void SetSignBit(ref float x, ref uint signBit)
    {
        Unsafe.As<float, uint>(ref x) |= signBit;
    }
}
