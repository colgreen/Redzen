// This file is part of the Redzen code library; Copyright Colin D. Green.
// See LICENSE.txt for details.
using System.Buffers;
using Redzen.Buffers;

namespace Redzen.Numerics;

/// <summary>
/// Histogram data. Frequency counts arranged into bins.
/// </summary>
public sealed class HistogramData : IDisposable
{
    private HistogramBin[]? _binArr;

    /// <summary>
    /// Gets the number of bins in the histogram.
    /// </summary>
    public int BinCount { get; }

    /// <summary>
    /// The minimum value in the data series the distribution represents.
    /// </summary>
    public double Min { get; }

    /// <summary>
    /// The maximum value in the data series the distribution represents.
    /// </summary>
    public double Max { get; }

    /// <summary>
    /// Gets the nominal bin width. A constant series has width zero.
    /// </summary>
    /// <remarks>
    /// Rounded bin boundaries can coincide. If a single bin spans a range for which
    /// <c>Max - Min</c> overflows, its width is <see cref="double.PositiveInfinity"/>.
    /// Use <see cref="Min"/> and <see cref="Max"/> for the finite bounds.
    /// </remarks>
    public double Increment { get; }

    private HistogramData(
        HistogramBin[] binArr,
        int binCount,
        double min, double max,
        double increment)
    {
        _binArr = binArr ?? throw new ArgumentNullException(nameof(binArr));

        if(binCount > binArr.Length)
        {
            throw new ArgumentOutOfRangeException(
                nameof(binCount),
                $"Value must be less than or equal to the length of the {nameof(binArr)} array.");
        }

        BinCount = binCount;
        Min = min;
        Max = max;
        Increment = increment;
    }

    /// <summary>
    /// Get a span that contains the histogram bin data.
    /// Each element of the span represents a single bin. The span is valid only until disposal.
    /// </summary>
    /// <returns>
    /// A <see cref="Span{T}"/> that contains the histogram bin data.
    /// </returns>
    public Span<HistogramBin> GetBinSpan()
    {
        var binArr = _binArr;
        ObjectDisposedException.ThrowIf(binArr is null, this);
        return binArr.AsSpan(0, BinCount);
    }

    /// <summary>
    /// Lookup the index of the histogram bin that the given value falls within.
    /// </summary>
    /// <param name="x">The value to obtain a bin index for.</param>
    /// <returns>The index of the bin containing x. The last bin includes the maximum.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The value is NaN or outside the histogram range.</exception>
    /// <exception cref="ObjectDisposedException">The histogram has been disposed.</exception>
    public int LookupBinIndex(double x)
    {
        if(!(x >= Min && x <= Max))
            throw new ArgumentOutOfRangeException(nameof(x), "Value is outside the range represented by the distribution data.");

        return FindBin(x, Min, Max, Increment, GetBinSpan());
    }

    private static int FindBin(
        double x, double min, double max, double increment,
        ReadOnlySpan<HistogramBin> bins)
    {
        // Only the last bin includes its upper bound. This also handles a constant series.
        if(x == max)
            return bins.Length - 1;

        // Check the estimate against the bin bounds. Rounding can put it on the wrong
        // side of a boundary (e.g. 0.6 / 0.1 is just below 6), and x - min can overflow.
        int idx = (int)((x - min) / increment);
        if((uint)idx < (uint)bins.Length && x >= bins[idx].LowerBound && x < bins[idx].UpperBound)
            return idx;

        return FindBinByUpperBound(x, bins);
    }

    private static int FindBinByUpperBound(double x, ReadOnlySpan<HistogramBin> bins)
    {
        // Find the first upper bound strictly above x, even if some bounds coincide.
        int lo = 0, hi = bins.Length - 1;
        while(lo < hi)
        {
            int mid = lo + ((hi - lo) >> 1);
            if(x < bins[mid].UpperBound)
                hi = mid;
            else
                lo = mid + 1;
        }
        return lo;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        var binArr = Interlocked.Exchange(ref _binArr, null);
        if(binArr is not null)
            ArrayPool<HistogramBin>.Shared.Return(binArr);
    }

    /// <summary>
    /// Builds a histogram using the Rice rule to choose the bin count.
    /// Take the cube root of the sample count, multiply the result by 2, then round down.
    /// </summary>
    /// <param name="vals">A non-empty span of finite values.</param>
    /// <returns>A new instance of <see cref="HistogramData"/>.</returns>
    /// <remarks>
    /// For example, the cube root of 100 is about 4.64. Doubling gives about 9.28, so 100 samples
    /// yield 9 bins. If all samples are equal, the histogram always uses a single bin.
    /// </remarks>
    public static HistogramData BuildHistogramData(
        Span<double> vals)
    {
        // Since 2 cubed is 8, 2 * cbrt(n) = cbrt(8 * n).
        // Use long so that 8 * n cannot overflow for a large span.
        long target = 8L * vals.Length;
        int binCount = (int)Math.Cbrt(target);

        // We want the largest integer whose cube is at most 8 * n. If the cube root
        // rounded just below an integer, the cast lost a bin. Check the next integer
        // exactly. For 64 samples, a count of 7 becomes 8 because 8 * 8 * 8 = 512.
        long next = binCount + 1;
        if(next * next * next <= target)
            binCount++;

        return HistogramData.BuildHistogramData(vals, binCount);
    }

    /// <summary>
    /// Builds a histogram with the specified number of bins.
    /// </summary>
    /// <param name="vals">A non-empty span of finite values.</param>
    /// <param name="binCount">A positive bin count. A constant series uses a single bin.</param>
    /// <returns>A new instance of <see cref="HistogramData"/>.</returns>
    /// <remarks>
    /// Finite samples can span a range that overflows when subtracting the minimum from the maximum.
    /// For example, with samples <c>[-1e308, 1e308]</c>, two bins each have width <c>1e308</c>.
    /// With one bin, <see cref="Increment"/> is <see cref="double.PositiveInfinity"/>.
    /// The bin bounds, frequencies and <see cref="LookupBinIndex"/> remain valid in both cases.
    /// </remarks>
    /// <exception cref="ArgumentException">The data is empty or contains non-finite values.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The bin count is non-positive or the bin width underflows.</exception>
    public static HistogramData BuildHistogramData(
        Span<double> vals,
        int binCount)
    {
        if(vals.IsEmpty)
            throw new ArgumentException("At least one value is required.", nameof(vals));

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(binCount);
        MathSpan.MinMax(vals, out double min, out double max);
        if(!double.IsFinite(min) || !double.IsFinite(max))
            throw new ArgumentException("Histogram values must be finite.", nameof(vals));

        // Note. each bin's range has interval [low,high), i.e. samples exactly equal to 'high' will fall
        // into the next highest bin. Except for the last bin which has interval [low, high].
        double range = max - min;

        // Equal samples all belong in one bin, regardless of the requested bin count.
        HistogramBin[] binArr;
        if(range == 0.0)
        {
            binArr = ArrayPool<HistogramBin>.Shared.Rent(1);
            binArr[0] = new HistogramBin(min, max, vals.Length);

            return new HistogramData(
                binArr, 1,
                min, max,
                0.0);
        }

        // If the range overflowed, divide the endpoints first to recover a finite width for two or more bins.
        double incr = double.IsFinite(range) ? range / binCount : (max / binCount) - (min / binCount);
        if(incr == 0)
            throw new ArgumentOutOfRangeException(nameof(binCount), "The bin width is too small to represent.");

        // Rent temporary storage for the bin frequencies.
        // Rented arrays may contain data from a previous use, so clear the counters.
        using var frequencies = new RentedArray<int>(binCount);
        var frequencySpan = frequencies.AsSpan();
        frequencySpan.Clear();

        binArr = ArrayPool<HistogramBin>.Shared.Rent(binCount);
        try
        {
            // The rented array may be larger than requested. Restrict the span
            // to the actual number of bins.
            var bins = binArr.AsSpan(0, binCount);

            // Calculate each internal boundary from its position, avoiding accumulated rounding error.
            // If the range overflowed, interpolate directly between the finite endpoints.
            double lower = min;
            for(int i=1; i < binCount; i++)
            {
                double t = (double)i / binCount;
                double upper = double.IsFinite(range)
                    ? min + (range * t)
                    : (min * (1.0 - t)) + (max * t);
                bins[i - 1] = new HistogramBin(lower, upper, 0);
                lower = upper;
            }
            bins[^1] = new HistogramBin(lower, max, 0);

            // Count the samples using the same bin boundaries as LookupBinIndex().
            foreach(double x in vals)
                frequencySpan[FindBin(x, min, max, incr, bins)]++;

            // HistogramBin is immutable. Recreate each bin with its final frequency.
            for(int i=0; i < binCount; i++)
                bins[i] = new HistogramBin(bins[i].LowerBound, bins[i].UpperBound, frequencySpan[i]);

            return new HistogramData(binArr, binCount, min, max, incr);
        }
        catch
        {
            // Construction failed, so ownership of the rented array was never
            // transferred to a HistogramData instance.
            ArrayPool<HistogramBin>.Shared.Return(binArr);
            throw;
        }
    }
}
