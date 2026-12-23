# Provenance of the code

J2Net reproduces observable JVM behaviour exactly. Every part of the JDK shim reimplements that behaviour from two
sources: the Java SE API specification (Javadoc), and black-box comparison with a real JVM. The conformance and fuzz
tests compare the two outputs byte for byte. No OpenJDK source code is included, translated or adapted.

Most of this code was written with AI assistance (Anthropic's Claude), under human direction and review. This file is
a technical record, not legal advice.

## Classification per file

| File | Classification | Notes |
|---|---|---|
| `ClassFile.cs` | own code | Written from the JVM Specification (JVMS 25, chapter 4). |
| `Translator.cs` | own code | JVM bytecode to CIL design; has no JDK counterpart. |
| `Retarget.cs` | own code | Rewrites a translated image so that it references .NET reference assemblies; built on System.Reflection.Metadata. |
| `ShimBuckets.cs` | clean-room, from `docs/clean-room/SPEC.md` | Bucket cells, tree buckets and red-black balancing shared by HashMap and ConcurrentHashMap. The balancing is the textbook (CLRS) algorithm, written side-indexed: one code path covers both mirror cases. |
| `ShimHash.cs` | clean-room, from `docs/clean-room/SPEC.md` §1–2; TreeMap/EnumMap part: clean-room reimplementation | `HashMap`, `LinkedHashMap`, `HashSet` and `LinkedHashSet` were rewritten in December 2026 (see below). `TreeMap` is a sorted array, not the JDK's red-black tree. |
| `ShimChm.cs` | clean-room, from `docs/clean-room/SPEC.md` §3 | `ConcurrentHashMap`, rewritten in December 2026: one lock per map, explicit-stack weakly consistent traversal. |
| `ShimColl.cs` | clean-room reimplementation; `PriorityQueue` from `SPEC.md` §4 | `ArrayList`, `LinkedList` and `ArrayDeque` wrap .NET collections. `PriorityQueue` was rewritten in December 2026. |
| `ShimColl2.cs` | clean-room reimplementation; `Random` and `WeakHashMap` from `SPEC.md` §5–6 | `Random` follows the algorithm published in the `java.util.Random` specification. Its default seed no longer uses JDK-internal constants, and the range methods were matched against JVM output. `WeakHashMap` was rewritten from probe results. |
| `ShimLog.cs` | third-party algorithm under a permissive notice | Natural logarithm with exactly the results of `StrictMath.log`, which the Java spec defines as fdlibm's. It uses fdlibm's published method and coefficients and keeps fdlibm's notice (Sun Microsystems: "Permission to use, copy, modify, and distribute this software is freely granted, provided that this notice is preserved"). It was verified bit for bit against the JVM on 415,752 inputs. |
| (all shim files: `src/J2Net.Runtime`) `Shim.cs`, `ShimFmt.cs`, `ShimLang.cs`, `ShimConc.cs`, `ShimMath.cs`, `ShimIo.cs`, `ShimNio.cs`, `ShimMisc.cs`, `ShimReflect.cs`, `ShimGeneric.cs` | clean-room reimplementation | Built from the Javadoc contracts on .NET primitives (System.Numerics, System.IO, .NET regex and formatting). Their structure is unrelated to the JDK classes. |
| `Libs.cs`, `Host.cs`, `MetaStore.cs`, `Jdk.cs`, `JdkGlue.cs`, `J2Net.Cli/Program.cs`, `J2Net.MSBuild` | own code | Library and JDK loader, metadata format, command-line tool, build integration. |
| `ShimInvoke.cs`, `ShimProxy.cs`, `ShimAnnotation.cs`, `ShimRef.cs`, `ShimCore2.cs` | clean-room reimplementation | `java.lang.invoke`, `Proxy`, annotations, `java.lang.ref`, from the Javadoc contracts on .NET reflection and GC handles. |
| `Natives*.cs` | own code | C# bodies for `native` methods of JDK classes, from their signatures and documented behaviour, on libc, zlib and .NET. |
| `src/jdkglue/**/*.java` (compiled: `jdkglue.jar`) | own code, compiled against the JDK | Replacements for `System`, `ServiceLoader`, `StackWalker`, `ProcessImpl` and hooks into JDK-internal classes. `JLABase.java` is generated from the method signatures of one internal interface. |

No file is derived from OpenJDK source any longer.

**Full JDK mode** (`--jdk`) translates class files of the JDK on the user's machine, mechanically and at the user's
request. Neither those class files nor their translations are part of this repository or its packages. How the glue was
written: from public documentation, from member signatures (`javap` without `-c`), from the names of members that JDK
classes link to, and by running programs on the JVM. No JDK source was read. Once, `javap -c` was run on one JDK method
while looking for a bug, and the names of the methods it calls were displayed; no code came out of that.

## The December 2026 clean-room rewrite

An earlier draft contained about 1,730 lines that were structural translations of OpenJDK:
- `HashMap`, its `TreeNode`, `LinkedHashMap` and the two `HashSet` classes;
- the `ConcurrentHashMap` table, `transfer`, `TreeBin` and `Traverser`.

A few smaller pieces were unclear:
- `PriorityQueue.removeAt` and its growth policy;
- the `Random` seed-uniquifier constants and bounded `nextInt`;
- the `WeakHashMap` supplemental hash.

The draft reproduced these from the model's knowledge of the OpenJDK sources, so they were treated as derived from
OpenJDK (GPLv2 with the Classpath Exception). They were replaced as follows.

1. **Behaviour specification (`SPEC.md`).** This is a plain-language description of only the observable behaviour:
   - iteration order as a function of operation history;
   - growth points and capacities;
   - tree-bucket order rules;
   - the order changes caused by concurrent-style growth;
   - heap layout after removals;
   - random sequences;
   - WeakHashMap order.

   Each rule was obtained from, or checked against, the JVM itself (OpenJDK 25.0.5) by **oracle probes**:
   - black-box programs that print iteration order;
   - grey-box programs that read live table lengths, bucket chains and red-black shapes through reflection
     (`--add-opens`), the way a debugger would.

   The probes and their outputs are kept with the specification (`docs/clean-room/probes/` and `docs/clean-room/probes/out/`). They also exposed rules that
   the old derived code got wrong, which a reproduction from memory would have missed:
   - `ConcurrentHashMap.putAll` presizes only when a table exists, and `computeIfPresent` creates the table;
   - `WeakHashMap` undoes a `putAll` presize while the map is small, and its copy-constructor capacity is
     ⌈s/0.75⌉;
   - `PriorityQueue.removeIf/removeAll/retainAll` compact the array and re-heapify;
   - `Map.remove(key, value)` on an access-ordered `LinkedHashMap` must not count as an access;
   - `nextInt(origin, bound)` treats a range of exactly 2^31 as a power of two;
   - `nextGaussian` needs fdlibm's `log`.
2. **Rewrite from the specification**, with new data structures and naming:
   - a slot array holding chains or `Grove` tree buckets, with an explicit sequence list;
   - LinkedHashMap order kept in the same class instead of through subclass hooks;
   - a single side-indexed red-black routine;
   - an explicit frame stack for weakly consistent traversal;
   - a `List`-backed heap.

   No OpenJDK identifiers or internal method structure were reused. The old files were kept outside the repository
   for comparison only.
3. **Equivalence proof**, with the JVM as the oracle:
   - The existing conformance suite: 16 tests, `MapCheck` and `MapFuzz` among them.
   - Five new differential fuzzers that compare JVM and J2Net output byte for byte: `HashFuzz`, `ChmFuzz`,
     `PqFuzz`, `RandomFuzz` and `WeakFuzz`, run by `tests/run-fuzz.sh`. They cover:
     - random insert, remove, compute and merge sequences;
     - iterator removal;
     - copies and clones;
     - eviction;
     - modification during iteration;
     - five key families that force collisions and tree buckets: comparable, non-comparable and mixed-class keys, and
       null keys;
     - many seeds.
   - Results at the time of the rewrite:
     - 21 out of 21 conformance tests are byte-identical, counting the fuzzers at their default size.
     - The heavy fuzz runs are all identical:

       | Fuzzer | Volume |
       |---|---|
       | HashMap family | 5,000 seeds, about 5.6 million operations, each applied to 4 maps and 2 sets |
       | ConcurrentHashMap | 5,000 seeds, about 5.6 million operations, including iteration during growth |
       | PriorityQueue | 5,000 seeds, 6 million operations |
       | Random | 10,000 seeds, 3 million calls |
       | WeakHashMap | 5,000 seeds, about 5.6 million operations |

     - The same fuzzers fail against the old derived implementation, so they are discriminating.

Honest limits of the method:
- The rewrite was done by an AI model that, like most programmers, knows how `java.util.HashMap` works in general.
  "Clean-room" here means the following:
  - the code was written from the written specification and checked only against JVM behaviour;
  - no OpenJDK source was present or consulted;
  - the code shares no expression with OpenJDK: names, structure and decomposition all differ.
- Algorithms and the iteration orders they produce are functional facts, and matching them requires the same
  algorithm. Copyright covers expression, not algorithms.
- This is the standard argument for behaviour-compatible reimplementations, not a legal opinion.

## Third-party names

Java, OpenJDK, Kotlin, Gson and fastutil appear only as names of the APIs being implemented or of test subjects. No
third-party jars or OpenJDK files are included. The optional Gson and fastutil tests need the jars from Maven Central.
