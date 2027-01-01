// This file is part of the Redzen code library; Copyright Colin D. Green.
// See LICENSE.txt for details.
using System.Diagnostics.CodeAnalysis;

namespace Redzen.Structures;

/// <summary>
/// A fixed-capacity circular buffer of key-value pairs with lookup by key.
/// Enqueuing into a full buffer overwrites the oldest item.
/// </summary>
/// <remarks>
/// The key lookup contains only the items currently in the buffer.
/// The positional indexer inherited from <see cref="CircularBuffer{T}"/> counts from the oldest item.
/// </remarks>
/// <typeparam name="K">Key type.</typeparam>
/// <typeparam name="V">Value type.</typeparam>
public sealed class KeyedCircularBuffer<K,V> : CircularBuffer<ValueTuple<K,V>>
    where K : notnull
{
    readonly Dictionary<K,V> _dictionary;

    /// <summary>
    /// Constructs a circular buffer with the specified capacity.
    /// </summary>
    /// <param name="capacity">The maximum number of items the buffer can hold.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity"/> is less than one.</exception>
    public KeyedCircularBuffer(int capacity)
        : base(capacity)
    {
        _dictionary = new Dictionary<K,V>(capacity);
    }

    /// <summary>
    /// Clear the buffer and its key lookup.
    /// </summary>
    public override void Clear()
    {
        base.Clear();
        _dictionary.Clear();
    }

    /// <summary>
    /// Enqueue a new item.
    /// </summary>
    /// <param name="key">The key of the new item to enqueue.</param>
    /// <param name="value">The value of the new item to enqueue.</param>
    /// <remarks>
    /// Enqueuing a new item overwrites the oldest item in the buffer if the buffer is at maximum capacity.
    /// The new item can reuse the key of the item it overwrites.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="key"/> is null.</exception>
    /// <exception cref="ArgumentException">The key is already present and is not being evicted.</exception>
    public void Enqueue(in K key, in V value)
    {
        Enqueue((key, value));
    }

    /// <summary>
    /// Enqueue a new item.
    /// </summary>
    /// <param name="item">The key-value pair to enqueue.</param>
    /// <remarks>
    /// Enqueuing a new item overwrites the oldest item in the buffer if the buffer is at maximum capacity.
    /// The new item can reuse the key of the item it overwrites.
    /// </remarks>
    /// <exception cref="ArgumentNullException">The key in <paramref name="item"/> is null.</exception>
    /// <exception cref="ArgumentException">The key is already present and is not being evicted.</exception>
    public override void Enqueue(in (K, V) item)
    {
        K key = item.Item1;
        if(Length == _buff.Length)
        {
            // The base buffer will overwrite the oldest item at _tailIdx.
            // Reject a duplicate of any other key before removing the oldest key.
            K oldestKey = _buff[_tailIdx].Item1;
            if(_dictionary.ContainsKey(key) && !_dictionary.Comparer.Equals(oldestKey, key))
                throw new ArgumentException("The key is already present in the buffer.", nameof(item));

            _dictionary.Remove(oldestKey);
        }

        // When there is space, Add checks for duplicates before the buffer changes.
        _dictionary.Add(key, item.Item2);
        base.Enqueue(item);
    }

    /// <summary>
    /// Removes the oldest item from the back end of the buffer, and returns it.
    /// </summary>
    /// <returns>The dequeued item.</returns>
    /// <exception cref="InvalidOperationException">If the buffer is empty.</exception>
    public override (K, V) Dequeue()
    {
        var item = base.Dequeue();
        _dictionary.Remove(item.Item1);
        return item;
    }

    /// <summary>
    /// Pops the most recently added item from the front end of the buffer, and returns it.
    /// </summary>
    /// <returns>The popped item.</returns>
    /// <exception cref="InvalidOperationException">If the buffer is empty.</exception>
    public override (K, V) Pop()
    {
        var item = base.Pop();
        _dictionary.Remove(item.Item1);
        return item;
    }

    /// <summary>
    /// Gets the value associated with the specified key.
    /// </summary>
    /// <param name="key">Item key.</param>
    /// <remarks>
    /// For <c>int</c> keys, <c>buffer[0]</c> looks up key zero. To access the oldest item by position,
    /// use the indexer through a <c>CircularBuffer&lt;(K, V)&gt;</c> reference.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="key"/> is null.</exception>
    /// <exception cref="KeyNotFoundException">The buffer does not contain the specified key.</exception>
    public V this[K key] => _dictionary[key];

    /// <summary>
    /// Determines whether the buffer contains an item with the specified key.
    /// </summary>
    /// <param name="key">Item key.</param>
    /// <returns>True if the buffer contains an item with the specified key, otherwise false.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="key"/> is null.</exception>
    public bool ContainsKey(in K key)
    {
        return _dictionary.ContainsKey(key);
    }

    /// <summary>
    /// Gets the value associated with the specified key.
    /// </summary>
    /// <param name="key">Item key.</param>
    /// <param name="value">The associated value, or the default value of <typeparamref name="V"/> if the key is absent.</param>
    /// <returns>True if the buffer contains an item with the specified key, otherwise false.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="key"/> is null.</exception>
    public bool TryGetValue(
        in K key,
        [MaybeNullWhen(false)] out V value)
    {
        return _dictionary.TryGetValue(key, out value);
    }
}
