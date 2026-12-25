#!/usr/bin/env bash
# Native AOT: the conformance programs in one native executable, compared with the JVM byte for byte, plus the documented limits.
#   JDK=/path/to/jdk-25 tests/run-aot.sh [rid]        run tests/run-conformance.sh first: it makes the jar and the JVM's outputs
# Needs the native AOT compiler package and a C compiler (clang on Linux).
set -euo pipefail
D=$(cd "$(dirname "$0")" && pwd); ROOT=$(dirname "$D"); O=$D/out; W=$O/aot; RID=${1:-linux-x64}; JB=${JDK:+$JDK/bin/}
[ -f "$O/conformance.jar" ] || { echo "run tests/run-conformance.sh first"; exit 1; }
rm -rf "$W"; mkdir -p "$W/c" "$W/p"
"${JB}javac" -d "$W/c" "$D/aot/AotLimits.java"; "${JB}jar" --create --file "$W/limits.jar" -C "$W/c" .
dotnet "$ROOT/src/J2Net.Cli/bin/Release/net10.0/j2net.dll" build "$O/conformance.jar" "$W/limits.jar" -o "$W/dll" >/dev/null; cp "$ROOT/src/J2Net.Runtime/bin/Release/net10.0/J2Net.Runtime.dll" "$W/dll/"
ALL="OpsCheck ExcCheck EnumCheck PatternCheck MapCheck MapFuzz ConcCheck FmtCheck LangCheck LinkCheck ReflCheck BridgeCheck TransCheck MissCheck HashFuzz ChmFuzz PqFuzz RandomFuzz WeakFuzz TreeFuzz AnnCheck FuncCheck TokenCheck SortCheck FileOpsCheck StreamCheck LineCheck LocaleCheck"
{ echo 'switch (args[0]) {'; for c in $ALL; do echo "case \"$c\": j2net.conformance.$c.main(System.Array.Empty<string>()); break;"; done; echo 'case "AotLimits": AotLimits.main(System.Array.Empty<string>()); break; }'; } >"$W/p/Program.cs"
cat >"$W/p/app.csproj" <<P
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><PublishAot>true</PublishAot></PropertyGroup>
<ItemGroup><Reference Include="../dll/*.dll" />
<TrimmerRootAssembly Include="conformance" /><TrimmerRootAssembly Include="limits" /><TrimmerRootAssembly Include="J2Net.Runtime" /></ItemGroup></Project>
P
[ "${PREPARE_ONLY:-}" = 1 ] && exit 0   # the folder for tests/aot/run-aot.ps1
(cd "$W/p" && dotnet publish -nologo -v q -c Release -r $RID ${AOT_ARGS:-} -o "$W/exe" >"$W/publish.log" 2>&1) || { tail -20 "$W/publish.log"; exit 1; }
rm -rf "$W/p/obj" "$W/p/bin"; same=0; diff=0
for c in $ALL; do
  # the conformance run leaves LocaleCheck's last language (de-DE) and LineCheck's CR LF
  loc=en-US; nl=lf; [ $c = LocaleCheck ] && loc=de-DE; [ $c = LineCheck ] && nl=crlf
  if J2NET_LOCALE=$loc J2NET_LINE_SEPARATOR=$nl "$W/exe/app" $c >"$W/$c.txt" 2>"$W/$c.err" && cmp -s "$O/$c.jvm.txt" "$W/$c.txt"; then echo "SAME  $c"; same=$((same + 1))
  else echo "DIFF  $c"; diff "$O/$c.jvm.txt" "$W/$c.txt" | head -8 || true; head -3 "$W/$c.err"; diff=$((diff + 1)); fi
done
"$W/exe/app" AotLimits >"$W/AotLimits.txt" 2>&1 || true
if cmp "$D/aot/expected.txt" "$W/AotLimits.txt"; then echo "limits: as documented"; else cat "$W/AotLimits.txt"; diff=$((diff + 1)); fi
echo "native AOT: $same same, $diff different, $(du -h "$W/exe/app" | cut -f1) executable"
[ $diff -eq 0 ]
