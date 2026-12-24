#!/usr/bin/env bash
# File.renameTo by the Windows rule (a target is never replaced), checked on any system: FileOpsCheck must differ from the usual output
# in exactly two lines, as observed on a JVM on Windows. Run tests/run-conformance.sh first.
set -u
D=$(cd "$(dirname "$0")" && pwd); O=$D/out; J2="${J2NET:-dotnet $(dirname "$D")/src/J2Net.Cli/bin/Release/net10.0/j2net.dll}"
J2NET_TEST_RENAME=windows $J2 run "$O/conformance.jar" --main j2net.conformance.FileOpsCheck >"$O/rename.net.txt" 2>"$O/rename.err"
sed -e "s|^renameTo file: .*|renameTo file: false  {a='AAA', b='BBBBB', e=/, full=/, full/x='X'}|" \
    -e "s|^rename folder to empty folder: .*|rename folder to empty folder: false  {a='AAA', b='BBBBB', e=/, full=/, full/x='X'}|" "$O/FileOpsCheck.jvm.txt" >"$O/rename.want.txt"
if [ "$(diff "$O/FileOpsCheck.jvm.txt" "$O/rename.want.txt" | grep -c '^>')" = 2 ] && cmp -s "$O/rename.want.txt" "$O/rename.net.txt"; then echo "SAME  renameTo with the Windows rule"
else echo "DIFF  renameTo with the Windows rule"; diff "$O/rename.want.txt" "$O/rename.net.txt" | head -10; exit 1; fi
