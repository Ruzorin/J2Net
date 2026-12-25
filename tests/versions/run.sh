#!/usr/bin/env bash
# Class file versions 70 and 71 (Java 26, 27): conformance programs re-marked as those versions must behave as before; 72 and preview
# class files must be refused. Run tests/run-conformance.sh first. JDK=/path/to/jdk-25 tests/versions/run.sh
set -u
D=$(cd "$(dirname "$0")" && pwd); ROOT=$(dirname "$(dirname "$D")"); O=$ROOT/tests/out; J2="${J2NET:-dotnet $ROOT/src/J2Net.Cli/bin/Release/net10.0/j2net.dll}"; bad=0
unset JAVA_TOOL_OPTIONS _JAVA_OPTIONS; export J2NET_LOCALE=en-US
for v in "70 0" "71 0"; do set -- $v; "$JDK/bin/java" "$D/Restamp.java" "$O/conformance.jar" "$O/v$1.jar" $1 $2
  for c in OpsCheck ExcCheck EnumCheck PatternCheck LangCheck ReflCheck BridgeCheck AnnCheck; do
    $J2 run "$O/v$1.jar" --main j2net.conformance.$c >"$O/v.txt" 2>/dev/null; cmp -s "$O/v.txt" "$O/$c.jvm.txt" && echo "SAME  $c as version $1" || { echo "DIFF  $c as version $1"; bad=1; }; done; done
for v in "72 0" "71 65535" "70 65535"; do set -- $v; "$JDK/bin/java" "$D/Restamp.java" "$O/conformance.jar" "$O/vx.jar" $1 $2
  if $J2 run "$O/vx.jar" --main j2net.conformance.OpsCheck 2>&1 | grep -q "class file version $1"; then echo "refused as it should: $1.$2"; else echo "DIFF  $1.$2 was not refused"; bad=1; fi; done
exit $bad
