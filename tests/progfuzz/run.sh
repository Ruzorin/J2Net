#!/usr/bin/env bash
# Random programs, JVM against j2net: tests/progfuzz/run.sh [first seed] [seeds] [methods per program]. Needs JDK and a built j2net.
# Files stay in tests/out/progfuzz.
set -u
D=$(cd "$(dirname "$0")" && pwd); ROOT=$(dirname "$(dirname "$D")"); JB=${JDK:+$JDK/bin/}; J2="${J2NET:-dotnet $ROOT/src/J2Net.Cli/bin/Release/net10.0/j2net.dll}"
unset JAVA_TOOL_OPTIONS _JAVA_OPTIONS
first=${1:-0}; n=${2:-20}; m=${3:-40}; bad=0; O=$ROOT/tests/out/progfuzz/$first; mkdir -p "$O/g" "$O/src" "$O/c"
"${JB}javac" -d "$O/g" "$D/Gen.java" || exit 1
files=(); for ((s = first; s < first + n; s++)); do "${JB}java" -cp "$O/g" Gen $s "$m" "$O/src/F$s.java"; files+=("$O/src/F$s.java"); done
"${JB}javac" --release 25 -nowarn -d "$O/c" "${files[@]}" 2>"$O/javac.log" || { grep -m5 -A2 error "$O/javac.log"; exit 1; }
"${JB}jar" --create --file "$O/f.jar" -C "$O/c" .
for ((s = first; s < first + n; s++)); do
  "${JB}java" -cp "$O/f.jar" F$s >"$O/$s.jvm" 2>&1; $J2 run "$O/f.jar" --main F$s >"$O/$s.net" 2>"$O/$s.err"
  cmp -s "$O/$s.jvm" "$O/$s.net" || { bad=$((bad + 1)); echo "DIFF seed $s: $(diff "$O/$s.jvm" "$O/$s.net" | sed -n '2p;/^>/{p;q}' | cut -c1-150) $(head -c 200 "$O/$s.err")"; }
done
echo "random programs: $((n - bad)) of $n identical ($m methods x 72 inputs each)"; [ $bad = 0 ]
