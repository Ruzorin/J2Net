#!/usr/bin/env bash
# builds the packages into artifacts/: J2Net.Runtime, J2Net.Translator, J2Net (MSBuild integration), J2Net.Tool (dotnet tool)
set -eu
cd "$(dirname "$0")"
for p in src/J2Net.Runtime src/J2Net.Translator src/J2Net.Cli src/J2Net.MSBuild; do dotnet pack -c Release -nologo -v q "$p"; done
ls -l artifacts/*.nupkg
