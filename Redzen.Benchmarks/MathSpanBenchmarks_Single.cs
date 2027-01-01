using BenchmarkDotNet.Attributes;
using Redzen.Numerics.Distributions.Float;

namespace Redzen;

public class MathSpanBenchmarks_Single
{
    const int Length = 1_000_003;

    readonly UniformDistributionSampler _sampler = new(100f, true, 0);

    readonly Memory<float> _memory = new(new float[Length * 2]);
    readonly Memory<float> _data;
    readonly Memory<float> _data2;

    public MathSpanBenchmarks_Single()
    {
        _data = _memory.Slice(0, Length);
        _data2 = _memory.Slice(Length, Length);
    }

    [GlobalSetup]
    public void GlobalSetup()
    {
        _sampler.Sample(_memory.Span);
    }

    [Benchmark]
    public void Clip()
    {
        MathSpan.Clip(_data.Span, -1000f, 1000f);
    }

    [Benchmark]
    public void Min()
    {
        _ = MathSpan.Min<float>(_data.Span);
    }

    [Benchmark]
    public void Max()
    {
        _ = MathSpan.Max<float>(_data.Span);
    }

    [Benchmark]
    public void MinMax()
    {
        MathSpan.MinMax<float>(_data.Span, out _, out _);
    }

    [Benchmark]
    public void Multiply()
    {
        MathSpan.Multiply(_data.Span, 1.000f);
    }

    [Benchmark]
    public float Sum() => MathSpan.Sum<float>(_data.Span);

    [Benchmark]
    public float SumCompensated() => MathSpan.SumCompensated<float>(_data.Span);

    [Benchmark]
    public float Mean() => MathSpan.Mean<float>(_data.Span);

    [Benchmark]
    public float MeanCompensated() => MathSpan.MeanCompensated<float>(_data.Span);

    [Benchmark]
    public void SumOfSquares()
    {
        _ = MathSpan.SumOfSquares<float>(_data.Span);
    }

    [Benchmark]
    public void SumSquaredDelta()
    {
        MathSpan.SumSquaredDelta<float>(_data.Span, _data2.Span);
    }
}
