// This file is part of the Redzen code library; Copyright Colin D. Green.
// See LICENSE.txt for details.
using System.Numerics;
using Redzen.Numerics;

namespace Redzen.Structures;

/// <summary>
/// A fixed-capacity circular buffer of floating-point values with a running sum and mean.
/// Enqueuing into a full buffer overwrites the oldest item.
/// </summary>
/// <remarks>
/// Uses a compensated double sum to limit rounding error. The sum is recomputed when
/// the head wraps or a removal involves a non-finite value or a previously overflowing sum.
/// The correction can itself lose precision. After large values leave the buffer,
/// the running sum can differ from a fresh sum of the remaining values.
/// Both statistics are zero when the buffer is empty.
/// </remarks>
/// <typeparam name="T">The buffer element type.</typeparam>
public sealed class CircularBufferWithStats<T>
    where T : struct, IBinaryFloatingPointIeee754<T>
{
    /// <summary>
    /// Internal array that stores the circular buffer's values.
    /// </summary>
    readonly T[] _buff;

    /// <summary>
    /// The index of the previously enqueued item. -1 if buffer is empty.
    /// </summary>
    int _headIdx;

    /// <summary>
    /// The index of the next item to be dequeued. -1 if buffer is empty.
    /// </summary>
    int _tailIdx;

    /// <summary>
    /// The sum of all current values in the buffer.
    /// </summary>
    CompensatedSum _sum;

    /// <summary>
    /// Constructs a circular buffer with the specified capacity.
    /// </summary>
    /// <param name="capacity">The maximum number of items the buffer can hold.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity"/> is less than one.</exception>
    public CircularBufferWithStats(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _buff = new T[capacity];
        _headIdx = _tailIdx = -1;
    }

    /// <summary>
    /// Gets the number of items in the buffer. Returns the buffer's capacity
    /// if it is full.
    /// </summary>
    public int Length
    {
        get
        {
            if(_headIdx == -1)
                return 0;

            if(_headIdx > _tailIdx)
                return (_headIdx - _tailIdx) + 1;

            if(_tailIdx > _headIdx)
                return (_buff.Length - _tailIdx) + _headIdx + 1;

            return 1;
        }
    }

    /// <summary>
    /// Gets the sum of all values in the buffer.
    /// </summary>
    public T Sum => T.CreateChecked(_sum.Value);

    /// <summary>
    /// Gets the arithmetic mean of all values in the buffer.
    /// </summary>
    public T Mean
    {
        get
        {
            if(_headIdx == -1)
                return T.Zero;

            return T.CreateChecked(_sum.Mean(Length));
        }
    }

    /// <summary>
    /// Clear the buffer and reset the sum and mean to zero.
    /// </summary>
    public void Clear()
    {
        _headIdx = _tailIdx = -1;
        _sum = default;
    }

    /// <summary>
    /// Enqueue a new item.
    /// </summary>
    /// <param name="val">The item to enqueue.</param>
    /// <remarks>
    /// Enqueuing a new item overwrites the oldest item in the buffer if the buffer is at maximum capacity.
    /// </remarks>
    public void Enqueue(T val)
    {
        if(_headIdx == -1)
        {   // buffer is currently empty.
            _headIdx = _tailIdx = 0;
            _buff[0] = val;
            _sum.Add(double.CreateChecked(val));
            return;
        }

        // Determine the index to write to.
        if(++_headIdx == _buff.Length)
        {   // Wrap around.
            _headIdx = 0;
        }

        // Recompute the sum each time the head wraps to limit rounding error.
        bool recalculate = _headIdx == 0;
        if(_headIdx == _tailIdx)
        {   // The buffer is full. The new item will overwrite the oldest item.
            T removed = _buff[_tailIdx];
            recalculate |= _sum.IsScaled || !T.IsFinite(removed);
            if(!recalculate)
                _sum.Add(-double.CreateChecked(removed));

            if(++_tailIdx == _buff.Length)
            {   // Wrap around.
                _tailIdx = 0;
            }
        }

        _buff[_headIdx] = val;

        if(recalculate)
            RecalculateSum();
        else
            _sum.Add(double.CreateChecked(val));
    }

    /// <summary>
    /// Removes the oldest item from the back end of the buffer, and returns it.
    /// </summary>
    /// <returns>The dequeued item.</returns>
    /// <exception cref="InvalidOperationException">If the buffer is empty.</exception>
    public T Dequeue()
    {
        if(_tailIdx == -1)
        {   // buffer is currently empty.
            throw new InvalidOperationException("buffer is empty.");
        }

        T item = _buff[_tailIdx];

        if(_tailIdx == _headIdx)
        {   // The buffer is now empty.
            Clear();
            return item;
        }

        if(++_tailIdx == _buff.Length)
        {   // Wrap around.
            _tailIdx = 0;
        }

        RemoveFromSum(item);
        return item;
    }

    /// <summary>
    /// Pops the most recently added item from the front end of the buffer, and returns it.
    /// </summary>
    /// <returns>The popped item.</returns>
    /// <exception cref="InvalidOperationException">If the buffer is empty.</exception>
    public T Pop()
    {
        if(_tailIdx == -1)
        {   // buffer is currently empty.
            throw new InvalidOperationException("buffer is empty.");
        }

        T item = _buff[_headIdx];

        if(_tailIdx == _headIdx)
        {   // The buffer is now empty.
            Clear();
            return item;
        }

        if(--_headIdx == -1)
        {   // Wrap around.
            _headIdx = _buff.Length - 1;
        }

        RemoveFromSum(item);
        return item;
    }

    private void RemoveFromSum(T removed)
    {
        if(_headIdx == _tailIdx || _sum.IsScaled || !T.IsFinite(removed))
            RecalculateSum();
        else
            _sum.Add(-double.CreateChecked(removed));
    }

    private void RecalculateSum()
    {
        _sum = default;
        int idx = _tailIdx;
        while(true)
        {
            _sum.Add(double.CreateChecked(_buff[idx]));
            if(idx == _headIdx)
                return;

            if(++idx == _buff.Length)
                idx = 0;
        }
    }
}
