# Redzen subject map

Use the [summary](summary.md) for current work and [terminology](terminology.md) for shared definitions.

The [17.0.0 release checks](build-and-package.md#redzen-1700) cover the package and changes for consumers. For background, the [archived bug plan](plans/archive/release-bugfixes.md#batches) groups findings and results in eight batches. The [baseline](build-and-package.md#single-package-release-baseline) identifies the reviewed build.

The [README project map](../README.md#redzen-project-map) introduces selected APIs by namespace. Its examples show how to [choose an operation with a discrete distribution](../README.md#choose-an-operation-by-weight) and [fill a rented buffer with Gaussian samples](../README.md#fill-a-buffer-with-gaussian-samples). The notes below connect the APIs to callers, decisions, tests and open questions.

| Subject | Where to follow it |
| --- | --- |
| Solution, tests, performance | [Build and package](build-and-package.md) explains verification and [benchmark setup checks](build-and-package.md#benchmark-setup-findings). [TimSort notices](build-and-package.md#timsort-notices) compares the manifest, root licence and file headers. |
| Random | [Seeds and integer ranges](random-and-sampling.md#seeds-and-integer-ranges) follows the default generator, Xoshiro variants and rejection sampling. See [range boundaries](random-and-sampling.md#range-boundaries) and [legacy Half and byte fills](random-and-sampling.md#half-precision-on-the-legacy-generator). |
| Numerics.Distributions | [Gaussian sampling](random-and-sampling.md#from-a-seed-to-a-gaussian-sample) traces a draw to its tests. [Box-Muller](random-and-sampling.md#what-stateless-means-for-box-muller) covers cached pairs. [Uniform bounds](random-and-sampling.md#uniform-bounds) explains when bounds are checked. [Discrete outcomes](random-and-sampling.md#discrete-outcomes) connects labels to [weight normalisation](random-and-sampling.md#finite-weights-can-produce-invalid-distributions). |
| Numerics and root maths | [Histograms](numerics.md#histograms-and-pooled-counts) covers bin ownership, lookup and stale counts. [Numerical helpers](numerics.md#how-the-numerical-helpers-fit-together) covers rounding and [overflow and scalar agreement](numerics.md#overflow-and-scalar-agreement). See also [compensated sums and means](compensated-sums.md) and [PrimeUtils boundaries](numerics.md#prime-helper-boundaries). |
| Sorting | [Sort choice](sorting.md#choosing-a-sort) explains stability and tie randomisation. [Following a sort](sorting.md#following-a-three-span-sort) covers stack sizing. Check [overlap and input restrictions](sorting.md#input-restrictions-and-mutation) before [reusing workspace](sorting.md#reusing-workspace). |
| IO | [File creation](io.md#file-creation-and-replacement) covers replacement and failure handling. [Streams](io.md#block-storage-and-stream-semantics) compares block storage with MemoryStream, including [truncation](io.md#truncated-bytes-can-reappear). [Base64](io.md#two-base64-formats) separates byte-stream finalisation from framed integer decoding. |
| Buffers, Collections, Linq | [Live views](collections-and-structures.md#views-of-existing-storage) covers list and stack operations. [Rented storage](collections-and-structures.md#rented-arrays-and-random-enumeration) covers disposal, random enumeration and the empty range. |
| Structures | [Circular buffers and IDs](collections-and-structures.md#fixed-capacity-and-ids) covers [rejected enqueues](collections-and-structures.md#ring-state-after-removal-or-rejection), rolling sums and exhaustion. [Compact storage](collections-and-structures.md#compact-representations) explains bit arrays, integer chunks and [fixed-point ordering and parsing](collections-and-structures.md#fixed-point-ordering-and-parsing). |

## Other root utilities

[SearchUtils.BinarySearch](../Redzen/SearchUtils.cs) accepts a comparison between element and lookup types. With duplicates, it can return any matching index. On a miss, complement the result with `~` to recover the insertion index. [SpanUtils](../Redzen/SpanUtils.cs) compares contents and shuffles in place. It appears in both the [stream fuzzer](../Redzen.Tests/IO/MemoryStreamFuzzer.cs) and [sorting helpers](../Redzen/Sorting/SortUtils.cs). [VariableUtils](../Redzen/VariableUtils.cs) swaps two values by reference.
