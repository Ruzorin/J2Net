# Changelog

Versions follow [Semantic Versioning](https://semver.org). While the version is 0.x, a minor version may change the API or
the format of translated assemblies: translate your jars again after an update (the MSBuild integration does it by itself).

## 0.1.0 (unreleased)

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
