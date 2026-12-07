"""Actual tax/map page failures and late A after new B, from a declared boundary archive."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import time
import traceback

HERE = Path(__file__).resolve().parent
specification = importlib.util.spec_from_file_location("page_dungeon_review", HERE / "run_natural.py")
module = importlib.util.module_from_spec(specification)
specification.loader.exec_module(module)


class PageCases(module.DungeonReview):
    def lifecycle(self, label=None):
        state = json.loads(self.call("DungeonTaxReviewObserver", "PageLifecycle"))
        if label:
            self.save(self.stamp(label), state)
        return state

    def page(self, owner):
        values = [page for page in self.lifecycle()["pages"] if page["active"] and page["type"] == owner]
        assert len(values) <= 1
        return values[0] if values else None

    def gate(self, member, *values):
        return self.call("DungeonTaxResourceBoundary", member, *values)

    def held(self):
        return json.loads(self.gate("Snapshot"))["held"]

    def open_tax(self):
        self.click("TaskClick")
        return self.wait(lambda: self.page("UIHomeTax"), "actual tax resident navigation and page", 40)

    def expected_null_console(self, path):
        errors = self.cli("console", "--type", "error", "--count", "100")
        self.save(self.stamp("expected-one-resource-null-console"), errors)
        assert errors["totalCount"] == errors["returnedCount"] == 1
        assert "Unable to load UI resource: " + path.lower() in errors["entries"][0]["message"]
        self.call("MiniwowUiAdaptationProbe", "ClearConsole")

    def viewports(self):
        results = []
        for height, inset in [(1920, False), (1920, True), (2400, False), (2400, True), (2160, False), (2340, False)]:
            environment = json.loads(self.call("DungeonTaxReviewObserver", "Environment"))
            if environment["height"] != height:
                self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
                    "--args-json", json.dumps([1080, height]))
                self.wait(lambda: self.dungeon()["height"] == height, "requested actual viewport once", 20)
            label = str(height) + ("-safe" if inset else "-full")
            if height in [1920, 2400]:
                self.begin_recording(self.stamp("actual-native-page-controls-" + label))
            self.open_tax()
            self.save(self.stamp("actual-safe-area-tax-" + label),
                json.loads(self.call("EquipmentReviewObserver", "ApplySafeArea", inset)))
            self.native_click("UIHomeTax", "ReportClick")
            self.wait(lambda: self.page("UIHomeTaxReport"), "actual sized report page", 30)
            self.save(self.stamp("actual-safe-area-report-" + label),
                json.loads(self.call("EquipmentReviewObserver", "ApplySafeArea", inset)))
            report = self.dungeon(self.stamp("viewport-report-" + label))
            self.capture(self.stamp("viewport-report-" + label))
            self.native_click("UIHomeTaxReport", "CloseClick")
            self.native_click("UIHomeTax", "CloseClick")
            self.click("MapClick")
            self.wait(lambda: self.page("UIBattleEntry"), "actual sized map before safe-area projection", 30)
            self.save(self.stamp("actual-safe-area-map-" + label),
                json.loads(self.call("EquipmentReviewObserver", "ApplySafeArea", inset)))
            self.native_click("BattleRandomMapCellView")
            self.wait(lambda: self.page("BattleRandomEntranceView"), "actual sized original boss popup", 30)
            time.sleep(2.25)
            preview = self.dungeon(self.stamp("viewport-preview-" + label))
            self.capture(self.stamp("viewport-preview-" + label))
            self.native_click("BattleRandomEntranceView", "RandomEntranceClose")
            self.close_pages()
            results.append({"height": height, "safeArea": inset, "actualReportAndPreviewObserved": True,
                "actualNativeCloseAndReportPointers": True, "readableVisualsIndependentlyReviewed": False,
                "knownCandidate04PreviewLayoutDefectRetained": True})
            self.console(self.stamp("viewport-original-play-console-" + label))
            self.end_recording()
        self.call("EquipmentReviewObserver", "ApplySafeArea", False)
        self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
            "--args-json", json.dumps([1080, 1920]))
        self.wait(lambda: self.dungeon()["height"] == 1920, "restore original viewport after actual size cases", 20)
        self.save("actual-viewport-controls-scoped-result", {"cases": results, "naturalSourceEvidence": False,
            "candidate04AllVisualsPassed": False})

    def exercise(self):
        tax_path = "Assets/Data/Widgets/Home/UIHomeTax.prefab"
        report_path = "Assets/Data/Widgets/Home/UIHomeTaxReport.prefab"
        map_path = "Assets/Data/Widgets/BattleEntry/UIBattleEntry.prefab"
        # Fail one real native tax load and then recover through its original entrance.
        self.begin_recording(self.stamp("actual-tax-page-null-and-late"))
        self.gate("Arm", tax_path)
        self.click("TaskClick")
        self.wait(lambda: self.held() == 1, "one intercepted actual tax request", 40)
        self.lifecycle("actual-tax-request-held")
        self.gate("Release", True)
        self.wait(lambda: not self.lifecycle()["loading"] and self.state()["input"], "real failed tax owner releases input", 30)
        assert self.page("UIHomeTax") is None
        self.expected_null_console(tax_path)
        self.open_tax()
        self.native_click("UIHomeTax", "CloseClick")
        # A is loading. Normal session Return invalidates A before a new Home and page B.
        self.gate("Arm", tax_path)
        self.click("TaskClick")
        self.wait(lambda: self.held() == 1, "old tax A really pending", 40)
        self.gate("RetainActualConsumer")
        self.return_login("pending tax A")
        assert "UIHomeTax" not in self.lifecycle()["loading"]
        self.gate("RestoreLoaderWhileHeld")
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true", "new Home B ready", 45)
        self.click("TaskClick")
        self.wait(lambda: "UIHomeTax" in self.lifecycle()["loading"], "new tax B queued on actual coalesced resource", 40)
        before = self.state(self.stamp("tax-B-before-late-A"))
        self.gate("Release", False)
        current = self.wait(lambda: self.page("UIHomeTax"), "only tax B accepts coalesced completion after cancelled A", 30)
        self.gate("ReplayRetiredConsumer")
        time.sleep(1)
        assert self.page("UIHomeTax")["instance"] == current["instance"]
        after = self.state(self.stamp("tax-B-after-late-A"))
        for field in ["items", "tax", "heroGold", "heroGoldById", "receipts", "fightReceipts"]:
            assert before["save"].get(field) == after["save"].get(field), field
        self.lifecycle("tax-B-remains-only-native-page")
        # Report null and close A -> new B -> late A exercise the original dynamic-row owner.
        self.gate("Arm", report_path)
        self.native_click("UIHomeTax", "ReportClick")
        self.wait(lambda: self.held() == 1, "actual report null request", 30)
        self.gate("Release", True)
        self.wait(lambda: not self.lifecycle()["loading"], "failed report load releases framework request", 30)
        assert self.page("UIHomeTaxReport") is None
        self.expected_null_console(report_path)
        self.gate("Arm", report_path)
        self.native_click("UIHomeTax", "ReportClick")
        self.wait(lambda: self.held() == 1, "report A actual pending", 30)
        self.gate("RetainActualConsumer")
        self.native_click("UIHomeTax", "CloseClick")
        assert "UIHomeTaxReport" not in self.lifecycle()["loading"]
        self.gate("RestoreLoaderWhileHeld")
        self.open_tax()
        self.native_click("UIHomeTax", "ReportClick")
        self.wait(lambda: "UIHomeTaxReport" in self.lifecycle()["loading"], "report B queued on original coalesced load", 30)
        self.gate("Release", False)
        current = self.wait(lambda: self.page("UIHomeTaxReport"), "only new actual report B created", 30)
        self.gate("ReplayRetiredConsumer")
        time.sleep(1)
        assert self.page("UIHomeTaxReport")["instance"] == current["instance"]
        self.lifecycle("report-B-after-late-A")
        self.capture(self.stamp("report-B-after-late-A"))
        self.native_click("UIHomeTaxReport", "CloseClick")
        self.native_click("UIHomeTax", "CloseClick")
        self.console(self.stamp("tax-report-original-play-console"))
        self.end_recording()
        # The same framework ownership rules must hold for the map's new event subtree.
        self.begin_recording(self.stamp("actual-map-null-and-late"))
        self.gate("Arm", map_path)
        self.click("MapClick")
        self.wait(lambda: self.held() == 1, "actual map null request", 30)
        self.gate("Release", True)
        self.wait(lambda: not self.lifecycle()["loading"] and self.state()["input"], "failed map releases input", 30)
        assert self.page("UIBattleEntry") is None
        self.expected_null_console(map_path)
        self.gate("Arm", map_path)
        self.click("MapClick")
        self.wait(lambda: self.held() == 1, "old map A actual pending", 30)
        self.gate("RetainActualConsumer")
        self.return_login("pending map A")
        assert "UIBattleEntry" not in self.lifecycle()["loading"]
        self.gate("RestoreLoaderWhileHeld")
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true", "Home B after old map", 45)
        self.click("MapClick")
        self.wait(lambda: "UIBattleEntry" in self.lifecycle()["loading"], "map B queued on original coalesced load", 30)
        self.gate("Release", False)
        current = self.wait(lambda: self.page("UIBattleEntry"), "only new actual map B created", 30)
        self.gate("ReplayRetiredConsumer")
        time.sleep(1)
        assert self.page("UIBattleEntry")["instance"] == current["instance"]
        self.lifecycle("map-B-after-late-A")
        self.capture(self.stamp("map-B-after-late-A"))
        self.close_pages()
        self.wait(lambda: not self.lifecycle()["loading"], "all declared requests complete", 30)
        self.console(self.stamp("map-original-play-console"))
        self.end_recording()
        self.save("page-boundary-result", {"passed": True, "naturalSourceEvidence": False,
            "actualNullAndCancelledAThenQueuedBCompletion": ["tax", "tax-report", "map"],
            "underlyingResourceCoalescedUntilOriginalRelease": True,
            "independentOldCallbackAfterAlreadyCreatedB": True})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + name, type=Path, required=True)
    for name in ["manifest-sha", "input-sha", "input-origin"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--execute", action="store_true")
    parser.add_argument("--detached-input", type=Path)
    parser.add_argument("--detached-input-sha")
    parser.add_argument("--detached-report", type=Path)
    parser.add_argument("--detached-report-sha")
    args = parser.parse_args()
    assert hashlib.sha256(args.manifest.read_bytes()).hexdigest() == args.manifest_sha
    assert hashlib.sha256(args.input.read_bytes()).hexdigest() == args.input_sha
    if args.detached_input:
        assert args.detached_report
        assert hashlib.sha256(args.detached_input.read_bytes()).hexdigest() == args.detached_input_sha
        assert hashlib.sha256(args.detached_report.read_bytes()).hexdigest() == args.detached_report_sha
    if not args.execute:
        print(json.dumps({"offlineOnly": True, "unityOperated": False}))
        return
    args.fresh = False
    args.mode = "dungeon-page-declared-boundaries"
    args.input_kind = "declared-boundary-fixture"
    args.stage = 201001
    args.speed = 2
    args.expected_win = "observe"
    args.height = 1920
    args.safe_area = False
    args.record_video = False
    args.skip_restart = True
    review = PageCases(args)
    print(review.output, flush=True)
    try:
        review.save("candidate-before", module.check_manifest(args.manifest))
        review.start()
        review.load_observer()
        review.install_exact_input()
        review.exercise()
        review.viewports()
        if args.detached_input:
            detached_spec = importlib.util.spec_from_file_location("combined_detached_review", HERE / "run_detached_boundaries.py")
            detached = importlib.util.module_from_spec(detached_spec)
            detached_spec.loader.exec_module(detached)
            detached.exercise(review, args.detached_input, args.detached_report)
    except BaseException:
        review.save("failure", {"traceback": traceback.format_exc()})
        review.save("failure-original-play-console", review.cli("console", "--type", "error", "--count", "100"))
        raise
    finally:
        review.end_recording()
        try:
            if review.backup is not None:
                if json.loads(review.gate("Snapshot"))["armed"]:
                    review.gate("Release", False)
        except BaseException:
            review.save("gate-observation-failed-before-mandatory-restoration", {"traceback": traceback.format_exc()})
        finally:
            review.restore_latest()
        review.save("candidate-after", module.check_manifest(args.manifest))
        review.save("full-native-after", module.namespace())
        review.save("final-editor-status", review.cli("run", "status"))


if __name__ == "__main__":
    main()
