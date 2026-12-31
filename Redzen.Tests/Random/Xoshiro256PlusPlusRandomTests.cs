using System.Runtime.InteropServices;
using Xunit;

namespace Redzen.Random;

public class Xoshiro256PlusPlusRandomTests : RandomSourceTests
{
    [Fact]
    public void MatchesReferenceSequence()
    {
        // Four SplitMix64 words from seed 1 initialise the reference implementation.
        ulong[] expected = [0xCFC5D07F6F03C29BUL, 0xBF424132963FE08DUL, 0x19A37D5757AAF520UL, 0xBF08119F05CD56D6UL];
        var rng = CreateRandomSource();
        foreach(ulong word in expected)
            Assert.Equal(word, rng.NextULong());

        rng.Reinitialise(1);
        var bytes = new byte[27];
        rng.NextBytes(bytes);
        Assert.True(bytes.AsSpan().SequenceEqual(MemoryMarshal.AsBytes(expected.AsSpan()).Slice(0, bytes.Length)));
    }

    protected override IRandomSource CreateRandomSource()
    {
        return new Xoshiro256PlusPlusRandom(1);
    }
}
