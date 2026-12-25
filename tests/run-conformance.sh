#!/usr/bin/env bash
# Conformance tests: every class runs on the JVM and through j2net; stdout must be byte-identical.
#   tests/run-conformance.sh [Class ...]
# Needs: JDK 25 (set JDK=/path/to/jdk-25, otherwise javac/java/jar from PATH) and the .NET 10 SDK.
# Optional library tests (GsonCheck, FastutilCheck): put gson-2.13.2.jar and fastutil-8.5.12.jar into tests/libs/.
set -u
# Git Bash on Windows: Java and .NET need D:/... paths and ; between jars
SEP=:; case "$(uname -s)" in MINGW*|MSYS*) SEP=";";; esac
wd() { pwd -W 2>/dev/null || pwd; }
D=$(cd "$(dirname "$0")" && wd); ROOT=$(dirname "$D"); C=$D/conformance; O=$D/out
JB=${JDK:+$JDK/bin/}
${JB}javac --release 25 -version >/dev/null 2>&1 || { echo "need JDK 25: set JDK=/path/to/jdk-25 ($(${JB}javac -version 2>&1 | tail -1) found)"; exit 1; }
mkdir -p "$O"
echo "building j2net (Release)..."
dotnet build "$ROOT/src/J2Net.Cli/J2Net.Cli.csproj" -c Release -v q -nologo >"$O/build.log" 2>&1 || { cat "$O/build.log"; exit 1; }
J2NET="dotnet $ROOT/src/J2Net.Cli/bin/Release/net10.0/j2net.dll"

echo "compiling Java tests (javac --release 25)..."
rm -rf "$O/classes" "$O/link1" "$O/libclasses"; mkdir -p "$O/classes" "$O/link1" "$O/libclasses"
set -e
${JB}javac --release 25 -g -d "$O/link1" $(find "$C/src_link/v1" -name '*.java')
${JB}javac --release 25 -g -cp "$O/link1" -d "$O/classes" $(find "$C/src" -name '*.java')
# LinkCheck/TransCheck run against v2 of the "Gone" API: members removed, GoneClass/GoneType* absent
${JB}javac --release 25 -g -d "$O/classes" $(find "$C/src_link/v2" -name '*.java')
# MissCheck is compiled against a patched java.lang.Math and runs against the real one
${JB}javac -g --patch-module java.base="$C/src_miss/patch" -d "$O/classes" "$C/src_miss/j2net/conformance/MissCheck.java"
rm -rf "$O/classes/java"
rm -f "$O/conformance.jar"; (cd "$O/classes" && ${JB}jar --create --file "$O/conformance.jar" .)
set +e

ALL="OpsCheck InterruptCheck VolatileCheck ExcCheck EnumCheck PatternCheck MapCheck MapFuzz ConcCheck FmtCheck LangCheck LinkCheck ReflCheck BridgeCheck TransCheck MissCheck HashFuzz ChmFuzz PqFuzz RandomFuzz WeakFuzz TreeFuzz AnnCheck FuncCheck TokenCheck SortCheck FileOpsCheck StreamCheck LineCheck LineCheck@crlf LocaleCheck@en-US LocaleCheck@tr-TR LocaleCheck@de-DE"
LIBJARS=$(ls "$D"/libs/*.jar 2>/dev/null | tr '\n' "$SEP" | sed "s/$SEP\$//")
if [ -n "$LIBJARS" ]; then
  if ${JB}javac --release 25 -g -cp "$LIBJARS" -d "$O/libclasses" $(find "$C/src_libs" -name '*.java') 2>"$O/libjavac.log"; then
    rm -f "$O/libtests.jar"; (cd "$O/libclasses" && ${JB}jar --create --file "$O/libtests.jar" .)
    ALL="$ALL GsonCheck FastutilCheck"
  else echo "library tests skipped (javac failed, see $O/libjavac.log)"; fi
fi
CLS=${*:-$ALL}

# the computer's settings for formats and display count separately, so all three are set
jloc() { for k in '' .format .display; do echo "-Duser.language$k=$1 -Duser.country$k=$2"; done; }
pass=0; fail=0
for t in $CLS; do
  c=${t%@*}; loc=en-US; nl=lf; case $t in *@crlf) nl=crlf;; *@*) loc=${t#*@};; esac   # Class@tr-TR: with that default locale; @crlf: Windows line ends
  sep=$'\n'; [ $nl = crlf ] && sep=$'\r\n'
  jar=$O/conformance.jar; jcp=$jar; extra=()
  case $c in GsonCheck|FastutilCheck) jar=$O/libtests.jar; jcp=$jar$SEP$LIBJARS; extra=(--lib "$LIBJARS" --cache "$O/libcache");; esac
  ${JB}java $(jloc ${loc%-*} ${loc#*-}) -Dline.separator="$sep" -Dstdout.encoding=UTF-8 -Dstderr.encoding=UTF-8 -cp "$jcp" j2net.conformance.$c >"$O/$c.jvm.txt" 2>"$O/$c.jvm.err"
  jrc=$?
  J2NET_LOCALE=$loc J2NET_LINE_SEPARATOR=$nl J2NET_LIBLOG=0 $J2NET run "$jar" --main j2net.conformance.$c "${extra[@]}" >"$O/$c.net.txt" 2>"$O/$c.net.err"
  nrc=$?
  if [ $jrc -eq 0 ] && [ $nrc -eq 0 ] && cmp -s "$O/$c.jvm.txt" "$O/$c.net.txt"; then
    printf 'SAME  %-18s %5d lines  md5 %s\n' "$t" "$(wc -l <"$O/$c.jvm.txt")" "$(md5sum <"$O/$c.jvm.txt" | cut -c1-8)"; pass=$((pass+1))
  else
    printf 'DIFF  %-18s (jvm exit %d, j2net exit %d)\n' "$t" $jrc $nrc; diff "$O/$c.jvm.txt" "$O/$c.net.txt" | head -${DIFFN:-15}; head -5 "$O/$c.net.err"; fail=$((fail+1))
  fi
done
echo "conformance: $pass same, $fail different"
[ $fail -eq 0 ]
