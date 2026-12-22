#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p build/cache
swiftc -module-cache-path "$PWD/build/cache" Sources/Session.swift Tests/SessionTest.swift -o build/session-test
build/session-test
plutil -lint Info.plist
python3 -m json.tool .agents/plugins/marketplace.json >/dev/null
python3 -m json.tool plugins/silverbell-mac/.codex-plugin/plugin.json >/dev/null
