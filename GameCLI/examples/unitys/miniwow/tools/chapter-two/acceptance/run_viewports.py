"""Independent four-height/source-page geometry using only retained natural checkpoints."""
from pathlib import Path
import argparse
import json
import time
from run_boundaries import BoundaryReview


class ChapterViewportReview(BoundaryReview):
    def view(self, page, required):
        def ready():
            self.call("ChapterTwoObserver", "ApplySafeArea", self.args.safe)
            value = json.loads(self.call("ChapterTwoObserver", "Snapshot"))
            if value["width"] != 1080 or value["height"] != self.args.height:
                return None
            if all(any(button["name"] == name and button["interactable"] and button["hitOwnsCenter"]
                       for button in value["buttons"]) for name in required):
                return value
            return None
        state = self.wait(ready, "settled source controls at actual viewport: " + page, timeout=30)
        self.save(page + "-actual-geometry", state)
        bottom = 64 if self.args.safe else 0
        top = self.args.height - (96 if self.args.safe else 0)
        for name in required:
            buttons = [button for button in state["buttons"] if button["name"] == name and button["hitOwnsCenter"]]
            assert buttons, (page, name)
            for button in buttons:
                width = button["maximum"][0] - button["minimum"][0]
                height = button["maximum"][1] - button["minimum"][1]
                # Source full-screen dismiss areas deliberately cover the whole page.
                if width > 800 and height > self.args.height * .7:
                    continue
                assert button["minimum"][0] >= -1 and button["maximum"][0] <= 1081, button
                assert button["minimum"][1] >= bottom - 1 and button["maximum"][1] <= top + 1, button
        self.visual(page)
        self.console_zero(page)

    def claim_visible(self, task_id, next_task):
        self.completed(task_id)
        self.close_page()
        self.click("TaskClick")
        self.task(next_task)

    def route_viewport(self):
        self.launch(self.args.fixture_root / "second-initial-natural-preferences.json")
        self.call("MiniwowHomeProbe", "SetResolution", 1080, self.args.height)
        self.wait(lambda: (value if (value := json.loads(self.call("ChapterTwoObserver", "Snapshot")))["height"]
                          == self.args.height and value["width"] == 1080 else None), "actual portrait resolution")
        self.view("income-entrance", ["TaskClick"])
        self.click("TaskClick")
        self.completed(60212)
        self.view("income", ["CloseClick"])
        self.claim_visible(60212, 60217)
        self.second_conversation(60217)
        self.claim_visible(60217, 60218)
        self.second_conversation(60218)
        self.wait(lambda: "FractureClick" in self.names(), "original whistle page")
        self.view("whistle", ["FractureClick"])
        self.fracture()
        self.task(60219)
        self.save("whistle-after-real-pointer", self.state())
        self.first_call()
        self.wait(lambda: len(json.loads(self.call("ChapterTwoObserver", "Snapshot"))["graphics"]) >= 3,
                  "three actual source Spine candidates loaded")
        self.view("call", ["DrawClick", "CloseClick"])
        self.click("DrawClick")
        self.completed(60219)
        self.view("calling", ["CallingSkipClick"])
        calling = json.loads(self.call("ChapterTwoCallingObserver", "Snapshot"))
        self.save("calling-native-resource-and-pointer-matrix", calling)
        assert calling["playing"] and not calling["home"]["CampVisible"]
        assert len(calling["cards"]) == 6
        for point in calling["pointerTargets"]:
            assert point["topGraphic"] and point["target"] not in ("DrawClick", "TaskClick", "MapClick"), point
        self.click("CallingSkipClick")
        self.wait(lambda: "ResultCloseClick" in self.names(), "actual result after source background skip")
        self.wait(lambda: json.loads(self.call("MiniwowIncomeRecruitProbe", "Observe"))["resultSprite"],
                  "actual result portrait loaded")
        self.view("result", ["ResultCloseClick"])
        self.click("ResultCloseClick")
        self.save("result-after-real-pointer", self.state())
        self.wait(lambda: json.loads(self.call("MiniwowHomeProbe", "Snapshot"))["campVisible"],
                  "main HUD restored after closing original call result")
        self.view("hud-restored", ["TaskClick"])
        self.claim_visible(60219, 60220)
        for button in ("MapClick", "StageClick", "OldRoadClick"):
            self.click(button)
        self.view("stage", ["GatherClick", "OldRoadClick"])
        self.click("GatherClick")
        self.completed(60220)
        self.view("assembly", ["Member0", "DepartClick"])
        self.click("Member0")
        self.view("assembly-edit", ["HeroSwap"])
        self.click("HeroSwap")
        self.save("assembly-after-real-pointer", self.state())

    def run(self):
        label = str(self.args.height) + ("-safe" if self.args.safe else "-full")
        with self.protected_case(label):
            self.route_viewport()
            self.call("ChapterTwoObserver", "ApplySafeArea", False)
            self.console_zero("viewports-before-stop")
        self.console_zero("viewports-after-stop")
        self.save("scoped-result", {"passed": True, "height": self.args.height, "simulatedSafeArea": self.args.safe,
                  "pages": ["income-entrance", "income", "whistle", "call", "calling", "result", "hud-restored", "stage", "assembly", "assembly-edit"], "wholeAcceptanceComplete": False})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest", "protection", "output", "observer", "fixture-root"):
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--opening-observer", type=Path)
    parser.add_argument("--from-fixture", type=Path)
    parser.add_argument("--height", type=int, choices=(1920, 2160, 2340, 2400), required=True)
    parser.add_argument("--safe", action="store_true")
    parser.add_argument("--execute", action="store_true")
    parser.set_defaults(case="viewports")
    args = parser.parse_args()
    if not args.execute:
        raise SystemExit("Prepared only: execute after frozen independent reviewer handoff.")
    ChapterViewportReview(args).run()


if __name__ == "__main__":
    main()
