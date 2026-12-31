// This file is part of the Redzen code library; Copyright Colin D. Green.
// See LICENSE.txt for details.
namespace Redzen.Structures;

/// <summary>
/// Conveniently encapsulates a single Int32, which is incremented to produce a sequence of integers.
/// </summary>
public sealed class Int32Sequence
{
    int _next;

    /// <summary>
    /// Construct, setting the initial sequence value to zero.
    /// </summary>
    public Int32Sequence()
    {
        _next = 0;
    }

    /// <summary>
    /// Construct, setting the initial sequence value to the given value.
    /// </summary>
    /// <param name="next">The initial sequence value.</param>
    public Int32Sequence(int next)
    {
        _next = next;
    }

    /// <summary>
    /// Gets the next ID without incrementing. A value of <see cref="int.MaxValue"/> indicates exhaustion.
    /// </summary>
    public int Peek => _next;

    /// <summary>
    /// Gets the next integer.
    /// </summary>
    /// <returns>The next integer in the sequence.</returns>
    /// <exception cref="InvalidOperationException">
    /// The next value is <see cref="int.MaxValue"/>. This value is never issued.
    /// The sequence remains exhausted until explicitly reset to a lower value.
    /// </exception>
    public int Next()
    {
        if(_next == int.MaxValue)
            throw new InvalidOperationException("Last ID has been reached.");

        return _next++;
    }

    /// <summary>
    /// Resets the next value to zero.
    /// </summary>
    public void Reset()
    {
        _next = 0;
    }

    /// <summary>
    /// Sets the next value to a given value.
    /// </summary>
    /// <param name="next">The next value in the sequence.</param>
    public void Reset(int next)
    {
        _next = next;
    }
}
