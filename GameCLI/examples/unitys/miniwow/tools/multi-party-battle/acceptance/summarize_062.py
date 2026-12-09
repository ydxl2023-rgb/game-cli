"""Hash independent 062 evidence without changing product, task status, or Unity."""
import datetime
import hashlib
import json
import re
from pathlib import Path
from s2_runner import check_manifest, read_json, ROOT, CLIENT

OUT = Path(__file__).resolve().parent
EVIDENCE = CLIENT / "Library/GameCLI/MultiPartyBattle/acceptance"
RUNS = {
    "economy": "20261204-124941-062-economy",
    "boundaries": "20261204-125025-062-boundaries",
    "legacy": "20261204-125127-062-legacy",
    "lifecycle": "20261204-125552-062-lifecycle",
    "ui": "20261204-125651-062-ui",
}


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def evidence(mode, *names):
    return [{"path": str(path.relative_to(ROOT)).replace("\\", "/"), "sha256": digest(path)}
            for name in names for path in [EVIDENCE / RUNS[mode] / name]]


def write(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2), encoding="utf8")


manifest = ROOT / "client/Library/GameCLI/MultiPartyBattle/s2-equipment-candidate-01/manifest.json"
candidate = check_manifest(manifest)
assert candidate["sha256"] == "41420a37b963e52d8a1980c5b8b2e28f9440976650ae7b7624236d5bbfb42b28"
for label, directory in RUNS.items():
    path = EVIDENCE / directory
    assert read_json(path / "scoped-result.json")["passed"]
    assert read_json(path / "console.json")["totalCount"] == 0
    assert read_json(path / "s0-user-restored.json")["archiveSha256"] == (
        "4da8d0d36b789cd7faca4b27b40f45179880845c7113bce8d9e42f5245af2096")
    assert read_json(path / "candidate-after.json")["changed"] == []

resource_map = read_json(ROOT / "tools/multi-party-battle/RESOURCE-MAP-equipment.json")
prior = {row["destination"]: row for row in read_json(EVIDENCE / "offline-062/resource-map-current.json")}
audit = []
for row in resource_map:
    source = Path(prior[row["destination"]]["actualSource"])
    target = CLIENT / row["destination"]
    guid = re.search(r"^guid: (\S+)", Path(str(target) + ".meta").read_text(), re.M).group(1)
    required = ["packageId", "itemId", "unityGuid", "originalVersion", "manifestSha256", "bundle",
                "serializedFile", "packagePathId"]
    value = {"source": str(source), "destination": row["destination"], "sourceSha256": digest(source),
             "targetSha256": digest(target), "registeredSha256": row["sha256"], "guid": guid,
             "registeredGuid": row["unityGuid"], "provenanceComplete": all(row.get(key) for key in required)}
    value["matched"] = (value["sourceSha256"] == value["targetSha256"] == value["registeredSha256"]
                         and guid == row["unityGuid"] and value["provenanceComplete"])
    assert value["matched"], value
    audit.append(value)
assert len(audit) == 31
resource_result = {"candidate": candidate, "matched": len(audit), "entries": audit,
                   "rawBundleCrcRecomputedThisRun": False, "uiPassedFromResourceAudit": False}
write(EVIDENCE / "resource-062-frozen-01-audit.json", resource_result)

cases = [
    {"id": "E01", "status": "passed", "scope": "S2 actual two-profession UI economy",
     "finding": "125/110001 and129/110002, three real forge/trade transactions including129 replacement; wood36/ore15/playerGold201 distinct from personal113+226; revenue339, exact instance conservation.",
     "evidence": evidence("economy", "economy-result.json", "after-all-forges.json", "replace-captain-after.json", "unity.jsonl")},
    {"id": "E02", "status": "passed", "finding": "Real confirmation rejects wood11<12, personal112<113, incompatible125/Captain weapon; explicit unowned999999 business request rejected with no mutation.",
     "evidence": evidence("boundaries", "boundary-result.json", "missing-one-material-before.json", "missing-one-material-after.json", "poor-buyer-after.json", "wrong-profession-after-invalid-buyer.json", "unity.jsonl")},
    {"id": "E03", "status": "passed", "finding": "Actual material/trade Cancel and duplicate Forge/Sell intentions preserve durable ledger; new selection accepts a legitimate replacement. Boundary event injection distinct from real UI clicks.",
     "evidence": evidence("economy", "before-material-cancel.json", "after-material-cancel.json", "duplicate-forge.json", "duplicate-sale.json")
        + evidence("boundaries", "before-trade-cancel.json", "after-trade-cancel.json")},
    {"id": "E04", "status": "passed", "scope": "S2 signed attribute-provider contract; actual060/063 combat consumer remains mandatory",
     "finding": "125/129 raw source base/equipment stats and exact equipmentIds track each owner before/after replacement;133 unchanged, no second attribute cache. This does not certify actual multiplayer battle.",
     "evidence": evidence("economy", "before-equipment-attributes.json", "two-equipped-attributes.json", "after-replacement-attributes.json")},
    {"id": "E05", "status": "passed", "finding": "Two real equipped heroes, one piece/Weapon slot each; replacement returns old instance to shelf. Same-hero multi-part subbranch N/A: all five supported source recipes Weapon1; no invented armor/ring.",
     "evidence": evidence("economy", "after-replacement-attributes.json", "replace-captain-after.json")},
    {"id": "E06", "status": "passed", "finding": "Complete Stop/Play preserves transactions and owners; legacy991 weapon retained, extra hero wallets migrate once and remain after second restart; original five recipes retained.",
     "evidence": evidence("economy", "post-trade-full-restart.json") + evidence("legacy", "legacy-result.json", "legacy-missing-wallet-map-actual-installed.json", "legacy-second-start.json", "unity.jsonl")},
]
summary = {
    "generatedUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(), "reviewer": "/root/r_acceptance",
    "implementationIndependent": True, "workOrder": "MW-062", "candidate": candidate,
    "accepted": False, "scopedBusinessRequired": 6, "scopedBusinessPassed": 6,
    "openDefects": ["D062-UI01"], "uiRequiredGateFailures": ["U1", "U5-equipped-tier-readability"],
    "cases": cases,
    "ui": {"U1": "failed: missing source ItemTier structure/style/localized unit",
           "U2": "S2 owned buyers/wallets/equipment correct; final formation deferred",
           "U3": "final multiplayer battle deferred; no S2 claim",
           "U4": "passed: true buttons, modal rejection, close and input restoration",
           "U5": "all6 geometries/4 actual size-safe click cases passed; equipped tier display defect remains",
           "U6": "passed: stable4 row identities after3 tab refreshes, natural postcommit duration, close-inflight/reopen no extra award"},
    "environment": {"preservedFailedUiRun": "20261204-125221-062-ui",
        "nativeMessages": "4 previous-domain GC-handle errors without stack; cause not proven",
        "recheck": "lifecycle and final UI run both record setup4 before first forge opening, establish preserved zero baseline; business0 and Stop0",
        "finalI06Required": True},
    "fixtures": "Explicit S2 synthetic60329Claimed/forge1/materials/wallets and lifecycle equipped991/992; never final natural I01 or parent chapter proof",
    "resources": {"matched": 31, "audit": str((EVIDENCE / "resource-062-frozen-01-audit.json").relative_to(ROOT)).replace("\\", "/")},
    "runs": RUNS, "lifecycleEvidence": evidence("lifecycle", "lifecycle-result.json", "lifecycle-initial-buyers.json", "lifecycle-post-commit-presentation.json", "lifecycle-actual-equipped-buyers.png", "console.json", "console-after-stop.json", "unity.jsonl"),
    "uiEvidence": evidence("ui", "ui-result.json", "1920-full-buyers.png", "1920-safe-buyers.png", "2400-full-buyers.png", "2400-safe-buyers.png", "2160-full-buyer-geometry.json", "2340-full-buyer-geometry.json", "console.json", "console-after-stop.json", "unity.jsonl"),
    "sourceEvidence": [{"path": str(path.relative_to(ROOT)).replace("\\", "/"), "sha256": digest(path)} for path in [
        ROOT / "research/code-study/managed/decompiled/HotUpdate/Zombie/UICommonEquipment.cs",
        ROOT / "tools/multi-party-battle/b/original-forge-controls.json",
        ROOT / "tools/multi-party-battle/b/equipment-root-pivot-evidence.json",
        ROOT / "tools/multi-party-battle/b/MW-062-MECHANISMS.md"]],
}
write(OUT / "SUMMARY-062.json", summary)
print(json.dumps({"accepted": False, "scopedBusinessPassed": 6, "openDefects": ["D062-UI01"],
                  "resourceMatches": len(audit), "summarySha256": digest(OUT / "SUMMARY-062.json")}))
