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
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void ArraySlicesAcrossBlocks(int blockSize)
    {
        using MemoryBlockStream stream = new(blockSize);
        byte[] source = [90, 2, 3, 4, 5, 6, 7, 91];
        stream.WriteByte(1);
        stream.Write(source, 1, 6);
        stream.Flush();

        Assert.Equal(7, stream.Position);
        Assert.Equal(7, stream.Length);
        Assert.Equal(new byte[] { 1, 2, 3, 4, 5, 6, 7 }, stream.ToArray());

        stream.Position = 1;
        byte[] destination = [80, 81, 82, 83, 84, 85, 86, 87];
        Assert.Equal(0, stream.Read(destination, destination.Length, 0));
        Assert.Equal(1, stream.Position);
        Assert.Equal(5, stream.Read(destination, 2, 5));
        Assert.Equal(6, stream.Position);
        Assert.Equal(new byte[] { 80, 81, 2, 3, 4, 5, 6, 87 }, destination);

        // Only one byte remains. The rest of the requested slice must stay untouched.
        Assert.Equal(1, stream.Read(destination, 1, 3));
        Assert.Equal(0, stream.Read(destination, 1, 3));
        Assert.Equal(7, stream.Position);
        Assert.Equal(new byte[] { 80, 7, 2, 3, 4, 5, 6, 87 }, destination);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InvalidArrayArgumentsLeaveStateUnchanged(bool write)
    {
        using MemoryBlockStream stream = new(2);
        stream.Write([1, 2, 3, 4]);
        stream.Position = 1;
        byte[] buffer = [5, 6, 7, 8];

        void Transfer(byte[] array, int offset, int count)
        {
            if(write)
                stream.Write(array, offset, count);
            else
                _ = stream.Read(array, offset, count);
        }

        Assert.Throws<ArgumentNullException>("buffer", () => Transfer(null, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>("offset", () => Transfer(buffer, -1, 1));
        Assert.Throws<ArgumentOutOfRangeException>("count", () => Transfer(buffer, 0, -1));
        Assert.Throws<ArgumentException>(() => Transfer(buffer, 3, 2));
        Assert.Throws<ArgumentException>(() => Transfer(buffer, 5, 0));
        Assert.Throws<ArgumentException>(() => Transfer(buffer, 1, int.MaxValue));

        Assert.Equal(1, stream.Position);
        Assert.Equal(4, stream.Length);
        Assert.Equal(new byte[] { 1, 2, 3, 4 }, stream.ToArray());
        Assert.Equal(new byte[] { 5, 6, 7, 8 }, buffer);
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
    public void InvalidBlockSize()
    {
        Assert.Throws<ArgumentOutOfRangeException>("blockSize", () => new MemoryBlockStream(0));
        Assert.Throws<ArgumentOutOfRangeException>("blockSize", () => new MemoryBlockStream(-1));
    }

    [Theory]
    [InlineData(SeekOrigin.Begin)]
    [InlineData(SeekOrigin.Current)]
    [InlineData(SeekOrigin.End)]
    public void SeekValidatesBeforeNarrowing(SeekOrigin origin)
    {
        using MemoryBlockStream stream = new();
        stream.WriteByte(1);

        Assert.Throws<IOException>(() => stream.Seek(-4_294_967_296L, origin));
        Assert.Throws<IOException>(() => stream.Seek(long.MinValue, origin));
        Assert.Throws<ArgumentOutOfRangeException>(() => stream.Seek(long.MaxValue, origin));
        Assert.Equal(1, stream.Position);
    }

    [Fact]
    public void InvalidSeekOriginLeavesPositionUnchanged()
    {
        using MemoryBlockStream stream = new();
        stream.Position = 1;
        Assert.Throws<ArgumentException>("origin", () => stream.Seek(0, (SeekOrigin)3));
        Assert.Equal(1, stream.Position);
    }

    [Fact]
    public void PositionAtLimit()
    {
        using MemoryBlockStream stream = new();
        stream.Position = int.MaxValue;
        Assert.Throws<IOException>(() => stream.Seek(1, SeekOrigin.Current));
        Assert.Throws<IOException>(() => stream.WriteByte(1));
        Assert.Throws<IOException>(() => stream.Write(new byte[1]));
        Assert.Equal(int.MaxValue, stream.Position);
        Assert.Equal(0, stream.Length);
    }

    [Fact]
    public void CannotReadWriteOrSeekAfterDisposal()
    {
        var stream = new MemoryBlockStream();
        stream.WriteByte(1);
        stream.Position = 0;
        Assert.True(stream.CanRead);
        Assert.True(stream.CanWrite);
        Assert.True(stream.CanSeek);

        stream.Dispose();

        Assert.False(stream.CanRead);
        Assert.False(stream.CanWrite);
        Assert.False(stream.CanSeek);

        byte[] buffer = [2];
        Assert.Throws<ObjectDisposedException>(() => stream.ReadByte());
        Assert.Throws<ObjectDisposedException>(() => stream.Read(buffer, 0, 1));
        Assert.Throws<ObjectDisposedException>(() => stream.Read(buffer.AsSpan()));
        Assert.Throws<ObjectDisposedException>(() => stream.Read(Span<byte>.Empty));
        Assert.Throws<ObjectDisposedException>(() => stream.WriteByte(2));
        Assert.Throws<ObjectDisposedException>(() => stream.Write(buffer, 0, 1));
        Assert.Throws<ObjectDisposedException>(() => stream.Write(buffer.AsSpan()));
        Assert.Throws<ObjectDisposedException>(() => stream.Write(ReadOnlySpan<byte>.Empty));
        Assert.Throws<ObjectDisposedException>(() => stream.Seek(0, SeekOrigin.Begin));
        Assert.Equal(new byte[] { 1 }, stream.ToArray());
        Assert.Equal(2, buffer[0]);
    }

    [Fact]
    public void CannotResizeAfterDisposal()
    {
        var stream = new MemoryBlockStream();
        stream.WriteByte(1);
        stream.Dispose();

        Assert.Throws<ObjectDisposedException>(() => stream.SetLength(0));
        Assert.Throws<ObjectDisposedException>(() => stream.SetLength(2));
        Assert.Equal(new byte[] { 1 }, stream.ToArray());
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
