#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
testapp="$PWD/build/SilverBellCheck.app"
# Keep test preferences independent across runs.
testid="local.silverbell.check.$(uuidgen)"
trap 'defaults delete "$testid" >/dev/null 2>&1 || true' EXIT
mkdir -p "$testapp/Contents/MacOS" "$testapp/Contents/Resources"
cp Info.plist "$testapp/Contents/"
plutil -replace CFBundleIdentifier -string "$testid" "$testapp/Contents/Info.plist"
cp plugins/silverbell-mac/SilverBell.app/Contents/Resources/* "$testapp/Contents/Resources/"
swiftc -module-cache-path "$PWD/build/cache" Sources/{PetView,Companion,Session}.swift Tests/UITest.swift -o "$testapp/Contents/MacOS/SilverBell"
codesign --force --sign - "$testapp"
"$testapp/Contents/MacOS/SilverBell" "$PWD/build"
