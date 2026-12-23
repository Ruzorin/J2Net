#!/usr/bin/env bash
# Translates every jar below ~/.m2 on its own (default mode, dependencies absent) and compiles every method with the JIT.
# out/scan.tsv: jar, result (ok | error | timeout | no classes), classes, methods the JIT rejected, unsupported places
set -u
D=$(cd "$(dirname "$0")" && pwd); ROOT=$(dirname "$(dirname "$D")"); O=$D/out; M2=${M2:-$HOME/.m2}; T=${T:-120}
unset JAVA_TOOL_OPTIONS _JAVA_OPTIONS; export J2NET_LIBCACHE=off
mkdir -p "$O"; : >"$O/scan.tsv"
find "$M2" -name '*.jar' ! -name '*-sources.jar' | sort | while read -r j; do
  n=$(basename "$j" .jar)
  if ! unzip -Z1 "$j" 2>/dev/null | grep '\.class$' | grep -qv '^META-INF/\|module-info'; then printf '%s\tno classes\t0\t0\t0\n' "$n" >>"$O/scan.tsv"; continue; fi
  timeout "$T" dotnet "$ROOT/src/J2Net.Cli/bin/Release/net10.0/j2net.dll" scan "$j" >"$O/scan.out" 2>"$O/scan.err"; rc=$?
  c=$(sed -n 's/^\([0-9]*\) classes translated.*/\1/p' "$O/scan.out"); p=$(sed -n 's/^problems: //p' "$O/scan.out"); b=$(grep -c '^  JIT ' "$O/scan.out")
  if [ $rc = 124 ]; then r=timeout; elif [ -n "$c" ]; then r=ok; else r="error: $(grep -m1 -i 'exception' "$O/scan.err" | cut -c1-150)"; fi
  printf '%s\t%s\t%s\t%s\t%s\n' "$n" "$r" "${c:-0}" "$b" "${p:-0}" >>"$O/scan.tsv"
done
rm -f "$O/scan.out" "$O/scan.err"; cut -f2 "$O/scan.tsv" | sed 's/:.*//' | sort | uniq -c
