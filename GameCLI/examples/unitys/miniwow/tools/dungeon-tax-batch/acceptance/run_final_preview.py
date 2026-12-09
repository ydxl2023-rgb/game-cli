"""Final-candidate native preview impact checks; no battle, income or natural source claim."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import time
import traceback

HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("final_preview_pages", HERE / "run_page_boundaries.py")
pages = importlib.util.module_from_spec(spec)
spec.loader.exec_module(pages)
module = pages.module


class FinalPreview(pages.PageCases):
    def layouts(self):
        rows = []
        for height, safe in [(1920, False), (1920, True), (2400, False), (2400, True), (2160, False), (2340, False)]:
            current = json.loads(self.call("DungeonTaxReviewObserver", "Environment"))
            if current["height"] != height:
                self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
                    "--args-json", json.dumps([1080, height]))
                self.wait(lambda: self.dungeon()["height"] == height, "one actual viewport change", 30)
            label = str(height) + ("-safe" if safe else "-full")
            if height in [1920, 2400]:
                self.begin_recording(self.stamp("final-preview-native-" + label))
            before = self.state(self.stamp("preview-before-" + label))
            self.click("MapClick")
            self.wait(lambda: self.page("UIBattleEntry"), "actual original map", 30)
            self.save(self.stamp("safe-area-" + label), json.loads(self.call("EquipmentReviewObserver", "ApplySafeArea", safe)))
            self.native_click("BattleRandomMapCellView")
            self.wait(lambda: self.page("BattleRandomEntranceView"), "actual final preview", 30)
            time.sleep(2.25)
            layout = json.loads(self.call("DungeonTaxReviewObserver", "PreviewLayout"))
            self.save(self.stamp("stable-layout-" + label), layout)
            self.capture(self.stamp("stable-layout-" + label))
            assert layout["title"]["alignment"] == "UpperLeft"
            assert layout["title"]["horizontalOverflow"] == layout["title"]["verticalOverflow"] == "Overflow"
            assert layout["title"]["horizontalFit"] == layout["title"]["verticalFit"] == "PreferredSize"
            assert all(abs(actual - expected / 255) < .00001 for actual, expected in zip(layout["title"]["color"], [35, 26, 16, 255]))
            assert abs(layout["model"]["position"][1] - (-967.574951)) < .01
            assert layout["model"]["sibling"] < layout["bannerSibling"]
            after = self.state(self.stamp("preview-no-fee-" + label))
            for field in ["items", "heroGold", "heroGoldById", "tax", "fightReceipts", "receipts", "assemblies", "lastFight"]:
                assert before["save"].get(field) == after["save"].get(field), field
            self.native_click("BattleRandomEntranceView", "RandomEntranceClose")
            self.close_pages()
            self.console(self.stamp("preview-same-play-console-" + label))
            self.end_recording()
            rows.append({"height": height, "safe": safe, "actualPointers": True, "nativeSourceLayoutFields": True})
        self.call("EquipmentReviewObserver", "ApplySafeArea", False)
        self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution", "--args-json", "[1080,1920]")
        self.save("final-preview-native-layout-result", {"nativeFieldsPassed": True, "cases": rows,
            "visualReviewPending": True, "naturalSourceEvidence": False, "battleOrEconomyReplay": False})

    def map_lifetime(self):
        path = "Assets/Data/Widgets/BattleEntry/UIBattleEntry.prefab"
        self.begin_recording(self.stamp("final-map-null-and-late"))
        self.gate("Arm", path)
        self.click("MapClick")
        self.wait(lambda: self.held() == 1, "actual final map null request", 30)
        self.gate("Release", True)
        self.wait(lambda: not self.lifecycle()["loading"] and self.state()["input"], "map null cleanup", 30)
        assert self.page("UIBattleEntry") is None
        self.expected_null_console(path)
        self.gate("Arm", path)
        self.click("MapClick")
        self.wait(lambda: self.held() == 1, "real final map A pending", 30)
        self.gate("RetainActualConsumer")
        self.return_login("final map A pending")
        assert "UIBattleEntry" not in self.lifecycle()["loading"]
        self.gate("RestoreLoaderWhileHeld")
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true", "normal Home B", 45)
        self.click("MapClick")
        self.wait(lambda: "UIBattleEntry" in self.lifecycle()["loading"], "actual B queues on original resource", 30)
        self.gate("Release", False)
        current = self.wait(lambda: self.page("UIBattleEntry"), "actual B created", 30)
        before = self.state(self.stamp("final-map-B-before-retired-A"))
        self.gate("ReplayRetiredConsumer")
        assert self.page("UIBattleEntry")["instance"] == current["instance"]
        after = self.state(self.stamp("final-map-B-after-retired-A"))
        for field in ["items", "heroGold", "heroGoldById", "tax", "fightReceipts", "receipts"]:
            assert before["save"].get(field) == after["save"].get(field), field
        self.close_pages()
        assert not self.lifecycle()["loading"]
        self.console(self.stamp("final-map-original-play-console"))
        self.end_recording()
        self.save("final-preview-map-lifetime-result", {"passed": True, "nullRecovery": True,
            "actualCancelledConsumerReplayedAfterB": True, "normalConsoleErrors": 0})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + name, type=Path, required=True)
    for name in ["manifest-sha", "input-sha", "input-origin"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    assert hashlib.sha256(args.manifest.read_bytes()).hexdigest() == args.manifest_sha
    assert hashlib.sha256(args.input.read_bytes()).hexdigest() == args.input_sha
    if not args.execute:
        print(json.dumps({"offlineOnly": True}))
        return
    args.fresh = False
    args.mode = "dungeon-final-preview"
    args.input_kind = "declared-boundary-fixture"
    args.stage, args.speed, args.expected_win = 201001, 2, "observe"
    args.height, args.safe_area, args.record_video, args.skip_restart = 1920, False, False, True
    review = FinalPreview(args)
    print(review.output, flush=True)
    try:
        review.save("candidate-before", module.check_manifest(args.manifest))
        review.start()
        review.load_observer()
        review.install_exact_input()
        review.layouts()
        review.map_lifetime()
    except BaseException:
        review.save("failure", {"traceback": traceback.format_exc()})
        raise
    finally:
        try:
            if review.backup is not None and json.loads(review.gate("Snapshot"))["armed"]:
                review.gate("Release", False)
        except BaseException:
            review.save("gate-observation-before-restoration-failed", {"traceback": traceback.format_exc()})
        finally:
            review.restore_latest()
        review.save("candidate-after", module.check_manifest(args.manifest))
        review.save("final-editor-status", review.cli("run", "status"))


if __name__ == "__main__":
    main()
