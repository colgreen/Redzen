using System.Text;
using Xunit;

namespace Redzen.IO;

public class Base64EncodingOutputStreamTests
{
    [Theory]
    [InlineData("M", true)]
    [InlineData("M", false)]
    [InlineData("Ma", true)]
    [InlineData("Ma", false)]
    [InlineData("Man", true)]
    [InlineData("Man", false)]
    public void DisposeFinalisesOnce(string text, bool leaveOpen)
    {
        using var output = new MemoryStream();
        var encoder = new Base64EncodingOutputStream(output, Encoding.UTF8, leaveOpen);
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        encoder.Write(bytes);
        encoder.Dispose();
        encoder.Dispose();

        Assert.False(encoder.CanWrite);
        Assert.Equal(leaveOpen, output.CanWrite);
        Assert.Equal(Convert.ToBase64String(bytes), Encoding.UTF8.GetString(output.ToArray()));
    }

    [Fact]
    public void FlushKeepsPartialGroup()
    {
        using var output = new MemoryStream();
        using(var encoder = new Base64EncodingOutputStream(output, Encoding.ASCII))
        {
            encoder.Write("M"u8);
            encoder.Flush();
            Assert.Equal(0, output.Length);
            encoder.Write("an"u8);
        }

        Assert.Equal("TWFu", Encoding.ASCII.GetString(output.ToArray()));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FailedFinalWriteRespectsOwnership(bool leaveOpen)
    {
        using var output = new MemoryStream(Array.Empty<byte>());
        var encoder = new Base64EncodingOutputStream(output, Encoding.ASCII, leaveOpen);
        encoder.WriteByte(77);

        Assert.Throws<NotSupportedException>(encoder.Dispose);
        Assert.False(encoder.CanWrite);
        Assert.Equal(leaveOpen, output.CanWrite);
        encoder.Dispose();
    }
}
