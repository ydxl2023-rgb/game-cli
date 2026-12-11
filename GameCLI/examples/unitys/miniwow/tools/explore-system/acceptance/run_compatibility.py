"""Detached historical report round trips over the existing protected exploration runner.

Only preserved rule2/format3, rule2/format4, rule2/format5 and rule3/format5
sources are accepted. No version edits, state installation of these reports,
resolution, settlement or full-screen playback is performed by this case.
"""
import argparse
import hashlib
import json
from pathlib import Path

from run_cases import CaseReview
import run_explore as existing


COMBINATIONS = ((2, 3), (2, 4), (2, 5), (3, 5))
DEFAULT_INDEX = existing.ROOT / (
    "client/Library/GameCLI/ExploreSystem/acceptance/preparation/historical-report-sources-r01.json")


def digest(raw):
    return hashlib.sha256(raw).hexdigest()


def extract_report(document):
    """Read only the actual indexed source schemas, without migration or mutation."""
    if "home.homeentity.village" in document:
        village = json.loads(document["home.homeentity.village"])
        return village["lastFight"], "$['home.homeentity.village']<JSON-decoded>.lastFight"
    if "save" in document:
        return document["save"]["lastFight"], "$.save.lastFight"
    if "battle" in document:
        return document["battle"], "$.battle"
    if "attemptId" in document:
        return document, "$"
    raise AssertionError("Unsupported historical source schema; do not invent a report.")


def source_plan(index_path):
    """Validate one original preferred source per actual combination entirely offline."""
    index_path = index_path.resolve(strict=True)
    raw_index = index_path.read_bytes()
    index = json.loads(raw_index.decode("utf-8-sig"))
    selected = {}
    for row in index["preferredSources"]:
        combination = (row["ruleVersion"], row["formatVersion"])
        if combination not in COMBINATIONS or combination in selected:
            continue
        source = Path(row["source"]).resolve(strict=True)
        raw = source.read_bytes()
        assert len(raw) == row["bytes"] and digest(raw) == row["sha256"], str(source)
        report, pointer = extract_report(json.loads(raw.decode("utf-8-sig")))
        assert isinstance(report, dict) and report["attemptId"], "A real report identity is required."
        assert (report["ruleVersion"], report["formatVersion"]) == combination
        assert report["attemptId"] == row["attemptId"] and report["stageId"] == row["stageId"]
        assert report.get("formation"), "The historical report must contain its actual formation."
        selected[combination] = {"source": str(source), "sourceBytes": len(raw),
            "sourceSha256": digest(raw), "jsonPointer": pointer,
            "sourceNature": row["sourceNature"], "sourceProof": row.get("sourceProof"),
            "ruleVersion": combination[0], "formatVersion": combination[1],
            "attemptId": report["attemptId"], "stageId": report["stageId"],
            "sourceReceiptForAttempt": row.get("receiptForAttempt"), "report": report}
    assert set(selected) == set(COMBINATIONS), "Missing actual combination; never convert versions to fill it."
    return {"index": str(index_path), "indexSha256": digest(raw_index),
        "sources": [selected[pair] for pair in COMBINATIONS], "unityCalled": False,
        "versionFieldsModified": False, "fullScreenPlaybackAccepted": False}


def changed_keys(before, after):
    return sorted(key for key in set(before) | set(after) if before.get(key) != after.get(key))


class CompatibilityReview(CaseReview):
    def whole_checkpoint(self, label):
        # Party Snapshot includes the whole saved aggregate, unlike the hospital projection.
        snapshot = json.loads(self.call("PartyReviewObserver", "Snapshot"))
        typed = json.loads(self.call("MiniwowChapterProbe", "CapturePreferences"))
        assert isinstance(snapshot["save"], dict) and isinstance(typed, dict)
        self.save(label + "-whole-saved-and-frame", snapshot)
        self.save(label + "-whole-typed", typed)
        return snapshot, typed

    def chain(self):
        plan = source_plan(self.arguments.sources_index)
        assert plan["indexSha256"] == self.arguments.sources_index_sha
        self.save("archive-roundtrip-source-plan", plan)
        self.install_exact_input()
        self.business_guards_started = True
        self.check_live_guards()
        initial_saved, initial_typed = self.whole_checkpoint("compatibility-initial")
        results = []
        for row in plan["sources"]:
            self.check_live_guards()
            label = "archive-rule" + str(row["ruleVersion"]) + "-format" + str(row["formatVersion"])
            raw = Path(row["source"]).read_bytes()
            assert len(raw) == row["sourceBytes"] and digest(raw) == row["sourceSha256"]
            report, pointer = extract_report(json.loads(raw.decode("utf-8-sig")))
            assert pointer == row["jsonPointer"] and report == row["report"]
            with (self.output / (label + "-original-source.json")).open("xb") as stream:
                stream.write(raw)
            extracted = self.output / (label + "-extracted-report.json")
            payload = (json.dumps(report, ensure_ascii=False, separators=(",", ":")) + "\n").encode("utf-8")
            with extracted.open("xb") as stream:
                stream.write(payload)
            assert json.loads(payload) == report, "Extraction changed the original report value."
            provenance = {key: value for key, value in row.items() if key != "report"}
            provenance.update({"extractedPath": str(extracted.resolve()), "extractedSha256": digest(payload),
                "extractedBytes": len(payload), "wholeReportValuePreservedOffline": True,
                "versionFieldsModified": False, "originalSourceInstalledAsPlayerState": False,
                "jsonPointerNotation": "<JSON-decoded> explicitly decodes the existing string value"})
            self.save(label + "-provenance", provenance)
            before, typed_before = self.whole_checkpoint(label + "-before")
            result = json.loads(self.call("FixedBattleReviewObserver", "ArchiveRoundTrip", str(extracted.resolve())))
            self.save(label + "-actual-compiled-roundtrip", result)
            after, typed_after = self.whole_checkpoint(label + "-after")
            for name in ("oldFieldsPreserved", "canonicalCaptureEqual", "playbackDefinitionsPresent",
                    "liveAggregateUnchanged"):
                assert result[name] is True, (label, name)
            assert result["source"] == report and result["typed"] == result["captured"]
            for captured in (result["source"], result["typed"], result["captured"]):
                for name in ("ruleVersion", "formatVersion", "attemptId", "stageId"):
                    assert captured[name] == report[name], (label, name)
            assert result["playbackActions"] > 0, "A vacuous report does not prove frozen playback definitions."
            assert digest(extracted.read_bytes()) == provenance["extractedSha256"]
            assert digest(Path(row["source"]).read_bytes()) == row["sourceSha256"]
            observed = {"provenance": provenance, "compiledReadOnlyContractPassed": True,
                "frameBefore": before["frame"], "frameAfter": after["frame"],
                "wholeSavedChangedKeys": changed_keys(before["save"], after["save"]),
                "wholeTypedChangedKeys": changed_keys(typed_before, typed_after),
                "crossCallDeltaClassification": "preserved-for-review; separate CLI calls allow natural frames",
                "sameFrameWholeTypedProofProvided": False,
                "primaryNoMutationEvidence": "compiled ArchiveRoundTrip compares whole village inside its method",
                "fullScreenPlaybackAccepted": False, "wholeSystemAccepted": False}
            self.save(label + "-scope-and-cross-call-deltas", observed)
            results.append(observed)
        final_saved, final_typed = self.whole_checkpoint("compatibility-final")
        self.save("archive-roundtrip-scoped-result", {"passed": True, "case": self.arguments.case,
            "combinations": [list(pair) for pair in COMBINATIONS], "results": results,
            "wholeRunSavedChangedKeys": changed_keys(initial_saved["save"], final_saved["save"]),
            "wholeRunTypedChangedKeys": changed_keys(initial_typed, final_typed),
            "crossFrameDeltasRequireReview": True, "sameFrameWholeTypedProofProvided": False,
            "scope": "actual compiled historical JSON Capture/Playback data contract only",
            "fullScreenPlaybackAccepted": False, "wholeSystemAccepted": False})
        self.check_live_guards()
        self.checkpoint("archive-roundtrip-scope-end")
        self.console("archive-roundtrip-current-console")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest", "protection", "observer", "input"):
        parser.add_argument("--" + name, type=Path)
    for name in ("manifest-sha", "input-sha", "input-origin", "unity-lease"):
        parser.add_argument("--" + name)
    parser.add_argument("--purpose", choices=["independent-acceptance"], default="independent-acceptance")
    parser.add_argument("--case", choices=["archive-roundtrip"], default="archive-roundtrip")
    parser.add_argument("--sources-index", type=Path, default=DEFAULT_INDEX)
    parser.add_argument("--offline-sources-only", action="store_true",
        help="Validate indexed originals and extraction schemas, without candidate arguments or Unity.")
    parser.add_argument("--declared-fields", nargs="*", default=[])
    parser.add_argument("--stop-request", type=Path)
    parser.add_argument("--recording-backend", choices=["window", "jpg"], default="window")
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    if args.offline_sources_only and args.execute:
        parser.error("--offline-sources-only cannot execute Unity.")
    plan = source_plan(args.sources_index)
    args.sources_index_sha = plan["indexSha256"]
    if args.offline_sources_only:
        summary = {key: value for key, value in plan.items() if key != "sources"}
        summary["sources"] = [{key: value for key, value in row.items() if key != "report"}
            for row in plan["sources"]]
        print(json.dumps(summary, ensure_ascii=True))
        return
    required = ("manifest", "protection", "observer", "input", "manifest_sha", "input_sha",
        "input_origin", "unity_lease")
    missing = ["--" + name.replace("_", "-") for name in required if getattr(args, name) is None]
    if missing:
        parser.error("Protected candidate mode requires " + ", ".join(missing))
    args.hero = 129
    args.select_area = None
    args.rules = []
    args.seconds = 0
    args.food_batches = 0
    args.medicine_batches = 0
    args.require_main_and_secondary = False
    args.require_hospital_loop = False
    existing.ExploreReview = CompatibilityReview
    existing.execute(args)


if __name__ == "__main__":
    main()
