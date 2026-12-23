# J2Net collection behaviour specification

This document describes, in plain terms, the **externally observable behaviour** that J2Net's `HashMap`, `LinkedHashMap`,
`HashSet`, `LinkedHashSet`, `ConcurrentHashMap`, `PriorityQueue`, `Random` and `WeakHashMap` must reproduce. Observable
behaviour here means what a Java program can see: iteration order, `toString`, sizes, values returned, exceptions,
and the order in which user callbacks run.

The rules were obtained from the JVM itself and are not a description of anyone's source code:

- **Black-box probes** print iteration order after chosen operation sequences.
- **Grey-box probes** run on the stock JDK 25 (`openjdk 25.0.5.1`) with `--add-opens java.base/java.util=ALL-UNNAMED`.
  They read the live object graph through reflection: table length, per-bucket chain order, and the colour and shape of
  red-black bins. This is observation of runtime state, the same as a debugger shows. No JDK source was read; the
  container has no `src.zip`.

Each rule below names the probe output that confirms it. The probes are in `probes/`, and their outputs are in
`probes/out/`. Rules are stated as a model: an implementation may use any internal representation, as long as the same
operation sequence yields the same observable results. The rewrite in `src/J2Net.Runtime/ShimHash.cs`,
`ShimChm.cs`, `ShimColl.cs` (PriorityQueue) and `ShimColl2.cs` (Random, WeakHashMap) was written from this document.

Terminology used below:

| Term | Meaning |
|---|---|
| spread(h) | `h XOR (h >>> 16)`, applied to the key's `hashCode()`. A `null` key has spread hash 0. |
| bucket of a key | `spread(h) AND (capacity − 1)`. The capacity is always a power of two. |
| bucket order | For each bucket, the sequence its entries are visited in during iteration. |
| pow2ceil(x) | The smallest power of two ≥ x, where x ≤ 1 gives 1. |

---

## 1. HashMap

### 1.1 Iteration order

Iteration visits buckets in ascending index order, and inside a bucket it follows the bucket order. The key set, the
values collection, the entry set, `forEach`, `toString`, `hashCode`, `equals` and `replaceAll` all use this order.

### 1.2 Capacity and growth

Confirmed by `ProbeSize`: `HM default`, `HM(c)`, `HM(c,lf)`, `copy`.

- **No table until first insert.** A new map has no table. The first insertion creates one.
  - The default constructor gives capacity 16.
  - `new HashMap(c)` or `new HashMap(c, lf)` gives capacity pow2ceil(c), so `c = 0` gives 1.
- **Threshold on creation.** When a table is created, its threshold is ⌊capacity × lf⌋, computed in 32-bit float. The
  default load factor is 0.75.
- **When it grows.** After an insertion that adds a mapping, if the size is greater than the threshold, the capacity
  doubles.
  - If the old capacity was at least 16, the new threshold is twice the old threshold.
  - Otherwise, the new threshold is ⌊new capacity × lf⌋.
  - These two rules differ for load factors such as 0.6: at capacity 32 the threshold is 18, not 19. See
    `HM(1,0.6)`: growth at sizes 10, 19, 37.
- **Very small thresholds.** A threshold of 0 (for example, capacity 1 with lf 0.75) means the first insertion
  immediately grows the table to 2.
- **Treeify request in a small table.** When a bucket reaches the treeify point (see 1.4) and the capacity is below 64,
  the table doubles instead of treeifying.
  - This happens before the size check of the same insertion, so one `put` can double the table twice. See `HM collide(16)
    put`: the 9th collision gives 32, and the 10th gives 64.
- **Copy constructor and `clone`.** `new HashMap(map)` with s mappings, and `clone()`, create the table with capacity
  pow2ceil(⌈s / lf⌉), computed in double. Then they insert the source's entries in the source's iteration order.
  - So s = 12 gives 16, and s = 13 gives 32.
  - A clone can therefore have a different order from the original (`ProbeOrder` 10).
- **`putAll` into a map with no table.** The pending capacity becomes pow2ceil(⌈s / lf⌉) if that exceeds the pending
  capacity, so `new HashMap(64).putAll(49 entries)` gives 128.
- **`putAll` into a map with a table.** While s > threshold, the table doubles. Then the entries are inserted one by one,
  with normal growth.
- **`HashMap.newHashMap(n)`.** Same as `new HashMap(⌈n / 0.75⌉)`.
- **`clear()`.** Keeps the current capacity (`after clear cap=256`).
- **`compute`, `computeIfAbsent` and `merge`** check growth **before** inserting.
  - If the size is already greater than the threshold when the call starts, or there is no table yet, the table grows
    (or is created) first.
  - These calls never grow after inserting. So with the default capacity, the 14th mapping added by `computeIfAbsent` is
    the one that sees capacity 32 (`cia: size14->32`).
  - The pre-check happens even if the function then returns `null` and nothing is added.

### 1.3 Bucket order for plain (list) buckets

Confirmed by `ProbeOrder` 1 and 2.

- **Where new mappings go.**
  - `put`, `putIfAbsent` and the copy or `putAll` paths append a new mapping at the **end** of its bucket.
  - `computeIfAbsent`, `compute` and `merge` insert a new mapping at the **front** of its bucket when the bucket is a
    list. In `ProbeOrder` 1, the chain reads `12,11,10,0,1,2,3,13`.
- **Existing keys.** Updating the value of an existing key does not move it.
- **Removal.** Removing a mapping unlinks it and keeps the others in order.
- **Growth splits each bucket into two:** the mappings whose spread hash has the new bit clear stay at index i, and those
  with it set go to index i + old capacity. Each half keeps its previous relative order.

### 1.4 Tree buckets

Confirmed by `ProbeOrder` 3–6 and `ProbeSize` `HM collide`.

**When a bucket becomes a tree.**
- `put`-style insertion appends to a list bucket that already holds **8** entries (it now has 9). The same applies to
  `computeIfAbsent`, `compute` or `merge` adding to a list bucket that already holds **7** (it now has 8).
- If the capacity is ≥ 64, the bucket becomes a tree bucket. Otherwise the table doubles (1.2).
- Entry objects previously handed out for that bucket become detached. `setValue` on them no longer affects the map
  (`ProbeOrder` 6).

**Tree ordering key.** Inside a tree bucket, entries form a red-black search tree ordered by:
1. The spread hash, compared as a signed int.
2. If equal, natural order. This applies only when both keys have the same class and that class is "self-comparable":
   `String`, the boxed primitives, `BigInteger`, `BigDecimal`, `UUID`, or a class that directly declares
   `implements Comparable<ItsOwnClass>`. A result of 0 counts as undecided.
3. If still undecided, the class names compared as strings. If those are equal too, the identity hash codes, where
   smaller-or-equal goes left. This last step is per-run random on the JVM too, so it is not a conformance target.

**Red-black rules.** The tree uses the classic red-black insertion and deletion rebalancing (CLRS). The colours and
shapes printed by `ProbeOrder` 3 and 4 are the reference: for example, the 9 sequential keys produce
`((0b 1r 2b) 3b (4b 5r (6r 7b 8r)))`.

When a node with two children is deleted, its in-order successor takes its place and its colour, and the rebalancing
runs from the successor's old position.

**Bucket order of a tree bucket.** A tree bucket still has a bucket order, a doubly linked sequence, and that sequence is
what iteration follows:
- **On conversion,** the sequence is the old list order, with the tree's root moved to the front.
- **On insert into the tree** (`put` or `compute` style alike), the new entry is placed in the sequence **immediately
  after its tree parent**, and then the root is moved to the front.
- **On removal through the map** (`remove`, `compute` returning null, and so on), the entry is unlinked from the
  sequence. The tree is rebalanced, and the (possibly new) root is moved to the front.
- **On removal through an iterator** (`Iterator.remove`), the entry is unlinked and the tree rebalanced, but the root is
  **not** moved. The bucket is also never converted back to a list (`ProbeOrder` 4 `itremove`: `ROOT-NOT-FIRST`).

**Back to a list on removal.** This is decided by the shape **before** the removal: if the root has no right child, or
no left child, or its left child has no left child, the bucket becomes a plain list in its current sequence order, with
fresh entry objects, and the entry is then removed from that list. This applies only to removal through the map, not
through an iterator.

**Splitting a tree bucket on growth.** The sequence is split into the low and high halves, keeping order. For each
non-empty half:
- With ≤ 6 entries, it becomes a plain list (fresh entry objects).
- Otherwise, if the other half is non-empty, it becomes a new tree built by inserting its entries in sequence order,
  with the root then moved to the front.
- If the other half is empty, the existing tree is kept as it is, with the same shape and the same sequence
  (`ProbeOrder` 5).

**Building a tree from a list.** The entries are inserted in list order, then the root is moved to the front of the
sequence.

### 1.5 Iterators, views, `forEach`

- **Structural modifications** are the ones that change the mapping set, plus `clear` and access-order moves (2.1).
  Value updates are not structural.
- **Fail-fast iterators.** An iterator precomputes the next entry. `hasNext()` only checks whether that precomputed
  entry exists.
  - `next()` throws `ConcurrentModificationException` if a structural modification happened that the iterator did not
    make itself.
  - `remove()` without a preceding `next()` throws `IllegalStateException`.
- **`forEach` and `replaceAll`** walk the table and then throw `ConcurrentModificationException` at the end if the map
  was structurally modified during the walk.
- **`HashSet`** is a view over a `HashMap`, and `LinkedHashSet` over a `LinkedHashMap`. Their constructors from a
  collection of size s use capacity pow2ceil(⌈max(s, 12) / 0.75⌉) (`HS(coll)`, `LHS(coll)`). Then they add the
  elements in the collection's order.
- **Entry objects** compare by key and value. Their hash code is `hash(key) ^ hash(value)`, and `toString` is
  `key=value`.

## 2. LinkedHashMap

### 2.1 Order

- **Iteration order** is the sequence of entries kept in addition to the buckets.
- **In insertion-order mode,** a new mapping is appended at the end of that sequence, and re-inserting an existing key
  does not move it.
- **In access-order mode** (`new LinkedHashMap(cap, lf, true)`), these operations move an existing entry to the end
  (`ProbeOrder` 7):
  - `get`, `getOrDefault` (when the key is present);
  - `put`, `putIfAbsent`, `replace` (both forms), `computeIfAbsent`, `computeIfPresent`, `compute` and `merge` on an
    existing key;
  - `putAll`, which uses put.

  These do **not** move entries: `containsKey`, iteration, `Entry.setValue`, `forEach`, `replaceAll`, and
  `remove(key, value)` when the value does not match (`HashFuzz` seed 0). Each move is
  a structural modification.
- **Bucket changes keep the sequence.** When a bucket is converted to or from a tree, or split, the sequence position of
  each mapping is unchanged.

### 2.2 `removeEldestEntry`

After every operation that **adds** a mapping (`put`, `putIfAbsent`, `computeIfAbsent`, `compute`, `merge`, `putAll`),
`removeEldestEntry(eldest)` is called with the first entry of the sequence, while the new size is still visible.

If it returns true, that eldest mapping is removed. It is **not** called by the copy constructor (`ProbeOrder` 8:
`log=[a@1, a@2, a@3, a@4, b@4, ...]`, `ctor log=[]`).

### 2.3 Sequenced methods

`firstEntry`, `lastEntry`, `pollFirstEntry` and `pollLastEntry` return snapshot entries, or `null` if the map is empty.
Their `setValue` throws `UnsupportedOperationException("not supported")`.

## 3. ConcurrentHashMap

Confirmed by `ProbeSize` (CHM rows) and `ProbeChm`.

### 3.1 Hash, buckets and iteration order

- **Hash and buckets.** The spread hash is `(h XOR (h >>> 16)) AND 0x7fffffff`. Iteration visits buckets in ascending
  order (but see 3.5 for growth during iteration).
- **Insertion position.** `put`, `putIfAbsent`, `computeIfAbsent`, `compute` and `merge` all **append** to a list bucket
  (`ProbeChm` 1).

### 3.2 Capacity

- **No table until first insert.** Default capacity is 16. Every insert-capable call creates the table, even when it
  ends up adding nothing: `put`, `putIfAbsent`, `computeIfAbsent`, `computeIfPresent`, `compute` and `merge`. So
  `computeIfPresent` on a fresh empty map makes the next `putAll` presize (found by `ChmFuzz` seed 211). Removal and
  `clear` do not create it.
- **`new CHM(c, lf, level)`.** First c becomes max(c, level). The capacity is then pow2ceil(trunc(1 + c / lf)), computed
  in double and then truncated as a long. Examples:
  - `CHM(11)` gives 16 and `CHM(12)` gives 32;
  - `CHM(16, 0.5)` gives 64 and `CHM(16, 0.5, 64)` gives 256.
- **When it grows.** The "control size" of a table of capacity n is n − n/4.
  - The table doubles when, **after** an insertion, the count is **≥** the control size. The default map therefore
    grows at size 12, not 13.
  - A capacity-1 table has control size 1.
- **`putAll(m)` on a map that has a table:** first a presize request for (current size + m.size()), then the entries are
  put one by one. On a map with no table, it just puts.
- **Presize request for x.** Let target = pow2ceil(x + x/2 + 1). While the control size < target, the table doubles.
- **Copy constructor.** `new CHM(m)` is `new CHM(m.size())` followed by `putAll(m)`, so it has no presize
  (`CHM copy` rows).
- **Treeify in a small table.** A bucket that reaches the treeify point in a table of capacity < 64 makes a presize
  request for 2 × capacity instead. For 16 this grows to 128, and for 32 to 256 (`CHM collide`).

### 3.3 Growth: how bucket order changes

The old table's buckets are processed from the highest index to 0. For each list bucket (`ProbeChm` 2):
1. Find the longest suffix of the chain whose entries all go to the same half (low: new bit clear; high: set). That
   suffix moves as a block, in its order.
2. Every entry before that suffix is **pushed onto the front** of its half's new chain, in chain order. Their relative
   order therefore reverses in front of the suffix.

For example, low/high pattern `L H L H L L` over entries 0..5 gives low `2,0,4,5` and high `3,1`.

New entry objects are created for the pushed entries. The suffix entries are reused, and old chains are not mutated, so
an iterator inside an old chain can finish it.

For a tree bucket, the sequence is split into low and high halves, appending and keeping order. For each half:
- With ≤ 6 entries, it becomes a list.
- Otherwise, if the other half is non-empty, it becomes a new tree built in sequence order.
- Otherwise the old tree bucket is reused unchanged.

### 3.4 Tree buckets

- **When a bucket becomes a tree.** Adding to a list bucket that already holds **8** entries (it now holds 9) treeifies
  it when the capacity is ≥ 64. This holds for every insertion method.
- **Ordering and rebalancing.** The tree ordering key and the red-black rules are the same as for `HashMap` (1.4).
- **Sequence order.** The sequence keeps the list order on conversion. The root is never moved to the front, and **a
  new entry is placed at the front of the sequence** (`ProbeChm` 3).
- **Removal.** Removal, including through an iterator, unlinks the entry from the sequence. If the root has no right
  child, or no left child, or its left child has no left child (checked before the removal), the bucket becomes a list
  in sequence order. Otherwise the tree is rebalanced (`ProbeChm` 3, 7).

### 3.5 Iteration (weakly consistent)

Iterators never throw `ConcurrentModificationException`. An iterator remembers the table it started on (the
**base table**, capacity B), and it **prefetches** the next entry (`ProbeChm` 5, 6).

- **When the next entry is found.** At creation and after each `next()`, the iterator locates the following entry. So
  an entry that was prefetched is still returned even if it was removed in the meantime. Its key is fixed, and its value
  is read when `next()` returns it.
- **Walking a bucket.** Inside a bucket it follows the chain or tree sequence from where it is.
- **Moving to the next bucket.** The bucket slot is read only when the iterator gets there.
  - It visits base positions 0..B−1.
  - When the slot it reads in a table T (capacity L) has been moved to a larger table T′ by growth, it visits position p
    and then p + L of T′, recursively, so moves into T″ nest in the same way, before returning to the next position of
    T.
  - With two growths during one iteration this produces the order p, p + 2L, p + L, p + 3L.
- **Iterator `remove()`** removes the last returned key from the map.
- **Entries.** Entries handed out by entry iterators are snapshots `(key, value)`. Their `setValue` writes through with
  `put`.

## 4. PriorityQueue

Confirmed by `ProbeMisc` `pq`.

### 4.1 Heap layout and basic operations

The queue is an array laid out as a binary min-heap: the children of i are 2i+1 and 2i+2, under the comparator or the
natural order. Iteration, `toString` and `toArray` follow array order.

| Operation | Behaviour |
|---|---|
| **Sift up** of element x from position i | Repeatedly compare x with the parent and stop when x ≥ parent. Otherwise the parent moves down. |
| **Sift down** of element x from position i | Pick the left child, unless the right child exists and is **strictly** smaller than the left. Stop when x ≤ the picked child. |
| `offer` / `add` | Append, then sift up. `addAll` offers each element in turn. |
| `poll` | Take position 0, move the last element to position 0, and sift it down. |
| **removeAt(i)** | Move the last element into i (unless i was last) and sift it down. If it did not move, sift it up. When it moved up, the operation reports that element as "moved up". |
| `remove(o)` | removeAt at the first position whose element `equals` o. |

**Bulk removal** (`removeIf`, `removeAll`, `retainAll`): the condition is evaluated once per element, in array order.
The survivors are compacted, keeping their array order, and the whole array is then heapified as in 4.2. Even when
nothing is removed, the call still counts as a modification (`PqFuzz`).

**Comparator arguments.** User comparators are called as `compare(new, parent)` when sifting up, and as
`compare(left, right)` then `compare(x, child)` when sifting down.

### 4.2 Construction from a collection

- From a `SortedSet` or a `PriorityQueue`: take its comparator and copy its elements in its iteration order, without
  re-heaping.
- From anything else: copy the elements, then heapify by sifting down each position from ⌊n/2⌋−1 down to 0.

`ProbeMisc` shows `heapify [0, 1, 3, 2, 5, 4, 7, 9, 6, 8]` for the input 9..0.

### 4.3 Iterator

The iterator walks array positions with a cursor. If its `remove()` causes an element to be "moved up" (4.1), that
element goes into a FIFO side list and is returned after the array walk ends. Otherwise the cursor steps back by one.
Removing a side-list element removes it from the queue by identity. See `pq it seen 0 10 1 2 11 12 4 3 13 14 15 16 7 6 5`.

## 5. Random

This section is public specification. The `java.util.Random` Javadoc states the algorithm as code. The rules below are
verified by `ProbeMisc` `rnd`.

### 5.1 Core generator

- **State and seeding.** The state is 48 bits. `setSeed(s)` sets the state to `(s XOR 0x5DEECE66D) mod 2^48`.
- **`next(bits)`.** Sets the state to `(state × 0x5DEECE66D + 0xB) mod 2^48` and returns the top `bits` bits as a
  signed int.

### 5.2 Derived methods (as documented in the Javadoc)

| Method | Definition |
|---|---|
| `nextInt()` | `next(32)` |
| `nextLong()` | `(next(32) << 32) + next(32)` |
| `nextBoolean()` | `next(1) != 0` |
| `nextFloat()` | `next(24) / 2^24` |
| `nextDouble()` | `((next(26) << 27) + next(27)) × 2^-53` |
| `nextBytes` | Fills bytes from successive `nextInt()` values, low byte first, 4 bytes per int. |
| `nextInt(bound)` | For a power-of-two bound: `(bound × next(31)) >> 31`. Otherwise draw r = `next(31)`, take m = r mod bound, and redraw while `r − m + (bound−1)` overflows. |
| `nextGaussian()` | The polar method with a cached second value, as documented. It uses `StrictMath.log`, whose results are defined as fdlibm's. A correctly rounded log differs from fdlibm in about 7% of the inputs this method produces, so an fdlibm-equivalent log is required. It was verified on 415,752 inputs. |

### 5.3 Range methods

The range methods were checked against the probe outputs:

- **`nextInt(origin, bound)`** draws r = `nextInt()`.
  - If n = bound − origin is a positive power of two, the result is `(r AND (n−1)) + origin`.
  - If n is positive otherwise: take u = r >>> 1, accept when `u + (n−1) − (u mod n)` does not overflow (else draw a new
    `nextInt()`), and the result is `u mod n + origin`.
  - n = 2^31 (for example, origin −1, bound `Integer.MAX_VALUE`) overflows to a negative int, but still counts as a
    power of two, so the first rule applies (`RandomFuzz` seed 11).
  - If n overflows int otherwise: draw until origin ≤ r < bound.
- **`nextLong(bound)` and `nextLong(origin, bound)`** follow the same scheme on `nextLong()`.
- **`nextDouble(bound)`, `nextDouble(origin, bound)`, `nextFloat(bound)` and `nextFloat(origin, bound)`** compute
  `nextDouble() × (bound − origin) + origin` (float arithmetic for the float forms). If the result is ≥ bound, it is
  replaced by the largest double (or float) below bound. `nextDouble(bound)` is the same with origin 0.

### 5.4 Default seed

The seed of `new Random()` is not observable or reproducible: the JVM mixes in `System.nanoTime()`. Any scheme that
gives distinct seeds for instances created in quick succession is conforming.

## 6. WeakHashMap

Confirmed by `ProbeMisc` `whm` and `ProbeSize` `WHM`.

- **Hash.** For a key with hash code h, the internal hash is: `h ^= (h >>> 20) ^ (h >>> 12); h ^ (h >>> 7) ^ (h >>> 4)`.
  Observed: 1000 → 977, 1185 → 1250. It is a fixed function, not an expression of code. The bucket is that value AND
  (capacity − 1).
- **Table and growth.**
  - The table exists from construction, with capacity pow2ceil(c), where 0 gives 1. The default is 16.
  - The threshold is ⌊capacity × lf⌋. When an insertion makes the size **greater** than the threshold, the capacity
    doubles.
  - `new WeakHashMap(m)` uses capacity max(⌈s / 0.75⌉, 16), then `putAll(m)`. A copy of 12 mappings therefore stays at 16. This was found by `WeakFuzz` and confirmed by a probe over s = 0..199.
- **Growing and undoing.** "Growing to capacity C" moves the entries into a new table, as described under
  **Growth** below. Then, if the size is **less than half the old threshold** (integer division), the growth is undone:
  the entries are moved back into the old table the same way, and the threshold is unchanged. This rule matters only for
  `putAll`. Otherwise the threshold becomes ⌊C × lf⌋.
- **`putAll(m)` with s = m.size() > threshold.** The map first grows to the smallest power of two ≥ trunc(s / lf), where
  the division is float, if that is larger than the current capacity. Then it puts the entries one by one. These
  rules were selected among alternatives by simulating each candidate against 2,520 JVM `putAll` cases
  (`probes/WhmPutAll`): 0 mismatches for this rule, and 48 to 1,086 for the others.
- **Insertion.** A new entry goes at the **front** of its bucket, and updating an existing key keeps its position.
- **Growth.** Old buckets are processed from index 0 upward. Each chain is processed front to back, and every entry is
  pushed to the front of its new bucket.
- **Iteration.** Buckets are visited from the **highest** index down to 0, each chain front to back.
- **Not targeted.** A `null` key's position is per-run random on the JVM, and stale-entry expunging depends on the GC.
  Neither is a conformance target.
