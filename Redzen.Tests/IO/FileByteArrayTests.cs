using Xunit;

namespace Redzen.IO;

public sealed class FileByteArrayTests : IDisposable
{
    readonly DirectoryInfo _dir = Directory.CreateTempSubdirectory();

    string FilePath => Path.Combine(_dir.FullName, "data.bin");

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(16_383)]
    [InlineData(16_384)]
    [InlineData(16_385)]
    [InlineData(32_768)]
    [InlineData(33_000)]
    public void CreateAndReplace(int length)
    {
        for(int i=0; i < 2; i++)
        {
            using(var array = new FileByteArray(FilePath, length))
            {
                Assert.Equal(FilePath, array.FilePath);
                Assert.Equal(length, array.Length);
            }

            Assert.Equal(new byte[length], File.ReadAllBytes(FilePath));

            if(i == 0)
            {
                // Leave non-zero bytes and a different length for the replacement.
                File.WriteAllBytes(FilePath, [1, 2, 3]);
            }
        }

        Assert.Single(_dir.GetFiles());
    }

    [Fact]
    public void OpenAndModifyExisting()
    {
        File.WriteAllBytes(FilePath, [1, 2, 3]);

        using(var array = new FileByteArray(FilePath))
        {
            Assert.Equal(3, array.Length);
            Assert.Equal(1, array[0]);
            Assert.Equal(3, array[2]);
            array[1] = 4;
        }

        Assert.Equal(new byte[] { 1, 4, 3 }, File.ReadAllBytes(FilePath));
    }

    [Fact]
    public void CreatedFileRemainsWritableAfterRename()
    {
        using(var array = new FileByteArray(FilePath, 16_385))
        {
            array[0] = 1;
            array[16_384] = 2;
            Assert.Equal(1, array[0]);
            Assert.Equal(2, array[16_384]);
        }

        using var reopened = new FileByteArray(FilePath);
        Assert.Equal(16_385, reopened.Length);
        Assert.Equal(1, reopened[0]);
        Assert.Equal(2, reopened[16_384]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void NegativeLengthDoesNotTouchDestination(bool exists)
    {
        byte[] original = [1, 2, 3];
        if(exists)
            File.WriteAllBytes(FilePath, original);

        Assert.Throws<ArgumentOutOfRangeException>("length", () => new FileByteArray(FilePath, -1));

        if(exists)
            Assert.Equal(original, File.ReadAllBytes(FilePath));
        else
            Assert.Empty(_dir.GetFiles());
    }

    [Fact]
    public void FailedReplacementCleansUpTemporaryFile()
    {
        Directory.CreateDirectory(FilePath);

        Exception ex = Record.Exception(() => new FileByteArray(FilePath, 16_385));
        Assert.True(ex is IOException or UnauthorizedAccessException);
        Assert.True(Directory.Exists(FilePath));
        Assert.Empty(_dir.GetFiles());
    }

    [Fact]
    public void FailedReplacementPreservesLockedFileOnWindows()
    {
        // Unix permits renaming over an open file.
        if(!OperatingSystem.IsWindows())
            return;

        byte[] original = [1, 2, 3];
        File.WriteAllBytes(FilePath, original);
        using(File.Open(FilePath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Exception ex = Record.Exception(() => new FileByteArray(FilePath, 16_385));
            Assert.True(ex is IOException or UnauthorizedAccessException);
        }

        Assert.Equal(original, File.ReadAllBytes(FilePath));
        Assert.Single(_dir.GetFiles());
    }

    public void Dispose()
    {
        _dir.Delete(recursive: true);
    }
}
