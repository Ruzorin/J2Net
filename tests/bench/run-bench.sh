#!/usr/bin/env bash
# Benchmarks: JVM, J2Net on the .NET JIT, J2Net as native AOT. JDK=/path/to/jdk-25 tests/bench/run-bench.sh [rid]
# Needs tests/libs/gson-2.13.2.jar. Results: tests/bench/out/{jvm,jit,aot}.<round>.tsv, load.txt and start.txt
set -euo pipefail
D=$(cd "$(dirname "$0")" && pwd); ROOT=$(dirname "$(dirname "$D")"); O=$D/out; G=$ROOT/tests/libs/gson-2.13.2.jar; RID=${1:-linux-x64}
unset JAVA_TOOL_OPTIONS _JAVA_OPTIONS
mkdir -p "$O/c" "$O/p"; "$JDK/bin/javac" -cp "$G" -d "$O/c" "$D/Bench.java"
cat > "$O/c/Hello.java" <<'J'
public class Hello { public static void main(String[] a) { System.out.println("hello " + a.length); } }
J
"$JDK/bin/javac" -d "$O/c" "$O/c/Hello.java"; rm "$O/c/Hello.java"; "$JDK/bin/jar" --create --file "$O/bench.jar" -C "$O/c" .
J2="${J2NET:-dotnet $ROOT/src/J2Net.Cli/bin/Release/net10.0/j2net.dll}"
$J2 build "$O/bench.jar" "$G" -o "$O/dll" >/dev/null
cat > "$O/p/app.csproj" <<P
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><RuntimeIdentifier>$RID</RuntimeIdentifier><SelfContained>false</SelfContained>
<ServerGarbageCollector>false</ServerGarbageCollector><OptimizationPreference>Speed</OptimizationPreference></PropertyGroup><ItemGroup><Reference Include="../dll/*.dll" /><Reference Include="$ROOT/src/J2Net.Runtime/bin/Release/net10.0/J2Net.Runtime.dll" />
<TrimmerRootAssembly Include="bench" /><TrimmerRootAssembly Include="gson-2.13.2" /><TrimmerRootAssembly Include="J2Net.Runtime" /></ItemGroup></Project>
P
echo 'if (args.Length > 0 && args[0] == "hello") Hello.main(System.Array.Empty<string>()); else Bench.main(args);' > "$O/p/Program.cs"
cd "$O/p"; [ "${RUN_ONLY:-}" = 1 ] || dotnet build -nologo -v q -c Release -o "$O/jit" >/dev/null; [ "${RUN_ONLY:-}" = 1 ] || dotnet publish -nologo -v q -c Release -p:PublishAot=true -p:SelfContained=true -o "$O/aot" >/dev/null
[ "${BUILD_ONLY:-}" = 1 ] && exit 0
# the three runtimes take turns; ROUNDS complete passes (default 3)
: >"$O/load.txt"
for r in $(seq "${ROUNDS:-3}"); do
  uptime >>"$O/load.txt"; "$JDK/bin/java" -cp "$O/bench.jar:$G" Bench >"$O/jvm.$r.tsv"
  uptime >>"$O/load.txt"; dotnet "$O/jit/app.dll" >"$O/jit.$r.tsv"
  uptime >>"$O/load.txt"; "$O/aot/app" >"$O/aot.$r.tsv"
done
uptime >>"$O/load.txt"
t() { local n=$1; shift; for i in $(seq 15); do local s=$(date +%s%N); "$@" >/dev/null 2>&1; echo $(( ($(date +%s%N) - s) / 1000 )); done | sort -n | awk -v n="$n" '{a[NR]=$1} END {printf "%s\t%.0f\t%.0f\t%.0f\n", n, a[int((NR+1)/2)]/1000, a[1]/1000, a[NR]/1000}'; }
{ t "JVM hello" "$JDK/bin/java" -cp "$O/bench.jar" Hello; t "J2Net JIT hello" dotnet "$O/jit/app.dll" hello; t "J2Net AOT hello" "$O/aot/app" hello; } | tee "$O/start.txt"; uptime | tee -a "$O/load.txt"
