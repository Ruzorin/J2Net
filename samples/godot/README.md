# Godot 4 (.NET) sample

**Status: not verified in the engine yet.** These files were written from Godot's documented C# project format. Nobody has
opened them in Godot. If you try it, please open an issue with the result, good or bad.

Needs a Godot .NET build that accepts `net10.0` projects, because `J2Net.Runtime` is built for .NET 10. A `net8.0` build of
the runtime is planned; it could not be made or tested yet.

1. Create a Godot 4 .NET project, or copy `project.godot`, `JavaGame.csproj` and `JavaLabel.cs` into an empty folder.
2. Put your jar into `libs/` (for the sample: `greeter.jar`, see [../README.md](../README.md)).
3. Build the C# solution in the editor. The `J2Net` package translates the jar during that build.
4. Add a `Label` node, attach `JavaLabel.cs`, run the scene. It should show `Hello, Godot!`.

For exports with native AOT (iOS), translated assemblies are kept whole automatically. The same package setup was tested as
a native AOT console program on Linux, not on a phone.
