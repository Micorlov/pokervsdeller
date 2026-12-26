#!/bin/bash
# Run from any folder on macOS. Changes to scripts are made in the scratch copy.
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd)
root=$(cd "$here/../.." && pwd)
version=$(awk '/^m_EditorVersion:/ {print $2}' "$root/ProjectSettings/ProjectVersion.txt")
unity=${UNITY:-"/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"}
test -x "$unity"
mkdir -p "$root/Builds"
export REVIEW=$(mktemp -d "$root/Builds/DealerTests.XXXXXX")
echo "$REVIEW"
mkdir "$REVIEW/frames"
scratch=$(mktemp -d "${TMPDIR:-/tmp}/DealerTests.XXXXXX")
echo "Scratch copy at $scratch"
cd "$scratch"
cp -R "$root"/{Assets,Packages,ProjectSettings} .
cp "$here/DealerReview.cs" Assets/Game/
python3 "$here/prepare.py"
if [ "${CAPTURE:-0}" != 1 ]; then export SKIP=1; fi
"$unity" -batchmode -nographics -quit -buildTarget OSXUniversal -projectPath "$PWD" -executeMethod BuildGame.Mac -logFile "$REVIEW/build.log"
app="Builds/Poker Offline - 5 Card Draw.app"
exe=$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "$app/Contents/Info.plist")
"$app/Contents/MacOS/$exe" -screen-width 880 -screen-height 780 -screen-fullscreen 0 -logFile "$REVIEW/player.log" > "$REVIEW/run.log"
grep 'DEALER REVIEW' "$REVIEW/player.log"
