#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
bash test.sh
bash build.sh
bash ui-test.sh
arch=$(uname -m)
arches=("$arch")
if [[ "${SILVERBELL_UNIVERSAL:-0}" == 1 ]]; then
  arch=universal
  arches=(arm64 x86_64)
fi
version=$(plutil -extract CFBundleShortVersionString raw Info.plist)
name="SilverBell-$version-macOS-$arch"
out="$(mktemp -d "$PWD/build/candidate.XXXXXX")"
root="$out/$name"
mkdir -p "$root/.agents/plugins"
cp .agents/plugins/marketplace.json "$root/.agents/plugins/"
cp README.md TESTING.md ../NOTICE.md ../LICENSE "$root/"
# Include only the expected plugin tree and the just-built application.
source_plugin=plugins/silverbell-mac
mkdir -p "$root/$source_plugin/.codex-plugin" "$root/$source_plugin/skills/silverbell-mac"
cp "$source_plugin/.mcp.json" "$root/$source_plugin/"
cp "$source_plugin/.codex-plugin/plugin.json" "$root/$source_plugin/.codex-plugin/"
cp "$source_plugin/skills/silverbell-mac/SKILL.md" "$root/$source_plugin/skills/silverbell-mac/"
ditto "$source_plugin/SilverBell.app" "$root/$source_plugin/SilverBell.app"
ditto -c -k --keepParent "$root" "$out/$name.zip"
ditto -x -k "$out/$name.zip" "$out/check"
plugin="$out/check/$name/plugins/silverbell-mac"
app="$plugin/SilverBell.app"
if [[ -n "${SILVERBELL_PACK:-}" ]]; then
  python3 ../tools/runtime-pack.py --candidate "$app/Contents/Resources/animations"
else
  test ! -e "$app/Contents/Resources/animations"
fi
test -s "$plugin/.mcp.json"
test -s "$plugin/.codex-plugin/plugin.json"
test -s "$plugin/skills/silverbell-mac/SKILL.md"
test -s "$out/check/$name/.agents/plugins/marketplace.json"
test "$(plutil -extract CFBundleShortVersionString raw "$app/Contents/Info.plist")" = "$version"
for file in pet.png extra.png SilverBell.icns lines.json NOTICE.md ARTWORK.md LICENSE; do
  test -s "$app/Contents/Resources/$file"
done
lipo -info "$app/Contents/MacOS/SilverBell"
lipo "$app/Contents/MacOS/SilverBell" -verify_arch "${arches[@]}"
codesign --verify --strict --deep --all-architectures "$app"
echo "OK · extracted app, verified signature and ${arches[*]} on $(uname -m)"
# Exercise the extracted executable without reading the developer's own chat history.
empty="$(mktemp -d "$out/profile.XXXXXX")"
result=0
CODEX_HOME="$empty" "$app/Contents/MacOS/SilverBell" --status > "$out/status.txt" || result=$?
test "$result" = 1
grep -q "上下文" "$out/status.txt"
echo "OK · extracted executable disconnected status"
if [[ "${GITHUB_ACTIONS:-}" == true ]]; then python3 ../tools/check-bridge.py "$plugin"; fi
cd "$out"
shasum -a 256 "$name.zip" | tee SHA256SUMS-macOS.txt
echo "$out"
