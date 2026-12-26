# Changelog

Versions follow [Semantic Versioning](https://semver.org). While the version is 0.x, a minor version may change the API or
the format of translated assemblies: translate your jars again after an update (the MSBuild integration does it by itself).

## 0.2.1

Bug fixes. Translate your jars again after the update (the MSBuild integration does it by itself).

- **Volatile fields** (and `set` of `AtomicInteger`, `AtomicLong`, `AtomicBoolean`, `AtomicReference`): a write is now followed by a full memory fence, as Java requires. Before, a thread could read another thread's
  volatile field too early; locks and queues built on volatile fields could miss a wake-up and wait for ever.
- **Thread interrupts**: an interrupt that was still pending when a thread ended with an uncaught exception could end the whole process.
  `Thread.interrupted()` clears the interrupt completely; the status is cleared after an `InterruptedException`.
- **Library classes come first**: when an application's jar has its own copy of a library class, `Class.forName` returns the library's class,
  as with a class loader that asks its parent first. Before, the order of a hash table decided, and a library could get the application's
  copy of its own class (`ClassCastException`).

## 0.2.0

Translate your jars again after the update, as after every minor version.

- **Faster, third step**: the check against stack overflow in methods that may recurse no longer calls into the .NET runtime each time (it was
  more than half of the time in several tasks); sorting objects, parsing numbers, `Matcher.matches`, `EnumMap`, string hashes and
  `switch` with many labels were rewritten.
- **Native AOT**: `Proxy`, method handles for overridden `super` methods and translating at run time now fail with a message that names the
  reason. New page [docs/AOT.md](docs/AOT.md) and a test, `tests/run-aot.sh`.
- **The runtime compiles for `netstandard2.1`** (Unity). It has not been run in Unity; see [docs/ENGINES.md](docs/ENGINES.md).
- New in default mode: `StringTokenizer`; `Enumeration` is an interface that Java classes can implement.
- Benchmark for Windows (`tests/bench/run-bench.ps1`) that waits for a quiet computer; eight more benchmark tasks.
- **Faster translated code**: `try` regions, pattern `switch`, string concatenation, counting array loops and short-lived plain objects
  are translated differently; `HashMap`, `TreeMap`, `String.format` and `String.split` were reworked.
- **Default locale** for `String.format`, `printf`, `toUpperCase` and `toLowerCase`; upper and lower case like Java's (`ß` becomes `SS`).
- **`TreeMap`/`TreeSet`** are red-black trees with live sub-map, descending and key-set views.
- **Networking in full JDK mode** (Linux, IPv4): sockets, channels, selectors, HTTP and TLS.
- **Byte streams in default mode**: `InputStream`, `OutputStream`, the array, buffered and file streams, `Files.newInputStream`,
  `newOutputStream` and `copy` with streams.
- **Class files of Java 26 and 27** (versions 70 and 71, without preview features).
- **Line ends on Windows are CR LF in default mode**, as Java's are: `println`, `%n`, `newLine`, `System.lineSeparator`,
  `Files.write` with lines. Before, J2Net always wrote LF. `J2NET_LINE_SEPARATOR=lf` keeps the old output.
- Messages of `FileNotFoundException` carry the Windows reason.
- New in default mode: `String.getBytes` and `new String` with a charset.
- **`net8.0` build of the runtime** and a sample that ran in Godot 4.7.2.
- `j2net build` deletes only its own old dlls in the output folder; before, it deleted every dll there.
- New tests: TreeFuzz, LocaleCheck, network tests, and a generator of random programs (`tests/progfuzz`).

## 0.1.2

Update from 0.1.1 if your Java code renames files on Windows.

- **`File.renameTo` on Windows could overwrite a file (default mode).** If the target existed, J2Net replaced it and returned `true`.
  Java on Windows returns `false` and keeps both files. The same went for renaming a folder onto an empty folder. The method was
  new in 0.1.1; older versions did not have it. Linux and macOS replace the target, as Java does there.
- Opening a folder as a file on Windows throws `AccessDeniedException`, as Java does there, not `FileSystemException`.

## 0.1.1

Bug fixes only. Several concern files; update if your Java code moves, copies or writes files.

- **Full JDK mode, Linux: a target file could be lost.** `Files.move` with `REPLACE_EXISTING` between two file systems deleted
  the old target and then failed with `UnsatisfiedLinkError`. The source file was not harmed. Moving a file between file systems
  without that option and `Files.copy` with `COPY_ATTRIBUTES` failed with the same error. The cause was a missing native method.
- **Default mode: writing with `CREATE` but without `TRUNCATE_EXISTING` cut the file off.** Java keeps the bytes behind the
  ones it writes; J2Net emptied the file first. Calls without options were and are right.
- Default mode: `Files.move` and `Files.copy` now treat folders, a file moved or copied onto itself, `ATOMIC_MOVE` and missing
  target folders as the JVM does, with its exceptions.
- Full JDK mode: `File.renameTo` replaces an empty folder and refuses to move between file systems, as on the JVM.
- Full JDK mode: calling a default method that a JDK interface inherits from another one (`List.reversed()`) on a class of your own threw
  `AbstractMethodError`.
- Full JDK mode: `HashMap` ordered colliding `Long`, `Double` and other boxed keys differently from the JVM, and differently in every
  run.
- Full JDK mode: `getInterfaces()` of `String`, `Integer` and the other core classes named .NET interfaces; it now lists the Java ones,
  and their methods can be called through reflection.
- Full JDK mode: a JDK class that a jar names only in method signatures could stop the whole jar from loading.
- An object without a `toString` of its own printed only its class name, without `@` and the hash code.
- New in default mode: `Files.createTempDirectory`, `Files.setLastModifiedTime`, `File.renameTo`.
- New tests: `FileOpsCheck` makes 67 moves, copies, deletions and writes, each in its own folder, in both modes;
  `tests/fulljdk/run-small.sh` runs the full JDK mode programs.

## 0.1.0

First packaged version.

- **NuGet packages**: `J2Net` (`<JavaReference Include="libs/foo.jar" />` translates jars at build time),
  `J2Net.Runtime`, `J2Net.Translator` (for run-time translation), and `J2Net.Tool` (the `j2net` command as a dotnet tool).
- **`j2net build`** translates several jars that use each other, one dll per jar.
- **Reflection works on directly referenced dlls**: the Java metadata is embedded in the translated assembly. It also works
  under native AOT.
- **`java.lang.invoke`**: `MethodHandle`, `VarHandle`, `MethodType`, method handle and dynamic constants, and
  `invokedynamic` with any bootstrap method.
- **`java.lang.reflect.Proxy`** (needs a JIT) and **`java.lang.ref`** (weak and phantom references on the .NET GC).
- **Full JDK mode** (`--jdk <path>`, experimental): takes JDK classes that J2Net lacks from the local JDK. See
  [docs/FULL_JDK.md](docs/FULL_JDK.md).
- **Run-time annotations** on classes, methods, fields and constructors.
- **Optional Java stack traces** (`J2NET_STACKTRACES=1`); `ClassCastException` messages name the classes.
- Faster array access and `StringBuilder.charAt`; all default methods of `java.util.function`.
- Library metadata loads on demand, so cached libraries start faster.
- Fixed: `super.equals`/`hashCode`/`toString` that end at `Object` recursed forever; endless recursion was an endless loop
  under native AOT; `equals(null)` never reached the overridden method; jars that depend on each other.
- Fixed: default methods against abstract superclasses, static fields inherited from interfaces, `byte[]` element type,
  serializable and marker lambdas, classes that implement `CharSequence`, unpaired surrogates in UTF-8.
