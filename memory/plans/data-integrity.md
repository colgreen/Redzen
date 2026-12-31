# File creation and data integrity

**In progress · 31 December 2026.** The [release batches](release-bugfixes.md#batches) set the working order.

## File creation

**Agreed and implemented in batch 1.** Replace on success and preserve the original if initialisation fails. The [file creation notes](../io.md#file-creation-and-replacement) explain the trade-offs and the checks for existing files, immediate reopening and length limits.

## Remaining checks

1. For histograms, check the exact total and per-bin counts independently of prior pool contents. Check that lookup and construction agree at the minimum, internal boundaries, maximum and for constant input. Make the pre-existing counter values deterministic in a regression check, since pool reuse can vary.
2. Clarify the expected response to truncated integer encodings, repeated encoder disposal and zero-byte writes beyond the end of a stream. Check valid round trips and compare the stream case with `MemoryStream`.

Each subject can be handled separately. For an agreed change, record the decision with its subject, add a focused regression and run the [relevant checks](../../AGENTS.md#checks-from-the-solution-root).
