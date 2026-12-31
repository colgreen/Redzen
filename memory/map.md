# Redzen subject map

Use the [summary](summary.md) for current work and [terminology](terminology.md) for shared definitions.

The [README project map](../README.md#redzen-project-map) introduces selected APIs by namespace. Its examples show how to [choose an operation with a discrete distribution](../README.md#choose-an-operation-by-weight) and [fill a rented buffer with Gaussian samples](../README.md#fill-a-buffer-with-gaussian-samples). The notes below connect the APIs to callers, decisions, tests and open questions.

| Subject | Where to follow it |
| --- | --- |
| Solution, tests, performance | [Build and package](build-and-package.md) explains the three projects, verification commands, benchmark selection and the test baseline. [TimSort notices](build-and-package.md#timsort-notices) compares the manifest, root licence and file headers. |
| Random | [Seeds and integer ranges](random-and-sampling.md#seeds-and-integer-ranges) follows the default generator, distinguishes Xoshiro variants and explains rejection sampling. See also [legacy Half behaviour](random-and-sampling.md#half-precision-on-the-legacy-generator). |
| Numerics.Distributions | [Gaussian sampling](random-and-sampling.md#from-a-seed-to-a-gaussian-sample) traces a draw to its tests. [Box-Muller](random-and-sampling.md#what-stateless-means-for-box-muller) covers cached pairs. [Discrete outcomes](random-and-sampling.md#discrete-outcomes) links weights, labels and validation to the generic maths helpers. |
| Numerics and root maths | [Histograms](numerics.md#histograms-and-pooled-counts) covers bin ownership, lookup and stale counts. [Numerical helpers](numerics.md#how-the-numerical-helpers-fit-together) connects vector and scalar code, rounding and floating-point checks. See also [PrimeUtils boundaries](numerics.md#prime-helper-boundaries). |
| Sorting | [Sort choice](sorting.md#choosing-a-sort) distinguishes stable ordering, two payloads and deliberate tie randomisation. [Following a sort](sorting.md#following-a-three-span-sort) explains stack sizing. [Workspace reuse](sorting.md#reusing-workspace) affects allocation measurements. |
| IO | [File creation](io.md#file-creation-can-truncate-the-destination) covers the overwrite hazard. [Streams](io.md#block-storage-and-stream-semantics) compares block storage with MemoryStream. [Base64](io.md#two-base64-formats) separates byte-stream finalisation from framed integer decoding. |
| Buffers, Collections, Linq | [Live views](collections-and-structures.md#views-of-existing-storage) covers list and stack operations. [Rented storage](collections-and-structures.md#rented-arrays-and-random-enumeration) covers disposal, random enumeration and the empty range. |
| Structures | [Circular buffers and IDs](collections-and-structures.md#fixed-capacity-and-ids) covers eviction, lookup, rolling sums and exhaustion. [Compact storage](collections-and-structures.md#compact-representations) explains bit arrays, integer chunks and decimal scale. |

## Other root utilities

[SearchUtils.BinarySearch](../Redzen/SearchUtils.cs) accepts a comparison between element and lookup types. With duplicates, it can return any matching index. On a miss, complement the result with `~` to recover the insertion index. [SpanUtils](../Redzen/SpanUtils.cs) compares contents and shuffles in place. It appears in both the [stream fuzzer](../Redzen.Tests/IO/MemoryStreamFuzzer.cs) and [sorting helpers](../Redzen/Sorting/SortUtils.cs). [VariableUtils](../Redzen/VariableUtils.cs) swaps two values by reference.
