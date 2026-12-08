"""Independent early integration: lawful food production and real non-primary inn loops.

Requires M's frozen exclusive Unity lease. Reuses existing protected sessions,
actual native pointers, actual Game View recording and normal shutdown restoration.
No fish, personal gold, stamina, seed, arrival, task result or service deadline is injected.
"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys
import time
import traceback

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "tools/growth-capability-batch/acceptance"))
from run_growth import GrowthReview, purchase_module


class InnEarlyReview(GrowthReview):
    def inn(self, label=None):
        value = json.loads(self.call("InnReviewObserver", "Snapshot"))
        for visit in value.get("visits") or []:
            if visit["startTicks"] > 0:
                self.observed_visits[visit["visitId"]] = visit
        with (self.output / "inn-observations.jsonl").open("a", encoding="utf-8") as stream:
            stream.write(json.dumps(value, ensure_ascii=False) + "\n")
        if label:
            self.save(self.stamp(label), value)
        return value

    def pointer_page(self, type_name, name):
        self.wait(lambda: any(button["name"] == name and button["active"] and button["interactable"]
            and button["ownsTopRaycast"] for page in self.page(type_name)["pages"] if page["active"]
            for button in page["buttons"]), "actual pointer readiness " + type_name + "/" + name, 30)
        value = json.loads(self.call("InnReviewObserver", "ClickPage", type_name, name))
        self.save(self.stamp("actual-pointer-" + type_name + "-" + name), value)
        assert value["accepted"], "Rejected actual pointer; do not repeat the business intention blindly."
        return value

    def chain(self):
        self.observed_visits = {}
        self.install_exact_input()
        initial = self.inn("legal-input-loaded-before-food")
        assert initial["items"].get("77011", 0) >= self.arguments.supply_batches
        assert initial["heroId"] == 125 and initial["buildings"]["60017"] == 1
        for identity in ["129", "133"]:
            assert initial["explore"]["dispatches"][identity]["stamina"] == 0
            assert initial["heroGoldById"][identity] >= 17
        trace = self.output / "actual-inn-world-frames.jsonl"
        assert self.call("InnReviewObserver", "BeginTrace", str(trace.resolve())).lower() == "true"
        self.save("actual-world-bindings", json.loads(self.call("InnReviewObserver", "WorldBindings")))
        self.begin_recording(self.stamp("legal-food-crafting-and-first-nonprimary-paid-services"))
        self.walk_to(60017)
        self.growth_pointer("UIHomeHospitalEntry", "HotelClick")
        self.wait_page("UIInn")
        for batch in range(self.arguments.supply_batches):
            self.inn("before-craft-" + str(batch + 1))
            click = self.pointer_page("UIInn", "CraftClick")
            before = click["before"]
            after = click["after"]
            assert after["innCrafts"] == before["innCrafts"] + 1
            assert after["inn"]["crafts"]["77111"] == before["inn"]["crafts"].get("77111", 0) + 1
            assert after["items"]["77011"] == before["items"]["77011"] - 1
            assert after["items"].get("77111", 0) == before["items"].get("77111", 0) + 1
            assert after["heroGold"] == before["heroGold"]
            assert after["heroGoldById"] == before["heroGoldById"]
            self.inn("after-craft-" + str(batch + 1))
            deadline = time.monotonic() + 3.1
            self.wait(lambda: time.monotonic() >= deadline, "actual post-commit production presentation", 8)
        self.pointer_page("UIInn", "CloseClick")
        self.wait(lambda: not any(row["active"] for row in self.page("UIInn")["pages"]), "actual inn page closed", 20)
        self.end_recording()
        self.begin_recording(self.stamp("actual-nonprimary-explore-depletion-return-rest-and-departure"))
        self.growth_pointer("UIHome", "MapClick")
        self.wait_page("UIBattleEntry")
        map_open = True
        completed = None
        started = time.monotonic()
        while time.monotonic() - started < 330:
            current = self.inn()
            receipts = set(current["inn"]["mealReceipts"])
            done = {identity: [visit for key, visit in self.observed_visits.items()
                if visit["heroId"] == identity and key in receipts] for identity in [129, 133]}
            dispatches = current["explore"]["dispatches"]
            if map_open and any(dispatches[str(identity)]["stamina"] == 0 for identity in [129, 133]):
                self.growth_pointer("UIBattleEntry", "CloseClick")
                self.wait(lambda: not any(row["active"] for row in self.page("UIBattleEntry")["pages"]),
                    "map closed before actual return and meal", 20)
                map_open = False
            if all(len(done[identity]) >= 2 and dispatches[str(identity)]["stamina"] > 0
                and dispatches[str(identity)]["phase"] in [1, 2, 3, "Departing", "Moving", "Executing"]
                for identity in [129, 133]):
                completed = current
                self.save("actual-two-nonprimary-completed-visits", done)
                break
            time.sleep(.35)
        assert completed is not None, "The two real non-primary loops did not complete; retain actual trace and report the blocking stage."
        self.inn("real-nonprimary-paid-recovery-and-next-departure-complete")
        self.end_recording()
        self.call("InnReviewObserver", "EndTrace")
        self.console("original-early-chain-console")
        self.checkpoint("actual-early-nonprimary-loop-complete")
        self.save("early-chain-result", {"earlyIntegrationOnly": True, "heroIdentities": [129, 133],
            "initialInputUnmodified": True, "supplyBatches": self.arguments.supply_batches,
            "completeSystemAccepted": False, "mediaAuditPending": True,
            "rawTrace": str(trace), "observedVisitOwners": self.observed_visits})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + name, type=Path, required=True)
    for name in ["manifest-sha", "input-sha", "input-origin", "unity-lease"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--supply-batches", type=int, default=8)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    assert args.unity_lease == "R-exclusive-early-integration"
    assert hashlib.sha256(args.manifest.read_bytes()).hexdigest() == args.manifest_sha
    assert hashlib.sha256(args.input.read_bytes()).hexdigest() == args.input_sha
    frozen = purchase_module.module.check_manifest(args.manifest)
    if not args.execute:
        print(json.dumps({"offlineOnly": True, "candidate": frozen, "completeSystemAccepted": False}))
        return
    target = json.loads((args.protection.parent / "full-native-namespace-stopped.json").read_text(encoding="utf-8"))
    assert purchase_module.module.namespace() == target, "Protect newer user changes before any test."
    args.purchase_observer = args.observer
    args.growth_observer = args.observer
    args.inspector_observer = args.observer
    args.fresh = False
    args.resume_run = None
    args.mode = "inn-early-nonprimary"
    args.stage = 201002
    args.speed = 2
    args.expected_win = "observe"
    args.input_kind = "unmodified-natural-checkpoint-with-recorded-origin"
    args.height = 1920
    args.safe_area = False
    args.record_video = False
    args.skip_restart = True
    review = InnEarlyReview(args)
    review.staging_started = False
    review.observed_visits = {}
    print(review.output, flush=True)
    review.save("inn-early-execution-contract", {"candidate": frozen, "source": str(args.input),
        "sourceSha256": args.input_sha, "restorationSource": str(args.protection),
        "completeSystemAccepted": False, "syntheticGameplayFields": []})
    try:
        review.start()
        review.load_observer()
        review.chain()
    except BaseException:
        review.save("inn-early-failure", {"traceback": traceback.format_exc()})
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
