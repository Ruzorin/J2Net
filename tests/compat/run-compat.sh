#!/usr/bin/env bash
# Library compatibility: every program in smoke/ uses one third-party library. It runs on the JVM, through J2Net's default mode and in
# full JDK mode; stdout must be byte-identical to the JVM.  JDK=/path/to/jdk-25 tests/compat/run-compat.sh [Name ...]
# Jars are looked up by file name in M2 (default ~/.m2) and are not part of this repository. Results: out/results.tsv
set -u
D=$(cd "$(dirname "$0")" && pwd); ROOT=$(dirname "$(dirname "$D")"); O=$D/out; M2=${M2:-$HOME/.m2}; JB=$JDK/bin
unset JAVA_TOOL_OPTIONS _JAVA_OPTIONS
J="dotnet $ROOT/src/J2Net.Cli/bin/Release/net10.0/j2net.dll"; T=${T:-90}
mkdir -p "$O/c" "$O/cache"; [ -f "$O/jars.txt" ] || find "$M2" -name '*.jar' >"$O/jars.txt"
[ $# -eq 0 ] && { set -- $(cd "$D/smoke" && ls *.java | sed 's/Smoke\.java//'); : >"$O/results.tsv"; }
why() { # first useful error line, or the first differing line
  grep -hoE "(NoClassDefFoundError|NoSuchMethodError|NoSuchFieldError|UnsatisfiedLinkError|Unhandled exception|java\.[a-z.]+\.[A-Za-z]+(Error|Exception)|com\.[A-Za-z.]+Exception).*" "$1.err" | tail -1 | cut -c1-170 | grep . || { diff "$2" "$1.txt" | grep '^>' | head -1 | cut -c1-150 | grep .; } || echo "output differs"; }
for n in "$@"; do
  jars=""; miss=""
  for j in $(sed -n '1s#^// jars: ##p' "$D/smoke/${n}Smoke.java"); do f=$(grep -m1 "/$j\.jar$" "$O/jars.txt"); [ -n "$f" ] && jars="$jars${jars:+:}$f" || miss="$miss $j"; done
  if [ -n "$miss" ]; then r="$n\t-\tskipped\tskipped\tmissing jar:$miss\t"
  elif rm -rf "$O/c/$n"; ! $JB/javac -nowarn -cp "$jars" -d "$O/c/$n" "$D/smoke/${n}Smoke.java" >"$O/$n.javac" 2>&1; then r="$n\t-\tskipped\tskipped\tdoes not compile\t"
  else
    (cd "$O/c/$n" && $JB/jar --create --file "$O/c/$n.jar" .)
    $JB/java -Duser.language=en -Duser.country=US -Dstdout.encoding=UTF-8 -cp "$O/c/$n.jar:$jars" "${n}Smoke" >"$O/$n.jvm" 2>"$O/$n.jvm.err" || echo "$n: exit $? on the JVM" >&2
    res() { # mode-suffix extra-args
      J2NET_LIBCACHE=$O/cache/$1 J2NET_LIBLOG=0 timeout $T $J run "$O/c/$n.jar" --main "${n}Smoke" --lib "$jars" --no-jit-check "${@:2}" >"$O/$n.$1.txt" 2>"$O/$n.$1.err"; local rc=$?
      if cmp -s "$O/$n.jvm" "$O/$n.$1.txt" && [ $rc = 0 ]; then echo -e "identical\t"; elif [ $rc = 124 ]; then echo -e "fails\ttimeout after $T s"; else echo -e "fails\t$(why "$O/$n.$1" "$O/$n.jvm")"; fi; }
    s=$(res shim); k=$(res jdk --jdk "$JDK")
    r="$n\t$(wc -l <"$O/$n.jvm")\t${s%%$'\t'*}\t${k%%$'\t'*}\t${s#*$'\t'}\t${k#*$'\t'}"
  fi
  grep -v "^$n	" "$O/results.tsv" >"$O/r.tmp" 2>/dev/null; echo -e "$r" >>"$O/r.tmp"; sort "$O/r.tmp" >"$O/results.tsv"; echo -e "$r" | cut -c1-260
done
echo "total $(wc -l <"$O/results.tsv"); default mode identical: $(cut -f3 "$O/results.tsv" | grep -c identical); full JDK mode identical: $(cut -f4 "$O/results.tsv" | grep -c identical)"
