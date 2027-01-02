// This file is part of the Redzen code library; Copyright Colin D. Green.
// See LICENSE.txt for details.
using System.Numerics;
using System.Runtime.InteropServices;
using Redzen.Numerics;

namespace Redzen;

/// <summary>
/// Math utility methods for working with spans of numbers.
/// </summary>
public static class MathSpan
{
    /// <summary>
    /// Clip the elements of a span in place to the inclusive interval
    /// from <paramref name="min"/> to <paramref name="max"/>.
    /// </summary>
    /// <typeparam name="T">Span numeric element type.</typeparam>
    /// <param name="s">Span containing the elements to clip.</param>
    /// <param name="min">Minimum value.</param>
    /// <param name="max">Maximum value.</param>
    /// <remarks>
    /// NaN elements remain NaN. Infinite elements are clipped to the interval.
    /// The bounds may be equal or infinite. For example, use positive infinity as
    /// the upper bound to clip only values below <paramref name="min"/>.
    /// </remarks>
    /// <exception cref="ArgumentException">
    /// The minimum exceeds the maximum or either bound is NaN. This check runs
    /// before any elements are written and applies even to an empty span.
    /// </exception>
    public static void Clip<T>(Span<T> s, T min, T max)
        where T : struct, INumber<T>
    {
        if(!(min <= max))
            throw new ArgumentException("The minimum must be less than or equal to the maximum.");

        // Run the vectorised code only if the hardware acceleration is available, and there are
        // enough span elements to utilise it.
        if(Vector.IsHardwareAccelerated && Vector<T>.IsSupported && (s.Length >= Vector<T>.Count))
        {
            var minVec = new Vector<T>(min);
            var maxVec = new Vector<T>(max);

            // Loop over vector sized slices.
            do
            {
                var vec = new Vector<T>(s);
                vec = Vector.Max(minVec, vec);
                vec = Vector.Min(maxVec, vec);
                vec.CopyTo(s);
                s = s.Slice(Vector<T>.Count);
            }
            while(s.Length >= Vector<T>.Count);
        }

        // Note. If the above vectorized code executed then this handles remaining elements,
        // otherwise it handles all elements.
        for(int i = 0; i < s.Length; i++)
        {
            if(s[i] < min)
                s[i] = min;
            else if(s[i] > max)
                s[i] = max;
        }
    }

    /// <summary>
    /// Determine the minimum value in the provided span.
    /// </summary>
    /// <typeparam name="T">Span numeric element type.</typeparam>
    /// <param name="s">The span.</param>
    /// <returns>The minimum value, or NaN if any element is NaN.</returns>
    /// <remarks>
    /// Negative infinity is less than every finite value and positive infinity is greater.
    /// If positive and negative zero tie for the minimum, either sign may be returned.
    /// </remarks>
    /// <exception cref="ArgumentException">The span is empty.</exception>
    public static T Min<T>(ReadOnlySpan<T> s)
        where T : struct, INumber<T>
    {
        if(s.Length == 0) throw new ArgumentException("The span must contain at least one element.", nameof(s));

        T min;

        // Run the vectorised code only if the hardware acceleration is available, and there are
        // enough span elements to utilise it.
        if(Vector.IsHardwareAccelerated && Vector<T>.IsSupported && (s.Length >= Vector<T>.Count << 1))
        {
            var minVec = new Vector<T>(s);
            if(ContainsNaN(minVec))
                return T.CreateChecked(double.NaN);

            s = s.Slice(Vector<T>.Count);

            // Loop over vector sized slices.
            do
            {
                var vec = new Vector<T>(s);
                if(ContainsNaN(vec))
                    return T.CreateChecked(double.NaN);

                minVec = Vector.Min(minVec, vec);
                s = s.Slice(Vector<T>.Count);
            }
            while(s.Length >= Vector<T>.Count);

            // Calc min(minVec).
            min = minVec[0];
            for(int i = 1; i < Vector<T>.Count; i++)
            {
                if(minVec[i] < min)
                    min = minVec[i];
            }
        }
        else
        {
            min = s[0];
        }

        // Calc min.
        // Note. If the above vectorized code executed then this handles remaining elements,
        // otherwise it handles all elements.
        for(int i = 0; i < s.Length; i++)
        {
            if(T.IsNaN(s[i]))
                return s[i];

            if(s[i] < min)
                min = s[i];
        }

        return min;
    }

    /// <summary>
    /// Determine the maximum value in the provided span.
    /// </summary>
    /// <typeparam name="T">Span numeric element type.</typeparam>
    /// <param name="s">The span.</param>
    /// <returns>The maximum value, or NaN if any element is NaN.</returns>
    /// <remarks>
    /// Negative infinity is less than every finite value and positive infinity is greater.
    /// If positive and negative zero tie for the maximum, either sign may be returned.
    /// </remarks>
    /// <exception cref="ArgumentException">The span is empty.</exception>
    public static T Max<T>(ReadOnlySpan<T> s)
        where T : struct, INumber<T>
    {
        if(s.Length == 0) throw new ArgumentException("The span must contain at least one element.", nameof(s));

        T max;

        // Run the vectorised code only if the hardware acceleration is available, and there are
        // enough span elements to utilise it.
        if(Vector.IsHardwareAccelerated && Vector<T>.IsSupported && (s.Length >= Vector<T>.Count << 1))
        {
            var maxVec = new Vector<T>(s);
            if(ContainsNaN(maxVec))
                return T.CreateChecked(double.NaN);

            s = s.Slice(Vector<T>.Count);

            // Loop over vector sized slices.
            do
            {
                var vec = new Vector<T>(s);
                if(ContainsNaN(vec))
                    return T.CreateChecked(double.NaN);

                maxVec = Vector.Max(maxVec, vec);
                s = s.Slice(Vector<T>.Count);
            }
            while(s.Length >= Vector<T>.Count);

            // Calc max(maxVec).
            max = maxVec[0];
            for(int i = 1; i < Vector<T>.Count; i++)
            {
                if(maxVec[i] > max)
                    max = maxVec[i];
            }
        }
        else
        {
            max = s[0];
        }

        // Calc max.
        // Note. If the above vectorized code executed then this handles remaining elements,
        // otherwise it handles all elements.
        for(int i = 0; i < s.Length; i++)
        {
            if(T.IsNaN(s[i]))
                return s[i];

            if(s[i] > max)
                max = s[i];
        }

        return max;
    }

    /// <summary>
    /// Determine the minimum and maximum values in the provided span.
    /// </summary>
    /// <typeparam name="T">Span numeric element type.</typeparam>
    /// <param name="s">The span.</param>
    /// <param name="min">The minimum value, or NaN if any element is NaN.</param>
    /// <param name="max">The maximum value, or NaN if any element is NaN.</param>
    /// <remarks>
    /// Negative infinity is less than every finite value and positive infinity is greater.
    /// If positive and negative zero tie for either result, that result may have either sign.
    /// </remarks>
    /// <exception cref="ArgumentException">The span is empty.</exception>
    public static void MinMax<T>(ReadOnlySpan<T> s, out T min, out T max)
        where T : struct, INumber<T>
    {
        if(s.Length == 0) throw new ArgumentException("The span must contain at least one element.", nameof(s));

        // Run the vectorised code only if the hardware acceleration is available, and there are
        // enough span elements to utilise it.
        if(Vector.IsHardwareAccelerated && Vector<T>.IsSupported && (s.Length >= Vector<T>.Count << 1))
        {
            var minVec = new Vector<T>(s);
            if(ContainsNaN(minVec))
            {
                min = max = T.CreateChecked(double.NaN);
                return;
            }

            var maxVec = minVec;
            s = s.Slice(Vector<T>.Count);

            // Loop over vector sized slices.
            do
            {
                var vec = new Vector<T>(s);
                if(ContainsNaN(vec))
                {
                    min = max = T.CreateChecked(double.NaN);
                    return;
                }

                minVec = Vector.Min(minVec, vec);
                maxVec = Vector.Max(maxVec, vec);
                s = s.Slice(Vector<T>.Count);
            }
            while(s.Length >= Vector<T>.Count);

            // Calc min(minVec) and max(maxVec).
            min = minVec[0];
            max = maxVec[0];
            for(int i = 1; i < Vector<T>.Count; i++)
            {
                if(minVec[i] < min) min = minVec[i];
                if(maxVec[i] > max) max = maxVec[i];
            }
        }
        else
        {
            min = max = s[0];
        }

        // Calc min/max.
        // Note. If the above vectorized code executed then this handles remaining elements,
        // otherwise it handles all elements.
        for(int i = 0; i < s.Length; i++)
        {
            T val = s[i];
            if(T.IsNaN(val))
            {
                min = max = val;
                return;
            }

            if(val < min)
                min = val;
            else if(val > max)
                max = val;
        }
    }

    private static bool ContainsNaN<T>(Vector<T> values)
        where T : struct
    {
        // Check each input vector before Min or Max can overwrite a NaN lane.
        return (typeof(T) == typeof(float) || typeof(T) == typeof(double))
            && !Vector.EqualsAll(values, values);
    }

    /// <summary>
    /// Calculate the arithmetic mean of the span elements.
    /// </summary>
    /// <typeparam name="T">Span numeric element type.</typeparam>
    /// <param name="s">The span.</param>
    /// <returns>The arithmetic mean, or zero if the span is empty.</returns>
    /// <remarks>
    /// For binary floating-point types, this divides <see cref="Sum{T}"/> by the length in the element type.
    /// The mean is NaN if any element is NaN or if the span contains infinities of both signs.
    /// Otherwise, an infinite element gives infinity of the same sign unless a partial sum or
    /// the length overflows. For example, a length of 65,536 converts to infinity in
    /// <see cref="Half"/>, so dividing an infinite sum by that length gives NaN.
    /// <see cref="MeanCompensated{T}"/> can reduce rounding error and avoid intermediate overflow.
    /// For <see cref="decimal"/>, the calculation avoids overflow of the intermediate sum.
    /// </remarks>
    public static T Mean<T>(ReadOnlySpan<T> s)
        where T : struct, IFloatingPoint<T>
    {
        if(s.IsEmpty)
            return T.Zero;

        if(typeof(T) == typeof(decimal))
            return T.CreateChecked(MeanDecimal(MemoryMarshal.Cast<T, decimal>(s)));

        return Sum(s) / T.CreateChecked(s.Length);
    }

    private static decimal MeanDecimal(ReadOnlySpan<decimal> s)
    {
        // Split each term into an integer quotient and a remainder. The quotients
        // fit even if all values are decimal.MaxValue. Remainders total at most n².
        decimal whole = 0;
        decimal remainder = 0;
        foreach(decimal x in s)
        {
            decimal rem = x % s.Length;
            whole += (x - rem) / s.Length;
            remainder += rem;
        }

        return whole + (remainder / s.Length);
    }

    /// <summary>
    /// Calculates the arithmetic mean using compensated summation in double precision.
    /// </summary>
    /// <typeparam name="T">Binary floating-point element type.</typeparam>
    /// <param name="s">The span.</param>
    /// <returns>The arithmetic mean, or zero if the span is empty.</returns>
    /// <remarks>
    /// The mean is NaN if any element is NaN or if the span contains infinities of both signs.
    /// Otherwise, an infinite element gives infinity of the same sign.
    /// The span length is exact in double precision, even when it exceeds <see cref="Half.MaxValue"/>.
    /// Compensation can retain small contributions that <see cref="Mean{T}"/> loses to rounding.
    /// The mean can be finite even when <see cref="SumCompensated{T}"/> would overflow.
    /// The same limits on precision and addition order apply as for <see cref="SumCompensated{T}"/>.
    /// </remarks>
    public static T MeanCompensated<T>(ReadOnlySpan<T> s)
        where T : struct, IBinaryFloatingPointIeee754<T>
    {
        if(s.IsEmpty)
            return T.Zero;

        return T.CreateChecked(AccumulateCompensated(s).Mean(s.Length));
    }

    private static CompensatedSum AccumulateCompensated<T>(ReadOnlySpan<T> s)
        where T : struct, IBinaryFloatingPointIeee754<T>
    {
        CompensatedSum sum = default;
        if(Vector.IsHardwareAccelerated
            && (typeof(T) == typeof(double) || typeof(T) == typeof(float))
            && s.Length >= Vector<T>.Count * 4)
        {
            int consumed = typeof(T) == typeof(double)
                ? AccumulateVectors(MemoryMarshal.Cast<T, double>(s), ref sum)
                : AccumulateVectors(MemoryMarshal.Cast<T, float>(s), ref sum);

            // A non-finite lane leaves sum untouched and consumes zero elements.
            // The scalar loop then retries the whole span instead of just the tail.
            s = s.Slice(consumed);
        }

        foreach(T value in s)
            sum.Add(double.CreateChecked(value));

        return sum;
    }

    private static int AccumulateVectors(ReadOnlySpan<double> s, ref CompensatedSum total)
    {
        int length = s.Length;
        CompensatedVectorSum lanes = default;
        do
        {
            lanes.Add(new Vector<double>(s));
            s = s.Slice(Vector<double>.Count);
        }
        while(s.Length >= Vector<double>.Count);

        if(!lanes.IsFinite)
            return 0;

        for(int i=0; i < Vector<double>.Count; i++)
            lanes.AddLaneTo(i, ref total);

        return length - s.Length;
    }

    private static int AccumulateVectors(ReadOnlySpan<float> s, ref CompensatedSum total)
    {
        int length = s.Length;

        // Each float vector widens to two double vectors. Keep a separate
        // sum and correction for each original lane.
        CompensatedVectorSum lower = default;
        CompensatedVectorSum upper = default;
        do
        {
            Vector.Widen(new Vector<float>(s), out var lo, out var hi);
            lower.Add(lo);
            upper.Add(hi);
            s = s.Slice(Vector<float>.Count);
        }
        while(s.Length >= Vector<float>.Count);

        if(!lower.IsFinite || !upper.IsFinite)
            return 0;

        // Interleave the halves to preserve the order of additions.
        for(int i=0; i < Vector<double>.Count; i++)
        {
            lower.AddLaneTo(i, ref total);
            upper.AddLaneTo(i, ref total);
        }

        return length - s.Length;
    }

    /// <summary>
    /// Calculate the mean of the squared differences between corresponding elements of two spans.
    /// </summary>
    /// <typeparam name="T">Span numeric element type.</typeparam>
    /// <param name="a">Span a.</param>
    /// <param name="b">Span b.</param>
    /// <returns>The mean squared difference, or zero if both spans are empty.</returns>
    /// <remarks>
    /// For binary floating-point types, the result is NaN if either span contains NaN or if
    /// corresponding elements are infinities of the same sign. Otherwise, any infinite
    /// difference gives positive infinity.
    /// The mean can be finite even when <see cref="SumSquaredDelta{T}"/> overflows.
    /// For built-in integers the mean is truncated towards zero after division.
    /// </remarks>
    /// <exception cref="ArgumentException">The spans have different lengths.</exception>
    /// <exception cref="OverflowException">The integer or decimal result is out of range.</exception>
    public static T MeanSquaredDelta<T>(ReadOnlySpan<T> a, ReadOnlySpan<T> b)
        where T : struct, INumber<T>
    {
        if(a.Length != b.Length)
            throw new ArgumentException("Array lengths are not equal.");

        if(a.IsEmpty)
            return T.Zero;

        if(typeof(T) == typeof(float) || (typeof(T) == typeof(NFloat) && NFloat.Size == sizeof(float)))
            return T.CreateChecked(MeanSquaredDeltaSingle(a, b));

        if(typeof(T) == typeof(Half))
        {
            double sum = 0;
            for(int i = 0; i < a.Length; i++)
            {
                double diff = double.CreateChecked(a[i]) - double.CreateChecked(b[i]);
                sum += diff * diff;
            }

            return T.CreateChecked(sum / a.Length);
        }

        if(typeof(T) == typeof(decimal))
        {
            try
            {
                return SumSquaredDelta(a, b) / T.CreateChecked(a.Length);
            }
            catch(OverflowException)
            {
                return ScaledMeanSquaredDelta(a, b, T.CreateChecked(100_000));
            }
        }

        if(typeof(T) == typeof(int) || typeof(T) == typeof(uint)
            || typeof(T) == typeof(short) || typeof(T) == typeof(ushort)
            || typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte) || typeof(T) == typeof(char))
        {
            // The magnitude of a difference is at most uint.MaxValue. Each square
            // fits in a ulong and the sum of up to int.MaxValue squares in a UInt128.
            UInt128 sum = 0;
            for(int i = 0; i < a.Length; i++)
            {
                ulong diff = (ulong)Math.Abs(long.CreateChecked(a[i]) - long.CreateChecked(b[i]));
                sum += diff * diff;
            }

            return T.CreateChecked(sum / (uint)a.Length);
        }

        if(typeof(T) == typeof(long) || typeof(T) == typeof(ulong)
            || typeof(T) == typeof(nint) || typeof(T) == typeof(nuint)
            || typeof(T) == typeof(Int128) || typeof(T) == typeof(UInt128) || typeof(T) == typeof(BigInteger))
        {
            BigInteger sum = BigInteger.Zero;
            for(int i = 0; i < a.Length; i++)
            {
                BigInteger diff = BigInteger.CreateChecked(a[i]) - BigInteger.CreateChecked(b[i]);
                sum += diff * diff;
            }

            return T.CreateChecked(sum / a.Length);
        }

        T total = SumSquaredDelta(a, b);
        if((typeof(T) == typeof(double) || typeof(T) == typeof(NFloat)) && T.IsInfinity(total))
            return ScaledMeanSquaredDelta(a, b, T.CreateChecked(65_536));

        return total / T.CreateChecked(a.Length);
    }

    private static double MeanSquaredDeltaSingle<T>(ReadOnlySpan<T> sourceA, ReadOnlySpan<T> sourceB)
        where T : struct
    {
        // A 32-bit NFloat stores a single float. Use the scalar loop below for it.
        var a = MemoryMarshal.Cast<T, float>(sourceA);
        var b = MemoryMarshal.Cast<T, float>(sourceB);

        // Widen before subtracting. Even the largest single-precision difference
        // can be squared and accumulated in double precision for any span length.
        int count = a.Length;
        double sum = 0;
        if(Vector.IsHardwareAccelerated && typeof(T) == typeof(float) && a.Length >= Vector<float>.Count)
        {
            var sumLo = Vector<double>.Zero;
            var sumHi = Vector<double>.Zero;
            do
            {
                Vector.Widen(new Vector<float>(a), out var aLo, out var aHi);
                Vector.Widen(new Vector<float>(b), out var bLo, out var bHi);
                var diffLo = aLo - bLo;
                var diffHi = aHi - bHi;
                sumLo += diffLo * diffLo;
                sumHi += diffHi * diffHi;
                a = a.Slice(Vector<float>.Count);
                b = b.Slice(Vector<float>.Count);
            }
            while(a.Length >= Vector<float>.Count);

            sum = Vector.Sum(sumLo + sumHi);
        }

        for(int i=0; i < a.Length; i++)
        {
            double diff = (double)a[i] - b[i];
            sum += diff * diff;
        }

        return sum / count;
    }

    private static T ScaledMeanSquaredDelta<T>(ReadOnlySpan<T> a, ReadOnlySpan<T> b, T scale)
        where T : struct, INumber<T>
    {
        // Only retry on overflow, so small squares normally retain their precision.
        // In either radix, scale² exceeds int.MaxValue. The scaled sum therefore
        // fits whenever the unscaled mean does.
        T sum = T.Zero;
        for(int i = 0; i < a.Length; i++)
        {
            T diff = (a[i] - b[i]) / scale;
            sum += diff * diff;
        }

        return (sum / T.CreateChecked(a.Length)) * (scale * scale);
    }

    /// <summary>
    /// Returns the median of a span of sorted integers.
    /// </summary>
    /// <typeparam name="T">Integer element type.</typeparam>
    /// <param name="s">The span, sorted in ascending or descending order.</param>
    /// <returns>The middle value for an odd length, or the mean of the two middle values for an even length.</returns>
    /// <remarks>
    /// Only the middle one or two elements are read. The sort order is not checked.
    /// The exact median is rounded once to the nearest <see cref="double"/>, with ties to even.
    /// Overflow gives infinity of the same sign.
    /// </remarks>
    /// <exception cref="ArgumentException">The span is empty.</exception>
    public static double MedianOfSortedIntegers<T>(ReadOnlySpan<T> s)
        where T : struct, IBinaryInteger<T>
    {
        if(s.Length == 0) throw new ArgumentException("The span must contain at least one element.", nameof(s));

        int mid = s.Length >> 1;
        T right = s[mid];
        if((s.Length & 1) != 0)
            return ScaleIntegerToDouble(right, halve: false);

        T left = s[mid - 1];
        if(left.GetByteCount() <= sizeof(ulong) && right.GetByteCount() <= sizeof(ulong))
        {
            // Add exactly before converting so opposite signs can cancel. The sum
            // needs at most 65 bits. A direct Int128 to double conversion can round
            // twice on .NET 8 for magnitudes above long.MaxValue.
            Int128 sum = Int128.CreateChecked(left) + Int128.CreateChecked(right);

            // sum = high * 2^32 + low, including for negative sums. Both parts
            // fit exactly in double, so only the addition rounds. Halving is exact.
            const double twoTo32 = 1L << 32;
            long high = (long)(sum >> 32);
            uint low = unchecked((uint)sum);
            return ((high * twoTo32) + low) * 0.5;
        }

        BigInteger total = BigInteger.CreateChecked(left) + BigInteger.CreateChecked(right);
        return ScaleIntegerToDouble(total, halve: true);
    }

    // Round a single middle value or half the exact sum of the middle pair.
    private static double ScaleIntegerToDouble<T>(T value, bool halve)
        where T : struct, IBinaryInteger<T>
    {
        // A BigInteger's bit count can exceed int.MaxValue.
        long bits = typeof(T) == typeof(BigInteger)
            ? BigInteger.CreateChecked(value).GetBitLength()
            : value.GetShortestBitLength();

        // Converting via a signed long rounds once, even for a BigInteger
        // whose direct conversion to double would discard low bits.
        if(bits <= 63)
        {
            double result = long.CreateChecked(value);
            return halve ? result * 0.5 : result;
        }

        // Beyond 1025 bits even half the magnitude is too large for a finite double.
        if(bits > 1025)
            return T.IsNegative(value) ? double.NegativeInfinity : double.PositiveInfinity;

        // Keep enough bits for a double's 53-bit significand plus rounding bits.
        // Using a signed long avoids the .NET 8 ulong conversion's double rounding.
        int shift = (int)bits - 63;
        long leading = long.CreateChecked(value >> shift);

        // If the shift discards any 1 bit, value / 2^shift lies strictly between
        // leading and leading + 1. At this magnitude every midpoint between doubles
        // is an even integer. Setting the low bit (the sticky bit) picks the odd
        // endpoint, keeping the value on the correct side of the midpoint for either sign.
        if(T.TrailingZeroCount(value) < T.CreateChecked(shift))
            leading |= 1;

        // Convert once, then undo the shift and apply the requested scale together.
        // For example, a sum of 2^1024 overflows double but its half, 2^1023, fits.
        return Math.ScaleB(leading, halve ? shift - 1 : shift);
    }

    /// <summary>
    /// Returns the median of a span of sorted floating-point values.
    /// </summary>
    /// <typeparam name="T">Floating-point element type.</typeparam>
    /// <param name="s">The span, sorted in ascending or descending order.</param>
    /// <returns>The middle value for an odd length, or the mean of the two middle values for an even length.</returns>
    /// <remarks>
    /// Only the middle one or two elements are read. The sort order is not checked.
    /// NaNs count towards the span length, so the median of <c>[NaN, 1, 3]</c> is 1.
    /// The result is NaN if a middle value is NaN or the middle pair contains opposite infinities.
    /// Otherwise, a middle infinity gives infinity of the same sign.
    /// </remarks>
    /// <exception cref="ArgumentException">The span is empty.</exception>
    public static T MedianOfSorted<T>(ReadOnlySpan<T> s)
        where T : struct, IFloatingPoint<T>
    {
        if(s.Length == 0) throw new ArgumentException("The span must contain at least one element.", nameof(s));

        if(s.Length == 1)
            return s[0];

        if(s.Length % 2 == 0)
        {
            // There are an even number of values. The values are already sorted so we
            // simply take the mean of the two central values.
            int idx = s.Length >> 1;
            T left = s[idx - 1];
            T right = s[idx];
            T half = T.CreateChecked(0.5);

            // Decimal throws on overflow. For large values of the same sign,
            // the difference fits even when the sum does not.
            if(typeof(T) == typeof(decimal) && T.IsNegative(left) == T.IsNegative(right))
            {
                T limit = T.CreateChecked(decimal.MaxValue / 2);
                if(T.Abs(left) >= limit || T.Abs(right) >= limit)
                    return left + ((right - left) * half);
            }

            // Add first to preserve subnormals. Only halve the terms separately
            // if adding two finite values overflowed.
            T sum = left + right;
            return T.IsInfinity(sum) && T.IsFinite(left) && T.IsFinite(right)
                ? (left * half) + (right * half)
                : sum * half;
        }

        // Odd number of values. Return the middle value.
        // Note. bit shift right by one bit results in integer division by two with the fraction part truncated, e.g. 3/2 = 1.
        return s[s.Length >> 1];
    }

    /// <summary>
    /// Multiply each element of a span by a single scalar value.
    /// </summary>
    /// <typeparam name="T">Span numeric element type.</typeparam>
    /// <param name="s">The span with the elements to multiply.</param>
    /// <param name="x">The scalar value to multiply each span element by.</param>
    /// <remarks>
    /// For binary floating-point types, each product follows IEEE 754 arithmetic.
    /// The product is NaN if either operand is NaN or if one is zero and the other is infinite.
    /// </remarks>
    public static void Multiply<T>(Span<T> s, T x)
        where T : struct, INumber<T>
    {
        // Run the vectorised code only if hardware acceleration is available, and there are enough span
        // elements to justify its use.
        if(Vector.IsHardwareAccelerated && Vector<T>.IsSupported && (s.Length >= Vector<T>.Count << 1))
        {
            // Loop over vector sized slices.
            do
            {
                var vec = new Vector<T>(s);
                vec *= x;
                vec.CopyTo(s);
                s = s.Slice(Vector<T>.Count);
            }
            while(s.Length >= Vector<T>.Count);
        }

        // Note. If the above vectorized code executed then this handles remaining elements,
        // otherwise it handles all elements.
        for(int i = 0; i < s.Length; i++)
            s[i] *= x;
    }

    /// <summary>
    /// Calculate the sum of the span elements.
    /// </summary>
    /// <typeparam name="T">Span numeric element type.</typeparam>
    /// <param name="s">The span.</param>
    /// <returns>The sum of the elements, or zero if the span is empty.</returns>
    /// <remarks>
    /// Accumulates in the element type. For binary floating-point types, the sum is NaN if any
    /// element is NaN or if the span contains infinities of both signs. Otherwise, an infinite
    /// element gives infinity of the same sign unless a partial sum overflows to the opposite
    /// infinity, in which case the result is NaN.
    /// The order of additions can vary with the vector width and affect rounding and overflow.
    /// Use <see cref="SumCompensated{T}"/> to reduce rounding error.
    /// </remarks>
    public static T Sum<T>(ReadOnlySpan<T> s)
        where T : struct, INumber<T>
    {
        T sum = T.Zero;

        // Run the vectorised code only if hardware acceleration is available, and there are enough span
        // elements to justify its use.
        if(Vector.IsHardwareAccelerated && Vector<T>.IsSupported && (s.Length >= Vector<T>.Count << 1))
        {
            var sumVec = new Vector<T>(s);
            s = s.Slice(Vector<T>.Count);

            // Loop over vector sized slices.
            do
            {
                var vec = new Vector<T>(s);
                sumVec += vec;
                s = s.Slice(Vector<T>.Count);
            }
            while(s.Length >= Vector<T>.Count);

            // Sum the elements of sumVec.
            sum = Vector.Sum(sumVec);
        }

        // Note. If the above vectorized code executed then this handles remaining elements,
        // otherwise it handles all elements.
        for(int i = 0; i < s.Length; i++)
            sum += s[i];

        return sum;
    }

    /// <summary>
    /// Calculates the sum using compensated summation in double precision.
    /// </summary>
    /// <typeparam name="T">Binary floating-point element type.</typeparam>
    /// <param name="s">The span.</param>
    /// <returns>The sum of the elements, or zero if the span is empty.</returns>
    /// <remarks>
    /// The sum is NaN if any element is NaN or if the span contains infinities of both signs.
    /// Otherwise, an infinite element gives infinity of the same sign.
    /// Compensation can retain small contributions that <see cref="Sum{T}"/> loses to rounding.
    /// The order of additions can vary with the vector width and affect the result.
    /// Scaling after intermediate overflow can round very small doubles to zero.
    /// The final sum can still overflow the element type. To calculate a mean,
    /// use <see cref="MeanCompensated{T}"/> directly.
    /// </remarks>
    public static T SumCompensated<T>(ReadOnlySpan<T> s)
        where T : struct, IBinaryFloatingPointIeee754<T>
    {
        return T.CreateChecked(AccumulateCompensated(s).Value);
    }

    /// <summary>
    /// Calculate the sum of the squares of the span elements.
    /// </summary>
    /// <typeparam name="T">Span numeric element type.</typeparam>
    /// <param name="s">The span.</param>
    /// <returns>The sum of the squares of the elements, or zero if the span is empty.</returns>
    /// <remarks>
    /// For binary floating-point types, any NaN element gives a NaN result.
    /// Otherwise, an infinity of either sign gives positive infinity.
    /// </remarks>
    public static T SumOfSquares<T>(ReadOnlySpan<T> s)
        where T : struct, INumber<T>
    {
        T sum = T.Zero;

        // Run the vectorised code only if hardware acceleration is available, and there are enough span
        // elements to justify its use.
        if(Vector.IsHardwareAccelerated && Vector<T>.IsSupported && (s.Length >= Vector<T>.Count))
        {
            var sumVec = Vector<T>.Zero;

            // Loop over vector sized slices.
            do
            {
                var vec = new Vector<T>(s);
                sumVec += vec * vec;
                s = s.Slice(Vector<T>.Count);
            }
            while(s.Length >= Vector<T>.Count);

            // Sum the elements of sumVec.
            sum = Vector.Sum(sumVec);
        }

        // Note. If the above vectorized code executed then this handles remaining elements,
        // otherwise it handles all elements.
        for(int i = 0; i < s.Length; i++)
            sum += s[i] * s[i];

        return sum;
    }

    /// <summary>
    /// Calculate the sum of the squared differences between corresponding elements of two spans.
    /// </summary>
    /// <typeparam name="T">Span numeric element type.</typeparam>
    /// <param name="a">Span a.</param>
    /// <param name="b">Span b.</param>
    /// <returns>The sum of the squared differences, or zero if both spans are empty.</returns>
    /// <remarks>
    /// For binary floating-point types, the result is NaN if either span contains NaN or if
    /// corresponding elements are infinities of the same sign. Otherwise, any infinite
    /// difference gives positive infinity.
    /// </remarks>
    /// <exception cref="ArgumentException">The spans have different lengths.</exception>
    public static T SumSquaredDelta<T>(ReadOnlySpan<T> a, ReadOnlySpan<T> b)
        where T : struct, INumber<T>
    {
        if(a.Length != b.Length) throw new ArgumentException("Array lengths are not equal.");

        T total = T.Zero;

        // Run the vectorised code only if the hardware acceleration is available, and there are
        // enough span elements to utilise it.
        if(Vector.IsHardwareAccelerated && Vector<T>.IsSupported && (a.Length >= Vector<T>.Count))
        {
            var sumVec = Vector<T>.Zero;

            // Loop over vector sized slices, calc the squared error for each, and accumulate in sumVec.
            do
            {
                var av = new Vector<T>(a);
                var bv = new Vector<T>(b);
                var cv = av - bv;
                sumVec += cv * cv;

                a = a.Slice(Vector<T>.Count);
                b = b.Slice(Vector<T>.Count);
            }
            while(a.Length >= Vector<T>.Count);

            // Sum the elements of sumVec.
            total = Vector.Sum(sumVec);
        }

        // Note. If the above vectorized code executed then this handles remaining elements,
        // otherwise it handles all elements.
        for(int i = 0; i < a.Length; i++)
        {
            T err = a[i] - b[i];
            total += err * err;
        }

        return total;
    }
}
