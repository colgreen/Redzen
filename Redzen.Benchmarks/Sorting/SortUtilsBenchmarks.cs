using BenchmarkDotNet.Attributes;
using Redzen.Numerics.Distributions.Float;

namespace Redzen.Sorting;

public class SortUtilsBenchmarks
{
    const int Length = 10_000;
    readonly UniformDistributionSampler _sampler = new(100f, true, 0);
    readonly float[] _valsSorted = new float[Length];
    readonly float[] _valsSortedWithTies = new float[Length];
    readonly Key[] _keysSorted = new Key[Length];
    readonly float[] _valsRandom = new float[Length];
    readonly float[] _valsUnsortedAtEnd = new float[Length];

    [GlobalSetup]
    public void Setup()
    {
        _sampler.Sample(_valsSorted);
        _valsSorted.AsSpan().Sort();

        for(int i=0; i < Length; i++)
        {
            _valsSortedWithTies[i] = i / 8;
            _keysSorted[i] = new Key(i);
        }

        _sampler.Sample(_valsRandom);

        _sampler.Sample(_valsUnsortedAtEnd);
        _valsUnsortedAtEnd.AsSpan().Sort();
        _valsUnsortedAtEnd.AsSpan().Slice(_valsUnsortedAtEnd.Length - 6, 6).Reverse();
    }

    [Benchmark]
    public bool IsSortedAscending_Sorted()
    {
        return SortUtils.IsSortedAscending<float>(_valsSorted);
    }

    [Benchmark]
    public bool IsSortedAscending_SortedWithTies()
    {
        return SortUtils.IsSortedAscending<float>(_valsSortedWithTies);
    }

    [Benchmark]
    public bool IsSortedAscending_ReferenceKeys()
    {
        return SortUtils.IsSortedAscending<Key>(_keysSorted);
    }

    [Benchmark]
    public bool IsSortedAscending_Random()
    {
        return SortUtils.IsSortedAscending<float>(_valsRandom);
    }

    [Benchmark]
    public bool IsSortedAscending_UnsortedAtEnd()
    {
        return SortUtils.IsSortedAscending<float>(_valsUnsortedAtEnd);
    }

    sealed class Key(int value) : IComparable<Key>
    {
        readonly int _value = value;

        public int CompareTo(Key other) => _value.CompareTo(other._value);
    }
}
