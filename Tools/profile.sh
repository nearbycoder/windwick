#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
mkdir -p Local
log="$PWD/Local/Profile.log"
"${PLAYER:-Builds/Mac/Windwick.app/Contents/MacOS/Windwick}" -screen-fullscreen 0 -screen-width 1280 -screen-height 800 -windwickProfile -logFile "$log" >Local/profile-console.log 2>&1
grep -E 'PROFILE |BENCH ' "$log"
grep -q 'PROFILE complete' "$log"
if grep -E 'Exception:|Error:|failed to' "$log"; then exit 1; fi
