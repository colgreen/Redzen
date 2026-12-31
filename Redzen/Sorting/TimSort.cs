// This file is part of the Redzen code library; Copyright Colin D. Green.
// See LICENSE.txt for details.
namespace Redzen.Sorting;

/// <summary>
/// Stably sorts keys and any accompanying values in ascending key order.
/// </summary>
/// <remarks>
/// Keys must be non-null and floating-point keys must not be NaN. The sort assumes these
/// preconditions without scanning for violations. Accompanying values may be null or NaN.
///
/// Small sorts can complete without workspace. When a sort uses workspace, the reference
/// parameters return the arrays after any growth during merging, ready for reuse.
/// Use separate variables for each array. All spans and work arrays must be disjoint.
/// </remarks>
public static class TimSort
{
    /// <summary>
    /// Sort the items of the given span.
    /// </summary>
    /// <typeparam name="T">The span element type.</typeparam>
    /// <param name="span">The keys to sort. Keys must be non-null and must not be NaN.</param>
    public static void Sort<T>(Span<T> span)
        where T : IComparable<T>
    {
        T[]? work = null;
        TimSort<T>.Sort(span, ref work);
    }

    /// <summary>
    /// Sort the items of the given span, using the optional working array when provided.
    /// </summary>
    /// <typeparam name="T">The span element type.</typeparam>
    /// <param name="span">The keys to sort. Keys must be non-null and must not be NaN.</param>
    /// <param name="work">An optional working array.</param>
    /// <remarks>
    /// Pass null or a reusable array. If a larger array is needed, it is returned in <paramref name="work"/>.
    /// </remarks>
    /// <exception cref="ArgumentException">The input span overlaps the work array or its reference parameter.</exception>
    /// <exception cref="ArrayTypeMismatchException">The work array cannot store every value of its element type.</exception>
    public static void Sort<T>(Span<T> span, ref T[]? work)
        where T : IComparable<T>
    {
        SortValidation.ValidateWorkspace(span, ref work);

        TimSort<T>.Sort(span, ref work);
    }

    /// <summary>
    /// Sort a pair of spans, based on the sort order of elements in <paramref name="keys"/>.
    /// </summary>
    /// <typeparam name="K">The key span element type.</typeparam>
    /// <typeparam name="V">The secondary values span element type.</typeparam>
    /// <param name="keys">The keys to sort. Keys must be non-null and must not be NaN.</param>
    /// <param name="vals">The secondary values span.</param>
    /// <remarks>
    /// The elements of <paramref name="keys"/> are sorted normally.
    /// The elements of <paramref name="vals"/> are re-ordered in parallel with the keys, such that each key-value
    /// pair is maintained.
    /// </remarks>
    /// <exception cref="ArgumentException">The input spans differ in length or overlap.</exception>
    public static void Sort<K,V>(Span<K> keys, Span<V> vals)
        where K : IComparable<K>
    {
        K[]? work = null;
        V[]? workv = null;
        SortValidation.ValidateInputs(keys, vals);
        TimSort<K, V>.Sort(keys, vals, ref work, ref workv);
    }

    /// <summary>
    /// Sort a pair of spans, based on the sort order of elements in <paramref name="keys"/>.
    /// </summary>
    /// <typeparam name="K">The key span element type.</typeparam>
    /// <typeparam name="V">The secondary values span element type.</typeparam>
    /// <param name="keys">The keys to sort. Keys must be non-null and must not be NaN.</param>
    /// <param name="vals">The secondary values span.</param>
    /// <param name="work">An optional working array.</param>
    /// <param name="workv">An optional working array, for the secondary values.</param>
    /// <remarks>
    /// Pass two nulls or two reusable arrays of the same length.
    /// When a merge needs more workspace, the reference parameters return the larger arrays for reuse.
    /// </remarks>
    /// <exception cref="ArgumentException">
    /// The input spans differ in length, the work arrays are incomplete or differ in length,
    /// or any inputs, work arrays or reference parameters overlap.
    /// </exception>
    /// <exception cref="ArrayTypeMismatchException">A work array cannot store every value of its element type.</exception>
    public static void Sort<K,V>(
        Span<K> keys,
        Span<V> vals,
        ref K[]? work,
        ref V[]? workv)
        where K : IComparable<K>
    {
        SortValidation.ValidateInputs(keys, vals);
        SortValidation.ValidateWorkArrays(ref work, ref workv);
        SortValidation.ValidateWorkspace(keys, ref work, ref workv);
        SortValidation.ValidateWorkspace(vals, ref work, ref workv);

        TimSort<K, V>.Sort(
            keys, vals,
            ref work,
            ref workv);
    }

    /// <summary>
    /// Sort three spans, based on the sort order of elements in <paramref name="keys"/>.
    /// </summary>
    /// <typeparam name="K">The key span element type.</typeparam>
    /// <typeparam name="V">The secondary values span element type.</typeparam>
    /// <typeparam name="W">The tertiary values span element type.</typeparam>
    /// <param name="keys">The keys to sort. Keys must be non-null and must not be NaN.</param>
    /// <param name="vals">The secondary values span.</param>
    /// <param name="wals">The tertiary values span.</param>
    /// <remarks>
    /// The elements of <paramref name="keys"/> are sorted normally.
    /// The elements of <paramref name="vals"/> and <paramref name="wals"/> are re-ordered in parallel with the
    /// keys, such that each key-value-value tuple is maintained.
    /// </remarks>
    /// <exception cref="ArgumentException">The input spans differ in length or overlap.</exception>
    public static void Sort<K, V, W>(
        Span<K> keys,
        Span<V> vals,
        Span<W> wals)
        where K : IComparable<K>
    {
        K[]? work = null;
        V[]? workv = null;
        W[]? workw = null;
        SortValidation.ValidateInputs(keys, vals, wals);
        TimSort<K, V, W>.Sort(keys, vals, wals, ref work, ref workv, ref workw);
    }

    /// <summary>
    /// Sort three spans, based on the sort order of elements in <paramref name="keys"/>.
    /// </summary>
    /// <typeparam name="K">The key span element type.</typeparam>
    /// <typeparam name="V">The secondary values span element type.</typeparam>
    /// <typeparam name="W">The tertiary values span element type.</typeparam>
    /// <param name="keys">The keys to sort. Keys must be non-null and must not be NaN.</param>
    /// <param name="vals">The secondary values span.</param>
    /// <param name="wals">The tertiary values span.</param>
    /// <param name="work">An optional working array.</param>
    /// <param name="workv">An optional working array, for the secondary values.</param>
    /// <param name="workw">An optional working array, for the tertiary values.</param>
    /// <remarks>
    /// Pass three nulls or three reusable arrays of the same length.
    /// When a merge needs more workspace, the reference parameters return the larger arrays for reuse.
    /// </remarks>
    /// <exception cref="ArgumentException">
    /// The input spans differ in length, the work arrays are incomplete or differ in length,
    /// or any inputs, work arrays or reference parameters overlap.
    /// </exception>
    /// <exception cref="ArrayTypeMismatchException">A work array cannot store every value of its element type.</exception>
    public static void Sort<K, V, W>(
        Span<K> keys,
        Span<V> vals,
        Span<W> wals,
        ref K[]? work,
        ref V[]? workv,
        ref W[]? workw)
        where K : IComparable<K>
    {
        SortValidation.ValidateInputs(keys, vals, wals);
        SortValidation.ValidateWorkArrays(ref work, ref workv);
        SortValidation.ValidateWorkArrays(ref work, ref workw);
        SortValidation.ValidateWorkArrays(ref workv, ref workw);
        SortValidation.ValidateWorkspace(keys, ref work, ref workv, ref workw);
        SortValidation.ValidateWorkspace(vals, ref work, ref workv, ref workw);
        SortValidation.ValidateWorkspace(wals, ref work, ref workv, ref workw);

        TimSort<K, V, W>.Sort(
            keys, vals, wals,
            ref work,
            ref workv,
            ref workw);
    }
}
