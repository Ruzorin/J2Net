#!/usr/bin/env bash
# Compiles the glue (own Java code, MIT) against the local JDK 25 into src/J2Net.Translator/jdkglue.jar, which J2Net.Translator embeds.
# Only needed after a change in this folder. JDK=/path/to/jdk-25 src/jdkglue/build.sh
set -eu
D=$(cd "$(dirname "$0")" && pwd); JB=${JDK:+$JDK/bin/}; O=$(mktemp -d); trap 'rm -rf "$O"' EXIT
${JB}javac -nowarn -g:none -XDstringConcat=inline -d "$O" --patch-module java.base="$D" $(find "$D" -name '*.java') 2>&1 | grep -v "^Note:\|^warning\|^[0-9]* warning" || true
[ -f "$O/j2net/glue/JLA.class" ] || { echo "javac failed"; exit 1; }
(cd "$O" && ${JB}jar --create --no-manifest --date=2026-01-01T00:00:00Z --file "$D/../J2Net.Translator/jdkglue.jar" $(find . -name '*.class' | sort))
ls -l "$D/../J2Net.Translator/jdkglue.jar"
