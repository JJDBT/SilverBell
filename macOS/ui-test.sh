#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p build/cache
# A deterministic 512px RGBA fixture with both transparent and visible pixels.
python3 - <<'PY'
import struct, zlib
from pathlib import Path
def part(tag, data):
    return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data))
header = struct.pack(">IIBBBBB", 512, 512, 8, 6, 0, 0, 0)
row = bytes(1) + bytes(1024) + bytes([215, 40, 58, 255]) * 256
Path("build/rgba-512.png").write_bytes(bytes.fromhex("89504e470d0a1a0a") +
    part(b"IHDR", header) + part(b"IDAT", zlib.compress(row * 512)) + part(b"IEND", b""))
PY
testapp="$(mktemp -d "$PWD/build/ui.XXXXXX")/SilverBellCheck.app"
# Keep test preferences independent across runs.
testid="local.silverbell.check.$(uuidgen)"
trap 'defaults delete "$testid" >/dev/null 2>&1 || true' EXIT
mkdir -p "$testapp/Contents/MacOS" "$testapp/Contents/Resources"
cp Info.plist "$testapp/Contents/"
plutil -replace CFBundleIdentifier -string "$testid" "$testapp/Contents/Info.plist"
cp -R plugins/silverbell-mac/SilverBell.app/Contents/Resources/* "$testapp/Contents/Resources/"
swiftc -O -D SILVER_TEST -module-cache-path "$PWD/build/cache" Sources/{PetView,Companion,Session,FramePlayer,LocalBridge}.swift Tests/UITest.swift -o "$testapp/Contents/MacOS/SilverBell"
codesign --force --sign - "$testapp"
"$testapp/Contents/MacOS/SilverBell" "$PWD/build"
# Isolated app identity, synthetic host presence and real AppKit / stdio lifetimes.
hostapp="$(mktemp -d "$PWD/build/lifetime.XXXXXX")/SilverBellHostTest.app"
mkdir -p "$hostapp/Contents/MacOS" "$hostapp/Contents/Resources"
cp "$testapp/Contents/Info.plist" "$hostapp/Contents/"
cp "$testapp/Contents/Resources/"{pet.png,extra.png,lines.json} "$hostapp/Contents/Resources/"
swiftc -O -D SILVER_HOST_TEST -module-cache-path "$PWD/build/cache" Sources/*.swift -o "$hostapp/Contents/MacOS/SilverBell"
codesign --force --sign - "$hostapp"
python3 ../tools/check-lifetime.py "$hostapp/Contents/MacOS/SilverBell"
