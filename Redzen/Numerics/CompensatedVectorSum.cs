// This file is part of the Redzen code library; Copyright Colin D. Green.
// See LICENSE.txt for details.
using System.Numerics;

namespace Redzen.Numerics;

/// <summary>
/// Performs Neumaier compensated summation independently in each double lane.
/// </summary>
internal struct CompensatedVectorSum
{
    Vector<double> _sum;
    Vector<double> _correction;

    /// <summary>
    /// Gets a value indicating whether every lane has a finite running sum.
    /// </summary>
    public readonly bool IsFinite
        => Vector.LessThanAll(Vector.Abs(_sum), new Vector<double>(double.PositiveInfinity));

    /// <summary>
    /// Adds one value to each lane.
    /// </summary>
    /// <param name="values">The values to add.</param>
    public void Add(Vector<double> values)
    {
        var next = _sum + values;
        _correction += Vector.ConditionalSelect(
            Vector.GreaterThanOrEqual(Vector.Abs(_sum), Vector.Abs(values)),
            (_sum - next) + values,
            (values - next) + _sum);
        _sum = next;
    }

    /// <summary>
    /// Adds a lane's sum and correction separately so cancellation between lanes
    /// can recover small contributions.
    /// </summary>
    /// <param name="lane">The lane index.</param>
    /// <param name="total">The scalar accumulator.</param>
    public readonly void AddLaneTo(int lane, ref CompensatedSum total)
    {
        total.Add(_sum[lane]);
        total.Add(_correction[lane]);
    }
}
