using FluentAssertions;
using Xunit;

namespace Redzen.Buffers;

public class RentedArraySpanTests
{
    [Fact]
    public void DefaultRentalHasNoStorageToReturn()
    {
        RentedArray<int> rental = default;
        Assert.True(rental.AsSpan().IsEmpty);
        rental.Dispose();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    [InlineData(23)]
    [InlineData(100)]
    [InlineData(101)]
    public void RentedArrayShouldHaveCorrectLength(int length)
    {
        using var rented = new RentedArray<int>(length);

        rented.Should().NotBeNull();
        var span = rented.AsSpan();
        span.Length.Should().Be(length);
    }

    [Fact]
    public void RentingNegativeLengthShouldThrow()
    {
        Func<RentedArray<int>> cstr = () => new RentedArray<int>(-1);

        cstr.Should().Throw<ArgumentOutOfRangeException>();
    }
}
