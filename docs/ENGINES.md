# Using J2Net output in Godot and Unity: feasibility check

Status: 21 December 2026. Everything here was run in the build container, offline. Nothing was downloaded, and no
engine was installed, so the Godot and Unity parts are reasoned from the engines' documented runtime models. The .NET
results come from real runs.

## Update, 23 December 2026

- **The split is done.** `J2Net.Runtime` holds what translated code needs; `J2Net.Translator` holds the translator.
- **`ExcCheck` finishes under native AOT** and matches the JVM. The cause was an implicit tail call that turned endless
  recursion into an endless loop.
- **A `net8.0` or `netstandard2.1` build of the runtime was not possible here**: the machine has only the .NET 10
  reference assemblies and no access to nuget.org. It is untried, not known to work or to fail.
- **Samples** are in [samples](../samples). They have not been opened in an engine.

The rest of this document is the state of 21 December 2026.

## Summary

| Target | Today | What it needs |
|---|---|---|
| Normal .NET 10 project referencing the translated DLL at compile time | **Works** (fixed in this round, see 1) | Nothing. `j2net translate` now writes a DLL that references reference assemblies. |
| Native AOT (no JIT, no Reflection.Emit at run time) | **Works for most code**: 13 of 14 conformance programs ran byte-identical as a native AOT executable | Root the translated assembly and J2Net.Runtime for the trimmer (two lines in the .csproj). One test, `ExcCheck`, hangs under AOT; this is not investigated yet. |
| Godot 4 .NET, desktop (CoreCLR) | Expected to work once J2Net.Runtime targets the project's .NET version | Multi-target J2Net.Runtime to `net8.0`, and translate with `--ref` pointing at the net8.0 reference pack. |
| Godot 4 .NET, iOS (Native AOT) and Android | Expected to work with ahead-of-time translation only | Same as above. The native AOT experiment in this round is the closest available proxy for iOS. |
| Unity (Mono or IL2CPP) | **Not yet**: J2Net.Runtime is a `net10.0` library, and Unity loads .NET Standard 2.1 / .NET Framework assemblies | Split the runtime shim from the translator, build the shim for `netstandard2.1`, and retarget translated DLLs to `netstandard.dll`. The translated code itself is already portable. Details in 4. |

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

Two things a consumer needs to know (they belong in the README):
- **Native AOT and trimming.** Root both assemblies, because the shim discovers enum constants and some members by
  reflection:
  ```xml
  <TrimmerRootAssembly Include="yourlib" /> <TrimmerRootAssembly Include="J2Net.Runtime" />
  ```
  Without this, enums fail with `... is not an enum class`.
- **Reflection metadata.** Java reflection on translated classes (`Class.forName(...).getMethod(...)`) needs the
  metadata that the translator registers when it loads the assembly itself. A directly referenced DLL does not
  register it yet. `classes.json` would have to carry the full member table, as the cache's `.json` does. That is a
  small follow-up; plain calls, lambdas, collections, formatting and exceptions do not need it.

## 2. Two ways to use J2Net, and why only one of them works on AOT platforms

| Mode | How | Needs at run time |
|---|---|---|
| **Run-time translation** | `j2net run`, or the `Translator` API inside your app | Reflection.Emit, which needs a JIT. Libraries passed with `--lib` are also translated on demand. |
| **Ahead-of-time translation** | `j2net translate` on the developer machine; ship `yourlib.dll` + `J2Net.Runtime.dll` | Only ordinary IL, so any .NET runtime, including AOT compilers. |

Game engines on consoles, iOS and the web compile everything ahead of time (Unity IL2CPP, .NET Native AOT). There,
**only the second mode is possible.** The translator stays a build tool.

In the run-time shim, one corner still uses Reflection.Emit: `ShimGeneric` builds placeholder types for missing classes
in generic signatures. It is reached only through Java reflection on generic types of classes that are absent. On AOT
targets it must be replaced by a non-emitting placeholder; this is a small change.

## 3. Godot 4 (.NET)

Godot 4's C# support runs on Microsoft .NET:
- **Desktop.** CoreCLR with a JIT. Godot 4.x projects target `net8.0`, and a project can raise that.
- **Android.** The .NET Android runtime.
- **iOS.** Native AOT.
- **Web.** Godot 4 does not support C# on web export yet.

What is needed:
1. **Target framework.** `J2Net.Runtime` is built for `net10.0` and cannot load into a .NET 8 process.
   - The shim uses nothing that is .NET 9/10-only, except in the translator: `PersistedAssemblyBuilder` exists only on
     .NET 9+, and it is a build-time dependency.
   - So split the project into `J2Net.Runtime` (the shim; multi-target `net8.0;net10.0`) and `J2Net.Translator` (the
     tool; `net10.0`).
   - Translate with `--ref <dotnet>/packs/Microsoft.NETCore.App.Ref/8.0.x/ref/net8.0`. The retargeter then writes 8.0
     reference versions.
   - This could not be tested here: only the 10.0 reference pack is installed offline.
2. **Desktop.** With step 1, both modes work. Run-time translation is possible, which is useful for loading user-made
   Java mods at run time.
3. **iOS and Android.** Use ahead-of-time translation. The native AOT experiment above (13/14 programs identical) is
   the evidence that the translated code and the shim compile and behave correctly without a JIT.
4. **Usage in a Godot script.** Add the two DLLs as `<Reference>`s in the game's `.csproj` and call the Java API from C#.
   - Java `String`, `int` and `long` map to C# types directly.
   - Java collections are J2Net shim types (`java.util.HashMap` and so on). They implement the Java interfaces, not
     `IDictionary`, so a thin adapter is convenient.

## 4. Unity (Mono / IL2CPP)

Unity runs C# on its own **Mono** runtime (editor, desktop) or converts IL to C++ with **IL2CPP** (consoles, iOS,
WebGL, usually Android). Its API compatibility levels are **.NET Standard 2.1** and **.NET Framework 4.x**.
- Assemblies built for `net8.0` or `net10.0` cannot be used.
- IL2CPP has no JIT, so Reflection.Emit at run time is unavailable. Ordinary reflection works when the members are kept
  (`link.xml`).

What is needed:
1. **Ahead-of-time translation only** (section 2).
2. **A `netstandard2.1` build of the runtime shim.** An API scan of `J2Net.Runtime.dll` against the only offline
   netstandard reference (`netstandard.dll` 2.0) found 136 type references outside it. Almost all of them belong to the
   **translator and retargeter**, not the shim:
   - `System.Reflection.Emit.*`;
   - `System.Reflection.Metadata.*`;
   - `PEReader`;
   - `AssemblyLoadContext`;
   - `System.Text.Json` for the cache.

   They disappear with the Runtime/Translator split. The few that the shim itself uses each need a one-line polyfill.
   Note that `Span`, `MathF`, `Index` and `Range` exist in 2.1, and the C# compiler attributes can be polyfilled:

   | Type the shim uses | Polyfill |
   |---|---|
   | `BitOperations` | Small helper |
   | `ReferenceEqualityComparer` | 5-line class |
   | `BinaryPrimitives` | System.Memory package, or a helper |
   | `DefaultInterpolatedStringHandler` | Compiler-generated: set `LangVersion` or add a polyfill |
3. **Retarget translated DLLs to `netstandard.dll`** with `j2net translate --ref <dir containing netstandard.dll 2.1>`.
   - The translated conformance DLL references only 13 framework types, **all present even in .NET Standard 2.0**.
   - That is expected: translated Java code calls the J2Net shim, not the BCL. So the translated side is portable as it
     is.
4. **IL2CPP specifics:**
   - a `link.xml` that preserves the translated assembly and `J2Net.Runtime` (the equivalent of the trimmer roots
     above);
   - Java threads become .NET threads, which WebGL does not have;
   - code that uses only collections, math, strings and formatting runs on all IL2CPP targets.
   - **Generics:** Java erases them, so translated code is almost entirely non-generic. That avoids IL2CPP's
     generic-sharing pitfalls.
5. **Unity's own JSON and serializers are unaffected.** Java objects are ordinary C# objects of the translated types.

Estimated work:
- Runtime/Translator split, the `net8.0` and `netstandard2.1` builds of the shim, polyfills and the placeholder change
  in `ShimGeneric`: about 1–2 days.
- Verifying in real Godot and Unity projects: about 1 day per engine, on a machine with the engines installed.

## 5. Other JVM languages

All JVM languages compile to the same class files, so J2Net is not limited to Java source. Checked in this round:

| Language | Result |
|---|---|
| **Kotlin 2.0.21** | Compiled offline with the Kotlin compiler that ships inside the installed Gradle, run on JDK 21. The test program uses data classes, a sealed interface with `when`, collection pipelines (`map`/`filter`/`groupBy`/`fold`), `hashMapOf`, `buildString`, `String.format` and sequences. It ran through `j2net run --lib kotlin-stdlib-2.0.21.jar` with output **byte-identical** to the JVM. Translating the 993 classes of kotlin-stdlib took about 1.6 s and reported 701 problem sites: kotlin-stdlib APIs that use JDK parts J2Net does not provide. Those throw only if called. Evidence is in `probes/kotlin/`. |
| **Scala, Clojure, Groovy** | **Untested.** No compiler is available offline. In principle they produce ordinary class files too. In practice, Scala and Clojure use `invokedynamic` and runtime class generation more heavily, so expect more unsupported sites. |
