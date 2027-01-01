# Files, streams and Base64

## File creation and replacement

**Decision · 31 December 2026.** The owner chose replacement on success and preservation of the original if initialisation fails. [FileByteArray](../Redzen/IO/FileByteArray.cs) validates the length, writes zeroes in blocks of at most 16,384 bytes to a new sibling file, flushes it and moves it over the destination. Keeping the handle open across the rename avoids a second open that could fail after replacement. On Windows the handle permits renaming and deletion while denying other reads and writes. The path-only overload still opens an existing file exclusively.

Replacement needs space for both files and permission to create and rename in the directory. It replaces the directory entry, so callers should not rely on retaining the original file identity or metadata. This protects against initialisation errors. It gives no power-loss guarantee.

**Regression at `e46e3d1`.** `FileMode.Create` truncated a disposable file before a 16,385-byte write from a 16,384-byte buffer failed. A negative length also truncated before throwing. On Windows failed constructors kept the handle until finalisation. [FileByteArrayTests](../Redzen.Tests/IO/FileByteArrayTests.cs) covers new and existing files at block boundaries, invalid lengths, indexed access after replacement, failed moves and cleanup. On a locked Windows destination, replacement failed, the original three bytes survived and no staging file remained.

The path-only constructor now rejects lengths above `int.MaxValue` with `IOException` and closes the handle. A separate Windows check used a fresh sparse file under `tmp/`. Set length to 2,147,483,647 and read the last byte, then extend by one, check rejection and immediately reopen exclusively. Both boundaries passed without writing gigabytes.

## Block storage and stream semantics

[MemoryBlockStream](../Redzen/IO/MemoryBlockStream.cs) adds blocks (8,192 bytes by default) so growth can avoid recopying all the previous bytes. Position and length are separate 32-bit fields. Shortening the stream can leave allocated blocks in place. `Trim` releases excess blocks, extension clears any gap before exposing new bytes, and `ToArray` copies the logical contents regardless of position.

[StreamHelper](../Redzen/IO/StreamHelper.cs) uses that stream in `ReadToByteArray`. Its `Read` loops over short reads until the span fills or the stream ends. `ReadFill` throws on an early end.

The [README project map](../README.md#redzen-project-map) lists [NonClosingStream](../Redzen/IO/NonClosingStream.cs) under `Redzen.IO`. Closing the wrapper flushes the underlying stream and leaves it open. Commit `ca7e836` renamed the wrapper from `NonClosingStreamWrapper`.

**Batch 2.** Seeking or setting position alone does not allocate. All write paths, including zero-byte writes, ensure the logical contents are backed by storage. An empty write after `Seek(1, Begin)` now yields a single zero byte, matching `MemoryStream`. Setting length also clamps a position past the end when the length is unchanged.

[MemoryBlockStreamTests](../Redzen.Tests/IO/MemoryBlockStreamTests.cs) compares 100,000 operations over ten seeded stream pairs. Each pair gets a new [fuzzer](../Redzen.Tests/IO/MemoryStreamFuzzer.cs). It uses a [discrete distribution](random-and-sampling.md#discrete-outcomes) to select operations. Choosing a target and then a seek origin covers backward movement, end-relative seeks and gaps. The earlier branch never reached `SeekOrigin.End`. The expanded fuzzer caught a read mismatch before the fix.

**Test coverage · 1 January 2027.** The fuzzer compares reads as they happen and checks contents and position every 100 operations. Its single-buffer calls use the span overloads. `ArraySlicesAcrossBlocks` exercises both three-argument array overloads with one-, two- and three-byte blocks. Distinct bytes around the destination slice expose unintended writes, including on a short read at EOF. Other tests check rejected array arguments, invalid seek origins and access after disposal. Release coverage on .NET 8.0.34 reached all 176 executable lines and all reported branches in `MemoryBlockStream`.

An independent check matched `MemoryStream` on 6,312 combinations. For block size `b` in 1, 2, 3, 5, 8, 17, 31, 256 and 8,192, write `3b+2` non-zero bytes. Independently choose a truncation length and a seek target from the distinct values in `{0, 1, b-1, b, b+1, 2b-1, 2b, 2b+1, 3b, 3b+2}`. With and without `Trim` after truncation, seek relative to the end and write 0, 1, `b+1` or `2b+1` bytes from array offset 3. Read back from one byte before the target (or zero) into array offset 5. Compare counts, complete destination arrays, position, length and contents.

**Exception differences on .NET 8.** For a four-byte buffer, offset 3 and count 2, both array overloads throw `ArgumentException` as on `main` at `358c4d4`. `MemoryStream` throws `ArgumentOutOfRangeException` for `count`. After disposal, Redzen rejects `SetLength(0)` with the documented `ObjectDisposedException` and preserves the contents. `MemoryStream` throws `NotSupportedException`. The old Redzen implementation allowed the truncation.

### Truncated bytes can reappear

**Before batch 2 on .NET 8.** For each row, write `[1,2,3,4]` to a fresh stream, call `SetLength(1)`, then `Seek(3, SeekOrigin.Begin)`. Compare `ToArray()` in order.

| Final operation | `MemoryBlockStream(2)` | `MemoryStream` |
| --- | --- | --- |
| Write 9 via `WriteByte`, an array slice or a span | `[1,2,3,9]` | `[1,0,0,9]` |
| Write an empty array slice or span | `[1,2,3]` | `[1,0,0]` |
| `SetLength(4)` | `[1,0,0,0]` | `[1,0,0,0]` |

The regression checks now match the right column. Both positioning methods are covered, with and without `Trim`.

In the first row, `ZeroFillGap` clears offsets 1 and 2 before the write stores 9 at offset 3. In the last row, `SetLength(4)` also clears offset 3. [MemoryBlockStream](../Redzen/IO/MemoryBlockStream.cs) clears only the portion of the gap in retained blocks. It allocates any new blocks afterwards because they already contain zeroes.

**Stream limits.** A current-relative seek of −4,294,967,296 used to succeed because of an early cast. Seeks now check the full 64-bit result before changing position. Invalid block sizes are rejected at construction. `SetLength` on a closed stream throws `ObjectDisposedException` like the other mutating methods. `ToArray` can still copy the final contents.

## Two Base64 formats

[Base64EncodingOutputStream](../Redzen/IO/Base64EncodingOutputStream.cs) accepts ASCII or UTF-8 and emits four characters per three input bytes. It can hold back one or two bytes across writes.

**Why flushing leaves a partial group open.** Write the byte for `M` and call `Flush`. The call reaches the inner stream, but the encoder still holds `M`. A later write of `an` completes `Man` and produces `TWFu`. Disposing after just `M` calls `FlushComplete` and produces `TQ==` instead. The inner stream stays open by default. The encoder explicitly zeroes unused bytes in the last group because [SkipLocalsInit](../Redzen/AssemblyAttributes.cs) applies to stack storage.

**Batch 2.** The encoder marks itself closed before attempting the final group. Disposing twice after writing `M` previously produced `TQ==TQ==` or threw when the inner stream had already closed. [Regression tests](../Redzen.Tests/IO/Base64EncodingOutputStreamTests.cs) cover partial groups, intermediate flushes and both ownership modes. A final write to a fixed-size empty memory stream throws `NotSupportedException`. An owned stream still gets closed and a second disposal does not retry that write. The [encoder fuzzer](../Redzen.Tests/IO/Base64EncodingOutputStreamFuzzerTests.cs) checks whole and fragmented writes against `Convert.ToBase64String`.

[Base64Utils](../Redzen/IO/Base64Utils.cs) stores integers. It writes a 7-bit encoded count followed by that many 7-bit encoded integers, then converts only the written bytes to Base64. An empty list is `AA==`. The [round-trip tests](../Redzen.Tests/IO/Base64UtilsTests.cs) cover empty input, integer extremes and lengths around changes in count width.

**Decoding boundary fixed in batch 2.** `FromBase64String` limits the stream to `bytesWritten` and checks that the count can fit in the remaining bytes before allocating. Missing or malformed counts and values now raise `ArgumentException` for `s`, like invalid Base64. In the original decoder `AQ==` supplied a count of one and no value. Renting three bytes on the same thread, setting byte 1 to 7 or 42 and returning them without clearing could make that input decode as `[7]` or `[42]`. The regression tests cover the missing value and `AYA=`, where the final integer starts but never finishes.
