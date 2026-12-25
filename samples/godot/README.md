# Godot 4 (.NET) sample

**Status: runs in Godot 4.7.2 (.NET build) on Linux**, output identical to the JVM; see [ENGINES.md](../../docs/ENGINES.md). That test
referenced the translated dll and the `net8.0` runtime directly, not through the NuGet package.

1. Create a Godot 4 .NET project, or copy `project.godot`, `JavaGame.csproj` and `main.tscn`, `JavaLabel.cs` and `DungeonView.cs` into an empty folder.
2. Put your jar into `libs/` (for the sample: `greeter.jar`, see [../README.md](../README.md)).
3. Build the C# solution in the editor. The `J2Net` package translates the jar during that build.
4. Add a `Label` node, attach `JavaLabel.cs`, run the scene. It should show `Hello, Godot!`.

For exports with native AOT (iOS), translated assemblies are kept whole automatically. The same package setup was tested as
a native AOT console program on Linux, not on a phone.
