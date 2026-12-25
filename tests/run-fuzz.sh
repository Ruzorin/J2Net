#!/usr/bin/env bash
# Heavy differential fuzzing: each fuzz class runs on the JVM and through j2net with the same arguments; stdout must be
# byte-identical. Run tests/run-conformance.sh first (it builds j2net and tests/out/conformance.jar).
#   tests/run-fuzz.sh                    # default sizes below
#   tests/run-fuzz.sh HashFuzz 0 5000 200   # one class with its own arguments
set -u
D=$(cd "$(dirname "$0")" && pwd); ROOT=$(dirname "$D"); O=$D/out
JB=${JDK:+$JDK/bin/}
J2NET="dotnet $ROOT/src/J2Net.Cli/bin/Release/net10.0/j2net.dll"
[ -f "$O/conformance.jar" ] || { echo "run tests/run-conformance.sh first"; exit 1; }
if [ $# -gt 0 ]; then RUNS=("$*"); else RUNS=(
  "HashFuzz 0 3000 200"
  "ChmFuzz 0 3000 200"
  "PqFuzz 0 5000 300"
  "RandomFuzz 0 5000 200"
  "WeakFuzz 0 3000 200"
  "TreeFuzz 20000 400 200"
); fi
fail=0
for run in "${RUNS[@]}"; do
  set -- $run; c=$1; shift
  tag="$c-$(echo "$*" | tr ' ' '_')"
  ${JB}java -Duser.language=en -Duser.country=US -Dstdout.encoding=UTF-8 -cp "$O/conformance.jar" j2net.conformance.$c "$@" >"$O/fuzz-$tag.jvm.txt" 2>"$O/fuzz-$tag.jvm.err"; jrc=$?
  $J2NET run "$O/conformance.jar" --main j2net.conformance.$c -- "$@" >"$O/fuzz-$tag.net.txt" 2>"$O/fuzz-$tag.net.err"; nrc=$?
  if [ $jrc -eq 0 ] && [ $nrc -eq 0 ] && cmp -s "$O/fuzz-$tag.jvm.txt" "$O/fuzz-$tag.net.txt"; then
    printf 'SAME  %-11s %-16s %8d lines  %s\n' "$c" "$*" "$(wc -l <"$O/fuzz-$tag.jvm.txt")" "$(tail -1 "$O/fuzz-$tag.jvm.txt")"
  else
    printf 'DIFF  %-11s %-16s (jvm exit %d, j2net exit %d)\n' "$c" "$*" $jrc $nrc
    diff "$O/fuzz-$tag.jvm.txt" "$O/fuzz-$tag.net.txt" | head -${DIFFN:-8}; head -5 "$O/fuzz-$tag.net.err"; fail=$((fail+1))
  fi
done
[ $fail -eq 0 ]
