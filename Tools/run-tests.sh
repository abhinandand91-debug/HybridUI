#!/bin/bash
# Usage: run-tests.sh <EditMode|PlayMode>
# Runs the HybridUI Unity project (repository root, Unity 6) in batch mode and prints the real counts.
# Exit code 0 only if at least one test ran and none failed. Close the project in the Editor first.
set -u
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
MODE="${1:?EditMode or PlayMode}"
OUT="$ROOT/TestOutput/Main"
UNITY="$("$ROOT/Tools/unity-path.sh" "$ROOT")" || exit 1
mkdir -p "$OUT"
rm -f "$OUT/$MODE.xml"
"$UNITY" -batchmode -nographics -projectPath "$ROOT" -runTests -testPlatform "$MODE" \
  -testResults "$OUT/$MODE.xml" -logFile "$OUT/$MODE.log"
echo "unity exit code: $?  log: $OUT/$MODE.log"
python3 "$ROOT/Tools/hybridui_tests.py" summary --results "$OUT/$MODE.xml" --mode "$MODE" --log "$OUT/$MODE.log"
