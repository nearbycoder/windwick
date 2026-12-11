#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
mkdir -p Local/Survey
exec Builds/Mac/Windwick.app/Contents/MacOS/Windwick -screen-fullscreen 0 -screen-width 1440 -screen-height 900 -windwickSurvey "$PWD/Local/Survey" -logFile "$PWD/Local/Survey.log"
