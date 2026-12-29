"""Build from the pinned R1 set, replacing only work with the P5b typing loop."""
import hashlib
import json
from pathlib import Path
import re
import sys

R1 = "0f42fac83e5a6aaa1bc59936a61896524b2f8d1aab71528a8bd130513c8d856d"
P5B = "185c8a39d1f387cc542f083ce1e213c4b35691204e6611e4e75c8bae57c06d44"
ROOT = Path(__file__).resolve().parents[1]


def read(root, name):
    path = root / name
    if root.is_symlink() or path.is_symlink() or path.parent.is_symlink() or not path.is_file():
        raise ValueError("missing or linked asset " + name)
    return path.read_bytes()


def typing():
    # Preserve the original 30 fps time boundaries, including the final 4533 ms.
    return {"loop": True, "fallback": "work", "frames": [
        {"file": f"typing/{i:04}.png", "ms": round((i + 1) * 1000 / 30) - round(i * 1000 / 30)}
        for i in range(136)
    ]}


def names(data):
    return {frame["file"] for c in data["clips"].values() for frame in c["frames"]}


def verify(root, candidate=False):
    data = json.loads(read(root, "manifest.json"))
    groups = json.loads((ROOT / "fixtures/frames.json").read_bytes())["poses"]
    required = {key for _, _, *actions in groups for key in actions} - {"medal"}
    clips = data["clips"]
    if data["version"] != 1 or set(clips) != required:
        raise ValueError("unexpected action table")
    if candidate and clips["work"] != typing():
        raise ValueError("missing two-hand P5b typing sequence")
    files = names(data)
    if any(not re.fullmatch(r"[a-z_]+/[0-9]{4}\.png", name) for name in files):
        raise ValueError("invalid frame path")
    digest = hashlib.sha256()
    for name in sorted(files | {"manifest.json"}):
        b = read(root, name)
        digest.update((hashlib.sha256(b).hexdigest() + "  " + name + "\n").encode())
    if digest.hexdigest() != (P5B if candidate else R1):
        raise ValueError("runtime asset digest mismatch")
    label = "P5b" if candidate else "R1"
    count = sum(len(c["frames"]) for c in clips.values())
    print(f"PASS {label}: 23 actions, {count} timed frames, {len(files)} PNGs", digest.hexdigest())
    return data


def stage(root, output):
    data = verify(root)
    data["clips"]["work"] = typing()
    output.mkdir(parents=True, exist_ok=False)
    # Keep the 18 old work/ frames used by tap_laptop, but no unused frames.
    for name in sorted(names(data)):
        source = ROOT / "artwork" if name.startswith("typing/") else root
        dest = output / name
        dest.parent.mkdir(exist_ok=True)
        dest.write_bytes(read(source, name))
    (output / "manifest.json").write_bytes(json.dumps(data, separators=(",", ":")).encode())
    verify(output, candidate=True)


if __name__ == "__main__":
    if len(sys.argv) == 2:
        verify(Path(sys.argv[1]))
    elif len(sys.argv) == 3 and sys.argv[1] == "--candidate":
        verify(Path(sys.argv[2]), candidate=True)
    elif len(sys.argv) == 3:
        stage(Path(sys.argv[1]), Path(sys.argv[2]))
    else:
        raise SystemExit("runtime-pack.py SOURCE [NEW_DESTINATION] | --candidate EXTRACTED")
