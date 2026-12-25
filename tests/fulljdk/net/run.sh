#!/usr/bin/env bash
# java.net / NIO / HTTP / TLS over loopback: JVM and j2net --jdk, alone and against each other. JDK=/path/to/jdk-25 tests/fulljdk/net/run.sh
set -u
D=$(cd "$(dirname "$0")" && pwd); ROOT=$(cd "$D/../../.." && pwd); O=$ROOT/tests/out/net; J2="${J2NET:-dotnet $ROOT/src/J2Net.Cli/bin/Release/net10.0/j2net.dll}"
unset JAVA_TOOL_OPTIONS _JAVA_OPTIONS; mkdir -p "$O/c"
"$JDK/bin/javac" -nowarn -d "$O/c" "$D/NetCheck.java" || exit 1; "$JDK/bin/jar" --create --file "$O/net.jar" -C "$O/c" .
# throw-away certificate for "localhost", made here
[ -f "$O/test.p12" ] || "$JDK/bin/keytool" -genkeypair -alias t -keyalg EC -groupname secp256r1 -dname "CN=localhost" -ext san=dns:localhost,ip:127.0.0.1 -validity 3650 -storetype PKCS12 -storepass secret -keystore "$O/test.p12" 2>/dev/null
P="-Duser.language=en -Duser.country=US -Djava.net.preferIPv4Stack=true -Djava.net.useSystemProxies=false"
J="$JDK/bin/java $P -cp $O/net.jar NetCheck"; N="$J2 run $O/net.jar --main NetCheck --jdk $JDK --"; export J2NET_LOCALE=en-US; bad=0
same() { if cmp -s "$O/$2" "$O/$3"; then echo "SAME  $1 ($(wc -l <"$O/$2") probes)"; else echo "DIFF  $1"; diff "$O/$2" "$O/$3" | head -${DIFFN:-20} | cut -c1-220; bad=1; fi; }
pair() { : >"$O/port"; $2 server "$O/test.p12" "$O/port" 120000 >"$O/$1.server" 2>&1 & local s=$!; for i in $(seq 240); do [ -s "$O/port" ] && break; sleep 0.5; done; $3 client "$O/test.p12" "$O/port" >"$O/$1.client" 2>"$O/$1.err"; kill $s 2>/dev/null; wait $s 2>/dev/null; }
$J local "$O/test.p12" >"$O/jvm.local" 2>"$O/jvm.err"; $N local "$O/test.p12" >"$O/net.local" 2>"$O/net.err"; same "one process, j2net against JVM output" jvm.local net.local
pair jj "$J" "$J"; pair nj "$N" "$J"; pair jn "$J" "$N"
same "server j2net, client JVM" jj.client nj.client; same "server JVM, client j2net" jj.client jn.client
exit $bad
