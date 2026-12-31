// This file is part of the Redzen code library; Copyright Colin D. Green.
// See LICENSE.txt for details.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Redzen.Sorting;

internal static class SortValidation
{
    public static void ValidateInputs<K, V>(Span<K> keys, Span<V> vals)
    {
        if(keys.Length != vals.Length)
            throw new ArgumentException("The key and value spans must have the same length.");

        ThrowIfOverlapping(keys, vals);
    }

    public static void ValidateInputs<K, V, W>(Span<K> keys, Span<V> vals, Span<W> wals)
    {
        ValidateInputs(keys, vals);
        ValidateInputs(keys, wals);
        ThrowIfOverlapping(vals, wals);
    }

    public static void ValidateWorkArrays<T, U>(ref T[]? first, ref U[]? second)
    {
        if(first?.Length != second?.Length)
            throw new ArgumentException("Work arrays must all be null or all have the same length.");

        // The caller must be able to receive both arrays independently. A ref
        // parameter can itself point into another work array, e.g. a jagged array.
        var firstRef = MemoryMarshal.CreateSpan(ref first, 1);
        var secondRef = MemoryMarshal.CreateSpan(ref second, 1);
        ThrowIfOverlapping(firstRef, secondRef);
        if(first is not null)
        {
            ThrowIfOverlapping(first.AsSpan(), second.AsSpan());
            ThrowIfOverlapping(first.AsSpan(), secondRef);
            ThrowIfOverlapping(second.AsSpan(), firstRef);
        }
    }

    public static void ValidateWorkspace<T, U>(Span<T> input, ref U[]? work)
    {
        if(RuntimeHelpers.IsReferenceOrContainsReferences<T>())
            ThrowIfOverlapping(input, MemoryMarshal.CreateSpan(ref work, 1));

        if(work is not null)
            ThrowIfOverlapping(input, work.AsSpan());
    }

    public static void ValidateWorkspace<T, U, V>(Span<T> input, ref U[]? first, ref V[]? second)
    {
        ValidateWorkspace(input, ref first);
        ValidateWorkspace(input, ref second);
    }

    public static void ValidateWorkspace<T, U, V, W>(Span<T> input, ref U[]? first, ref V[]? second, ref W[]? third)
    {
        ValidateWorkspace(input, ref first, ref second);
        ValidateWorkspace(input, ref third);
    }

    private static void ThrowIfOverlapping<T, U>(Span<T> first, Span<U> second)
    {
        if(first.IsEmpty || second.IsEmpty)
            return;

        // Span.Overlaps requires matching element types. A cast can expose the same
        // storage with different element sizes, so compare the byte ranges instead.
        // Only measure the distance between the references, without reading either byte.
        nint offset = Unsafe.ByteOffset(
            ref Unsafe.As<T, byte>(ref first[0]),
            ref Unsafe.As<U, byte>(ref second[0]));

        if((nuint)offset < (nuint)first.Length * (nuint)Unsafe.SizeOf<T>()
            || (nuint)(-offset) < (nuint)second.Length * (nuint)Unsafe.SizeOf<U>())
        {
            throw new ArgumentException("Sort inputs and workspace must not overlap.");
        }
    }
}
