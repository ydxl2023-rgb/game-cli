"""Scoped independent checks using the existing protected exploration session and restoration."""
import argparse
import json
from pathlib import Path
import time

import run_explore as existing


class CaseReview(existing.ExploreReview):
    def chain(self):
        self.install_exact_input()
        self.business_guards_started = True
        self.check_live_guards()
        self.observe("scoped-input-loaded")
        for group in self.arguments.rules:
            result = json.loads(self.call("ExploreRulesReview", "Verify", group,
                str((self.output / ("detached-" + group + ".json")).resolve())))
            self.save("detached-" + group + "-summary", result)
            assert result["passed"], "Detached decisions failed; retain the full original group."
        if self.arguments.case == "boundaries":
            self.checkpoint("scoped-boundaries-end")
            self.console("scoped-boundaries-console")
            return
        self.call("HospitalReviewObserver", "BeginTrace", str((self.output / "scoped-world-trace.jsonl").resolve()))
        self.begin_recording(self.stamp("actual-map-native-diagnostic"))
        self.growth_pointer("UIHome", "MapClick")
        self.wait_page("UIBattleEntry")
        if self.arguments.case == "bigmap-diagnostic":
            self.growth_pointer("UIBattleEntry", "RegionLabel")
            try:
                self.wait_page("UIExploreBigMap")
            except existing.CurrentConsoleError:
                self.bigmap_geometry()
                raise
            self.bigmap_geometry()
            self.next_console_check = 0
            self.check_live_guards()
            self.checkpoint("scoped-bigmap-diagnostic-end")
            self.end_recording()
            self.call("HospitalReviewObserver", "EndTrace")
            return
        if self.arguments.select_area is not None:
            self.select_area(self.arguments.select_area)
        deadline = time.monotonic() + self.arguments.seconds
        while time.monotonic() < deadline:
            self.check_live_guards()
            self.observe()
            time.sleep(.4)
        self.save("actual-detail-geometry", json.loads(self.call("ExploreReviewObserver", "DetailGeometry")))
        self.page("UIBattleEntry", "actual-map-native-page")
        self.capture("actual-map-native-screenshot")
        self.cli("screenshot", "--dst", str((self.output / "actual-editor-native-window.png").resolve()))
        self.checkpoint("scoped-map-end")
        self.end_recording()
        self.call("HospitalReviewObserver", "EndTrace")
        self.console("scoped-map-console")

    def bigmap_geometry(self):
        self.page("UIExploreBigMap", "actual-bigmap-native-page")
        self.save("actual-bigmap-page-roots", json.loads(self.call("ExploreReviewObserver", "PageRoots", "UIExploreBigMap")))
        self.capture("actual-bigmap-native-pixels")
        self.cli("screenshot", "--dst", str((self.output / "actual-bigmap-independent-native-window.png").resolve()))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + name, required=True, type=Path)
    for name in ["manifest-sha", "input-sha", "input-origin", "unity-lease"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--purpose", default="independent-acceptance",
        choices=["development-observation", "independent-acceptance"])
    parser.add_argument("--case", choices=["boundaries", "map-diagnostic", "bigmap-diagnostic"], required=True)
    parser.add_argument("--rules", nargs="*", default=[])
    parser.add_argument("--select-area", type=int)
    parser.add_argument("--seconds", type=int, default=15)
    parser.add_argument("--declared-fields", nargs="*", default=[])
    parser.add_argument("--stop-request", type=Path)
    parser.add_argument("--recording-backend", choices=["jpg", "window"])
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    args.hero = 129
    args.food_batches = 0
    args.medicine_batches = 0
    args.require_main_and_secondary = False
    args.require_hospital_loop = False
    existing.ExploreReview = CaseReview
    existing.execute(args)


if __name__ == "__main__":
    main()
