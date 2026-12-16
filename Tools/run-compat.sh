#!/bin/bash
# Usage: run-compat.sh
# Checks that Assets/HybridUI compiles and its EditMode tests pass on the Unity 2022.3 baseline.
# Builds a throwaway project in TestOutput/Compat2022 (git-ignored) holding a copy of Assets/HybridUI only,
# so the main Unity 6 project is never opened by an older editor.
set -u
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
VERSION="2022.3.62f3"
PROJECT="$ROOT/TestOutput/Compat2022"
OUT="$ROOT/TestOutput/Compat2022Results"
UNITY="$("$ROOT/Tools/unity-path.sh" --version "$VERSION")" || exit 1
mkdir -p "$PROJECT/Assets" "$PROJECT/Packages" "$PROJECT/ProjectSettings" "$OUT"
rm -f "$OUT"/*.xml
rsync -a --delete "$ROOT/Assets/HybridUI/" "$PROJECT/Assets/HybridUI/"
echo "m_EditorVersion: $VERSION" > "$PROJECT/ProjectSettings/ProjectVersion.txt.new"
if ! grep -q "$VERSION" "$PROJECT/ProjectSettings/ProjectVersion.txt" 2>/dev/null; then
  mv "$PROJECT/ProjectSettings/ProjectVersion.txt.new" "$PROJECT/ProjectSettings/ProjectVersion.txt"
else
  rm "$PROJECT/ProjectSettings/ProjectVersion.txt.new"
fi
cat > "$PROJECT/Packages/manifest.json" <<JSON
{
  "dependencies": {
    "com.unity.test-framework": "1.1.33",
    "com.unity.ugui": "1.0.0",
    "com.unity.modules.uielements": "1.0.0",
    "com.unity.modules.ui": "1.0.0",
    "com.unity.modules.imgui": "1.0.0",
    "com.unity.modules.jsonserialize": "1.0.0"
  }
}
JSON
"$UNITY" -batchmode -nographics -projectPath "$PROJECT" -runTests -testPlatform EditMode \
  -testResults "$OUT/EditMode.xml" -logFile "$OUT/EditMode.log"
echo "unity $VERSION exit code: $?  log: $OUT/EditMode.log"
python3 "$ROOT/Tools/hybridui_tests.py" summary --results "$OUT/EditMode.xml" --mode "EditMode (Unity $VERSION)" --log "$OUT/EditMode.log"
