#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
M="${MONO_HOME:-/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/Resources/Scripting/MonoBleedingEdge}"
mkdir -p Local
"$M/bin/mono" "$M/lib/mono/4.5/csc.exe" -nologo -optimize+ -out:Local/Check.exe Game/Assets/Scripts/Core/*.cs Tools/Check.cs Tools/Performance.cs
"$M/bin/mono" Local/Check.exe "$@"
