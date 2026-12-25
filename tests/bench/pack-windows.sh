#!/usr/bin/env bash
# Makes the folder that run-bench.ps1 needs (built here, run on Windows): JDK=/path/to/jdk-25 tests/bench/pack-windows.sh <folder>
# Needs tests/libs/gson-2.13.2.jar and a Release build of src/J2Net.Cli.
set -euo pipefail
D=$(cd "$(dirname "$0")" && pwd); ROOT=$(dirname "$(dirname "$D")"); G=$ROOT/tests/libs/gson-2.13.2.jar; P=$1; unset JAVA_TOOL_OPTIONS _JAVA_OPTIONS
mkdir -p "$P/src/dll"; W=$(mktemp -d); trap 'rm -rf "$W"' EXIT; mkdir "$W/c"
echo 'public class Hello { public static void main(String[] a) { System.out.println("hello " + a.length); } }' >"$W/Hello.java"
"$JDK/bin/javac" -nowarn -cp "$G" -d "$W/c" "$D/Bench.java" "$W/Hello.java"; "$JDK/bin/jar" --create --file "$P/bench.jar" -C "$W/c" .; cp "$G" "$P/"
dotnet "$ROOT/src/J2Net.Cli/bin/Release/net10.0/j2net.dll" build "$P/bench.jar" "$G" -o "$P/src/dll" >/dev/null; cp "$ROOT/src/J2Net.Runtime/bin/Release/net10.0/J2Net.Runtime.dll" "$P/src/dll/"
cat >"$P/src/app.csproj" <<'X'
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><UseAppHost>false</UseAppHost><UseAppHost Condition="'$(PublishAot)' == 'true'">true</UseAppHost>
<ServerGarbageCollector>false</ServerGarbageCollector><OptimizationPreference>Speed</OptimizationPreference></PropertyGroup><ItemGroup><Reference Include="dll/*.dll" />
<TrimmerRootAssembly Include="bench" /><TrimmerRootAssembly Include="gson-2.13.2" /><TrimmerRootAssembly Include="J2Net.Runtime" /></ItemGroup></Project>
X
echo 'if (args.Length > 0 && args[0] == "hello") Hello.main(System.Array.Empty<string>()); else Bench.main(args);' >"$P/src/Program.cs"
(cd "$P/src" && dotnet build -nologo -v q -c Release ${BUILD_ARGS:-} -o ../jit >/dev/null); rm -rf "$P/src/obj" "$P/src/bin"
cp "$D/run-bench.ps1" "$P/"; git -C "$ROOT" rev-parse HEAD >"$P/COMMIT.txt"; du -sh "$P"
