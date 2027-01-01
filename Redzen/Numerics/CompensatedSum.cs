// This file is part of the Redzen code library; Copyright Colin D. Green.
// See LICENSE.txt for details.
namespace Redzen.Numerics;

/// <summary>
/// Accumulates doubles using Neumaier compensated summation.
/// </summary>
/// <remarks>
/// The correction collects the rounding errors of individual additions. For example,
/// adding 3 to 1e16 rounds up by 1. The correction of -1 recovers 3 when 1e16 is
/// subtracted later. The correction is itself a double and can also lose precision.
/// </remarks>
internal struct CompensatedSum
{
    // 2^31 exceeds the maximum span length or buffer capacity. Dividing each term
    // by this power of two leaves room to add even int.MaxValue copies of double.MaxValue.
    const double Scale = 1L << 31;

    // The rounded running sum and its accumulated correction use the same scale.
    double _sum;
    double _correction;

    /// <summary>
    /// True if the running sum and correction have been scaled down to avoid overflow.
    /// </summary>
    public bool IsScaled { readonly get; private set; }

    /// <summary>
    /// Gets the corrected sum in the original units. The result can overflow.
    /// </summary>
    public readonly double Value => IsScaled ? (_sum + _correction) * Scale : _sum + _correction;

    /// <summary>
    /// Calculates the mean before restoring the scale, so a finite mean is possible
    /// even when <see cref="Value"/> overflows.
    /// </summary>
    /// <param name="count">The positive number of values represented by the sum.</param>
    /// <returns>The arithmetic mean in the original units.</returns>
    public readonly double Mean(int count)
    {
        double scale = IsScaled ? Scale : 1d;

        // A single division suffices when there is no correction. This includes
        // NaN and infinity because Add clears the correction in those cases.
        if(_correction == 0)
            return (_sum / count) * scale;

        double sum = _sum;
        double correction = _correction;
        double total = sum + correction;
        if(!double.IsFinite(total))
        {
            // Both parts are finite, so halving them makes their sum representable.
            // Dividing each part by count separately would round both quotients.
            sum *= 0.5;
            correction *= 0.5;
            total = sum + correction;
            scale *= 2;
        }

        double mean = total / count;

        // Only the part of the correction lost when forming total is still missing.
        // If that addition was exact, the division above already rounded the mean.
        double residual = AdditionError(sum, correction, total);
        if(residual != 0)
        {
            // Recover total - mean * count without rounding the product first.
            double remainder = Math.FusedMultiplyAdd(-mean, count, total);
            mean += (remainder + residual) / count;
        }

        return mean * scale;
    }

    /// <summary>
    /// Updates the running sum and its correction.
    /// </summary>
    /// <param name="value">The value to add, in the original units.</param>
    public void Add(double value)
    {
        if(IsScaled)
            value /= Scale;

        double next = _sum + value;
        if(!double.IsFinite(next))
        {
            if(!double.IsFinite(value) || !double.IsFinite(_sum))
            {
                // Preserve the IEEE result. Trying to recover a rounding error
                // from infinity minus infinity would introduce a spurious NaN.
                _sum = next;
                _correction = 0;
                return;
            }

            // Retry the overflowing addition in scaled units. Delay scaling until
            // needed because very small terms can underflow when divided by Scale.
            IsScaled = true;
            _sum /= Scale;
            _correction /= Scale;
            value /= Scale;
            next = _sum + value;
        }

        _correction += AdditionError(_sum, value, next);
        _sum = next;
    }

    private static double AdditionError(double a, double b, double roundedSum)
    {
        // FastTwoSum. Subtract the rounded sum from the operand of greater
        // magnitude first. This order recovers the error of the finite addition
        // exactly, even when the smaller operand was rounded away completely.
        return Math.Abs(a) >= Math.Abs(b) ? (a - roundedSum) + b : (b - roundedSum) + a;
    }
}
