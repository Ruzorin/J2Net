#!/usr/bin/env bash
# Package test: builds the .nupkg files, uses them from a local folder feed in a fresh project with two JavaReference jars
# (one depends on the other, reflection included) and compares the output with the JVM.
#   JDK=/path/to/jdk-25 tests/package/run.sh [--aot [rid]]      needs tests/libs/gson-2.13.2.jar
set -eu
wd() { pwd -W 2>/dev/null || pwd; }   # Git Bash on Windows
D=$(cd "$(dirname "$0")" && wd); ROOT=$(dirname "$(dirname "$D")"); JB=${JDK:+$JDK/bin/}
G=$ROOT/tests/libs/gson-2.13.2.jar; [ -f "$G" ] || { echo "skipped: $G is missing"; exit 0; }
"$ROOT/pack.sh" >/dev/null
W=$(cd "$(mktemp -d)" && wd); trap 'rm -rf "$W"' EXIT; mkdir "$W/libs"; cp "$G" "$W/libs/"
${JB}javac -cp "$G" -d "$W/c" "$D/java/Conf.java"; ${JB}jar --create --file "$W/libs/conf.jar" -C "$W/c" demo
${JB}java -cp "$W/libs/*" "$D/java/Ref.java" >"$W/jvm.txt"
cp "$D/app.csproj.txt" "$W/app.csproj"; cp "$D/Program.cs" "$W/"
echo "<configuration><packageSources><add key=\"j2net-local\" value=\"$ROOT/artifacts\" /></packageSources></configuration>" >"$W/nuget.config"
export NUGET_PACKAGES=$W/packages; cd "$W"
dotnet build -nologo -v q; dotnet bin/Debug/net10.0/app.dll >net.txt; tr -d "\r" <net.txt | cmp - <(tr -d "\r" <jvm.txt); echo "package test (JIT): identical"
[ "$(dotnet build -nologo -v m | grep -c 'J2Net: translating')" = 0 ]; echo "second build: jars not translated again"
if [ "${1:-}" = --aot ]; then dotnet publish -nologo -v q ${2:+-r "$2"} -p:PublishAot=true -o aot; ./aot/app >aot.txt; tr -d "\r" <aot.txt | cmp - <(tr -d "\r" <jvm.txt); echo "package test (native AOT): identical"; fi
