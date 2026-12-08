"""Targeted actual unpaid-inn cancellation and normal counter reservation in one native frame.

An item is genuinely forged first. The isolated native1/5 Home wait is a labelled
input boundary, never a natural exploration claim or a source of money/rewards.
"""
import argparse
import copy
import hashlib
import json
import time
from pathlib import Path

from prepare_boundary_inputs import differences
from run_extended_boundaries import ExtendedReview
from run_final_natural import execute
from run_early_chain import purchase_module


class HandoffReview(ExtendedReview):
    def chain(self):
        self.install_exact_input()
        self.observed_visits = {}
        self.begin_recording(self.stamp("actual-item-forged-before-route-handoff"))
        self.buy_missing_copper(12)
        self.walk_to(60002)
        self.click("ForgeClick")
        self.wait_page("UIBlacksmith")
        equipment_id = self.ensure_shelf_instance(110002)
        self.close_pages()
        self.checkpoint("actual-forged-item-before-declared-unpaid-handoff")
        source = self.output / "actual-forged-item-before-declared-unpaid-handoff-natural-preferences.json"
        preferences = json.loads(source.read_text(encoding="utf-8"))
        original = json.loads(preferences["home.homeentity.village"])
        saved = copy.deepcopy(original)
        for dispatch in saved["explore"]["dispatches"].values():
            dispatch["phase"] = 0
            dispatch["endTicks"] = 0
        saved["explore"]["dispatches"]["129"].update(phase=0, stamina=1, endTicks=0)
        saved["inn"]["visits"]["129"] = {"visitId": "declared-unpaid129-single-frame-counter-handoff",
            "heroId": 129, "phase": 0, "waitReason": 3, "startTicks": 0, "endTicks": 0,
            "productId": 0, "paidGold": 0, "recoveryPercent": 0, "recoveredPower": 0, "powerCapacity": 5}
        preferences["home.homeentity.village"] = json.dumps(saved, ensure_ascii=False, separators=(",", ":"))
        fixture = self.output / "declared-unpaid129-actual-forged-item-preferences.json"
        fixture.write_text(json.dumps(preferences, ensure_ascii=False, indent=2), encoding="utf-8")
        self.save("declared-single-frame-boundary-origin", {"source": str(source),
            "sourceSha256": hashlib.sha256(source.read_bytes()).hexdigest(), "fixture": str(fixture),
            "fixtureSha256": hashlib.sha256(fixture.read_bytes()).hexdigest(), "diffs": differences(original, saved),
            "actualForgedInstance": equipment_id, "fishAllWalletsFoodReceiptsAndSeedsUnchanged": True,
            "naturalPartialPowerClaimed": False})
        self.return_login("actual forged item before isolated unpaid route handoff")
        self.end_recording()
        self.arguments.input = fixture
        self.arguments.input_sha = hashlib.sha256(fixture.read_bytes()).hexdigest()
        self.arguments.input_kind = "declared-unpaid129-native1of5-with-real-forged-equipment"
        self.install_exact_input()
        trace = self.output / "actual-inn-single-frame-handoff-world-frames.jsonl"
        assert self.call("InnReviewObserver", "BeginTrace", str(trace.resolve())).lower() == "true"
        self.purchase("Start", str((self.output / "actual-counter-single-frame-handoff-frames.jsonl").resolve()))
        self.begin_recording(self.stamp("actual-native-unpaid-cancel-normal-reservation-handoff"))
        self.lifecycle(10009, False)
        self.open_inn()
        self.pointer_page("UIInn", "RestClick")
        before = self.inn("actual-still-owned-unpaid-129-route-before-one-frame-handoff")
        visit = next(visit for visit in before["visits"] if visit["heroId"] == 129)
        assert visit["phase"] == "GoingToWait", "Missed actual still-owned route window; incomplete tool capture."
        self.save("actual-owned-inn-route-before-native-cancel", json.loads(
            self.call("InnReviewObserver", "CaptureRouteNotification", 129)))
        pointer = json.loads(self.call("InnSameFrameBoundaryReview", "CancelAndReservePurchase", 129, equipment_id))
        self.save("actual-one-frame-cancel-and-normal-purchase", pointer)
        assert pointer["accepted"] and pointer["purchase"]["result"] == 0
        self.pointer_page("UIInn", "HeroesCloseClick")
        self.pointer_page("UIInn", "CloseClick")
        observations = []
        until = time.monotonic() + 5
        while time.monotonic() < until:
            value = json.loads(self.purchase("Snapshot"))
            observations.append(value)
            time.sleep(.15)
        self.save("actual-owner-actor-route-after-single-frame-handoff", observations)
        actor_id = next(actor["actorId"] for actor in before["actors"] if actor["heroId"] == 129)
        actor_rows = [next(actor for actor in row["actors"] if actor["actorId"] == actor_id) for row in observations]
        pinned = len(actor_rows) > 4 and all(actor["phase"] == "Waiting" and len(actor["route"]) == 1
            and actor["position"] == actor_rows[0]["position"] for actor in actor_rows)
        assert not pinned, "Actual new counter owner kept its order but old inn cleanup replaced movement with a stationary one-point route."
        sold = self.wait(lambda: value if (value := self.inn())["blacksmith"]["equipped"]["129"]["id"] == equipment_id
            else None, "actual replacement counter route reaches original0.5s own sale", 90)
        assert sold["heroGoldById"]["129"] == pointer["pointer"]["before"]["heroGoldById"]["129"] \
            - pointer["purchase"]["orders"][0]["price"]
        self.save("actual-unpaid-to-purchase-handoff-result", {"before": before, "pointer": pointer, "sold": sold})
        self.stable(8, "actual original action wait and independent result feedback finish")
        self.call("InnReviewObserver", "EndTrace")
        self.purchase("Stop")
        self.end_recording()
        self.console("actual-unpaid-purchase-handoff-console")
        assert not purchase_module.module.check_manifest(self.arguments.manifest)["changed"]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + name, type=Path, required=True)
    for name in ["manifest-sha", "input-sha", "input-origin", "unity-lease"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    args.mode = "ix-route"
    args.case = "unpaid-purchase-handoff"
    args.hero = 129
    args.supply_batches = 0
    args.input_kind = "unmodified-natural-source-then-declared-unpaid-route-boundary"
    assert not purchase_module.module.check_manifest(args.manifest)["changed"]
    execute(args, HandoffReview)


if __name__ == "__main__":
    main()
