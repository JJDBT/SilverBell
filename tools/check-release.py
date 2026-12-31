"""Offline candidate consistency checks. No application or user profile access."""
from pathlib import Path
import csv
import hashlib
import json
import plistlib
import re

repo = Path(__file__).resolve().parents[1]
mac = repo / "macOS"


def check(condition, name):
    if not condition:
        raise SystemExit("FAIL " + name)


def load(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


release = (repo / "source/Release.cs").read_text(encoding="utf-8-sig")
version = re.search(r'Version="(\d+\.\d+\.\d+)"', release).group(1)
info = plistlib.loads((mac / "Info.plist").read_bytes())
check(info["CFBundleShortVersionString"] == version, "Mac bundle version")
check(info["LSMinimumSystemVersion"] == "13.0", "Mac deployment target")
for root, name in [(repo, "silverbell"), (mac, "silverbell-mac")]:
    market = load(root / ".agents/plugins/marketplace.json")
    item = next(p for p in market["plugins"] if p["name"] == name)
    check(item["source"]["path"] == "./plugins/" + name, name + " path")
    plugin = root / "plugins" / name
    metadata = load(plugin / ".codex-plugin/plugin.json")
    check(metadata["name"] == name, name + " identity")
    check(metadata["version"] == version, name + " version")
    check(metadata.get("mcpServers") == "./.mcp.json", name + " MCP manifest")
    target = "./bin/DragonDock.exe" if root == repo else "./SilverBell.app/Contents/MacOS/SilverBell"
    check(load(plugin / ".mcp.json")["mcpServers"] == {"silverbell": {
        "command": target, "args": ["--mcp"], "cwd": "."}}, name + " stdio entry")
    check((plugin / "skills" / name / "SKILL.md").is_file(), name + " skill")
publish = (repo / ".github/workflows/publish.yml").read_text(encoding="utf-8")
native = (repo / ".github/workflows/macos.yml").read_text(encoding="utf-8")
for item in (f"tags: [v{version}]", f"release%2Fv{version}", f"SilverBell-{version}-windows-x64.exe",
             f"SilverBell-{version}-macOS-universal.zip", f"RELEASE_NOTES-{version}.md"):
    check(item in publish, "release automation mismatch: " + item)
check((repo / f"RELEASE_NOTES-{version}.md").is_file(), "missing release notes")
check("SilverBell-macOS-macos-26 " in publish and "SilverBell-macOS-" in native and
      "macos-26-intel" in native, "Mac artifact mapping")
check((repo / "macOS/Sources/main.swift").read_text(encoding="utf-8-sig").count("--bind-thread") >= 1, "Mac binding entry")
art = (repo / "ARTWORK.md").read_text(encoding="utf-8-sig")
for name in ("pet.png", "extra.png"):
    check(name + "  " + sha(repo / "source" / name) in art, name)
with (repo / "originals.csv").open(encoding="utf-8-sig") as f:
    originals = list(csv.DictReader(f))
for row in originals:
    check(sha(repo / "source/Album" / row["File"]) == row["SHA256"].lower(), row["File"])
check(len(originals) > 0, "empty original inventory")
windows = (repo / "source/FramePlayer.cs").read_text(encoding="utf-8-sig")
swift = (mac / "Sources/FramePlayer.swift").read_text(encoding="utf-8-sig")
names = re.findall(r'"([a-z_]+)"', windows.split("actions = {")[1].split("};")[0])
mac_names = swift.split('actions = Set("')[1].split('"')[0].split()
check(set(names) == set(mac_names), "animation names")
frames = load(repo / "fixtures/frames.json")
groups = frames["poses"]
tested = [action for _, _, *actions in groups for action in actions]
check(sorted(tested) == sorted(names) == sorted(mac_names), "missing or duplicate tested action")
check(sorted(cell for _, cell, *_ in groups) == [0, 1, 2, 3, 4, 5, 7], "static cells")
session = load(repo / "fixtures/session.json")
check(all(session[k] for k in ("routes", "events", "turns")), "empty session fixture")
print(f"PASS {version}, both marketplaces, {len(originals)} originals, 2 sheets, {len(names)} actions and fixtures")
