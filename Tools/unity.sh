#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
UNITY="${UNITY:-/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/MacOS/Unity}"
mkdir -p Local Builds
name=${1:-Prepare}
shift || true
case "$name" in
    Mac) target=StandaloneOSX ;;
    Web) target=WebGL ;;
    Linux) target=StandaloneLinux64 ;;
    Windows) target=StandaloneWindows64 ;;
    IOS) target=iOS ;;
    Android) target=Android ;;
    Prepare) target=StandaloneOSX ;;
    *) echo "Unknown build target $name" >&2; exit 2 ;;
esac
"$UNITY" -buildTarget "$target" -batchmode -quit -projectPath "$PWD/Game" -executeMethod WindwickBuild."$name" -logFile "$PWD/Local/$name.log" "$@"
# Some graphics backends can return a successful build with no GPU programs.
if [ "$name" != Prepare ]; then
    awk -f Tools/shaders.awk "Local/$name.log" >&2
fi
