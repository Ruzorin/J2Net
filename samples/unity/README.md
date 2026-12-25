# Unity

**Status: untested in Unity.** The parts compile for .NET Standard 2.1 and ran on .NET 10; nobody has opened them in the editor yet. What
is proven and what is not: [docs/ENGINES.md](../../docs/ENGINES.md#unity-what-is-proven-and-what-is-not).

1. Build the runtime for Unity: `dotnet build -c Release -p:J2NetAllTargets=true src/J2Net.Runtime`, then copy
   `src/J2Net.Runtime/bin/Release/netstandard2.1/J2Net.Runtime.dll` to `Assets/Plugins`.
2. Translate the jar: `j2net build greeter.jar -o Assets/Plugins --ref <folder with netstandard.dll 2.1>`. The folder is in the NuGet
   package `NETStandard.Library.Ref`, `ref/netstandard2.1`.
3. Set the API compatibility level of the project to .NET Standard 2.1.
4. Keep `Assets/J2Net/link.xml`, so that IL2CPP does not strip members that are reached by reflection. Add a line per translated dll.
5. Use the Java classes from any script: `new demo.Greeter().greet("Unity")`.
