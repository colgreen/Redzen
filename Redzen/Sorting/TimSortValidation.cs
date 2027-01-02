// This file is part of the Redzen code library; Copyright Colin D. Green.
// See LICENSE.txt for details.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Redzen.Sorting;

internal static class TimSortValidation
{
    public static void ValidateWorkspace<T>(Span<T> input, ref T[]? work)
    {
        ValidateInputAgainstWorkspace(input, ref work);
    }

    public static void ValidateWorkspace<K, V>(
        Span<K> keys,
        Span<V> vals,
        ref K[]? work,
        ref V[]? workv)
    {
        ValidateWorkArrays(ref work, ref workv);

        ValidateInputAgainstWorkspace(keys, ref work, ref workv);
        ValidateInputAgainstWorkspace(vals, ref work, ref workv);
    }

    public static void ValidateWorkspace<K, V, W>(
        Span<K> keys,
        Span<V> vals,
        Span<W> wals,
        ref K[]? work,
        ref V[]? workv,
        ref W[]? workw)
    {
        ValidateWorkArrays(ref work, ref workv);
        ValidateWorkArrays(ref work, ref workw);
        ValidateWorkArrays(ref workv, ref workw);

        ValidateInputAgainstWorkspace(keys, ref work, ref workv, ref workw);
        ValidateInputAgainstWorkspace(vals, ref work, ref workv, ref workw);
        ValidateInputAgainstWorkspace(wals, ref work, ref workv, ref workw);
    }

    private static void ValidateWorkArrays<T, U>(ref T[]? first, ref U[]? second)
    {
        if(first?.Length != second?.Length)
            throw new ArgumentException("Work arrays must all be null or all have the same length.");

        // These one-element spans cover the caller's variables. Even when both are null,
        // TimSort needs separate variables to return newly allocated arrays.
        var firstRef = MemoryMarshal.CreateSpan(ref first, 1);
        var secondRef = MemoryMarshal.CreateSpan(ref second, 1);
        SortValidation.ThrowIfOverlapping(firstRef, secondRef);

        if(first is not null)
        {
            // AsSpan() covers the array elements. If two variables refer to the same
            // non-empty array, writing one buffer can overwrite the other's merge data.
            SortValidation.ThrowIfOverlapping(first.AsSpan(), second.AsSpan());

            // Either variable can be an element of the other work array. For example,
            // with ref workv[0] and ref workv, a merge into the jagged array workv
            // could overwrite the reference to the first buffer.
            SortValidation.ThrowIfOverlapping(first.AsSpan(), secondRef);
            SortValidation.ThrowIfOverlapping(second.AsSpan(), firstRef);
        }
    }

    private static void ValidateInputAgainstWorkspace<T, U>(Span<T> input, ref U[]? work)
    {
        // Returning a buffer through an input element (e.g. ref vals[0]) would overwrite it.
        if(RuntimeHelpers.IsReferenceOrContainsReferences<T>())
            SortValidation.ThrowIfOverlapping(input, MemoryMarshal.CreateSpan(ref work, 1));

        if(work is not null)
            SortValidation.ThrowIfOverlapping(input, work.AsSpan());
    }

    private static void ValidateInputAgainstWorkspace<T, U, V>(
        Span<T> input,
        ref U[]? first,
        ref V[]? second)
    {
        ValidateInputAgainstWorkspace(input, ref first);
        ValidateInputAgainstWorkspace(input, ref second);
    }

    private static void ValidateInputAgainstWorkspace<T, U, V, W>(
        Span<T> input,
        ref U[]? first,
        ref V[]? second,
        ref W[]? third)
    {
        ValidateInputAgainstWorkspace(input, ref first, ref second);
        ValidateInputAgainstWorkspace(input, ref third);
    }
}
