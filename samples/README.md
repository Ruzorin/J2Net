# Samples

| Folder | What | Status |
|---|---|---|
| [dotnet](dotnet) | console application that uses a jar through the `J2Net` package | the same setup is tested by `tests/package/run.sh` |
| [godot](godot) | Godot 4 .NET project files and a script | ran in Godot 4.7.2 on Linux, see [ENGINES.md](../docs/ENGINES.md) |
| [unity](unity) | what a Unity project needs | **never opened in Unity**: see its README |

The samples use `libs/greeter.jar`, built from [java/demo/Greeter.java](java/demo/Greeter.java):

```sh
javac -d out samples/java/demo/Greeter.java && jar --create --file greeter.jar -C out demo
```
