"""Independently verify candidate delta and frozen resource identity without operating Unity."""
import hashlib
import json
import re
from pathlib import Path
from s2_runner import ROOT, CLIENT, read_json, check_manifest

EVIDENCE = CLIENT / "Library/GameCLI/MultiPartyBattle/acceptance"


def sha(data):
    return hashlib.sha256(data).hexdigest()


before_path = CLIENT / "Library/GameCLI/MultiPartyBattle/s2-equipment-candidate-01/manifest.json"
after_path = CLIENT / "Library/GameCLI/MultiPartyBattle/s2-equipment-candidate-02/manifest.json"
before = read_json(before_path)
after = read_json(after_path)
current = check_manifest(after_path)
before_files = {row["path"]: row for row in before["files"]}
after_files = {row["path"]: row for row in after["files"]}
assert before_files.keys() == after_files.keys()
changed = [key for key in before_files if before_files[key]["sha256"] != after_files[key]["sha256"]]
declared = read_json(ROOT / "tools/multi-party-battle/equipment-candidate-01-to-02.json")
assert sorted(changed) == sorted(row["path"] for row in declared["changed"])
assert len(changed) == 8
for row in declared["changed"]:
    assert row["before"] == before_files[row["path"]]
    assert row["after"] == after_files[row["path"]]

# Reverse the exact handed-off source patch in memory and prove it reconstructs
# each candidate01 C# file hash; this detects unrelated code edits in the delta.
patch = (ROOT / "tools/multi-party-battle/b/MW-062-item-tier-v7.patch").read_text(encoding="utf8")
verified_sources = []
for section in patch.split("--- a/")[1:]:
    path = section.splitlines()[0]
    # These files contain mixed CRLF/LF. Preserve every unchanged context byte;
    # try only the deleted original line's two possible Windows line endings.
    hashes = []
    for old_ending in ["\n", "\r\n"]:
        reconstructed = (ROOT / path).read_bytes().decode("utf8").splitlines(keepends=True)
        for hunk in reversed(re.split(r"^@@[^\n]*\n", section, flags=re.M)[1:]):
            lines = hunk.splitlines()
            new = [line[1:] for line in lines if line[:1] in [" ", "+"]]
            positions = [index for index in range(len(reconstructed) - len(new) + 1)
                if [line.rstrip("\r\n") for line in reconstructed[index:index + len(new)]] == new]
            assert len(positions) == 1, path
            position = positions[0]
            consumed = 0
            old = []
            for line in lines:
                if line.startswith(" "):
                    old.append(reconstructed[position + consumed])
                    consumed += 1
                elif line.startswith("+"):
                    consumed += 1
                elif line.startswith("-"):
                    old.append(line[1:] + old_ending)
            reconstructed[position:position + len(new)] = old
        hashes.append(sha("".join(reconstructed).encode("utf8")))
    assert before_files[path]["sha256"] in hashes, path
    verified_sources.append({"path": path, "beforeHashReconstructed": before_files[path]["sha256"]})

prior_resources = {row["destination"]: row for row in read_json(EVIDENCE / "offline-062/resource-map-current.json")}
resources = read_json(ROOT / "tools/multi-party-battle/RESOURCE-MAP-equipment.json")
audited = []
for row in resources:
    source = (Path(prior_resources[row["destination"]]["actualSource"])
        if row["destination"] in prior_resources else ROOT / row["source"])
    target = CLIENT / row["destination"]
    guid = re.search(r"^guid: (\S+)", Path(str(target) + ".meta").read_text(), re.M).group(1)
    assert sha(source.read_bytes()) == sha(target.read_bytes()) == row["sha256"], {
        "source": str(source), "target": str(target), "sourceSha": sha(source.read_bytes()),
        "targetSha": sha(target.read_bytes()), "registered": row["sha256"]}
    assert guid == row["unityGuid"]
    assert all(row.get(key) for key in ["packageId", "itemId", "originalVersion", "manifestSha256",
                                      "bundle", "serializedFile", "packagePathId"])
    audited.append({"source": str(source), "destination": row["destination"], "sha256": row["sha256"],
                    "guid": guid, "itemId": row["itemId"], "matched": True})
assert len(audited) == 32
tier = next(row for row in audited if row["itemId"] == "zp4obk34j2")
assert tier["guid"] == "ab3395ea95ec16c4caaa93983f889482"

result = {"beforeManifestSha256": sha(before_path.read_bytes()), "candidate": current,
    "changed": changed, "added": [], "removed": [], "sourcePatchVerified": verified_sources,
    "reusedEvidenceRationale": "Only ItemTier hierarchy/style and formatting+new text export. BlacksmithEntity/System, HomeVillage, HeroCollection, VM, trade/material configuration, and all storage/migration code hashes unchanged; boundaries and legacy-specific candidate01 evidence remain applicable. Two-owner transactions, raw attributes, restart, and UI/lifecycle reexecuted on candidate02.",
    "resourceMatched": len(audited), "resources": audited, "bundleCrcRecomputed": False}
(EVIDENCE / "candidate02-difference-resource-review.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf8")
print(json.dumps({"changed": len(changed), "sourcePatchVerified": len(verified_sources), "resourceMatched": len(audited)}))
