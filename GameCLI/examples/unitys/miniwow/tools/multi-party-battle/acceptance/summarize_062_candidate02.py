"""Publish R's reviewed 062 candidate02 verdict with explicit evidence reuse."""
import datetime
import hashlib
import json
import shutil
from pathlib import Path
from s2_runner import ROOT, CLIENT, read_json, check_manifest

OUT = Path(__file__).resolve().parent
BASE = CLIENT / "Library/GameCLI/MultiPartyBattle/acceptance"
RUNS = {"ui": "20261204-130835-062-ui", "economy": "20261204-130953-062-economy",
        "lifecycle": "20261204-131235-062-lifecycle"}


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def ref(path):
    return {"path": str(path.relative_to(ROOT)).replace("\\", "/"), "sha256": sha(path)}


def evidence(mode, *names):
    return [ref(BASE / RUNS[mode] / name) for name in names]


def write(path, data):
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding="utf8")


for name in ["SUMMARY-062.json", "REPORT-062.md", "UI-REVIEW-062.md", "RESOURCE-REVIEW-062.md", "DEFECTS-062.md"]:
    source = OUT / name
    archived = source.with_name(source.stem + "-candidate-01" + source.suffix)
    if not archived.exists():
        shutil.copyfile(source, archived)
previous = read_json(OUT / "SUMMARY-062-candidate-01.json")
candidate = check_manifest(CLIENT / "Library/GameCLI/MultiPartyBattle/s2-equipment-candidate-02/manifest.json")
assert candidate["sha256"] == "9e4ebfefe998f04f82e0cb298c98825a2bceac528c399e5f4396f10d5c9710cb"
difference = read_json(BASE / "candidate02-difference-resource-review.json")
assert len(difference["changed"]) == 8 and len(difference["sourcePatchVerified"]) == 2
assert difference["resourceMatched"] == 32
for mode, directory in RUNS.items():
    path = BASE / directory
    assert read_json(path / "scoped-result.json")["passed"]
    assert read_json(path / "console.json")["totalCount"] == 0
    assert read_json(path / "console-after-stop.json")["totalCount"] == 0
    assert read_json(path / "candidate-after.json")["changed"] == []
    assert read_json(path / "s0-user-restored.json")["archiveSha256"] == (
        "4da8d0d36b789cd7faca4b27b40f45179880845c7113bce8d9e42f5245af2096")

geometry = []
for label in ["1920-full", "1920-safe", "2160-full", "2340-full", "2400-full", "2400-safe"]:
    path = BASE / RUNS["ui"] / (label + "-buyer-geometry.json")
    observed = read_json(path)
    for row in observed["rows"]:
        if row["heroId"] not in [125, 129]:
            continue
        tier = row["equipmentTier"]
        assert tier["text"] == "10级" and tier["charactersVisible"] == 3
        assert tier["group"]["size"] == [69, 42] and tier["groupScale"] == [.75, .75]
        assert tier["label"]["size"] == [69, 37] and tier["alignment"] == "MiddleCenter"
        assert tier["fontSize"] == 22 and tier["fontStyle"] == "Bold"
        assert all(abs(a - b / 255) < 0.00001 for a, b in zip(tier["color"], [114, 70, 22, 255]))
        assert all(abs(a - b / 255) < 0.00001 for a, b in zip(tier["outline"][:4], [255, 210, 89, 255]))
        assert tier["outline"][4:] == [2, -2]
        assert tier["backgroundGuid"] == "ab3395ea95ec16c4caaa93983f889482" and tier["backgroundIsFirstSibling"]
    geometry.append(ref(path))

cases = previous["cases"]
for case in cases:
    case["candidate02Decision"] = "reused-by-reviewed-eight-file-difference"
    case["evidenceSourceCandidate"] = previous["candidate"]["sha256"]
replacement = {
    "E01": ["economy-result.json", "after-all-forges.json", "replace-captain-after.json", "two-buyers-actual-result.png", "unity.jsonl"],
    "E04": ["before-equipment-attributes.json", "two-equipped-attributes.json", "after-replacement-attributes.json"],
    "E05": ["after-replacement-attributes.json", "replace-captain-after.json"],
}
for case in cases:
    if case["id"] in replacement:
        case["evidence"] = evidence("economy", *replacement[case["id"]])
        case["candidate02Decision"] = "reexecuted"
        case["evidenceSourceCandidate"] = candidate["sha256"]
    if case["id"] == "E03":
        case["candidate02Decision"] = "duplicates/materialCancel reexecuted; tradeCancel reused unchanged transaction handlers"
        case["evidence"] += evidence("economy", "before-material-cancel.json", "after-material-cancel.json", "duplicate-forge.json", "duplicate-sale.json")
    if case["id"] == "E06":
        case["candidate02Decision"] = "postTrade fullRestart reexecuted; legacy-specific migration reused unchanged save/model/configuration code"
        case["evidence"] += evidence("economy", "post-trade-full-restart.json")
for case in cases:
    assert case["status"] == "passed"
    for row in case["evidence"]:
        assert sha(ROOT / row["path"]) == row["sha256"]

summary = {"generatedUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
    "reviewer": "/root/r_acceptance", "implementationIndependent": True, "workOrder": "MW-062",
    "passed": True, "accepted": True, "requiredCount": 6, "requiredPassed": 6,
    "requiredFailed": 0, "requiredIncomplete": 0,
    "candidateManifest": candidate["path"], "candidateSha256": candidate["sha256"], "frozenFiles": 5641,
    "identity": read_json(CLIENT / "ProjectSettings/GameCLIProject.json"), "candidate": candidate,
    "scope": "S2 equipment transactions and original-unit attribute-provider/count contract; actual battle consumption remains final060/063 requirement",
    "cases": cases, "openDefects": [], "closedDefects": [{"id": "D062-UI01", "status": "verified-fixed",
        "finding": "Exact source ItemTier background/hierarchy/style and localized10级 visibly restored for both equipped owners at all6 geometries; real post-trade/replace refresh and lifecycle verified."}],
    "differenceReview": ref(BASE / "candidate02-difference-resource-review.json"),
    "evidenceReuse": difference["reusedEvidenceRationale"],
    "previousCandidateFailurePreserved": ref(OUT / "SUMMARY-062-candidate-01.json"),
    "ui": {"U1": "passed within062 supported source page structure/resources", "U2": "062 real owned buyer state passed;063 formation remains required",
           "U3": "final multiplayer battle not claimed by062", "U4": "passed real clicks/modal/return/reopen",
           "U5": "passed six geometries/four real full-safe pointer cases with equipped125/129 full10级",
           "U6": "passed stable row instances, natural duration, close in flight/no additional award/reopen"},
    "uiGeometryEvidence": geometry,
    "uiScreenshots": evidence("ui", "1920-full-buyers.png", "1920-safe-buyers.png", "2400-full-buyers.png", "2400-safe-buyers.png"),
    "lifecycleEvidence": evidence("lifecycle", "lifecycle-result.json", "lifecycle-initial-buyers.json", "lifecycle-post-commit-presentation.json", "lifecycle-reopened-buyers.json", "unity.jsonl"),
    "runEvidence": {mode: evidence(mode, "candidate-before.json", "console-new-play-before-fixture.json", "console.json", "console-after-stop.json", "s0-user-restored.json", "candidate-after.json", "unity.jsonl") for mode in RUNS},
    "environment": {"nativePreviousDomainMessagesPreserved": True, "causeProven": False,
        "baseline": "Raw first-open setup native4 preserved when present; only exact no-stack previous-domain entries cleared before business; unexpected/business errors never cleared",
        "allCandidate02BusinessAndStopErrors": 0, "finalI06Required": True},
    "resourceMatched": 32, "fixtures": previous["fixtures"],
    "sourceEvidence": [ref(ROOT / name) for name in ["research/language.json",
        "research/code-study/managed/decompiled/HotUpdate/Zombie/UICommonEquipment.cs",
        "tools/multi-party-battle/b/original-forge-controls.json",
        "tools/multi-party-battle/b/D062-UI01-fix-v7.md"]],
    "reports": [ref(OUT / name) for name in ["REPORT-062.md", "UI-REVIEW-062.md",
        "RESOURCE-REVIEW-062.md", "DEFECTS-062.md"]],
    "finalNaturalI01Passed": False, "parentChaptersAccepted": False,
    "handoff": ref(BASE / RUNS["lifecycle"] / "handoff.json"),
}
write(OUT / "SUMMARY-062.json", summary)
print(json.dumps({"passed": True, "workOrder": "MW-062", "requiredPassed": 6, "requiredFailed": 0,
    "requiredIncomplete": 0, "candidateSha256": candidate["sha256"], "summarySha256": sha(OUT / "SUMMARY-062.json")}))
