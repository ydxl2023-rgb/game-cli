"""Produce a precise file impact list between two immutable candidate manifests."""
import argparse
import hashlib
import json
from pathlib import Path

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("before", type=Path)
parser.add_argument("after", type=Path)
parser.add_argument("--output", type=Path, required=True)
arguments = parser.parse_args()
before = json.loads(arguments.before.read_text(encoding="utf8"))
after = json.loads(arguments.after.read_text(encoding="utf8"))
assert before["identity"] == after["identity"]
previous = {row["path"]: row for row in before["files"]}
current = {row["path"]: row for row in after["files"]}
result = dict(before=before["label"], after=after["label"],
              beforeManifestSha256=hashlib.sha256(arguments.before.read_bytes()).hexdigest(),
              afterManifestSha256=hashlib.sha256(arguments.after.read_bytes()).hexdigest(),
              added=[current[key] for key in sorted(current.keys() - previous.keys())],
              removed=[previous[key] for key in sorted(previous.keys() - current.keys())],
              changed=[dict(path=key, before=previous[key], after=current[key])
                       for key in sorted(previous.keys() & current.keys())
                       if previous[key]["sha256"] != current[key]["sha256"]])
arguments.output.write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
print(json.dumps({key: len(result[key]) for key in ["added", "removed", "changed"]}))
