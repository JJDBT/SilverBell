"""Stage only the signed-off v1 runtime frames. No workshop exports or source media."""
import hashlib
import json
from pathlib import Path
import re
import sys

DIGEST = "58c9cf9d28e969cd5ef850d197551728aa5633e962aee84ebdccd39041300c90"
ROOT = Path(__file__).resolve().parents[1]


def verify(root, output=None):
    manifest = root / "manifest.json"
    if root.is_symlink() or manifest.is_symlink():
        raise ValueError("linked runtime directory or manifest")
    data = json.loads(manifest.read_bytes())
    groups = json.loads((ROOT / "fixtures/frames.json").read_bytes())["poses"]
    required = {key for _, _, *names in groups for key in names} - {"medal"}
    clips = data["clips"]
    if data["version"] != 1 or set(clips) != required:
        raise ValueError("unexpected R2 action table")
    names = {frame["file"] for c in clips.values() for frame in c["frames"]}
    if len(names) != 994 or sum(len(c["frames"]) for c in clips.values()) != 1313:
        raise ValueError("unexpected R2 frame count")
    if any(not re.fullmatch(r"[a-z_]+/[0-9]{4}\.png", name) for name in names):
        raise ValueError("invalid R2 path")
    actual = {p.relative_to(root).as_posix() for p in root.rglob("*") if p.is_file()}
    if actual != names | {"manifest.json"}:
        raise ValueError("unused or missing artwork")
    for key, start, n, ms in (("work", 0, 136, 4533), ("tap_laptop", 85, 23, 750)):
        seq = clips[key]["frames"]
        expected = [f"typing/{i:04}.png" for i in range(start, start + n)]
        if [f["file"] for f in seq] != expected or sum(f["ms"] for f in seq) != ms:
            raise ValueError("invalid two-hand sequence: " + key)
    if output:
        output.mkdir(parents=True, exist_ok=False)
    digest = hashlib.sha256()
    for name in sorted(names | {"manifest.json"}):
        path = root / name
        if path.is_symlink() or path.parent.is_symlink() or not path.is_file():
            raise ValueError("missing or linked asset " + name)
        b = path.read_bytes()
        digest.update((hashlib.sha256(b).hexdigest() + "  " + name + "\n").encode())
        if output:
            dest = output / name
            dest.parent.mkdir(exist_ok=True)
            dest.write_bytes(b)
    if digest.hexdigest() != DIGEST:
        raise ValueError("R2 asset digest mismatch")
    print("PASS R2: 23 actions, 1313 timed frames, 994 PNGs", DIGEST)


if __name__ == "__main__":
    if len(sys.argv) not in (2, 3):
        raise SystemExit("runtime-pack.py SOURCE [NEW_DESTINATION]")
    verify(*map(Path, sys.argv[1:]))
