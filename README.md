# J2Net

**Run modern Java (17–25) bytecode on .NET, with no JVM.**

*To our knowledge, the only open-source tool that turns Java 18–25 class files into .NET assemblies.*

J2Net turns compiled Java (`.jar` / `.class` files, up to Java 25) into ordinary .NET assemblies. The result runs inside
a .NET application, and its output is tested byte for byte against the real JVM (the known differences are
[listed below](#known-limitations)). This matters in exactly the places where "just run a JVM next to it" is not an
option:
- phones and consoles;
- game engines such as Unity and Godot;
- offline desktop apps;
- applications that load plugins written by other people at run time.

```xml
<PackageReference Include="J2Net" Version="0.1.2" />
<JavaReference Include="libs/mylib.jar" />     <!-- translated at build time, usable from C# with completion -->
```

```
j2net run app.jar -- arg1 arg2         # or translate and run main(String[]) in one step
```

*Version 0.1.2 is not on nuget.org yet: build the packages with `./pack.sh` and use the `artifacts` folder as a package
source.*

---

## Why this was considered impractical

Java and .NET are close cousins (both are typed bytecode virtual machines with garbage collection), and people have
wanted to run one on the other for twenty years. The established options today are:

- **Translators that stopped at Java 8.** [IKVM](https://github.com/ikvmnet/ikvm) is the long-standing,
  well-engineered Java→.NET translator. It ships a full OpenJDK class library, but it targets **Java SE 8** class files
  ([overview](https://en.wikipedia.org/wiki/IKVM)). Code compiled by a current JDK uses records, sealed types, pattern
  matching `switch` and `invokedynamic` everywhere, and is out of its reach.
- **Experimental newer forks.** [IKVM17](https://github.com/BiologyTools/IKVM17) extends IKVM to Java 17 class files
  and bundles the OpenJDK 17 class library. It describes itself as experimental.
- **Runtime bridges.** [JNBridgePro](https://jnbridge.com/jnbridgepro/jnbridgepro-vs-ikvm-vs-javonet-comparison),
  Javonet and JCOBridge support modern Java by running a **real JVM side by side** with .NET and calling across. That
  works on servers and desktops. It does not work where a JVM cannot be shipped or started: iOS, consoles, most game
  engines.
- **Compilers to other targets.** GraalVM Native Image compiles Java to native code.
  [TeaVM](https://github.com/konsoletyper/teavm/releases), [J2CL](https://github.com/google/j2cl) and
  [CheerpJ](https://cheerpj.com/?p=3820) target JavaScript and WebAssembly. None of them produces .NET.

The commonly cited reasons why nobody keeps a modern Java→.NET translator alive are real:
- modern bytecode leans on `invokedynamic` (lambdas, string concatenation, records, pattern `switch`);
- the JDK class library is enormous;
- programs depend on its exact behaviour: `HashMap` iteration order, `Double.toString` digits, `String.format`,
  `Random` sequences.

A translation that is "almost right" prints different output and breaks saved data.

**What J2Net does differently.** It does not port the JDK by hand. It does three things, and offers a fourth:

1. It **translates the bytecode itself**, including the modern constructs: `invokedynamic` lambdas and string
   concatenation, records, sealed hierarchies, pattern `switch` with guards and record patterns, and nestmates.
2. It **implements the parts of the JDK that real-world code uses** (collections, strings, formatting, math,
   concurrency, streams, reflection, I/O) in C#.
3. It **proves each part against the real JVM**:
   - every feature is exercised by a test that runs on JVM 25 and through J2Net;
   - the outputs must match byte for byte;
   - where behaviour depends on an internal algorithm (like `HashMap` order), randomized differential fuzzing compares
     millions of operations.

4. For everything else there is an experimental switch, **`--jdk <path>`**: JDK classes that J2Net lacks are translated from
   the JDK installed on your own machine. See [docs/FULL_JDK.md](docs/FULL_JDK.md).

To our knowledge, J2Net is the only open-source tool that translates class files **newer than Java 17 (up to Java 25)**
to .NET IL. IKVM (Java 8) and IKVM17 (Java 17) are far broader, because they carry a full OpenJDK class library; if your
library targets those versions and you need the whole JDK, look at them first. J2Net is small, contains no OpenJDK code,
and is MIT-licensed. (Files that `--jdk` produces on your machine are translated OpenJDK code and stay under its licence.)

---

## Proof

### Conformance: 24 of 24 byte-identical to JVM 25

`tests/run-conformance.sh` compiles each test with `javac --release 25`, runs it on the JVM and through J2Net, and
compares stdout byte for byte. Results on Linux x64, OpenJDK 25.0.5, .NET 10.0:

| Test | Covers | Result |
|---|---|---|
| OpsCheck | arithmetic, lambdas, records, sealed types, string switch | identical |
| ExcCheck | 17 faulting/throwing probes, `finally`, try-with-resources, stack overflow, init errors | identical |
| EnumCheck | enums, constant bodies, `$SwitchMap$`, `enumSwitch`, EnumMap/EnumSet | identical |
| PatternCheck | `typeSwitch` with guards, record/nested patterns, sealed exhaustiveness | identical |
| MapCheck | HashMap growth, tree buckets, LinkedHashMap LRU, TreeMap navigation, Collectors | identical |
| MapFuzz | seeded random operations on HashMap/LinkedHashMap/HashSet/ConcurrentHashMap, `Random` | identical |
| ConcCheck | monitors with 4 threads, atomics, executors, CompletableFuture, locks | identical |
| FmtCheck | `String.format` (every flag, 400 random doubles), `Double/Float.toString`, regex, Math edge cases | identical |
| LangCheck | init order, interface methods, inner classes, varargs, boxing caches, labeled loops | identical |
| LinkCheck, TransCheck, MissCheck | lazy linking against changed or missing APIs (JVM error types and messages) | identical |
| ReflCheck | reflection over translated and JDK classes | identical |
| BridgeCheck | bridge methods, default methods, IdentityHashMap, WeakHashMap | identical |
| HashFuzz, ChmFuzz, PqFuzz, RandomFuzz, WeakFuzz | differential fuzzers (default size in this suite, heavy size below) | identical |
| AnnCheck | run-time annotations: defaults, all member types, nesting, `toString`/`hashCode`; `super.equals` | identical |
| FuncCheck | default and static methods of `java.util.function` | identical |
| FileOpsCheck | moving, copying, deleting and writing files, each step in its own folder; also identical in full JDK mode | identical |
| GsonCheck *(optional)* | Gson 2.13.2: tree model, reflective (de)serialisation of classes and records | identical |
| FastutilCheck *(optional)* | fastutil 8.5.12: open hash maps (iteration order), views, sorting | identical |

### Fuzzing: millions of operations, zero differences

`tests/run-fuzz.sh` runs the differential fuzzers at full size. Each prints a digest of the complete iteration order
after every round, and the JVM's output is the reference:

| Fuzzer | What it hammers | Volume | Result |
|---|---|---|---|
| HashFuzz | HashMap, LinkedHashMap (insertion order, access order, eviction), HashSet, LinkedHashSet. Colliding, comparable, non-comparable, mixed-class and null keys; tree buckets; iterator removal; clones. | 5,000 seeds, ~5.6 M operations × 6 collections | identical |
| ChmFuzz | ConcurrentHashMap, including iteration **while the map grows** | 5,000 seeds, ~5.6 M operations | identical |
| PqFuzz | PriorityQueue array order after polls, removals, iterator removal, bulk removal | 5,000 seeds, 6 M operations | identical |
| RandomFuzz | `java.util.Random`, including range methods and `nextGaussian` | 10,000 seeds, 3 M calls | identical |
| WeakFuzz | WeakHashMap order, growth and batch insertion | 5,000 seeds, ~5.6 M operations | identical |

### Native AOT: no JIT

20 of these programs, published together as one native AOT executable on Linux x64, print the same as the JVM. That is all
of them except MissCheck, FileOpsCheck and the two library tests, which were not run that way. The package test (Gson with reflection)
is identical as native AOT too.

### Library compatibility

One small program per library, 59 libraries (Guava, Apache Commons, Gson, Netty, BouncyCastle, Protobuf, POI, JUnit 4,
Freemarker, ...), compared with the JVM byte for byte:

| Mode | Identical |
|---|---|
| Default mode | 13 of 59 |
| Full JDK mode (`--jdk`, experimental) | 59 of 59 |

The programs were written by this project and call only a few functions of each library. What fails in default mode is
nearly always a JDK class that the C# subset lacks. Table and reasons: [docs/COMPATIBILITY.md](docs/COMPATIBILITY.md).

### Speed

Slower than the JVM: about **4 times** as long in the geometric mean over 21 small tasks, on the .NET JIT and as native
AOT alike. Plain arithmetic loops are about equal; allocation, exceptions, pattern `switch` and `TreeMap` are 7 to 24 times
slower. Start-up is faster: hello world took 9 ms as native AOT and 41 ms on the JIT, against 56 ms on the JVM (medians).
Measured on a shared machine under load (load average 6 to 12 on 2 CPUs), so treat these as rough. Table and method:
[docs/BENCHMARKS.md](docs/BENCHMARKS.md).

### Real-world scale

- **A large real-world game-server plugin**: a Java 25 application of **4,841 classes and about 36,000 methods**
  translated with **0 errors**. First load (translate + JIT): **about 10 s** on 2 shared vCPUs. Later loads from
  J2Net's on-disk cache: **about 2.7 s**. (Measured with an earlier build.)
- **Libraries**: Gson 2.13.2 and fastutil 8.5.12 translate as libraries and pass the tests above. The Kotlin 2.0
  standard library (993 classes) translates in about 1.6 s.

### Exactness, in one example

```java
Map<String, Integer> m = new HashMap<>();
for (String s : List.of("banana", "apple", "cherry", "date", "elderberry", "fig", "grape",
                        "kiwi", "lemon", "mango", "nectarine", "orange", "papaya"))
    m.put(s, s.length());
System.out.println(m);
```

| Runtime | Output |
|---|---|
| JVM 25 | `{banana=6, date=4, papaya=6, cherry=6, kiwi=4, nectarine=9, fig=3, grape=5, elderberry=10, mango=5, orange=6, apple=5, lemon=5}` |
| J2Net | `{banana=6, date=4, papaya=6, cherry=6, kiwi=4, nectarine=9, fig=3, grape=5, elderberry=10, mango=5, orange=6, apple=5, lemon=5}` |

A plain .NET `Dictionary` would print the keys in insertion order. Programs that save, hash or compare such output (for
example, game save files or network messages) need the JVM's order, and they get it.

---

## What this means

> **In one sentence:** if you have a Java library and a .NET application (Unity, Godot, MAUI, desktop), you can use the
> library inside the application, with no Java installed.

### Before and after

```
Before:   .NET app  <-- bridge -->  separate JVM process running the Java library
          (a JVM must be installed and running; impossible on iOS, consoles, many game platforms)

After:    mylib.jar  -->  [ J2Net ]  -->  mylib.dll  -->  your .NET app
          (translated once, at build time; ships as ordinary .NET code)
```

### Who it helps

| Who | What they can do now | Why that was not possible before | Limits |
|---|---|---|---|
| A **game developer** using Unity or Godot | Use a Java library (pathfinding, procedural generation, a rules engine, a file-format parser) inside the game, including on mobile. | Game engines cannot run a JVM next to the game, and the established translator stops at Java 8. | Translated code works as an ordinary DLL and under ahead-of-time compilation (see above). Neither engine has been tried yet. The Unity and Godot builds of the runtime still need packaging work; see [docs/ENGINES.md](docs/ENGINES.md). |
| A **.NET mobile app** (MAUI, iOS, Android) team | Ship a Java library inside the app, with no Java installed on the phone. | iOS apps may not generate code at run time, which rules out a normal JVM, and bridges need a JVM process. | Only the JDK subset that J2Net implements is available. The `scan` command lists anything missing before you ship. |
| An **application that loads plugins** written by its users in Java | Load the plugin jars at run time, translate them on the fly, and call them like .NET code. This is how J2Net started: a game server ported to C# that still had to run its community's Java plugins. | Running user plugins meant embedding a whole JVM. | Run-time translation needs a JIT (desktop and server). On AOT-only platforms, plugins must be translated at build time. |
| A **company moving from Java to .NET** step by step | Keep the proven Java modules running inside the new .NET system while rewriting them one at a time, with byte-identical behaviour as the safety net. | The choice was "rewrite everything at once" or "run two stacks side by side". | Java code that uses parts of the JDK that J2Net does not cover (JDBC, AWT/Swing, sockets, serialization) needs a replacement for those parts first. |
| **Kotlin** developers (and other JVM languages) | Use Kotlin libraries the same way: all JVM languages compile to the same bytecode. A test program using Kotlin 2.0 data classes, sealed interfaces, `when`, collection pipelines and string formatting ran **byte-identical** to the JVM. | Same as above. | Kotlin was tested with a small program only. Scala, Clojure and Groovy are **untested**: they should work in principle, but use more run-time code generation. |

---

## Quick start

Requirements: the .NET 10 SDK. Running the tests also needs JDK 25. Tested on Linux x64 and Windows x64
(`tests/windows-check.ps1`: conformance and package test); macOS is untested.

### In a .NET project

```xml
<ItemGroup>
  <PackageReference Include="J2Net" Version="0.1.2" />
  <JavaReference Include="libs/*.jar" />
</ItemGroup>
```

```csharp
var g = new demo.Greeter();              // a Java class, used like any C# class
Console.WriteLine(g.greet("Ada"));       // Java String is System.String
Console.WriteLine(demo.Greeter.fib(20));
```

- List the jar **and the jars it depends on**. They are translated together, one dll per jar, into `obj`.
- Jars are translated again only when one of them changes. The build prints how many places each jar has that J2Net does
  not support, and where the list is.
- Native AOT and trimming work without extra settings.
- A working project is in [samples/dotnet](samples/dotnet).

### On the command line

```sh
./pack.sh && dotnet tool install --global J2Net.Tool --version 0.1.2 --add-source ./artifacts

j2net run app.jar -- hello world          # Main-Class from the manifest, or --main pkg.Main
j2net run app.jar --lib libs/             # library jars, translated once into their own cached assemblies
j2net run app.jar --jdk $JAVA_HOME        # experimental: missing JDK classes from the local JDK
j2net scan app.jar                        # list anything unsupported, plus a bytecode feature histogram
j2net build a.jar b.jar -o out/           # one dll per jar, for use from .NET projects
```

From a clone, without installing: `dotnet build -c Release src/J2Net.Cli` and
`dotnet src/J2Net.Cli/bin/Release/net10.0/j2net.dll`.

### Tests

```sh
JDK=/path/to/jdk-25 tests/run-conformance.sh       # needs tests/libs/*.jar for the two library tests
tests/run-fuzz.sh
JDK=/path/to/jdk-25 tests/package/run.sh           # packages in a fresh project
JDK=/path/to/jdk-25 tests/compat/run-compat.sh     # libraries from ~/.m2
JDK=/path/to/jdk-25 tests/bench/run-bench.sh
```

`j2net retarget old.dll` updates a DLL from an older J2Net version the same way.

### Translating at run time

Package `J2Net.Translator`:

```csharp
using J2Net;

var tr = new Translator("app");                    // or new Translator("app", persisted: true) to get tr.Image
foreach (var classBytes in ReadClassFilesFromJar("app.jar")) tr.Add(ClassFile.Parse(classBytes));
Dictionary<string, Type> types = tr.Build();       // Java internal name -> .NET type
types["demo/Main"].GetMethod("main")!.Invoke(null, new object[] { new[] { "x" } });
```

**Host types.** `Translator.HostAssemblies` is a list of assemblies whose C# types stand in for Java classes of the same
name. The JDK shim is the first entry. Add your own assembly, for example C# implementations of an API that a plugin jar
compiles against, and translated classes can call, extend and implement those types.

---

## Supported Java features

| Area | Support |
|---|---|
| Class files | versions 45–69 (Java 1.1 to 25). No `jsr`/`ret` (pre-Java-7 subroutines). |
| Core bytecode | all arithmetic with JVM semantics (`idiv` overflow, `f2i` saturation, shifts, NaN compares); arrays, including `multianewarray`; bounds and `NegativeArraySize` with Java messages |
| Exceptions | try/catch/finally, multi-catch, try-with-resources (`addSuppressed`), `return` in `finally`, arbitrary exception-table ranges. .NET faults surface as Java exceptions (NPE, `/ by zero`, `ClassCastException`, `StackOverflowError`, ...). |
| Classes | inheritance; interfaces with default/static/private methods; inner, local and anonymous classes; nestmates; enums; records; sealed hierarchies; `clone` |
| invokedynamic | any bootstrap method; built in: `LambdaMetafactory` (lambdas, method references, `altMetafactory`), `StringConcatFactory`, `ObjectMethods`, `SwitchBootstraps.typeSwitch` / `enumSwitch` |
| Linking | lazy, like the JVM: a missing class or member throws `NoClassDefFoundError` / `NoSuchFieldError` / `NoSuchMethodError` with the JVM's message, at the call site only |
| Concurrency | `synchronized`, `volatile`, `java.lang.Thread`, atomics, executors, `CompletableFuture`, locks, latches, semaphores, `ConcurrentHashMap` (JVM iteration order), `CopyOnWriteArrayList` |
| Collections | `HashMap`/`HashSet`/`LinkedHashMap`/`LinkedHashSet`/`ConcurrentHashMap`/`WeakHashMap`/`PriorityQueue` with the JVM's exact order; `TreeMap`/`TreeSet`, `ArrayList`, `LinkedList`, `ArrayDeque`, `EnumMap`/`EnumSet`, `IdentityHashMap`; `List/Set/Map.of`, `Collections`, `Arrays`; streams and `Collectors` |
| Text | `String` API, `StringBuilder`, `String.format`/`printf` (Locale.ROOT), `Double/Float.toString` (shortest-digit spec), `Integer/Long` parsing and radix, `Character`, regex (mapped to .NET regex) |
| Numbers | `java.util.Random` (exact sequences, including `nextGaussian`), `BigInteger`, `BigDecimal`, `Math` |
| Annotations | run-time visible annotations on classes, methods, fields and constructors (not on parameters) |
| Method handles | `MethodHandle`, `VarHandle`, `MethodType`, method handle and dynamic constants |
| Reflection | `Proxy` (needs a JIT); `Class.forName`, `getMethod`/`getDeclaredField`/`getConstructor`, `Method.invoke`, `Field.get/set`, generic signatures (enough for Gson's `TypeToken` and reflective adapters) |
| Libraries | library jars (`--lib`) are translated into their own assemblies on demand and resolved parent-first. Tested with Gson, fastutil and the Kotlin standard library. |
| I/O | `java.io` readers and writers; `java.nio.file.Files`/`Path` on the real file system, with JDK exception types |

## Known limitations

These are the honest edges of the project. `j2net scan` reports most of them for a given jar.

**Coverage (default mode)**
- **The JDK subset is small.** The following are not provided:
  - byte streams (`InputStream`, `OutputStream`), `Properties`, `Date`, `java.time`, `java.text`, `java.util.logging`;
  - serialization, `java.sql`, `java.security`, sockets, `sun.misc.Unsafe`;
  - AWT/Swing, JNI and native methods.

  A jar that uses them still translates, and the affected call site throws when it runs. Most of the list works in
  [full JDK mode](docs/FULL_JDK.md); sockets, AWT/Swing and JNI do not.
- **Not translated**: `jsr`/`ret` (class files from before Java 7).
- Default mode is the only one that the NuGet integration supports.

**Exception and error output**
- **Helpful NullPointerException messages** (Java 14+ `Cannot invoke "String.length()" because ...`) are not
  reproduced. An implicit NPE has a null message.
- **Stack traces** are off by default, because recording them costs time per exception. `J2NET_STACKTRACES=1` turns them
  on: class and method names, no line numbers, and methods that the .NET compiler inlined are missing.
- **ClassCastException** messages name both classes, without the JVM's part about modules and loaders.

**Behaviour that differs from the JVM**
- **Identity hash codes** differ from the JVM's, as they do between JVM runs. `Set.of`/`Map.of` use insertion order
  (the JVM randomizes it per run). A `WeakHashMap` with a `null` key has a per-run order on the JVM too.
- **Arrays of boxed types** (`Integer[]` and so on) are `object[]`. So `instanceof Integer[]` is true for any `Object[]`,
  and there is no `ArrayStoreException`.
- **Math transcendental functions** (`sin`, `pow`, `exp`, ...) use .NET's implementation, so the last unit in the last
  place (ulp) can differ. The Java spec allows this for `Math`, but not for `StrictMath`.
- **Default locale**: `String.format` and `printf` always format like `Locale.ROOT` (`3.70`). The JVM uses the computer's
  locale: on a Turkish or German system it prints `3,70`. The tests therefore run the JVM with an English locale.
- **Formatter**: no `%a`, no `%t`, no BigInteger/BigDecimal arguments, no non-ROOT locales.
- **Regex**: mapped onto .NET regex. Possessive quantifiers act as greedy ones.
- **TreeMap** is a sorted array: it has the same order and navigation, but sub-map views are snapshots, not live views.
- **Class initialisation across a hierarchy** follows .NET order. This is visible only when both static initializers
  have side effects.
- **WeakHashMap** holds its keys strongly. Entries are never expunged by the GC.

**Platform and runtime**
- **Threads** are platform threads. Virtual threads and priorities are not modelled. `ConcurrentHashMap` uses one lock
  per map: same results as the JVM, different contention.
- **Reflection** on the JDK's static-helper classes (`String`, boxed types) covers methods only.
- **Native AOT**: `java.lang.reflect.Proxy` is not available, because it generates code at run time.
- **Paths** follow Unix semantics on every OS.

## How the testing works

Every behaviour is defined by the JVM, not by our reading of the documentation:

1. **Conformance tests** (`tests/conformance`): Java programs that print what they observe. Each one runs on JVM 25 and
   through J2Net, and the outputs must be identical byte for byte.
2. **Differential fuzzers** (`HashFuzz`, `ChmFuzz`, `PqFuzz`, `RandomFuzz`, `WeakFuzz`): seeded random operation
   sequences. They print digests of the complete state after every round and run at any size (`tests/run-fuzz.sh`).
3. **Oracle probes** (`docs/clean-room/probes`): when an implementation depends on an internal algorithm, the rule is
   first observed on the JVM:
   - through black-box output;
   - or by reading live JDK objects through reflection with `--add-opens`, the way a debugger does.

   The rule is then written down in `docs/clean-room/SPEC.md`, and the code is written from that description.

## Repository layout

```
src/J2Net.Runtime/     what translated code needs at run time: the JDK shim (Shim*.cs), natives, metadata
src/J2Net.Translator/  bytecode to IL, retargeting, library and JDK loading
src/J2Net.Cli/         command-line tool j2net (package J2Net.Tool)
src/J2Net.MSBuild/     package J2Net: JavaReference items
src/jdkglue/           own Java classes for full JDK mode
tests/conformance/     Java tests against the JVM; tests/fulljdk: probes for full JDK mode
tests/compat/          one program per library; tests/bench: benchmarks; tests/package: NuGet test
samples/               .NET (tested), Godot and Unity (not verified in the engines)
docs/                  full JDK mode, compatibility, benchmarks, engines, clean-room specification
```

## Credits

**Created by Efe Güldal ([@Ruzorin](https://github.com/Ruzorin)).** Designed and directed by the author; implementation
assisted by AI agents (Anthropic's Claude). The tests above check the behaviour against the real JVM.

## Licence

[MIT](LICENSE). Security notes: [SECURITY.md](SECURITY.md). Changes: [CHANGELOG.md](CHANGELOG.md). Third-party notice for the fdlibm logarithm in [NOTICE](NOTICE). All code is original or a clean-room
reimplementation from observed JVM behaviour; no OpenJDK source is included. See [PROVENANCE.md](PROVENANCE.md).

Java and OpenJDK are trademarks or registered trademarks of Oracle and/or its affiliates. Kotlin is a trademark of
JetBrains. This project is not affiliated with or endorsed by Oracle or JetBrains.
