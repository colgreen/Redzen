# Redzen terminology

## Randomness

- A **seed source** provides a starting value. A **source factory** creates a generator. A **random source** is the generator whose state advances as values are drawn. PRNG means pseudo-random number generator. See [RandomDefaults](../Redzen/Random/RandomDefaults.cs).
- A **sampler** turns draws into values from a distribution. A **stateless sampler** takes the source per call. The [Box-Muller sampler](random-and-sampling.md#what-stateless-means-for-box-muller) caches a spare sample between calls only when it owns its random source.
- **Unit interval** usually means `[0,1)` (includes zero, excludes one). **NonZero** means `(0,1]`. Check the [HighRes exception](random-and-sampling.md#from-a-seed-to-a-gaussian-sample). `Half`, `float` (Single) and `double` (Double) are different precisions with [different support](random-and-sampling.md#half-precision-on-the-legacy-generator).
- A **weight** gives an outcome's relative chance in a [discrete distribution](random-and-sampling.md#discrete-outcomes). All-zero weights give equal chances. A **label** is the integer returned for that outcome. It can differ from the weight's index. A **bin** counts observations in a [histogram interval](numerics.md#histograms-and-pooled-counts).

## Storage and order

- A **span** is a view of contiguous storage. A **rental** borrows an array from a pool. The logical length can be smaller than the capacity, and existing elements can retain earlier contents. See [rental lifetimes](collections-and-structures.md#rented-arrays-and-random-enumeration).
- **K**, **V** and **W** in [sorting](sorting.md) name the key and up to two accompanying values. **Parallel** here means the same permutation is applied to corresponding positions. **Stable** means equal keys retain their input order.
- A **run** is an ordered stretch of keys. TimSort merges neighbouring runs. **Galloping** uses an expanding search followed by binary search to locate a block of elements to move. **Work arrays** hold temporary merge data and can be passed by reference for reuse. See [TimSortUtils](../Redzen/Sorting/TimSortUtils.cs).
- In a [circular buffer](collections-and-structures.md#fixed-capacity-and-ids), **head** is newest and **tail** is oldest. In a [stack](collections-and-structures.md#views-of-existing-storage), **peek** reads the top and **poke** replaces it. Neither changes the count.
