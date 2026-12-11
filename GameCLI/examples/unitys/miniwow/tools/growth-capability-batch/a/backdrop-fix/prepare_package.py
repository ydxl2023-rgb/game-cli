"""Prepare the isolated backdrop package; never copy into the frozen client or old staging tree."""
import difflib
import hashlib
import json
from pathlib import Path

area = Path(__file__).resolve().parent
product = area.parents[3]
manifest = []
patch = []
for staged in sorted((area / "staged").rglob("*.cs")):
    relative = staged.relative_to(area / "staged").as_posix()
    target = product / "client/Assets" / (relative if relative.startswith("Editor/") else "Scripts/" + relative)
    before = target.read_bytes() if target.exists() else b""
    after = staged.read_bytes()
    baseline = area / "baseline" / relative
    if target.exists() and not baseline.exists():
        baseline.parent.mkdir(parents=True, exist_ok=True)
        baseline.write_bytes(before)
    if baseline.exists():
        before = baseline.read_bytes()
    manifest.append({
        "staged": staged.relative_to(product).as_posix(),
        "target": target.relative_to(product).as_posix(),
        "baseSha256": hashlib.sha256(before).hexdigest() if baseline.exists() else None,
        "newSha256": hashlib.sha256(after).hexdigest(),
    })
    patch.extend(difflib.unified_diff(
        [line + "\n" for line in before.decode("utf-8-sig").splitlines()],
        [line + "\n" for line in after.decode("utf-8-sig").splitlines()],
        fromfile="a/" + target.relative_to(product).as_posix() if baseline.exists() else "/dev/null",
        tofile="b/" + target.relative_to(product).as_posix(),
    ))
(area / "manifest.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
(area / "review.patch").write_text("".join(patch), encoding="utf-8")
print(json.dumps({"files": len(manifest), "targets": [entry["target"] for entry in manifest]}, indent=2))
