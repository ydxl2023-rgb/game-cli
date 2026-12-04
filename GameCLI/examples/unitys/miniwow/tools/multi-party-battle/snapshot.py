"""Record reviewable candidate hashes and preserve the pre-existing dirty baseline."""
import argparse
import datetime
import hashlib
import json
from pathlib import Path
import shutil
import subprocess

ROOT = Path(__file__).resolve().parents[2]


def git(*args):
    return subprocess.check_output(["git", "-C", str(ROOT), *args])


def capture(label, baseline):
    destination = ROOT / "client/Library/GameCLI/MultiPartyBattle" / label
    destination.mkdir(parents=True, exist_ok=False)
    paths = []
    for folder in ("client/Assets", "client/LocalPackages", "client/Packages", "client/ProjectSettings", "config"):
        paths.extend(path for path in (ROOT / folder).rglob("*") if path.is_file()
                     and not any(part in {".git", ".svn", "bin", "obj", "node_modules", "__pycache__"}
                                 for part in path.relative_to(ROOT / folder).parts))
    rows = [{"path": path.relative_to(ROOT).as_posix(), "bytes": path.stat().st_size,
             "sha256": hashlib.sha256(path.read_bytes()).hexdigest()} for path in sorted(paths)]
    manifest = {"label": label, "utc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
                "identity": json.loads((ROOT / "client/ProjectSettings/GameCLIProject.json").read_text()),
                "head": git("rev-parse", "HEAD").decode().strip(), "files": rows}
    raw = (json.dumps(manifest, ensure_ascii=False, indent=2) + "\n").encode()
    (destination / "manifest.json").write_bytes(raw)
    (destination / "status.txt").write_bytes(git("status", "--short"))
    (destination / "tracked.patch").write_bytes(git("diff", "--binary", "HEAD"))
    if baseline:
        names = git("ls-files", "--modified", "--others", "--exclude-standard", "-z", "--", ".")
        for name in names.decode().split("\0"):
            if not name:
                continue
            source = ROOT / name
            if source.is_file():
                target = destination / "preserved" / name
                target.parent.mkdir(parents=True, exist_ok=True)
                shutil.copy2(source, target)
    print(json.dumps({"directory": str(destination), "files": len(rows),
                      "manifestSha256": hashlib.sha256(raw).hexdigest()}))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("label")
    parser.add_argument("--baseline", action="store_true")
    arguments = parser.parse_args()
    capture(arguments.label, arguments.baseline)
