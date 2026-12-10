"""Read-only hash/scope audit for the narrow recipe-list candidate."""
from pathlib import Path
import argparse
import hashlib
import json

PRODUCT = Path(__file__).resolve().parents[3]


def digest(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--manifest", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    current = json.loads(args.manifest.read_text(encoding="utf-8-sig"))
    baseline = json.loads((PRODUCT / "client/Library/GameCLI/HospitalSystem/candidate09/manifest.json").read_text(encoding="utf-8-sig"))
    drift = [row["path"] for row in current["files"]
             if not (PRODUCT / row["path"]).is_file() or digest(PRODUCT / row["path"]) != row["sha256"]]
    policy_drift = [row["path"] for row in current["policyDependencies"]
                    if digest(row["path"]) != row["sha256"]]
    old = {row["path"]: row["sha256"] for row in baseline["files"]}
    now = {row["path"]: row["sha256"] for row in current["files"]}
    changed = sorted(path for path in old.keys() & now.keys() if old[path] != now[path])
    allowed = sorted(["client/Assets/Editor/MiniwowInnSystemSetup.cs",
                      "client/Assets/Editor/MiniwowHospitalSystemSetup.cs",
                      "client/Assets/Data/Widgets/Inn/UIInn.prefab",
                      "client/Assets/Data/Widgets/Hospital/UIHospital.prefab"])
    product_new = sorted(path for path in now.keys() - old.keys() if path.startswith("client/Assets/"))
    allowed_new = ["client/Assets/Editor/MiniwowConsumableListLayout.cs",
                   "client/Assets/Editor/MiniwowConsumableListLayout.cs.meta"]
    runtime = [path for path in old if path.startswith("client/Assets/Scripts/")]
    runtime_same = all(now.get(path) == old[path] for path in runtime)
    rules = json.loads((PRODUCT / "tools/consumable-alignment/ORIGINAL-LIST-RULES.json").read_text(encoding="utf-8-sig"))
    source_package = PRODUCT / rules["source"]
    assert digest(source_package) == rules["sourceSha256"]
    before = json.loads((PRODUCT / "client/Library/GameCLI/ConsumableAlignment/before/source-copies.json").read_text(encoding="utf-8-sig"))
    before_verified = all(digest(row["copy"]) == row["sha256"] for row in before)
    guids_unchanged = all(digest(PRODUCT / row["path"]) == row["sha256"]
                         for row in before if row["path"].endswith(".meta"))
    result = {"reviewer": "/root/hospital_acceptance_r", "scope": "recipe-list alignment only",
              "manifest": str(args.manifest.resolve()), "manifestSha256": digest(args.manifest),
              "fileCount": len(now), "policyCount": len(current["policyDependencies"]),
              "changedFiles": drift, "changedPolicies": policy_drift,
              "changedExistingBaselinePaths": changed, "newProductPaths": product_new,
              "allPriorRuntimeSourcesUnchanged": runtime_same, "priorRuntimeFileCount": len(runtime),
              "beforeCopiesVerified": before_verified, "twoMainPrefabGuidsUnchanged": guids_unchanged,
              "originalPackageSha256": digest(source_package), "unityCalled": False, "productWrites": False,
              "passed": not drift and not policy_drift and changed == allowed and product_new == allowed_new
                        and runtime_same and before_verified and guids_unchanged}
    with args.output.open("x", encoding="utf-8") as stream:
        stream.write(json.dumps(result, ensure_ascii=False, indent=2))
    print(json.dumps(result))
    assert result["passed"]


if __name__ == "__main__":
    main()
