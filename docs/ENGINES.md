# J2Net in Godot, Unity and on Android

State of version 0.2 (24 December 2026).

| Target | State | Tested how |
|---|---|---|
| .NET 10 project | works | package test, conformance programs |
| Native AOT | works, see [AOT.md](AOT.md) | conformance programs as one native executable |
| Godot 4 .NET, desktop | works on Linux | in the engine, see below |
| Unity | **should load; never opened in Unity** | the `netstandard2.1` build ran on .NET 10 only, see below |
| Android (.NET for Android) | **builds of the libraries exist; not run on a device yet** | the same `net8.0` libraries on Linux |
| iOS, consoles, web | not tested | |

`J2Net.Runtime` builds for `net10.0`, `net8.0` and `netstandard2.1`: `dotnet build -c Release -p:J2NetAllTargets=true src/J2Net.Runtime`
(the reference packs come from nuget.org). Translate with `--ref <folder of the reference assemblies>` for the same target. The
`J2Net` NuGet package contains the `net10.0` build only.

## Godot 4.7.2: tested on Linux, 23 December 2026

![A cave made by a Java library, drawn by Godot](images/godot.png)

The sample in [samples/godot](../samples/godot) runs in the official .NET build of Godot 4.7.2 for Linux x64. The Java library
[Dungeon.java](../samples/java/demo/Dungeon.java) makes a cave, monsters and the shortest path; a Godot node draws them.

- The text report of 20 caves (50,813 bytes) written inside the engine is identical to the JVM's, headless and with a window.
- The project targets `net8.0` and uses the `net8.0` build of `J2Net.Runtime`. It ran on the .NET 10 runtime, because that was the only one
  on the test machine. The window was drawn by a software renderer.
- 21 conformance programs also ran against the `net8.0` build outside Godot, identical to the JVM.
- **Not tested**: exported games, Windows, macOS, Android, iOS, the `J2Net` NuGet package inside a Godot project.

## Unity: what is proven and what is not

Unity loads assemblies for .NET Standard 2.1. Since 0.2 the runtime compiles for it; before, about 180 places used newer .NET features.

**Checked, without Unity:**

- The runtime compiles for `netstandard2.1` without errors, against the official reference assembly.
- 24 conformance programs and the cave library, translated with `--ref` for `netstandard2.1`, print the same as the JVM. They ran on the
  .NET 10 runtime, not on Unity's.
- C# code written for language version 9 (Unity's) compiles against the runtime and the translated library, uses Java classes and
  implements a Java interface.

**Cannot be checked without Unity:**

- whether Unity's Mono and IL2CPP load and run the assemblies at all: they use default interface methods, exception filters and calls
  through function pointers;
- stripping by IL2CPP (`link.xml` in the sample is a proposal) and build time;
- number formatting: `Double.toString` relies on .NET's shortest round-trip digits, which Unity's Mono may write differently;
- speed and garbage collection in a game.

**Known to be missing in this build:** full JDK mode, and the callers of the handler in stack traces. Under IL2CPP the limits of
[native AOT](AOT.md) apply as well. If you try it, please open an issue with the Unity version and the first error.

## Android

`samples` has no Android project yet. The libraries for it are the `net8.0` build of the runtime and dlls translated with the `net8.0`
reference assemblies. A test application exists, but it has not run on a device or an emulator.

The rest of this document explains how the references work and is older (21 December 2026).

## 1. The compile-time reference problem, and the fix

**The problem.** `j2net translate` builds the assembly with `PersistedAssemblyBuilder`, Reflection.Emit's way of saving
an assembly. Every framework type it touches (`System.Object`, `System.String`, `System.Exception` and so on) is written
as a reference to the *implementation* assembly that holds it at run time, which is **System.Private.CoreLib**.

Compilers never see that assembly; a project compiles against **reference assemblies** (`System.Runtime.dll`,
`System.Collections.dll`, ...). Referencing the translated DLL therefore fails:

```
error CS0012: The type 'Object' is defined in an assembly that is not referenced. You must add a reference to assembly
'System.Private.CoreLib, Version=10.0.0.0, ...'
```

The previous README worked around this by saying "load it with `Assembly.LoadFrom` and use reflection". That is
unusable for a game engine, where you want to write `new demo.Greeter().greet("Ada")` in C#.

**The fix** is a new file, `src/J2Net.Translator/Retarget.cs`, used by `j2net translate` by default, plus a separate `j2net retarget`
command:

1. Read the translated image with `System.Reflection.Metadata`.
2. Copy every metadata table **row for row**, so that every token inside the IL stays valid. `ldstr` operands are the
   one exception: they point into the user-string heap, so they are remapped while the IL is copied.
3. Every type reference that pointed at a `System.Private.*` assembly is pointed instead at the reference assembly that
   publicly defines the type. The lookup uses an index of a reference directory, by default the installed
   `Microsoft.NETCore.App.Ref/<ver>/ref/net10.0`. The `--ref <dir>` option selects another one, for example a net8.0
   pack for Godot, or `netstandard.dll` for Unity.
4. Types that the chosen reference set does not contain are reported by name. That gives a direct portability check
   against a target profile.

At run time the reference names resolve to the framework's facades, which forward to the same types, so behaviour does
not change. Verification:

| Check | Result |
|---|---|
| A consumer `.csproj` with plain `<Reference>`s to `greeter.dll` and `J2Net.Runtime.dll`, and C# that calls translated Java classes directly | Compiles; output correct. Before the fix: CS0012. |
| The cached conformance image retargeted, then 16 conformance programs run from it | All identical to the JVM. |
| Native AOT publish of a consumer that calls 14 translated `main` methods directly | 13 identical to the JVM (including HashMap/CHM/PQ/Random/WeakHashMap fuzzers and the format tests). `ExcCheck` hangs. |

Another fix went in at the same time:
- **Problem.** A translated class declared `implements Comparable<Self>` was registered only when the translator
  itself loaded the assembly. With direct references, HashMap tree buckets lost that information, and the order of
  colliding keys changed: `MapCheck` showed a difference under AOT.
- **Fix.** The translator now also emits a `[J2Net.Rt.JavaSelfComparable]` attribute on those classes, and the runtime
  reads it.
- **Version.** Translator version `j2n1.1` invalidates older caches.

## 2. Two ways to use J2Net, and why only one of them works on AOT platforms

| Mode | How | Needs at run time |
|---|---|---|
| **Run-time translation** | `j2net run`, or the `Translator` API inside your app | Reflection.Emit, which needs a JIT. Libraries passed with `--lib` are also translated on demand. |
| **Ahead-of-time translation** | `j2net translate` on the developer machine; ship `yourlib.dll` + `J2Net.Runtime.dll` | Only ordinary IL, so any .NET runtime, including AOT compilers. |

Game engines on consoles, iOS and the web compile everything ahead of time (Unity IL2CPP, .NET Native AOT). There,
**only the second mode is possible.** The translator stays a build tool.

What still needs code generation at run time, and so fails under ahead-of-time compilation: see [AOT.md](AOT.md).

## 3. Other JVM languages

All JVM languages compile to the same class files, so J2Net is not limited to Java source. Checked in this round:

| Language | Result |
|---|---|
| **Kotlin 2.0.21** | Compiled offline with the Kotlin compiler that ships inside the installed Gradle, run on JDK 21. The test program uses data classes, a sealed interface with `when`, collection pipelines (`map`/`filter`/`groupBy`/`fold`), `hashMapOf`, `buildString`, `String.format` and sequences. It ran through `j2net run --lib kotlin-stdlib-2.0.21.jar` with output **byte-identical** to the JVM. Translating the 993 classes of kotlin-stdlib took about 1.6 s and reported 701 problem sites: kotlin-stdlib APIs that use JDK parts J2Net does not provide. Those throw only if called. Evidence is in `probes/kotlin/`. |
| **Scala, Clojure, Groovy** | **Untested.** No compiler is available offline. In principle they produce ordinary class files too. In practice, Scala and Clojure use `invokedynamic` and runtime class generation more heavily, so expect more unsupported sites. |
