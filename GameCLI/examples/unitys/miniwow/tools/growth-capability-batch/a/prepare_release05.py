"""Prepare only the reviewed release05 files; never synchronize the entire historical staging tree."""
import difflib
import hashlib
import json
from pathlib import Path

product = Path(__file__).resolve().parents[3]
area = Path(__file__).resolve().parent
paths = [
    "Systems/Explore/ExploreHornPresentation.cs",
    "Systems/Explore/ExploreLevelPresentation.cs",
    "Systems/Explore/UI/ExploreNumberText.cs",
    "Systems/Explore/UI/UIExploreLevel.cs",
    "Systems/Explore/UI/UIExploreLevelTips.cs",
    "Systems/Explore/UI/UIExploreHorn.cs",
    "Systems/Explore/UI/UIExploreHornReward.cs",
    "Systems/Explore/VM/VMExploreLevel.cs",
    "Systems/Explore/VM/VMExploreHorn.cs",
    "Systems/Explore/VM/VMExploreReward.cs",
    "Editor/MiniwowExploreLevelSetup.cs",
    "Editor/MiniwowExploreSupplySetup.cs",
]
manifest = []
patch = []
for relative in paths:
    source = area / "staged" / relative
    target = product / "client/Assets" / (relative if relative.startswith("Editor/") else "Scripts/" + relative)
    before = target.read_bytes() if target.exists() else b""
    after = source.read_bytes()
    if before == after:
        continue
    manifest.append({
        "staged": source.relative_to(product).as_posix(),
        "target": target.relative_to(product).as_posix(),
        "baseSha256": hashlib.sha256(before).hexdigest() if target.exists() else None,
        "newSha256": hashlib.sha256(after).hexdigest(),
    })
    patch.extend(difflib.unified_diff(
        [line + "\n" for line in before.decode("utf-8-sig").splitlines()],
        [line + "\n" for line in after.decode("utf-8-sig").splitlines()],
        fromfile="a/" + target.relative_to(product).as_posix() if target.exists() else "/dev/null",
        tofile="b/" + target.relative_to(product).as_posix(),
    ))
(area / "release05-manifest.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
(area / "release05.patch").write_text("".join(patch), encoding="utf-8", newline="\n")
print(json.dumps({"files": len(manifest), "targets": [entry["target"] for entry in manifest]}, indent=2))
