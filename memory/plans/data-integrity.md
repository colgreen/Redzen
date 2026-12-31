# File creation and data integrity

**In progress · 31 December 2026.** The [release batches](release-bugfixes.md#batches) set the working order.

## File creation

**Agreed and implemented in batch 1.** Replace on success and preserve the original if initialisation fails. The [file creation notes](../io.md#file-creation-and-replacement) explain the trade-offs and the checks for existing files, immediate reopening and length limits.

## Streams and Base64

**Implemented in batch 2.** Check [stream gaps](../io.md#truncated-bytes-can-reappear) against `MemoryStream`, preserve valid round trips, reject incomplete integer encodings and [finalise each encoder once](../io.md#two-base64-formats).

## Remaining checks

For histograms, check the exact total and per-bin counts independently of prior pool contents. Check that lookup and construction agree at the minimum, internal boundaries, maximum and for constant input. Exercise repeated builds and disposal as well as dirty pooled counters.
