// This file is part of the Redzen code library; Copyright Colin D. Green.
// See LICENSE.txt for details.
namespace Redzen.Structures;

#pragma warning disable CA2201 // Do not raise reserved exception types

/// <summary>
/// A generic circular buffer of items of type T.
///
/// A circular buffer must be assigned a capacity at construction time.
/// Items can be enqueued indefinitely, but when the buffer's capacity is reached the oldest values
/// in it are overwritten, thus the buffer is best thought of as a circular array or buffer.
/// </summary>
/// <typeparam name="T">The buffer element type.</typeparam>
public class CircularBuffer<T>
{
    /// <summary>
    /// Internal array that stores the circular buffer's values.
    /// </summary>
    protected readonly T[] _buff;

    /// <summary>
    /// The index of the previously enqueued item. -1 if buffer is empty.
    /// </summary>
    protected int _headIdx;

    /// <summary>
    /// The index of the next item to be dequeued. -1 if buffer is empty.
    /// </summary>
    protected int _tailIdx;

    /// <summary>
    /// Constructs a circular buffer with the specified capacity.
    /// </summary>
    /// <param name="capacity">The maximum number of items the buffer can hold.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity"/> is less than one.</exception>
    public CircularBuffer(int capacity)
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
    /// Gets an item at the specified index.
    /// </summary>
    /// <param name="idx">Buffer index, relative to the first (oldest) item in the buffer.</param>
    /// <exception cref="InvalidOperationException">The buffer is empty.</exception>
    /// <exception cref="IndexOutOfRangeException">The index is outside the live elements.</exception>
    public T this[int idx]
    {
        get
        {
            if(idx < 0)
                throw new IndexOutOfRangeException();

            if(_tailIdx == -1)
            {   // buffer is currently empty.
                throw new InvalidOperationException("buffer is empty.");
            }

            if(idx >= Length)
                throw new IndexOutOfRangeException();

            // Buffer index zero refers to the oldest item, at array index _tailIdx.
            // Check for wraparound first because _tailIdx + idx can overflow an int.
            int slotsBeforeWrap = _buff.Length - _tailIdx;
            if(idx < slotsBeforeWrap)
                return _buff[_tailIdx + idx];

            // The remaining items start at array index zero.
            return _buff[idx - slotsBeforeWrap];
        }
    }

    /// <summary>
    /// Clear the buffer.
    /// </summary>
    public virtual void Clear()
    {
        _headIdx = _tailIdx = -1;
    }

    /// <summary>
    /// Enqueue a new item.
    /// </summary>
    /// <param name="item">The item to enqueue.</param>
    /// <remarks>
    /// Enqueuing a new item overwrites the oldest item in the buffer if the buffer is at maximum capacity.
    /// </remarks>
    public virtual void Enqueue(in T item)
    {
        if(_headIdx == -1)
        {   // buffer is currently empty.
            _headIdx = _tailIdx = 0;
            _buff[0] = item;
            return;
        }

        // Determine the index to write to.
        if(++_headIdx == _buff.Length)
        {   // Wrap around.
            _headIdx = 0;
        }

        if(_headIdx == _tailIdx)
        {   // Buffer overflow. Increment tailIdx.
            if(++_tailIdx == _buff.Length)
            {   // Wrap around.
                _tailIdx=0;
            }
        }

        _buff[_headIdx] = item;
        return;
    }

    /// <summary>
    /// Removes the oldest item from the back end of the buffer, and returns it.
    /// </summary>
    /// <returns>The dequeued item.</returns>
    /// <exception cref="InvalidOperationException">If the buffer is empty.</exception>
    public virtual T Dequeue()
    {
        if(_tailIdx == -1)
        {   // buffer is currently empty.
            throw new InvalidOperationException("buffer is empty.");
        }

        T item = _buff[_tailIdx];

        if(_tailIdx == _headIdx)
        {   // The buffer is now empty.
            _headIdx = _tailIdx = -1;
            return item;
        }

        if(++_tailIdx == _buff.Length)
        {   // Wrap around.
            _tailIdx = 0;
        }

        return item;
    }

    /// <summary>
    /// Pops the most recently added item from the front end of the buffer, and returns it.
    /// </summary>
    /// <returns>The popped item.</returns>
    /// <exception cref="InvalidOperationException">If the buffer is empty.</exception>
    public virtual T Pop()
    {
        if(_tailIdx == -1)
        {   // buffer is currently empty.
            throw new InvalidOperationException("buffer is empty.");
        }

        T item = _buff[_headIdx];

        if(_tailIdx == _headIdx)
        {   // The buffer is now empty.
            _headIdx = _tailIdx = -1;
            return item;
        }

        if(--_headIdx == -1)
        {   // Wrap around.
            _headIdx=_buff.Length-1;
        }

        return item;
    }
}
