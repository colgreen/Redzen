# File creation and data integrity

**For review · 1 January 2027.** These checks support the [release review](release-bugfixes.md#first-pass). The file, stream and histogram fixes can be assessed separately.

**Data loss risk.** On `main` the [file constructor](../io.md#file-creation-can-truncate-the-destination) can truncate an existing file and then fail. Use disposable files for all reproductions.

## File replacement

For [FileByteArray](../../Redzen/IO/FileByteArray.cs), the owner chose to replace the destination on success and preserve the original if initialisation fails. Review candidate `5354a3b` separately. Check temporary space, directory permissions, file identity and handle lifetime before adopting the implementation.

## Possible checks after agreement

1. Use disposable paths, including one with known contents. Exercise lengths 0, 16,384, 16,385 and several blocks with a remainder. Verify the resulting length, zero fill, reopen behaviour and the agreed handling of a failed creation.
2. For [histograms](../numerics.md#histograms-and-pooled-counts), seed the rented counters deterministically and check the exact total and per-bin counts. Separately, check that lookup and construction agree at the minimum, internal boundaries, maximum and for constant input.
3. Clarify the expected response to truncated [Base64 integers](../io.md#two-base64-formats), repeated encoder disposal and zero-byte writes beyond the end of a [block stream](../io.md#block-storage-and-stream-semantics). Check valid round trips and compare the stream case with `MemoryStream`.

Each subject can be handled separately. For an agreed change, record the decision with its subject, add a focused regression and run the [relevant checks](../../AGENTS.md#checks-from-the-solution-root).
