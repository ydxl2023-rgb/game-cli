"""Protected actual area 1 -> 2 -> 1, repeat, cancel, lock and persistence checks.

Uses only authored native pointers and the established session/restoration chain.
No area, prerequisite, route, deadline, seed, HP or stock is written by this runner.
Four-continent drag coverage and business-task progress are separate scopes.
"""
import argparse
import copy
import json
from pathlib import Path

import run_explore as existing
from run_regions import RegionReview
from run_restart import RestartReview


def selection_delta(whole, identity, changed):
    """Compare the entire same-call village with the source's exact accepted recall changes."""
    assert whole["frameBefore"] == whole["frameAfter"]
    pointer = whole["pointer"]
    assert pointer["accepted"] and pointer["delivered"]
    assert pointer["before"]["frame"] == pointer["after"]["frame"] == whole["frameBefore"]
    before, after = whole["fullSavedBefore"], whole["fullSavedAfter"]
    if not changed:
        assert before == after, "A rejected/repeated area pointer changed the complete live village."
        assert whole["typedBefore"] == whole["typedAfter"], "A rejected/repeated area pointer wrote preferences."
        return
    assert before["explore"]["currentAreaId"] != identity
    assert identity in before["explore"]["unlockedAreas"]
    expected = copy.deepcopy(before)
    explore = expected["explore"]
    explore["currentAreaId"] = identity
    selections = explore.setdefault("areaSelections", {})
    if selections is None:
        selections = explore["areaSelections"] = {}
    selections[str(identity)] = selections.get(str(identity), 0) + 1
    for hero, dispatch in (explore.get("dispatches") or {}).items():
        if dispatch["phase"] in [0, 5, 6, 7]:
            continue
        actual = after["explore"]["dispatches"][hero]
        assert len(actual["dispatchId"]) == 32 and actual["dispatchId"] != dispatch["dispatchId"]
        int(actual["dispatchId"], 16)
        dispatch["dispatchId"] = actual["dispatchId"]
        dispatch["phase"] = 7 if dispatch["phase"] in [2, 3, 4] else 0
        dispatch["endTicks"] = 0
    assert expected == after, "Selection differed from the complete source-defined selection/recall transaction."


class AreaRoundtripReview(RestartReview, RegionReview):
    def whole_bound(self, identity):
        self.area_drag_count = 0
        def ready():
            value = json.loads(self.call("ExploreReviewObserver", "BoundControl", "area", identity, False))
            self.save(self.stamp("actual-area-pointer-ready-" + str(identity)), value)
            return value if value["accepted"] else None
        self.wait(ready, "actual area mount top raycast " + str(identity), 30)
        whole = json.loads(self.call("ExploreReviewObserver", "BoundControlWhole", "area", identity))
        self.save(self.stamp("actual-area-single-pointer-whole-" + str(identity)), whole)
        return whole

    def select_area(self, identity):
        # Reuse the existing original Cloud/resource-ACK implementation, replacing
        # only its single native click with the complete atomic observer wrapper.
        self.intercept_area_pointer = True
        self.area_drag_count = 0
        try:
            super().select_area(identity)
        finally:
            self.intercept_area_pointer = False

    def call(self, owner, member, *values):
        if owner == "ExploreReviewObserver" and member == "BoundControl" \
                and len(values) == 3 and values[0] == "area" and values[2] is True \
                and getattr(self, "intercept_area_pointer", False):
            whole = json.loads(super().call(owner, "BoundControlWhole", values[0], values[1]))
            self.save(self.stamp("actual-area-selection-whole-" + str(values[1])), whole)
            changed = whole["fullSavedBefore"]["explore"]["currentAreaId"] != values[1]
            selection_delta(whole, values[1], changed)
            self.selection_wholes.append(whole)
            return json.dumps(whole["pointer"], ensure_ascii=False)
        result = super().call(owner, member, *values)
        if owner == "ExploreReviewObserver" and member == "BoundControl" \
                and len(values) == 3 and values[0] == "area" and values[2] is False:
            pointer = json.loads(result)
            point = pointer.get("pointer", {}).get("point")
            height = pointer.get("before", {}).get("height")
            if not pointer["accepted"] and point and height and not 0 <= point[1] <= height \
                    and getattr(self, "area_drag_count", 0) < 12:
                self.area_drag_count += 1
                direction = 1 if point[1] > height else -1
                began = super().call("ExploreReviewObserver", "BeginBigMapDrag", direction)
                self.save(self.stamp("actual-offscreen-area-native-drag-start"), {
                    "pointerBefore": pointer, "direction": direction, "began": began})
                assert began.lower() == "true", "Actual top raycast did not route a native map drag."
                gesture = self.wait(lambda: json.loads(super(AreaRoundtripReview, self).call(
                    "ExploreReviewObserver", "BigMapDragResult")), "finite ordinary map drag release", 20)
                self.save(self.stamp("actual-offscreen-area-native-drag-released"), gesture)
                assert gesture["frameAfter"] >= gesture["frameBefore"] + 10
        if owner == "ExploreReviewObserver" and member == "MapResources" \
                and getattr(self, "observe_return_activation", False):
            cells = json.loads(super().call("ExploreReviewObserver", "MapCaptionVisuals"))
            self.save(self.stamp("return-area1-separate-native-cell-observation"), {
                "resources": json.loads(result), "cells": cells,
                "sameFrameBetweenSeparateCallsClaimed": False})
        return result

    def whole_close(self):
        whole = json.loads(self.call("ExploreReviewObserver", "ClickPageWhole", "UIExploreBigMap", "CloseClick"))
        self.save(self.stamp("actual-bigmap-cancel-whole"), whole)
        assert whole["frameBefore"] == whole["frameAfter"]
        assert whole["pointer"]["pointer"]["accepted"]
        assert whole["fullSavedBefore"] == whole["fullSavedAfter"]
        assert whole["typedBefore"] == whole["typedAfter"]
        self.wait_page("UIBattleEntry")

    def chain(self):
        self.selection_wholes = []
        self.install_exact_input()
        self.business_guards_started = True
        self.check_live_guards()
        initial = self.observe("actual-area-roundtrip-initial")
        assert initial["saved"]["explore"]["currentAreaId"] == 1
        assert 2 in initial["saved"]["explore"]["unlockedAreas"]
        assert self.arguments.locked_area not in initial["saved"]["explore"]["unlockedAreas"]
        self.call("HospitalReviewObserver", "BeginTrace", str((self.output / "actual-area-world-trace.jsonl").resolve()))
        self.begin_recording(self.stamp("actual-area-roundtrip-and-single-page-reactivation"))
        self.growth_pointer("UIHome", "MapClick")
        self.wait_page("UIBattleEntry")
        original = json.loads(self.call("ExploreReviewObserver", "MapResources"))
        instance = next(page["instance"] for page in original["pages"] if page["active"])
        self.select_area(2)
        self.observe_return_activation = True
        try:
            self.select_area(1)
        finally:
            self.observe_return_activation = False
        def active_idle():
            cells = json.loads(self.call("ExploreReviewObserver", "MapCaptionVisuals"))
            self.save(self.stamp("actual-returned-fixed-cell-native-animation"), cells)
            active = [cell for cell in cells if cell["active"]]
            return cells if active and all(cell["idleStarted"] for cell in active) else None
        self.wait(active_idle, "returned first-area fixed cell naturally completes In and starts Idle", 20)
        self.capture(self.stamp("actual-returned-first-area-stable-native-caption"))
        self.select_area(1)
        final = json.loads(self.call("ExploreReviewObserver", "MapResources"))
        assert next(page["instance"] for page in final["pages"] if page["active"]) == instance
        self.growth_pointer("UIBattleEntry", "RegionLabel")
        self.wait_page("UIExploreBigMap")
        locked = self.whole_bound(self.arguments.locked_area)
        selection_delta(locked, self.arguments.locked_area, False)
        self.page("UIExploreBigMap", "actual-locked-area-feedback")
        self.capture(self.stamp("actual-locked-area-native-feedback"))
        resources = json.loads(self.call("ExploreReviewObserver", "MapResources"))
        assert not any(cloud["active"] for cloud in resources["clouds"])
        self.whole_close()
        self.close_page("UIBattleEntry")
        self.checkpoint("actual-area-roundtrip-before-restart")
        self.end_recording()
        self.call("HospitalReviewObserver", "EndTrace")
        earliest = self.output / "actual-area-restart-earliest-Home.jsonl"
        self.startup_trace_pending = earliest
        self.capture_stopped_restart = True
        restarted = False
        try:
            self.full_restart()
            restarted = True
        finally:
            self.capture_stopped_restart = False
            if not restarted:
                self.startup_trace_pending = None
        self.load_observer()
        assert self.startup_trace_pending is None
        stopped = json.loads(self.stopped_restart_preferences["home.homeentity.village"])
        birth = next(json.loads(line) for line in earliest.read_text(encoding="utf-8-sig").splitlines()
            if line.strip() and json.loads(line).get("present") and json.loads(line).get("saved"))
        for field in ["currentAreaId", "areaSelections", "areaLevels", "unlockedAreas", "viewedAreas", "createdDayTicks"]:
            assert stopped["explore"].get(field) == birth["saved"]["explore"].get(field), field
        self.save("actual-area-roundtrip-scope-result", {"sameMapInstance": instance,
            "selectionPointers": self.selection_wholes, "earliestHome": birth,
            "stoppedWholeVillage": stopped, "areaPersistencePassed": True,
            "fourContinentDragVerified": False, "businessTaskProgressVerified": False,
            "wholeSystemAccepted": False})
        self.checkpoint("actual-area-roundtrip-end")
        self.call("HospitalReviewObserver", "EndTrace")
        self.console("actual-area-roundtrip-console")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + name, required=True, type=Path)
    for name in ["manifest-sha", "input-sha", "input-origin", "unity-lease"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--purpose", choices=["development-observation", "independent-acceptance"], default="independent-acceptance")
    parser.add_argument("--locked-area", type=int, default=3)
    parser.add_argument("--recording-backend", choices=["window", "jpg"], default="window")
    parser.add_argument("--declared-fields", nargs="*", default=[])
    parser.add_argument("--stop-request", type=Path)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    args.case, args.phase, args.hero = "area-roundtrip", "Moving", 143
    args.medicine_batches = args.food_batches = 0
    args.require_main_and_secondary = args.require_hospital_loop = False
    args.select_area, args.rules, args.seconds = None, [], 120
    existing.ExploreReview = AreaRoundtripReview
    existing.execute(args)


if __name__ == "__main__":
    main()
