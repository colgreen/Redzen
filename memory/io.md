# Files, streams and Base64

## File creation and replacement

**Decision · 31 December 2026.** The owner chose replacement on success and preservation of the original if initialisation fails. [FileByteArray](../Redzen/IO/FileByteArray.cs) validates the length, writes zeroes in blocks of at most 16,384 bytes to a new sibling file, flushes it and moves it over the destination. Keeping the handle open across the rename avoids a second open that could fail after replacement. On Windows the handle permits renaming and deletion while denying other reads and writes. The path-only overload still opens an existing file exclusively.

Replacement needs space for both files and permission to create and rename in the directory. It replaces the directory entry, so callers should not rely on retaining the original file identity or metadata. This protects against initialisation errors. It gives no power-loss guarantee.

**Regression at `e46e3d1`.** `FileMode.Create` truncated a disposable file before a 16,385-byte write from a 16,384-byte buffer failed. A negative length also truncated before throwing. On Windows failed constructors kept the handle until finalisation. [FileByteArrayTests](../Redzen.Tests/IO/FileByteArrayTests.cs) covers new and existing files at block boundaries, invalid lengths, indexed access after replacement, failed moves and cleanup. On a locked Windows destination, replacement failed, the original three bytes survived and no staging file remained.

The path-only constructor now rejects lengths above `int.MaxValue` with `IOException` and closes the handle. A separate Windows check used a fresh sparse file under `tmp/`. Set length to 2,147,483,647 and read the last byte, then extend by one, check rejection and immediately reopen exclusively. Both boundaries passed without writing gigabytes.

## Block storage and stream semantics

[MemoryBlockStream](../Redzen/IO/MemoryBlockStream.cs) adds blocks (8,192 bytes by default) so growth can avoid recopying all the previous bytes. Position and length are separate 32-bit fields. Shortening the stream can leave allocated blocks in place. `Trim` releases excess blocks, `SetLength` clears spare capacity on extension, and `ToArray` copies the logical contents regardless of position.

[StreamHelper](../Redzen/IO/StreamHelper.cs) uses that stream in `ReadToByteArray`. Its `Read` loops over short reads until the span fills or the stream ends. `ReadFill` throws on an early end.

The [README project map](../README.md#redzen-project-map) lists [NonClosingStream](../Redzen/IO/NonClosingStream.cs) under `Redzen.IO`. Closing the wrapper flushes the underlying stream and leaves it open. Commit `ca7e836` renamed the wrapper from `NonClosingStreamWrapper`.

**Open discrepancy with MemoryStream.** On an empty stream, call `Seek(1, SeekOrigin.Begin)`, `Write(Array.Empty<byte>(), 0, 0)`, then `ToArray()`. On .NET 8 both streams reported length 1. `MemoryStream` yielded one zero byte. `MemoryBlockStream` threw `ArgumentOutOfRangeException` copying a missing block. Both zero-length write branches deliberately extend length to mimic `MemoryStream`. Unlike the position setter, `Seek` can advance beyond allocated storage without ensuring capacity.

[MemoryBlockStreamTests](../Redzen.Tests/IO/MemoryBlockStreamTests.cs) compares position and bytes after batches of seeded operations. The [fuzzer](../Redzen.Tests/IO/MemoryStreamFuzzer.cs) samples operations from a [discrete distribution](random-and-sampling.md#discrete-outcomes), checks read lengths and contents, and uses offsets within the stream. Its `dice >= 0.33 || dice < 0.66` branch consumes every remaining case, so it never reaches `SeekOrigin.End`. The separate `WriteZeroBytes` case stays at or within the end. These tests leave the seek-past-end example open.

The test also tries to reset its streams above three billion bytes. That exceeds the 32-bit length limit, and replacing the local variables would still leave the fuzzer pointing at disposed streams. Exercise a small reset limit and recreate the fuzzer when replacing the streams. The byte-array comparisons here do enforce order, unlike the [integer sort assertions](sorting.md#following-a-three-span-sort).

### Truncated bytes can reappear

**Observed on .NET 8.** For each row, write `[1,2,3,4]` to a fresh stream, call `SetLength(1)`, then `Seek(3, SeekOrigin.Begin)`. Compare `ToArray()` in order.

| Final operation | `MemoryBlockStream(2)` | `MemoryStream` |
| --- | --- | --- |
| Write 9 via `WriteByte`, an array slice or a span | `[1,2,3,9]` | `[1,0,0,9]` |
| Write an empty array slice or span | `[1,2,3]` | `[1,0,0]` |
| `SetLength(4)` | `[1,0,0,0]` | `[1,0,0,0]` |

Only explicit length extension clears spare capacity. A write after a gap can expose bytes discarded by truncation. A zero-byte write can also leave the length larger than capacity, as above. Exercise both ways of moving the position, with and without `Trim`, and compare reads as well as copies.

Other independent differences on fresh streams are worth testing alongside the gap. After `Seek(1, Begin)`, `SetLength(0)` leaves position 1 instead of 0. `Seek(-4294967296L, Current)` succeeds at 0 instead of throwing. The current and end branches narrow before checking. `SetLength(2)` after disposal still creates two readable bytes via `ToArray()`. Block sizes 0 and −1 are accepted, then the first `WriteByte` fails with `DivideByZeroException` and `ArgumentOutOfRangeException` respectively.

## Two Base64 formats

[Base64EncodingOutputStream](../Redzen/IO/Base64EncodingOutputStream.cs) accepts ASCII or UTF-8 and emits four characters per three input bytes. It can hold back one or two bytes across writes.

**Why flushing leaves a partial group open.** Write the byte for `M` and call `Flush`. The call reaches the inner stream, but the encoder still holds `M`. A later write of `an` completes `Man` and produces `TWFu`. Disposing after just `M` calls `FlushComplete` and produces `TQ==` instead. The inner stream stays open by default. The encoder explicitly zeroes unused bytes in the last group because [SkipLocalsInit](../Redzen/AssemblyAttributes.cs) applies to stack storage.

The [encoder fuzzer](../Redzen.Tests/IO/Base64EncodingOutputStreamFuzzerTests.cs) compares whole and fragmented writes with `Convert.ToBase64String`. It reads the result after one disposal, leaving intermediate flushes and repeated disposal untested.

**Repeated disposal can append a second padded group.** With a fresh UTF-8 encoder over a memory stream, writing `M` and flushing left the inner length at 0 bytes. Disposing once raised it to 4 and disposing again to 8 (`TQ==TQ==`). The pending count remains set, so the second disposal calls `FlushComplete` with the same byte. With `leaveOpen: false`, the second disposal instead threw `ObjectDisposedException`.

The first disposal can also lose track of an owned stream. Use `new MemoryStream(Array.Empty<byte>())` as a writable, fixed-size destination, `Encoding.ASCII` and `leaveOpen: false`. Write one byte and dispose. The final write threw `NotSupportedException`. The encoder's `CanWrite` became false while the destination's remained true. The exception bypasses the call to close the inner stream. Preserve the write failure while honouring ownership.

[Base64Utils](../Redzen/IO/Base64Utils.cs) stores integers. It writes a 7-bit encoded count followed by that many 7-bit encoded integers, then converts only the written bytes to Base64. An empty list is `AA==`. The [round-trip tests](../Redzen.Tests/IO/Base64UtilsTests.cs) cover empty input, integer extremes and lengths around changes in count width.

**Confirmed decoding boundary.** `FromBase64String` receives `bytesWritten` from `TryFromBase64String` but wraps the entire rented array in a `MemoryStream`. `AQ==` decodes to a count of one with no integer. On .NET 8, rent three bytes from `ArrayPool<byte>.Shared`, set byte at index 1 to 7, return without clearing and immediately decode on the same thread. The result was `[7]`. Repeating with 42 gave `[42]`. Reuse varies. This input is outside the documented round trip, but the result should never come from a previous rental. The count also drives an allocation before the decoder checks whether that many values can fit. Each needs at least one byte. Limit reads to the decoded prefix and test incomplete multi-byte integers independently of the count check.
