"""Actual map, gathering, battle, result and return at current portrait sizes and simulated insets."""
from pathlib import Path
import argparse
import json
import time
from run_chapter import ChapterReview


class ViewportReview(ChapterReview):
    def view(self, label, controls=()):
        resolution_reapplied = 0
        def settled():
            nonlocal resolution_reapplied
            physical = json.loads(self.call("AcceptanceViewport", "Snapshot"))
            if physical["width"] != 1080 or physical["height"] != self.args.height:
                self.save(label + "-resolution-not-ready-" + str(time.monotonic_ns()), physical)
                if time.monotonic() - resolution_reapplied >= 3:
                    self.call("MiniwowHomeProbe", "SetResolution", 1080, self.args.height)
                    resolution_reapplied = time.monotonic()
                return None
            self.call("AcceptanceViewport", "ApplySafeArea", self.args.safe)
            current = json.loads(self.call("AcceptanceViewport", "Snapshot"))
            if current["width"] != 1080 or current["height"] != self.args.height:
                self.save(label + "-resolution-changed-" + str(time.monotonic_ns()), current)
                return None
            if all(any(entry["type"] == widget and any(button["name"] == name and button["interactable"] and button["hitOwnsCenter"]
                                                      for button in entry["buttons"]) for entry in current["widgets"])
                   for widget, name in controls):
                return current
            return None
        state = self.wait(settled, "actual settled viewport controls " + label, timeout=20)
        self.save(label + "-geometry", state)
        assert state["width"] == 1080 and state["height"] == self.args.height
        for widget, name in controls:
            rows = [button for entry in state["widgets"] if entry["type"] == widget
                    for button in entry["buttons"] if button["name"] == name and button["interactable"]]
            assert len(rows) == 1, (widget, name, rows)
            button = rows[0]
            assert button["hitOwnsCenter"], button
            bottom = 64 if self.args.safe else 0
            top = self.args.height - (96 if self.args.safe else 0)
            assert button["minimum"][0] >= -1 and button["maximum"][0] <= 1081, button
            assert button["minimum"][1] >= bottom - 1 and button["maximum"][1] <= top + 1, button
        self.capture(label)
        return state

    def run(self):
        label = str(self.args.height) + ("-safe" if self.args.safe else "-full")
        with self.protected_case(label):
            self.call("System.Reflection.Assembly", "LoadFrom", str(self.args.observer.resolve()))
            self.call("MiniwowHomeProbe", "SetResolution", 1080, self.args.height)
            self.probe("Prepare", True)
            self.call("MiniwowSessionProbe", "ClickStart")
            self.wait_read(lambda: self.reliability("HomeReady").lower() == "true", "viewport Home")
            self.wait_visible_home()
            self.begin_recording(label)
            try:
                baseline = self.observe()
                self.view("town")
                self.call("MiniwowRecruitProbe", "RepeatOpen")
                time.sleep(.8)
                self.view("map", (("UIBattleEntry", "StageClick"), ("UIBattleEntry", "CloseClick")))
                self.state("map-markers")
                self.click("StageClick")
                self.view("stage", (("UIBattleEntry", "SelectClick"),))
                self.click("SelectClick")
                self.view("selection", (("UIBattleEntry", "GatherClick"),))
                self.click("GatherClick")
                self.wait(lambda: self.press_ready("DepartClick"), "native gathering ready")
                self.view("gathering", (("UIFight", "DepartClick"),))
                self.state("gathering-markers")
                assert self.state()["input"] is False
                blocked = self.call("MiniwowHospitalProbe", "ClickHospitalScene")
                self.save("gathering-actual-hospital-pointer", {"accepted": blocked})
                assert blocked.lower() == "false", "Gathering accepted a disabled scene entrance."
                self.click("DepartClick")
                self.wait(lambda: self.observe()["current"], "actual viewport battle")
                geometry = self.view("battle", (("UIFight", "ContinueClick"),))
                assert len(geometry["rooms"]) == 3
                assert all(room["cameraOwnsTexture"] and room["texture"] and min(room["texture"]) > 0 for room in geometry["rooms"])
                self.click("ContinueClick")
                speed = json.loads(self.call("AcceptanceBattleInput", "Snapshot"))["runtimeSpeed"]
                self.save("actual-viewport-playback-speed", {"runtimeSpeed": speed,
                    "scope": "Real speed control after the initial battle layout capture; full1x/2x presentation has separate per-frame audits."})
                assert speed == 2
                result = self.settle()
                self.save("actual-settlement", result)
                assert result["wins"] == 3 and result["gold"] == 19000
                self.view("result", (("UIFight", "ContinueClick"),))
                self.town(baseline)
                self.view("returned-town")
                self.state("returned-markers")
                self.save("console", self.cli("console", "--type", "error", "--count", "100"))
            finally:
                self.end_recording()
        self.save("scoped-result", {"passed": True, "height": self.args.height, "simulatedSafeArea": self.args.safe})

    def press_ready(self, name):
        # Observe geometry and hit ownership only; this readiness check never dispatches the button.
        state = json.loads(self.call("AcceptanceViewport", "Snapshot"))
        return any(button["name"] == name and button["interactable"] and button["hitOwnsCenter"]
                   for widget in state["widgets"] for button in widget["buttons"])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest", "protection", "output", "observer"):
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--height", choices=(1920, 2160, 2340, 2400), type=int, required=True)
    parser.add_argument("--safe", action="store_true")
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    if not args.execute:
        raise SystemExit("Execute only after frozen independent handoff.")
    ViewportReview(args).run()


if __name__ == "__main__":
    main()
