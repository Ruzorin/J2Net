# Native AOT

A translated program can be published as one native executable, without a JIT and without .NET installed on the target:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <PublishAot>true</PublishAot>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="J2Net" Version="0.2.0" />
    <JavaReference Include="libs/*.jar" />
  </ItemGroup>
</Project>
```

```csharp
demo.Main.main(args);      // Program.cs: the main method of the Java program
```

```sh
dotnet publish -c Release -r linux-x64
```

The package keeps the translated assemblies and `J2Net.Runtime` whole, because Java code also reaches members through reflection.
Without the package (dlls made by `j2net build`), write that yourself: one `<TrimmerRootAssembly Include="name-of-the-dll" />` per
translated dll and one for `J2Net.Runtime`.

The build prints the warnings IL2104 and IL3053 for `J2Net.Runtime`: reflection by name and the code paths that need a JIT are
still in there. They are expected; what they mean for your program is this list:

## What does not work

Everything here needs code that is generated while the program runs. It fails at the call, with the reason in the message; the rest
of the program works.

| Java | What happens |
|---|---|
| `java.lang.reflect.Proxy` (dynamic proxies, also inside libraries: some dependency injection, mocking, annotation tools) | `UnsupportedOperationException: java.lang.reflect.Proxy (...) needs code generation at run time ...` |
| A method handle for `super.m()` (`findSpecial`, `unreflectSpecial`) on an object whose class overrides `m` | `UnsupportedOperationException`. Ordinary `super.m()` calls work. |
| Loading jars while the program runs (`Translator`, plugins) | `PlatformNotSupportedException` from `new Translator(...)`. Translate the jars at build time. |
| `Class.forName` of a class that was not translated | `ClassNotFoundException`, as on the JVM |
| Full JDK mode (`--jdk`) | Not supported. See [FULL_JDK.md](FULL_JDK.md). |

Lambdas, method references, string concatenation, records, pattern `switch`, enums, annotations and reflection on translated classes work.

## Test

`tests/run-aot.sh` publishes the conformance programs as one executable, compares each with the JVM, and checks the messages in the
table above. `tests/aot/run-aot.ps1` does the same on Windows. The package test does it for a project with Gson:
`tests/package/run.sh --aot`.
