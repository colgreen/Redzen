# File creation and data integrity

**Proposed** · No implementation agreed.

The [file constructor](../io.md#file-creation-can-truncate-the-destination) can destroy prior contents and fail, so it deserves attention first. [Histogram counts](../numerics.md#histograms-and-pooled-counts) come next because plausible-looking output can be wrong even for valid input. The [Base64](../io.md#two-base64-formats) and [block stream](../io.md#block-storage-and-stream-semantics) examples involve particular input or call sequences. This ordering reflects consequence and the examples available. There is no evidence here about frequency in downstream applications.

## First decision

Should the length overload of [FileByteArray](../../Redzen/IO/FileByteArray.cs) replace existing files, refuse them or offer both behaviours explicitly? What should survive if initialisation fails? Keeping today's successful overwrite behaviour and protecting existing contents during failure are separate concerns. Clarify them before changing file creation semantics.

## Possible checks after agreement

1. Use disposable paths, including one with known contents. Exercise lengths 0, 16,384, 16,385 and several blocks with a remainder. Verify the resulting length, zero fill, reopen behaviour and the agreed handling of a failed creation.
2. For histograms, check the exact total and per-bin counts independently of prior pool contents. Check that lookup and construction agree at the minimum, internal boundaries, maximum and for constant input. Make the pre-existing counter values deterministic in a regression check, since pool reuse can vary.
3. Clarify the expected response to truncated integer encodings, repeated encoder disposal and zero-byte writes beyond the end of a stream. Check valid round trips and compare the stream case with `MemoryStream`.

Each subject can be handled separately. For an agreed change, record the decision with its subject, add a focused regression and run the [relevant checks](../../AGENTS.md#checks-from-the-solution-root).
