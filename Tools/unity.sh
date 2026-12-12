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
run_windwick_build() {
    "$UNITY" -buildTarget "$target" -batchmode -quit -projectPath "$PWD/Game" \
        -executeMethod WindwickBuild."$name" -logFile "$PWD/Local/$name.log" "$@"
}
run_windwick_build "$@"
# Some graphics backends can return a successful build with no GPU programs.
if [ "$name" != Prepare ]; then
    # An incremental build can reuse every shader and omit all counts.
    # Get a fresh report once in that case. Errors and partial reports fail.
    if ! grep -qE "^Serialized binary data for shader Windwick/|Shader error in 'Windwick/" "Local/$name.log"; then
        echo "Cached shader data. Rebuilding $name to verify GPU programs."
        run_windwick_build -windwickRebuild "$@"
    fi
    awk -f Tools/shaders.awk "Local/$name.log" >&2
fi
