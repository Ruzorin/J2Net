# Unity

**Status: does not work yet.** Unity loads .NET Standard 2.1 or .NET Framework assemblies. `J2Net.Runtime` is built for
.NET 10 only.

Done: the runtime is separate from the translator, so the part a game needs no longer contains the translator. It still
uses `Reflection.Emit` in three places (proxies, `VarHandle` field addresses, stub classes); the last two have a path without it.

Still needed: a `netstandard2.1` build of `J2Net.Runtime`, and translated dlls retargeted to it. Neither was tried.

The intended use, once that exists:

1. On a PC: `j2net build greeter.jar -o Assets/Plugins --ref <folder with netstandard.dll 2.1>`.
2. Copy `J2Net.Runtime.dll` (netstandard2.1) next to it.
3. Keep `Assets/J2Net/link.xml`, so that IL2CPP does not strip members that are reached by reflection.
4. Use the Java classes from any script: `new demo.Greeter().greet("Unity")`.
