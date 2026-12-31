// This file is part of the Redzen code library; Copyright Colin D. Green.
// See LICENSE.txt for details.using System.Numerics;
using System.Numerics;

namespace Redzen.Sorting;

/// <summary>
/// For sorting a span of key values, and accompanying value spans, using Introsort
/// (see https://en.wikipedia.org/wiki/Introsort).
/// </summary>
/// <remarks>
/// This helper exists because Array.Sort() has an overload that takes a single additional value array only,
/// whereas this helper will sort two additional arrays.
///
/// Keys must be non-null and floating-point keys must not be NaN. The sort assumes these
/// preconditions without scanning for violations. Accompanying values may be null or NaN.
/// To put null or NaN keys first, move those records to the front together with both values,
/// then sort the remaining slices.
/// </remarks>
public static class IntroSort
{
    /// <summary>
    /// Sort the elements of <paramref name="keys"/>, keeping the corresponding elements of two value arrays
    /// aligned with the key elements.
    /// </summary>
    /// <typeparam name="K">Key item type.</typeparam>
    /// <typeparam name="V">Value item type.</typeparam>
    /// <typeparam name="W">Value item type, for the second values array.</typeparam>
    /// <param name="keys">The keys to sort. Keys must be non-null and must not be NaN.</param>
    /// <param name="values">The secondary values span.</param>
    /// <param name="values2">The tertiary values span.</param>
    /// <exception cref="ArgumentException">The input spans differ in length or overlap.</exception>
    public static void Sort<K,V,W>(
        Span<K> keys,
        Span<V> values,
        Span<W> values2)
        where K : IComparable<K>
    {
        SortValidation.ValidateInputs(keys, values, values2);
        if(keys.Length > 1)
        {
            IntroSort<K,V,W>.IntroSortInner(
                keys, values, values2,
                2 * (BitOperations.Log2((uint)keys.Length) + 1));
        }
    }
}
