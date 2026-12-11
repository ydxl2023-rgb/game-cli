"""Reduced layout acceptance: endpoint screenshots/pointers and intermediate geometry only."""
from pathlib import Path
import argparse
import json
from run_viewports import ChapterViewportReview


class FocusedLayoutReview(ChapterViewportReview):
    def run(self):
        with self.protected_case("layout-focus"):
            self.launch(self.args.fixture)
            self.first_call()
            baseline = self.state("unpaid-call-baseline")
            checks = []
            for height in (1920, 2160, 2340, 2400):
                for safe in (False, True):
                    self.args.height = height
                    self.args.safe = safe
                    label = str(height) + ("-safe" if safe else "-full")
                    self.call("MiniwowHomeProbe", "SetResolution", 1080, height)

                    def ready():
                        self.call("ChapterTwoObserver", "ApplySafeArea", safe)
                        value = json.loads(self.call("ChapterTwoObserver", "Snapshot"))
                        if value["width"] != 1080 or value["height"] != height:
                            return None
                        controls = [button for button in value["buttons"] if button["name"] in ("DrawClick", "CloseClick")]
                        if len(controls) == 2 and all(button["interactable"] and button["hitOwnsCenter"] for button in controls):
                            return value
                        return None

                    value = self.wait(ready, "settled focused geometry " + label, timeout=30)
                    self.save(label + "-geometry", value)
                    bottom = 64 if safe else 0
                    top = height - (96 if safe else 0)
                    controls = [button for button in value["buttons"] if button["name"] in ("DrawClick", "CloseClick")]
                    for button in controls:
                        assert button["minimum"][0] >= -1 and button["maximum"][0] <= 1081, button
                        assert button["minimum"][1] >= bottom - 1 and button["maximum"][1] <= top + 1, button
                    if height in (1920, 2400):
                        self.visual(label + "-call")
                        self.click("CloseClick")
                        self.wait(lambda: json.loads(self.call("ChapterTwoCallingObserver", "Snapshot"))["home"]["CampVisible"],
                                  "real close restores main HUD at " + label)
                        self.save(label + "-real-close-restores-HUD", json.loads(self.call("ChapterTwoCallingObserver", "Snapshot")))
                        self.first_call()
                    current = self.state(label + "-unpaid-ledger")
                    # Closing the modal resumes the existing autonomous exploration;
                    # compare transaction-owned ledgers rather than world timers.
                    for domain in ("items", "recruit", "receipts", "assemblies", "passedStages", "lastFight"):
                        assert current["save"][domain] == baseline["save"][domain], domain
                    checks.append({"label": label, "geometryPassed": True, "actualCloseAndReopen": height in (1920, 2400),
                                   "screenshot": label + "-call.png" if height in (1920, 2400) else None})
            self.call("ChapterTwoObserver", "ApplySafeArea", False)
            self.console_zero("layout-focus-before-stop")
        self.console_zero("layout-focus-after-stop")
        self.save("scoped-result", {"passed": True, "checks": checks,
                  "scope": "Latest user scope: layout anchors/stretch/major positions and pointers; no per-resolution full gameplay reruns or pixel matching",
                  "visualReviewPending": True, "wholeAcceptanceComplete": False})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest", "protection", "output", "observer", "fixture"):
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--opening-observer", type=Path)
    parser.add_argument("--from-fixture", type=Path)
    parser.add_argument("--execute", action="store_true")
    parser.set_defaults(case="layout-focus", safe=False, height=1920)
    args = parser.parse_args()
    assert args.execute, "Explicit independent handoff required."
    FocusedLayoutReview(args).run()


if __name__ == "__main__":
    main()
