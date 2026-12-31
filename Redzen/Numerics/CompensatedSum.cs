// This file is part of the Redzen code library; Copyright Colin D. Green.
// See LICENSE.txt for details.
namespace Redzen.Numerics;

/// <summary>
/// Accumulates floating-point values with Neumaier compensation. The correction retains
/// small terms that would otherwise be lost when adding and later subtracting a large term.
/// </summary>
internal struct CompensatedSum
{
    // Scaling by a power of two leaves space to add up to int.MaxValue finite doubles.
    const double Scale = 1L << 31;

    double _sum;
    double _correction;

    public bool IsScaled { readonly get; private set; }

    public readonly double Value => IsScaled ? (_sum + _correction) * Scale : _sum + _correction;

    public readonly double Mean(int count)
    {
        double total = _sum + _correction;
        double mean = total / count;
        if(_correction != 0 && double.IsFinite(_sum))
        {
            if(double.IsFinite(total))
            {
                // Only the part still missing from total can affect the division.
                // Using the original correction here can round an exact sum twice.
                double residual = AdditionError(_sum, _correction, total);
                if(residual != 0)
                    mean += (Math.FusedMultiplyAdd(-mean, count, total) + residual) / count;
            }
            else
            {
                mean = (_sum / count) + (_correction / count);
            }
        }

        return IsScaled ? mean * Scale : mean;
    }

    public void Add(double value)
    {
        if(IsScaled)
            value /= Scale;

        double next = _sum + value;
        if(!double.IsFinite(next))
        {
            if(!double.IsFinite(value) || !double.IsFinite(_sum))
            {
                _sum = next;
                _correction = 0;
                return;
            }

            // The sum overflowed despite finite inputs. Scale before adding so that
            // the mean and later cancellation can still produce finite results.
            IsScaled = true;
            _sum /= Scale;
            _correction /= Scale;
            value /= Scale;
            next = _sum + value;
        }

        _correction += AdditionError(_sum, value, next);
        _sum = next;
    }

    private static double AdditionError(double a, double b, double sum)
    {
        return Math.Abs(a) >= Math.Abs(b) ? (a - sum) + b : (b - sum) + a;
    }
}
