using Xunit;

namespace Redzen.Structures.Compact;

public class FixedPointDecimalTests
{
    [Fact]
    public void ComparisonsFollowNullableDecimalOrder()
    {
        decimal?[] values = [null, -1073.741823m, -2, -1, -0.000001m, 0, 0.000001m, 1, 1073.741823m];
        foreach(decimal? left in values)
        {
            foreach(decimal? right in values)
            {
                var a = new FixedPointDecimal(left);
                var b = new FixedPointDecimal(right);
                int expected = Nullable.Compare(left, right);
                Assert.Equal(Math.Sign(expected), Math.Sign(FixedPointDecimal.Compare(a, b)));
                Assert.Equal(expected < 0, a < b);
                Assert.Equal(expected <= 0, a <= b);
                Assert.Equal(expected > 0, a > b);
                Assert.Equal(expected >= 0, a >= b);
                Assert.Equal(expected == 0, a == b);
                Assert.Equal(expected != 0, a != b);
            }
        }
    }
}
