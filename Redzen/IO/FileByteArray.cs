// This file is part of the Redzen code library; Copyright Colin D. Green.
// See LICENSE.txt for details.
namespace Redzen.IO;

#pragma warning disable CA2201 // Do not raise reserved exception types

/// <summary>
/// A byte array backed by a file on disk.
///
/// The byte array has fixed length and random accessible as per a normal byte array, but is backed by a
/// file rather than memory.
/// </summary>
public sealed class FileByteArray : IDisposable
{
    readonly string _filePath;
    readonly FileStream _fileStream;
    readonly int _length;

    /// <summary>
    /// Open an existing byte array file.
    /// </summary>
    /// <param name="filePath">The full path to the file.</param>
    /// <exception cref="IOException">The file is longer than <see cref="int.MaxValue"/> bytes.</exception>
    public FileByteArray(string filePath)
    {
        _filePath = filePath;
        _fileStream = new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        try
        {
            long length = _fileStream.Length;
            if(length > int.MaxValue)
                throw new IOException("File is too large for a FileByteArray.");

            _length = (int)length;
        }
        catch
        {
            _fileStream.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Create a zero-filled byte array file with the specified length (in bytes).
    /// </summary>
    /// <param name="filePath">The full path of the destination file, including the file name.</param>
    /// <param name="length">The length of the byte array.</param>
    /// <remarks>
    /// An existing file is replaced only after the new file has been initialised.
    /// This requires permission to create and rename files in the destination directory.
    /// </remarks>
    /// <exception cref="ArgumentException"><paramref name="filePath"/> resolves to a root directory.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="length"/> is negative.</exception>
    public FileByteArray(string filePath, int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(length);

        _filePath = filePath;
        _length = length;

        // filePath must include the destination file name. Create the temporary file in the same folder.
        //   filePath               Path.GetDirectoryName(fullFilePath)
        //   @"C:\data\bytes.bin"   @"C:\data"
        //   @"C:\bytes.bin"        @"C:\"
        //   @"C:\"                 null (the root has no parent folder)
        string fullFilePath = Path.GetFullPath(filePath);
        string dir = Path.GetDirectoryName(fullFilePath)
            ?? throw new ArgumentException("A file name is required.", nameof(filePath));
        string tempPath = Path.Combine(dir, Path.GetRandomFileName());

        // Keep the same handle across the rename, so no further open can fail after replacement.
        FileShare share = OperatingSystem.IsWindows() ? FileShare.Delete : FileShare.None;
        _fileStream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.ReadWrite, share);

        try
        {
            byte[] buf = new byte[Math.Min(length, 16_384)];
            int remaining = length;
            while(remaining > 0)
            {
                int count = Math.Min(remaining, buf.Length);
                _fileStream.Write(buf, 0, count);
                remaining -= count;
            }

            _fileStream.Flush();
            File.Move(tempPath, fullFilePath, overwrite: true);
        }
        catch
        {
            try
            {
                _fileStream.Dispose();
            }
            finally
            {
                File.Delete(tempPath);
            }
            throw;
        }
    }

    /// <summary>
    /// Gets the full file path of the file that is backing the byte array.
    /// </summary>
    public string FilePath => _filePath;

    /// <summary>
    /// Gets the length of the array.
    /// </summary>
    /// <value>The length of the array.</value>
    public int Length => _length;

    /// <summary>
    /// Gets the byte at the specified index within the array.
    /// </summary>
    /// <param name="idx">The index of the byte to retrieve from the array.</param>
    /// <returns>The byte at the specified index.</returns>
    public byte this[int idx]
    {
        get
        {
            if(idx >= _length)
                throw new IndexOutOfRangeException();

            _fileStream.Seek(idx, SeekOrigin.Begin);
            return (byte)_fileStream.ReadByte();
        }

        set
        {
            if(idx >= _length)
                throw new IndexOutOfRangeException();

            _fileStream.Seek(idx, SeekOrigin.Begin);
            _fileStream.WriteByte(value);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _fileStream.Close();
    }
}
