#!/usr/bin/env bash
# Small programs in full JDK mode against the JVM: tests/fulljdk/run-small.sh. Needs JDK=/path/to/jdk-25 and a built j2net.
set -u
D=$(cd "$(dirname "$0")" && pwd); ROOT=$(cd "$D/../.." && pwd); O=$ROOT/tests/out/fulljdk; J2="${J2NET:-dotnet $ROOT/src/J2Net.Cli/bin/Release/net10.0/j2net.dll}"
unset JAVA_TOOL_OPTIONS _JAVA_OPTIONS; mkdir -p "$O/c"; export J2NET_LOCALE=en-US; bad=0
"$JDK/bin/javac" -nowarn -d "$O/c" "$D"/{DefCheck,GenCheck,DescCheck,ItfCheck}.java "$D/files/CrossMove.java" "$ROOT/tests/conformance/src/j2net/conformance/FileOpsCheck.java" 2>&1 | grep error
"$JDK/bin/jar" --create --file "$O/small.jar" -C "$O/c" .
run() { local n=$1; shift; "$JDK/bin/java" -Duser.language=en -Duser.country=US -cp "$O/small.jar" "$@" >"$O/$n.jvm" 2>/dev/null; $J2 run "$O/small.jar" --main "$1" --jdk "$JDK" -- "${@:2}" >"$O/$n.net" 2>"$O/$n.err"
  if [ -s "$O/$n.jvm" ] && cmp -s "$O/$n.jvm" "$O/$n.net"; then echo "SAME  $n ($(wc -l <"$O/$n.jvm") lines)"; else echo "DIFF  $n"; diff "$O/$n.jvm" "$O/$n.net" | head -10 | cut -c1-200; bad=1; fi; }
run FileOpsCheck j2net.conformance.FileOpsCheck; run DefCheck DefCheck; run GenCheck GenCheck; run DescCheck DescCheck; run ItfCheck ItfCheck
[ -d /dev/shm ] && run CrossMove CrossMove /tmp /dev/shm   # two file systems
exit $bad
