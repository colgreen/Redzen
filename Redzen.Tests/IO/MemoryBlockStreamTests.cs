using FluentAssertions;
using Redzen.Random;
using Xunit;

namespace Redzen.IO;

public class MemoryBlockStreamTests
{
    [Fact]
    public void MemoryBlockStreamFuzzer()
    {
        // Recreate the fuzzer with each stream pair so it cannot operate on disposed streams.
        for(int seed=0; seed < 10; seed++)
        {
            using MemoryStream ms = new();
            using MemoryBlockStream ms2 = new();
            MemoryStreamFuzzer fuzzer = new(ms, ms2, seed);

            for(int i=0; i < 100; i++)
            {
                fuzzer.PerformMultipleOps(100);
                CompareState(ms, ms2);
            }
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void WriteBeyondTruncatedEnd(bool trim, bool seek)
    {
        byte[] buffer = [8, 9, 10];
        Action<Stream>[] writes =
        [
            stream => stream.WriteByte(9),
            stream => stream.Write(buffer, 1, 1),
            stream => stream.Write(buffer.AsSpan(1, 1)),
            stream => stream.Write(buffer, 1, 0),
            stream => stream.Write(ReadOnlySpan<byte>.Empty),
            stream => stream.SetLength(7)
        ];

        foreach(var write in writes)
        {
            using MemoryStream expected = new();
            using MemoryBlockStream actual = new(2);

            foreach(Stream stream in new Stream[] { expected, actual })
            {
                stream.Write(buffer);
                stream.Write(buffer);
                stream.SetLength(1);
                if(trim && stream is MemoryBlockStream blocks)
                    blocks.Trim();

                if(seek)
                    stream.Seek(4, SeekOrigin.End);
                else
                    stream.Position = 5;

                write(stream);
            }

            CompareState(expected, actual);
            actual.Position = 0;
            byte[] read = new byte[actual.Length];
            actual.ReadExactly(read);
            Assert.Equal(expected.ToArray(), read);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EmptyWriteBeyondCapacity(bool useSpan)
    {
        using MemoryBlockStream stream = new(2);
        stream.Seek(4, SeekOrigin.Begin);

        if(useSpan)
            stream.Write(ReadOnlySpan<byte>.Empty);
        else
            stream.Write(Array.Empty<byte>(), 0, 0);

        Assert.Equal(4, stream.Position);
        Assert.Equal(4, stream.Length);
        Assert.Equal(new byte[4], stream.ToArray());
    }

    [Fact]
    public void SetSameLengthClampsPosition()
    {
        using MemoryBlockStream stream = new();
        stream.Seek(1, SeekOrigin.Begin);
        stream.SetLength(0);
        Assert.Equal(0, stream.Position);
    }

    [Fact]
    public void WriteZeroBytes()
    {
        byte[] buf = Array.Empty<byte>();
        using MemoryBlockStream ms = new();
        ms.Write(buf, 0, 0);
        Assert.Equal(0, ms.Length);

        IRandomSource rng = RandomDefaults.CreateRandomSource(1234567);
        byte[] buf2 = new byte[100];
        rng.NextBytes(buf2);
        ms.Write(buf2);

        buf2.Should().BeEquivalentTo(ms.ToArray());

        ms.Write(buf, 0, 0);
        buf2.Length.Should().Be((int)ms.Length);
    }

    private static void CompareState(MemoryStream ms, MemoryBlockStream ms2)
    {
        // Compare byte content.
        byte[] buff1 = ms.ToArray();
        byte[] buff2 = ms2.ToArray();

        // Compare read/write position.
        buff2.Should().BeEquivalentTo(buff1);
        ms2.Position.Should().Be(ms.Position);
    }
}
