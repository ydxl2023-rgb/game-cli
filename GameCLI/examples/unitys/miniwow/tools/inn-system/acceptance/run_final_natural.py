"""Independent final-candidate natural main/non-main loops using real material cells.

Offline by default; execution requires the explicit final R-exclusive Unity lease.
This is one scope of the complete acceptance matrix, not whole-system signoff.
"""
import argparse
import hashlib
import json
from pathlib import Path
import time
import traceback

from run_early_chain import InnEarlyReview, purchase_module


class FinalNaturalReview(InnEarlyReview):
    def inn(self, label=None):
        current = super().inn(label)
        if getattr(self, "staging_started", False) and self.observed_visits:
            pages = self.page("UIInn")
            if any(page["active"] for page in pages["pages"]):
                cells = json.loads(self.call("InnReviewObserver", "Cells"))
                with (self.output / "actual-native-cell-observations.jsonl").open("a", encoding="utf-8") as stream:
                    stream.write(json.dumps({"state": current, "cells": cells}, ensure_ascii=False) + "\n")
        return current

    def pointer_page(self, type_name, name):
        if type_name == "UIInn" and name == "CraftClick":
            pointer = json.loads(self.call("InnReviewObserver", "ClickRecipe", 77111, True))
            self.save(self.stamp("actual-bound-material-77111-pointer"), pointer)
            assert pointer["accepted"], "Preserve a rejected native material raycast; do not dispatch the VM."
            return pointer
        return super().pointer_page(type_name, name)

    def chain(self):
        super().chain()
        current = self.inn("final-natural-chain-observed-current-state")
        primary = [visit for visit in self.observed_visits.values() if visit["heroId"] == current["heroId"]
            and visit["visitId"] in current["inn"]["mealReceipts"]]
        assert primary, "The same lawful input must contain a primary completed meal as well."
        self.save("final-natural-scope-result", {"scope": "same lawful input real main/non-main depletion and recovery",
            "candidate": self.arguments.manifest_sha, "source": str(self.arguments.input.resolve()),
            "sourceSha256": self.arguments.input_sha, "primaryVisits": primary,
            "completeSystemAccepted": False, "traceRequiresIndependentAudit": True,
            "noFishGoldStaminaSeedOrArrivalInjection": True})


def main(review_type=FinalNaturalReview):
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + name, type=Path, required=True)
    for name in ["manifest-sha", "input-sha", "input-origin", "unity-lease"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--supply-batches", type=int, default=8)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    execute(args, review_type)


def execute(args, review_type=FinalNaturalReview):
    """Run one declared scope with the same mandatory current-user restoration."""
    assert args.unity_lease == "R-exclusive-final-inn-acceptance"
    assert hashlib.sha256(args.manifest.read_bytes()).hexdigest() == args.manifest_sha
    assert hashlib.sha256(args.input.read_bytes()).hexdigest() == args.input_sha
    frozen = purchase_module.module.check_manifest(args.manifest)
    if not args.execute:
        print(json.dumps({"offlineOnly": True, "candidate": frozen, "completeSystemAccepted": False}))
        return
    target = json.loads((args.protection.parent / "full-native-namespace-stopped.json").read_text(encoding="utf-8"))
    assert purchase_module.module.namespace() == target, "Protect newer user progress before testing."
    args.purchase_observer = args.observer
    args.growth_observer = args.observer
    args.inspector_observer = args.observer
    args.fresh = False
    args.resume_run = None
    args.mode = getattr(args, "mode", "inn-final-natural-main-nonprimary")
    args.stage = 201002
    args.speed = 2
    args.expected_win = "observe"
    args.input_kind = getattr(args, "input_kind", "unmodified-natural-checkpoint-with-recorded-origin")
    args.height = getattr(args, "height", 1920)
    args.safe_area = getattr(args, "safe_area", False)
    args.record_video = False
    args.skip_restart = True
    review = review_type(args)
    review.staging_started = False
    review.observed_visits = {}
    print(review.output, flush=True)
    archive = review.output / "inn-independent-source-at-start"
    archive.mkdir()
    source_paths = list(Path(__file__).resolve().parent.glob("*.py")) \
        + list(Path(__file__).resolve().parent.glob("*.cs"))
    for relative in ["tools/growth-capability-batch/acceptance/run_growth.py",
            "tools/equipment-purchase/acceptance/run_current_chain.py",
            "tools/multi-party-battle/acceptance/run_party_review.py",
            "tools/dungeon-tax-batch/acceptance/run_natural.py", "tools/chapter-one-closeout/session.py"]:
        source_paths.append(purchase_module.ROOT / relative)
    source_records = []
    for source in source_paths:
        target = archive / source.relative_to(purchase_module.ROOT)
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(source.read_bytes())
        source_records.append({"path": str(source), "sha256": hashlib.sha256(source.read_bytes()).hexdigest()})
    review.save("independent-source-hashes-at-start", source_records)
    review.save("final-natural-execution-contract", {"candidate": frozen, "input": str(args.input),
        "sourceSha256": args.input_sha, "restorationSource": str(args.protection),
        "completeSystemAccepted": False, "syntheticGameplayFields": []})
    try:
        review.start()
        review.load_observer()
        review.chain()
    except BaseException:
        review.save("final-natural-failure", {"traceback": traceback.format_exc()})
        try:
            review.save("original-play-console-before-restoration", review.cli("console", "--type", "error", "--count", "100"))
            review.checkpoint("failure-real-inn-operations-preserved")
        except BaseException:
            review.save("failure-observation-tool-error", {"traceback": traceback.format_exc()})
        raise
    finally:
        if review.staging_started:
            try:
                review.load_observer()
                review.call("InnReviewObserver", "EndTrace")
                review.purchase("Stop")
            finally:
                review.end_recording()
                review.restore_latest()
        review.save("candidate-after", purchase_module.module.check_manifest(args.manifest))
        review.save("full-native-after", purchase_module.module.namespace())
        review.save("final-editor-status", review.cli("run", "status"))


if __name__ == "__main__":
    main()
