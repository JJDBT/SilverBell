#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p build/cache
stage="$(mktemp -d "$PWD/build/bundle.XXXXXX")"
app="$stage/SilverBell.app"
res="$app/Contents/Resources"
mkdir -p "$app/Contents/MacOS" "$res"
cp Info.plist "$app/Contents/"
cp ../source/{pet,extra}.png ../{LICENSE,ARTWORK.md,NOTICE.md} "$res/"
# Use the upstream plugin icon and built-in dialogue. Do not execute bundled Windows binaries.
python3 - "$res" <<'PY'
from pathlib import Path
import json, re, sys, hashlib
res = Path(sys.argv[1])
for name in ['pet.png', 'extra.png']:
    digest = hashlib.sha256((res/name).read_bytes()).hexdigest()
    if f"{name}  {digest}" not in (res/'ARTWORK.md').read_text():
        sys.exit(f"Unexpected asset: {name}")
text = Path('../source/Surprises.cs').read_text(encoding='utf-8-sig')
lines = {k: json.loads('['+v+']') for k,v in re.findall(r'\{"(\w+)",new\[\]\{([^}]+)\}\}', text)}
if not {'head','pat','finish','rapid'} <= lines.keys():
    sys.exit("Missing local dialogue")
(res/'lines.json').write_text(json.dumps(lines, ensure_ascii=False))
# Wrap the unchanged 1024px PNG as the Retina icon.
import struct
icon = Path('../plugins/silverbell/assets/silverbell.png').read_bytes()
(res/'SilverBell.icns').write_bytes(struct.pack('>4sI4sI', b'icns', len(icon)+16, b'ic10', len(icon)+8) + icon)
PY
swiftc -O -target "$(uname -m)-apple-macosx13.0" -module-cache-path "$PWD/build/cache" Sources/*.swift -o "$app/Contents/MacOS/SilverBell"
codesign --force --sign - "$app"
codesign --verify --strict "$app"
dest="$PWD/plugins/silverbell-mac/SilverBell.app"
if [ -e "$dest" ]; then mv "$dest" "$stage/previous.app"; fi
mv "$app" "$dest"
echo "$dest"
