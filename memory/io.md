# Files, streams and Base64

## File creation can truncate the destination

[FileByteArray](../Redzen/IO/FileByteArray.cs) exposes fixed-length, indexed byte access through an exclusive read/write file handle. The path-only constructor opens an existing file. The length overload opens with `FileMode.Create` before writing zeroes. An existing file at that path loses its previous contents even if initialisation subsequently fails.

**Observed on .NET 8 during setup.** Starting with a disposable one-byte file for each case, `new FileByteArray(path, 16384)` succeeded and the file was 16,384 bytes long. With 16,385 the constructor threw `ArgumentOutOfRangeException` for `count` and the file was empty. Only use newly created, disposable paths when checking this behaviour.

The large-file branch allocates 16,384 bytes but passes the full requested length to the first `Write`. The comment mentions 80 KiB blocks. The public description promises a new array of the requested length and states no such limit. There is no corresponding fixture in [the IO tests](../Redzen.Tests/IO/). The intended overwrite policy and what should remain on a failed creation both need a decision. Changing the block size alone would move the failure boundary.

## Block storage and stream semantics

[MemoryBlockStream](../Redzen/IO/MemoryBlockStream.cs) adds blocks (8,192 bytes by default) so growth can avoid recopying all the previous bytes. Position and length are separate 32-bit fields. Shortening the stream can leave allocated blocks in place. `Trim` releases excess blocks, `SetLength` clears spare capacity on extension, and `ToArray` copies the logical contents regardless of position.

[StreamHelper](../Redzen/IO/StreamHelper.cs) uses that stream in `ReadToByteArray`. Its `Read` loops over short reads until the span fills or the stream ends. `ReadFill` throws on an early end. [NonClosingStream](../Redzen/IO/NonClosingStream.cs) lets a caller close a wrapper while retaining the underlying stream. The [README](../README.md#redzen-project-map) uses its earlier name, `NonClosingStreamWrapper` (rename in `ca7e836`).

**Open discrepancy with MemoryStream.** On an empty stream, call `Seek(1, SeekOrigin.Begin)`, `Write(Array.Empty<byte>(), 0, 0)`, then `ToArray()`. On .NET 8 both streams reported length 1. `MemoryStream` yielded one zero byte. `MemoryBlockStream` threw `ArgumentOutOfRangeException` copying a missing block. Both zero-length write branches deliberately extend length to mimic `MemoryStream`. Unlike the position setter, `Seek` can advance beyond allocated storage without ensuring capacity.

[MemoryBlockStreamTests](../Redzen.Tests/IO/MemoryBlockStreamTests.cs) compares position and bytes after batches of seeded operations. The [fuzzer](../Redzen.Tests/IO/MemoryStreamFuzzer.cs) samples operations from a [discrete distribution](random-and-sampling.md#discrete-outcomes), checks read lengths and contents, and uses offsets within the stream. Its `dice >= 0.33 || dice < 0.66` branch consumes every remaining case, so it never reaches `SeekOrigin.End`. The separate `WriteZeroBytes` case stays at or within the end. These tests leave the seek-past-end example open.

## Two Base64 formats

[Base64EncodingOutputStream](../Redzen/IO/Base64EncodingOutputStream.cs) writes ordinary Base64 characters as single bytes. Only ASCII and UTF-8 are accepted. It combines three input bytes into four characters, holding back one or two bytes across writes. `Flush` forwards to the inner stream because more input could complete the group. Disposal calls `FlushComplete` to write padding and leaves the inner stream open by default. Explicit zeroes in the last group matter because [SkipLocalsInit](../Redzen/AssemblyAttributes.cs) applies to stack storage.

The [encoder fuzzer](../Redzen.Tests/IO/Base64EncodingOutputStreamFuzzerTests.cs) compares whole and fragmented writes with `Convert.ToBase64String`, disposing once before reading the result. **Repeat disposal is uncovered.** Writing one byte to a fresh UTF-8 encoder over a memory stream left the inner length at 0 after flushing, 4 after disposal and 8 after disposing again. The pending count remains set and disposal calls `FlushComplete` again. This can append a second padded group.

[Base64Utils](../Redzen/IO/Base64Utils.cs) stores integers. It writes a 7-bit encoded count followed by that many 7-bit encoded integers, then converts only the written bytes to Base64. An empty list is `AA==`. The [round-trip tests](../Redzen.Tests/IO/Base64UtilsTests.cs) cover empty input, integer extremes and lengths around changes in count width.

**Open decoding boundary.** `FromBase64String` receives `bytesWritten` from `TryFromBase64String` but wraps the entire rented array in a `MemoryStream`. It also allocates the output using the decoded count. The source therefore permits reads beyond the decoded prefix if an integer sequence is incomplete. This is a code observation. The documented input is a string produced by the encoder. Behaviour for inconsistent counts or truncated data is unspecified and was not exercised during setup.
