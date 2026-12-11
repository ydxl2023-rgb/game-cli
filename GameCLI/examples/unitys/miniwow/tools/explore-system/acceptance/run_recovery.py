"""Protected real sanctuary/death replay; no manufactured health, actor arrivals or business results."""
import argparse
import json
from pathlib import Path
import time

import run_explore as existing
from run_cases import CaseReview


class RecoveryReview(CaseReview):
    def parsed(self, member, *values):
        if member == "Navigation" and values == (60005,):
            return json.loads(self.call("ExploreReviewObserver", "SanctuaryNavigation"))
        return super().parsed(member, *values)

    def bound(self, kind, hero, timeout=5):
        def ready():
            row = json.loads(self.call("ExploreReviewObserver", "BoundControl", kind, hero, False))
            self.save(self.stamp("native-bound-readiness-" + kind + "-" + str(hero)), row)
            return row if row["accepted"] else None
        self.wait(ready, "actual native " + kind + " identity " + str(hero), timeout)
        row = json.loads(self.call("ExploreReviewObserver", "BoundControl", kind, hero, True))
        self.save(self.stamp("single-native-" + kind + "-" + str(hero)), row)
        assert row["accepted"] and row["delivered"]
        return row

    def geometry(self, page, label, safe=False):
        self.save(self.stamp(label + "-simulated-inset"), json.loads(self.call("EquipmentReviewObserver", "ApplySafeArea", safe)))
        self.page(page, self.stamp(label + "-native-page"))
        self.save(self.stamp(label + "-roots"), json.loads(self.call("ExploreReviewObserver", "PageRoots", page)))
        self.capture(self.stamp(label + "-native-pixels"))

    def viewport(self, height):
        before = self.observe()
        self.save(self.stamp("actual-viewport-request-" + str(height)),
            self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
                "--args-json", json.dumps([1080, height])))
        def ready():
            current = self.observe()
            return current if current.get("present") and [current["width"], current["height"]] == [1080, height] and current["frame"] > before["frame"] else None
        after = self.wait(ready, "actual Home viewport height " + str(height), 20)
        self.save(self.stamp("actual-home-viewport-ready-" + str(height)), after)
        geometry = json.loads(self.call("MiniwowHomeProbe", "GameViewGeometry"))
        self.save(self.stamp("actual-gameview-render-geometry-" + str(height)), geometry)
        assert geometry["renderSize"] == [1080, height]

    def sanctuary_ui(self):
        self.begin_recording(self.stamp("actual-sanctuary-entrance-construction"))
        self.walk_to(60005)
        initial = self.observe("sanctuary-ui-before-any-construction")
        built = initial["saved"]["buildings"].get("60005", 0)
        self.growth_pointer("UIGraveyardEntry", "EnterClick" if built else "RepairClick")
        self.wait_page("UIGraveyard")
        self.geometry("UIGraveyard", "actual-initial-main")
        if not built:
            pointer = self.pointer_page("UIGraveyard", "Repair")
            a, b = pointer["before"]["saved"], pointer["after"]["saved"]
            assert b["buildings"]["60005"] == 1 and a["items"]["70001"] - b["items"]["70001"] == 1100
            self.wait_page("UIGraveyardUpgrade")
            self.end_recording()
            for height, safe in [(1920, False), (2400, False), (2400, True), (2160, False),
                    (2340, False), (1920, True), (1920, False)]:
                self.viewport(height)
                self.begin_recording(self.stamp("original-upgrade-result-" + str(height) + "-" + str(safe)))
                self.geometry("UIGraveyardUpgrade", "upgrade-" + str(height) + "-" + str(safe), safe)
                self.end_recording()
            self.pointer_page("UIGraveyardUpgrade", "CloseClick")
        else:
            self.end_recording()
        self.pointer_page("UIGraveyard", "Close")
        for height, safe in [(1920, False), (1920, True), (2160, False), (2340, False),
                (2400, False), (2400, True), (1920, False)]:
            self.viewport(height)
            self.begin_recording(self.stamp("actual-main-info-close-" + str(height) + "-" + str(safe)))
            self.growth_pointer("UIGraveyardEntry", "EnterClick")
            self.wait_page("UIGraveyard")
            self.geometry("UIGraveyard", "main-" + str(height) + "-" + str(safe), safe)
            self.page("UIGraveyardHero", self.stamp("actual-bound-empty-and-occupied-rows"))
            self.pointer_page("UIGraveyard", "Info")
            self.wait_page("UIGraveyardInfo")
            self.geometry("UIGraveyardInfo", "info-" + str(height) + "-" + str(safe), safe)
            self.pointer_page("UIGraveyardInfo", "CloseClick")
            self.wait_page("UIGraveyard")
            self.pointer_page("UIGraveyard", "Close")
            self.growth_pointer("UIGraveyardEntry", "EnterClick")
            self.wait_page("UIGraveyard")
            self.geometry("UIGraveyard", "same-size-reopened-main", safe)
            self.pointer_page("UIGraveyard", "Close")
            self.end_recording()
        self.call("EquipmentReviewObserver", "ApplySafeArea", False)
        self.checkpoint("actual-sanctuary-ui-viewport-roundtrip-complete")
        self.call("HospitalReviewObserver", "EndTrace")
        self.console("sanctuary-ui-current-console")

    def construct(self):
        self.begin_recording(self.stamp("actual-sanctuary-construction-and-original-pages"))
        self.walk_to(60005)
        before = self.observe("before-real-sanctuary-entrance")
        if before["saved"]["buildings"].get("60005", 0) == 0:
            self.growth_pointer("UIGraveyardEntry", "RepairClick")
            self.wait_page("UIGraveyard")
            pointer = self.pointer_page("UIGraveyard", "Repair")
            a, b = pointer["before"]["saved"], pointer["after"]["saved"]
            assert b["buildings"]["60005"] == 1 and a["items"]["70001"] - b["items"]["70001"] == 1100
            assert a["healthPoints"] == b["healthPoints"] and a["heroGoldById"] == b["heroGoldById"]
            self.wait_page("UIGraveyardUpgrade")
            self.page("UIGraveyardUpgrade", "original-real-construction-result")
            self.capture(self.stamp("original-real-sanctuary-result"))
            self.pointer_page("UIGraveyardUpgrade", "CloseClick")
        else:
            self.growth_pointer("UIGraveyardEntry", "EnterClick")
            self.wait_page("UIGraveyard")
        self.pointer_page("UIGraveyard", "Info")
        self.wait_page("UIGraveyardInfo")
        self.page("UIGraveyardInfo", "actual-original-sanctuary-information")
        self.pointer_page("UIGraveyardInfo", "CloseClick")
        self.pointer_page("UIGraveyard", "Close")
        self.checkpoint("actual-sanctuary-built-by-real-payment")
        self.end_recording()
        result = json.loads(self.call("ExploreRulesReview", "Verify", "graveyard",
            str((self.output / "detached-graveyard.json").resolve())))
        self.save("detached-graveyard-summary", result)
        assert result["passed"], "Inspect detached sanctuary decisions without changing the product."

    def chain(self):
        self.install_exact_input()
        self.business_guards_started = True
        self.check_live_guards()
        self.observe("declared-area-prerequisite-actually-loaded")
        self.viewport(1920)
        self.call("HospitalReviewObserver", "BeginTrace", str((self.output / "actual-death-world-and-ledgers.jsonl").resolve()))
        if self.arguments.food_batches:
            self.supply_actual_inn()
        if self.arguments.case == "sanctuary-ui":
            self.sanctuary_ui()
            return
        if self.arguments.diagnostic:
            self.begin_recording(self.stamp("actual-sanctuary-native-diagnostic"))
            self.walk_to(60005)
            self.growth_pointer("UIGraveyardEntry", "RepairClick")
            self.wait_page("UIGraveyard")
            self.page("UIGraveyard", "actual-sanctuary-page-all-native-buttons")
            self.save("actual-sanctuary-page-roots", json.loads(self.call("ExploreReviewObserver", "PageRoots", "UIGraveyard")))
            self.capture(self.stamp("actual-sanctuary-native-gpu"))
            self.cli("screenshot", "--dst", str((self.output / "actual-sanctuary-native-window.png").resolve()))
            self.checkpoint("actual-sanctuary-native-diagnostic-end")
            self.end_recording()
            self.call("HospitalReviewObserver", "EndTrace")
            return
        self.construct()
        self.begin_recording(self.stamp("actual-area2-hunting-and-death"))
        self.growth_pointer("UIHome", "MapClick")
        self.wait_page("UIBattleEntry")
        self.save("actual-original-map-caption-before-area-selection",
            json.loads(self.call("ExploreReviewObserver", "MapCaptionVisuals")))
        self.select_area(2)
        self.save("actual-original-map-caption-after-area-selection",
            json.loads(self.call("ExploreReviewObserver", "MapCaptionVisuals")))
        targets = [125, 143]
        deaths = {}
        visits = {}
        departures = {}
        normal = None
        accelerated = None

        def observe_deaths():
            current = self.observe()
            saved = current["saved"]
            for hero in targets:
                dispatch = saved["explore"]["dispatches"].get(str(hero))
                hunting = dispatch.get("hunting") if dispatch else None
                if hunting and hunting["healthAfter"] == 0 and hunting["receiptId"] in saved["explore"]["eventReceipts"]:
                    deaths.setdefault(hero, {"heroId": hero, "dispatchId": dispatch["dispatchId"],
                        "receiptId": hunting["receiptId"], "frozen": hunting, "actualHealth": saved["healthPoints"][str(hero)],
                        "observedFrame": current["frame"], "utcTicks": current["utcTicks"]})
                if hero in deaths and dispatch and dispatch["dispatchId"] != deaths[hero]["dispatchId"] \
                        and dispatch["phase"] in [1, 2, 3] and saved["healthPoints"][str(hero)] > 0:
                    departures.setdefault(hero, {"dispatchId": dispatch["dispatchId"], "phase": dispatch["phase"],
                        "frame": current["frame"], "actualHealth": saved["healthPoints"][str(hero)]})
            for visit in saved["graveyard"]["visits"].values():
                visits[visit["visitId"]] = dict(visit)
            return current

        self.wait(lambda: value if (value := observe_deaths()) and deaths else None,
            "accepted actual original hunting death", self.arguments.seconds)
        self.capture(self.stamp("actual-original-hunting-loss"))
        self.close_page("UIBattleEntry")
        self.end_recording()
        self.begin_recording(self.stamp("actual-ghost-world-arrival-free-revival-and81-gold"))
        deadline = time.monotonic() + self.arguments.seconds
        while time.monotonic() < deadline:
            self.check_live_guards()
            current = observe_deaths()
            saved = current["saved"]
            active = [v for v in saved["graveyard"]["visits"].values() if v["heroId"] in targets and v["phase"] == 2]
            if normal is None and active:
                normal = dict(active[0])
                self.save("actual-normal-free-revival-start", {"visit": normal, "snapshot": current})
            if normal and accelerated is None:
                candidate = next((v for v in active if v["heroId"] != normal["heroId"]
                    and v["endTicks"] - current["utcTicks"] > 6 * 10000000), None)
                if candidate:
                    self.growth_pointer("UIGraveyardEntry", "EnterClick")
                    self.wait_page("UIGraveyard")
                    pointer = self.bound("revival", candidate["heroId"], 4)
                    a, b = pointer["before"]["saved"], pointer["after"]["saved"]
                    visit = b["graveyard"]["visits"][str(candidate["heroId"])]
                    assert a["items"]["70001"] - b["items"]["70001"] == 81
                    assert a["heroGold"] == b["heroGold"] and a["heroGoldById"] == b["heroGoldById"]
                    assert visit["paidGold"] == 81 and visit["visitId"] in b["graveyard"]["receipts"]
                    assert b["healthPoints"][str(candidate["heroId"])] > 0
                    accelerated = {"visit": visit, "pointer": pointer}
                    self.save("actual81-player-gold-single-revival", accelerated)
                    repeat = json.loads(self.call("ExploreReviewObserver", "BoundControl", "revival", candidate["heroId"], True))
                    self.save("actual-completed-native-speed-control-unavailable", repeat)
                    assert not repeat["accepted"]
                    self.pointer_page("UIGraveyard", "Close")
            completed = visits.get(normal["visitId"]) if normal else None
            free = completed and completed["paidGold"] == 0 and completed["restoredHealth"] > 0 \
                and completed["visitId"] in saved["graveyard"]["receipts"]
            self.save("current-natural-death-recovery-progress", {"deaths": deaths, "visits": visits,
                "normal": normal, "accelerated": accelerated, "newDepartures": departures, "snapshot": current,
                "wholeSystemAccepted": False})
            if free and accelerated and all(hero in deaths and hero in departures for hero in targets):
                break
            time.sleep(.4)
        else:
            raise RuntimeError("Natural deaths/free-and-paid revival/new departures were not all observed.")
        self.capture(self.stamp("actual-free-and-paid-world-recovery-end"))
        self.checkpoint("actual-natural-death-recovery-loops-complete")
        self.end_recording()
        self.call("HospitalReviewObserver", "EndTrace")
        self.console("actual-death-recovery-current-console")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + name, required=True, type=Path)
    for name in ["manifest-sha", "input-sha", "input-origin", "unity-lease"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--purpose", choices=["development-observation", "independent-acceptance"], default="independent-acceptance")
    parser.add_argument("--recording-backend", choices=["window", "jpg"], default="window")
    parser.add_argument("--seconds", type=int, default=420)
    parser.add_argument("--food-batches", type=int, default=0)
    parser.add_argument("--declared-fields", nargs="*", default=[])
    parser.add_argument("--stop-request", type=Path)
    parser.add_argument("--diagnostic", action="store_true")
    parser.add_argument("--case", choices=["death-recovery", "sanctuary-ui"], default="death-recovery")
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    args.hero = 143
    args.medicine_batches = 0
    args.require_main_and_secondary = False
    args.require_hospital_loop = False
    args.select_area = None if args.diagnostic or args.case == "sanctuary-ui" else 2
    args.rules = []
    existing.ExploreReview = RecoveryReview
    existing.execute(args)


if __name__ == "__main__":
    main()
