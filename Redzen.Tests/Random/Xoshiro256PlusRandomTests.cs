using System.Runtime.InteropServices;
using Xunit;

namespace Redzen.Random;

public class Xoshiro256PlusRandomTests : RandomSourceTests
{
    [Fact]
    public void MatchesReferenceSequence()
    {
        // Four SplitMix64 words from seed 1 initialise the reference implementation.
        ulong[] expected = [0x02CBB47D774525CCUL, 0xE2CDC0C24434AB26UL, 0x288FE817477F7807UL, 0xB8C933A442343BD9UL];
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
        return new Xoshiro256PlusRandom(1);
    }
}
