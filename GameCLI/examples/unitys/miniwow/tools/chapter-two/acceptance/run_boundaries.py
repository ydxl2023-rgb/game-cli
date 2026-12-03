"""Independent isolated boundary cases and four-height geometry; never substitute these fixtures for the natural route."""
from pathlib import Path
import argparse
import copy
import hashlib
import json
import time
from run_natural import SecondChapterReview, CLIENT


class BoundaryReview(SecondChapterReview):
    def launch(self, source, change=None):
        if self.reliability("HomeReady").lower() == "true":
            self.call("MiniwowSessionProbe", "Return")
            self.wait_read(lambda: self.reliability("LoginReady").lower() == "true", "normal return to Login")
            closed = json.loads(self.call("ChapterTwoObserver", "Snapshot"))
            self.save("returned-login-clean-" + str(time.monotonic_ns()), closed)
            assert all(widget["count"] == 0 for widget in closed["widgets"]), closed["widgets"]
        original = json.loads(source.read_text(encoding="utf-8"))
        preferences = copy.deepcopy(original)
        village_key = next(key for key, value in preferences.items() if isinstance(value, str)
                           and '"hospitalRevenue"' in value and '"items"' in value)
        village = json.loads(preferences[village_key])
        if change:
            change(village)
            preferences[village_key] = json.dumps(village, ensure_ascii=False, separators=(",", ":"))
        destination = self.output / ("isolated-" + self.args.case + "-" + str(time.monotonic_ns()) + ".json")
        destination.write_text(json.dumps(preferences, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        self.save(destination.stem + "-origin", {"source": str(source.resolve()),
                  "sourceSha256": hashlib.sha256(source.read_bytes()).hexdigest(),
                  "syntheticBoundary": bool(change), "naturalMainRoute": False,
                  "changedPreferenceKeys": [key for key in preferences if preferences[key] != original[key]]})
        self.call("MiniwowPrebattleProbe", "RestoreUser", str(destination))
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait_read(lambda: self.reliability("HomeReady").lower() == "true", "actual isolated Home")
        return self.state("isolated-start")

    def first_call(self):
        self.second_conversation(60219)
        self.wait(lambda: self.call("MiniwowIncomeRecruitProbe", "IsButtonReady", "DrawClick").lower() == "true",
                  "real source draw control")

    def run_call(self):
        def change(village):
            if self.args.case == "call-insufficient":
                village["items"]["81001"] = 0
                village["items"]["83010"] = 100
            elif self.args.case == "call-fragments":
                village["items"]["31139"] = 5
            elif self.args.case == "call-owned":
                village["recruit"]["heroes"] = sorted(set(village["recruit"]["heroes"]) | {139})
        self.launch(self.args.fixture, change)
        self.first_call()
        before = self.state("before-boundary-call")
        self.click("DrawClick")
        if self.args.case == "call-fragments":
            self.completed(60219)
            def result_ready():
                value = json.loads(self.call("ChapterTwoObserver", "Snapshot"))
                return value if any(text["name"] == "ResultPieces" and text["text"] == "5/15"
                                    for text in value["texts"]) else None
            snapshot = self.wait(result_ready, "actual result displays existing five fragments", timeout=30)
            fill = next(image for image in snapshot["images"] if image["name"] == "ResultProgress")
            assert abs(fill["fillAmount"] - 1 / 3) < .001, fill
            self.save("actual-fragments-5-of-15", snapshot)
            self.visual("actual-fragments-5-of-15")
            after = self.state("after-boundary-call")
            assert after["save"]["items"]["31139"] == 5
            assert after["save"]["recruit"]["regularCount"] == 1
        else:
            time.sleep(.4)
            self.click("DrawClick")
            after = self.state("after-rejected-repeat")
            assert after["save"]["items"] == before["save"]["items"]
            assert after["save"]["recruit"] == before["save"]["recruit"]
            assert after["status"] == "Active" and after["tracked"] == 60219
            native = json.loads(self.call("ChapterTwoObserver", "Snapshot"))
            assert any(text["name"] == "Feedback" and text["text"].strip() for text in native["texts"]), native["texts"]
            self.visual("actual-call-rejection")

    def run_income_empty(self):
        def change(village):
            village["hospitalRevenue"] = 0
            village["hospitalCollections"] = 0
        initial = self.launch(self.args.fixture, change)
        for attempt in range(2):
            self.click("TaskClick")
            self.wait(lambda: "CloseClick" in self.names(), "actual hospital entered")
            time.sleep(.8)
            after = self.state("empty-hospital-" + str(attempt))
            assert after["save"]["items"] == initial["save"]["items"]
            assert after["save"]["hospitalRevenue"] == 0
            assert after["save"]["hospitalCollections"] == 0
            assert after["tracked"] == 60212 and after["status"] == "Active"
            self.close_page()
        self.visual("actual-empty-income")

    def run_legacy(self):
        def change(village):
            village.pop("hospitalCollections", None)
            village.pop("assemblies", None)
            village["recruit"].pop("regularCount", None)
            village["recruit"].pop("pendingCall", None)
        initial = self.launch(self.args.fixture, change)
        self.save("legacy-missing-new-fields", initial)
        assert initial["save"]["hospitalCollections"] == 0
        assert initial["save"]["assemblies"] == {}
        assert initial["save"]["recruit"]["regularCount"] == 0
        assert initial["save"]["recruit"]["pendingCall"] == 0
        assert {129, 133} <= set(initial["save"]["recruit"]["heroes"])
        assert 101001 in initial["save"]["passedStages"]
        self.restart("legacy-missing-fields")

    def run_stage_invalid(self):
        def change(village):
            village["healthPercent"] = 0
            village["recruit"]["health"] = {str(hero): 0 for hero in village["recruit"]["heroes"]}
        initial = self.launch(self.args.fixture, change)
        for name in ("MapClick", "StageClick", "OldRoadClick", "GatherClick"):
            self.click(name)
        time.sleep(.8)
        after = self.state("invalid-actual-party")
        assert after["save"]["assemblies"] == initial["save"]["assemblies"]
        assert after["save"]["passedStages"] == initial["save"]["passedStages"]
        assert after["save"]["items"] == initial["save"]["items"]
        native = json.loads(self.call("ChapterTwoObserver", "Snapshot"))
        assert next(widget for widget in native["widgets"] if widget["type"] == "UIFight")["count"] == 0
        self.visual("actual-invalid-party-feedback")

    def run(self):
        with self.protected_case(self.args.case):
            if self.args.case.startswith("call-"):
                self.run_call()
            elif self.args.case == "income-empty":
                self.run_income_empty()
            elif self.args.case == "legacy-fields":
                self.run_legacy()
            elif self.args.case == "stage-invalid":
                self.run_stage_invalid()
            self.console_zero("boundary-before-stop")
        self.console_zero("boundary-after-stop")
        self.save("scoped-result", {"passed": True, "case": self.args.case,
                  "naturalMainRoute": False, "wholeAcceptanceComplete": False})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest", "protection", "output", "observer", "fixture"):
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--opening-observer", type=Path)
    parser.add_argument("--from-fixture", type=Path)
    parser.add_argument("--case", choices=("call-insufficient", "call-fragments", "call-owned", "income-empty",
                                         "legacy-fields", "stage-invalid"), required=True)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    if not args.execute:
        raise SystemExit("Prepared only: explicit frozen reviewer handoff is required before execution.")
    BoundaryReview(args).run()


if __name__ == "__main__":
    main()
