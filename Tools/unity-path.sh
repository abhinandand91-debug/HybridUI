#!/bin/bash
# Usage: unity-path.sh <project-path>     editor for the project's ProjectVersion.txt
#        unity-path.sh --version <x.y.z>  editor for an explicit version
# Override the install root with UNITY_EDITORS_ROOT (default: Unity Hub's macOS location).
set -eu
if [ "$1" = "--version" ]; then
  VERSION="$2"
else
  VERSION="$(sed -n 's/^m_EditorVersion: //p' "$1/ProjectSettings/ProjectVersion.txt" | tr -d '[:space:]')"
fi
ROOT_DIR="${UNITY_EDITORS_ROOT:-/Applications/Unity/Hub/Editor}"
BINARY="$ROOT_DIR/$VERSION/Unity.app/Contents/MacOS/Unity"
if [ ! -x "$BINARY" ]; then
  echo "Unity $VERSION not found at $BINARY (set UNITY_EDITORS_ROOT)" >&2
  exit 1
fi
echo "$BINARY"
