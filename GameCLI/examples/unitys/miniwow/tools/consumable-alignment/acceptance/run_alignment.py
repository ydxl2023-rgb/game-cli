"""Run only the frozen native recipe-list alignment, with fresh archive protection."""
from pathlib import Path
import argparse
import hashlib
import json
import sys
import time
import traceback

PRODUCT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(PRODUCT / "tools/hospital-system/acceptance"))
from run_hospital import HospitalReview, purchase_module
from audit_restoration import audit


def digest(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


class AlignmentReview(HospitalReview):
    def geometry(self, system, label):
        value = json.loads(self.call("AlignmentReviewObserver", "Geometry", system))
        self.save(self.stamp(label), value)
        return value

    def pause_observe(self, seconds=.3):
        began = time.monotonic()
        self.wait(lambda: time.monotonic() >= began + seconds, "ordinary rendered UI frames", seconds + 10)

    def drag(self, system, name, forward):
        assert self.call("AlignmentReviewObserver", "Scroll", system, name, forward).lower() == "true"
        result = self.wait(lambda: json.loads(self.call("AlignmentReviewObserver", "ScrollResult")),
                           "actual finite native pointer drag", 20)
        self.save(self.stamp("actual-" + system + "-" + name + "-drag"), result)
        self.pause_observe()
        return result

    def recipe(self, system, product, material=True):
        if system == "Inn" and not material and self.hospital()["saved"]["items"].get("77111", 0) == 0:
            self.ensure_visible_food()
        name = "Materials" if material else "Products"
        for attempt in range(8):
            value = self.geometry(system, "actual-before-recipe-pointer")
            scroll = next(row for row in value["lists"] if row["name"] == name)
            card = next(row for row in scroll["cards"] if row["productId"] == product)
            viewport = scroll["viewport"]
            bounds = card["bounds"]
            if bounds[0] >= viewport[0] - 1 and bounds[2] <= viewport[2] + 1:
                break
            self.drag(system, name, bounds[2] > viewport[2])
        else:
            raise AssertionError("Actual recipe remained horizontally clipped after finite real drags.")
        value = self.wait(lambda: row if (row := json.loads(self.call("AlignmentReviewObserver", "Recipe",
            system, product, material)))["active"] and row["interactable"] and row["ownsTopRaycast"] else None,
            "actual stable recipe top raycast", 20)
        self.save(self.stamp("actual-recipe-pointer-readiness"), value)
        result = json.loads(self.call("HospitalReviewObserver", "ClickRecipe", system, product, material))
        self.save(self.stamp("actual-" + system + "-recipe-pointer-" + str(product)), result)
        assert result["pointer"]["accepted"]
        return result

    def assert_layout(self, value, initial=False):
        count = self.arguments.count
        for row in value["lists"]:
            cards = sorted(row["cards"], key=lambda item: item["bounds"][0])
            assert len(cards) == count, (row["name"], len(cards), count)
            assert all(card["button"]["active"] for card in cards), "Hidden HaveGoods rows are not visible alignment evidence."
            outer = row["viewportLayout"]
            inner = row["contentLayout"]
            assert outer and inner and not row["contentSizeFitter"]
            assert outer["childControlWidth"] and outer["childControlHeight"]
            assert outer["childForceExpandWidth"] and outer["childForceExpandHeight"]
            assert not any(inner[key] for key in ["childControlWidth", "childControlHeight",
                                                  "childForceExpandWidth", "childForceExpandHeight"])
            assert outer["padding"] == inner["padding"] == [0, 0, 0, 0]
            assert len(row["templates"]) == 1
            assert not row["templates"][0]["active"] and not row["templates"][0]["ignoreLayout"]
            expected = "MiddleCenter" if row["name"] == "Materials" else "UpperCenter"
            assert inner["alignment"] == expected
            expected_gap = 15 if row["name"] == "Materials" else 7.5
            assert inner["spacing"] == expected_gap
            viewport = row["viewport"]
            left = cards[0]["bounds"][0]
            right = cards[-1]["bounds"][2]
            content_width = right - left
            available = viewport[2] - viewport[0]
            scale = (cards[0]["bounds"][2] - cards[0]["bounds"][0]) / 184.5 \
                if row["name"] == "Products" else None
            # Pixel gaps are normalized by the actual canvas scale, recorded below.
            if content_width <= available + 1:
                assert abs((left + right) / 2 - (viewport[0] + viewport[2]) / 2) <= 1, row
            elif initial:
                assert abs(left - viewport[0]) <= 1, row
            for card in cards:
                bounds = card["bounds"]
                if row["name"] == "Materials" and bounds[3] - bounds[1] <= viewport[3] - viewport[1] + 1:
                    assert abs((bounds[1] + bounds[3]) / 2 - (viewport[1] + viewport[3]) / 2) <= 1
                if row["name"] == "Products":
                    assert abs(bounds[3] - viewport[3]) <= 1
            self.save(self.stamp("alignment-measured-" + row["name"]), {
                "count": count, "union": [left, right], "viewport": viewport,
                "underflow": content_width <= available + 1, "canvasScaleFromProduct": scale,
                "gapsPixels": [cards[index + 1]["bounds"][0] - cards[index]["bounds"][2]
                               for index in range(len(cards) - 1)], "passed": True})

    def open(self, system):
        self.walk_to(60017 if system == "Inn" else 60018)
        self.growth_pointer("UIHomeBuildingEntries", "HotelClick" if system == "Inn" else "EnterClick")
        self.wait_page("UI" + system)
        self.pause_observe()

    def ensure_visible_food(self):
        for batch in range(40):
            saved = self.hospital()["saved"]
            if saved["items"].get("77111", 0) >= (8 if self.arguments.count == 6 else 3):
                return
            value = self.recipe("Inn", 77111)
            before, after = value["before"]["saved"], value["after"]["saved"]
            assert after["items"].get("77011", 0) == before["items"].get("77011", 0) - 1
            assert after["items"].get("77111", 0) == before["items"].get("77111", 0) + 1
            self.pause_observe(3.15)
        raise AssertionError("Lawful food production did not leave a visible stock after bounded actual batches.")

    def chain(self):
        self.install_exact_input()
        initial = self.hospital("actual-layout-input-loaded")
        original = json.loads(json.loads(self.arguments.input.read_text(encoding="utf-8-sig"))["home.homeentity.village"])
        assert initial["saved"]["recruit"]["heroes"] == original["recruit"]["heroes"]
        assert initial["saved"]["buildings"] == original["buildings"]
        if self.arguments.presentation:
            return self.presentation()
        summaries = []
        for system in ["Inn", "Hospital"]:
            self.begin_recording(self.stamp(system + "-alignment-real-pointers"))
            self.open(system)
            first = 77111 if system == "Inn" else 77101
            raw = "77011" if system == "Inn" else "77001"
            crafted = self.recipe(system, first)
            before, after = crafted["before"]["saved"], crafted["after"]["saved"]
            assert after["items"].get(raw, 0) == before["items"].get(raw, 0) - 1
            assert after["items"].get(str(first), 0) == before["items"].get(str(first), 0) + 1
            self.capture(self.stamp("actual-centered-craft-flight-" + system))
            self.pause_observe(3.15)
            if system == "Inn":
                self.ensure_visible_food()
            for height, safe in [(1920, False), (1920, True), (2400, False), (2400, True), (1920, False)]:
                if system == "Inn" and self.hospital()["saved"]["items"].get("77111", 0) == 0:
                    self.ensure_visible_food()
                self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
                         "--args-json", json.dumps([1080, height]))
                self.wait(lambda: self.hospital()["height"] == height, "actual alignment Screen height", 20)
                applied = json.loads(self.call("EquipmentReviewObserver", "ApplySafeArea", safe))
                self.pause_observe()
                value = self.geometry(system, system + "-" + str(height) + "-safe-" + str(safe))
                self.assert_layout(value, initial=True)
                self.page("UI" + system, self.stamp("actual-page-native-texts"))
                self.capture(self.stamp("actual-native-full-page-" + system + "-" + str(height) + "-" + str(safe)))
                last = first + self.arguments.count - 1
                detail = self.recipe(system, last, False)
                self.pause_observe()
                selected = self.geometry(system, "actual-final-selected-product")
                self.capture(self.stamp("actual-last-product-selected-" + system))
                if self.arguments.count == 6 and height == 1920 and not safe and len(summaries) in [0, 5]:
                    refresh = self.recipe(system, first)
                    self.pause_observe(.3)
                    after_refresh = self.geometry(system, "actual-overflow-position-after-real-stock-refresh")
                    old_scroll = next(row for row in selected["lists"] if row["name"] == "Products")
                    new_scroll = next(row for row in after_refresh["lists"] if row["name"] == "Products")
                    assert abs(old_scroll["content"][0] - new_scroll["content"][0]) <= 1
                    self.save(self.stamp("actual-overflow-stock-refresh-kept-scroll"), {
                        "before": old_scroll, "after": new_scroll, "craft": refresh, "passed": True})
                if self.arguments.count == 6 and not (height == 1920 and not safe and len(summaries) in [4, 9]):
                    self.drag(system, "Products", False)
                summaries.append({"system": system, "height": height, "safe": safe,
                                  "appliedNormalizedArea": applied, "geometry": value,
                                  "selectedGeometry": selected, "pointerAccepted": detail["pointer"]["accepted"]})
            self.close_page("UI" + system)
            self.end_recording()
        self.console("alignment-current-console")
        self.save("alignment-scope-result", {"passed": True, "scope": "native list alignment only",
            "count": self.arguments.count, "cases": summaries, "fullSystemReaccepted": False,
            "mediaReviewPending": True})

    def presentation(self):
        self.begin_recording(self.stamp("centered-two-material-flights-close-and-bubble"))
        self.open("Hospital")
        self.call("EquipmentReviewObserver", "ApplySafeArea", True)
        self.pause_observe()
        before = self.geometry("Hospital", "actual-two-centered-material-origins")
        record_path = self.output / "actual-pair-flights-and-normal-close.json"
        assert self.call("AlignmentReviewObserver", "StartHospitalPairClose", str(record_path.resolve())).lower() == "true"
        self.wait(lambda: record_path.exists(), "two real flights render and ordinary close finishes", 20)
        record = json.loads(record_path.read_text(encoding="utf-8"))
        assert len(record["flightsAtCommit"]) == len(record["flightsBeforeClose"]) == 2
        sources = {card["productId"]: card["sourcePosition"] for row in before["lists"]
                   if row["name"] == "Materials" for card in row["cards"]}
        for flight in record["flightsAtCommit"] + record["flightsBeforeClose"]:
            assert all(abs(first - second) < .01 for first, second
                       in zip(flight["origin"], sources[flight["productId"]]))
            assert flight["distanceFromOriginalTrajectory"] < 1
            assert 0 <= flight["alongOriginalTrajectory"] < 1
        assert record["close"]["pointer"]["accepted"]
        assert all(row["currentModelIsNull"] and row["oldModelSubscriptionCount"] == 0
                   and row["oldPageFlightHandles"] == 0 and not row["oldPageProductionPending"]
                   for row in record["bindingsAfterClose"])
        assert record["firstPointer"]["accepted"] and record["secondPointer"]["accepted"]
        old, new = record["beforeItems"], record["afterItems"]
        for raw, product in [("77001", "77101"), ("77002", "77102")]:
            assert new.get(raw, 0) == old.get(raw, 0) - 1
            assert new.get(product, 0) == old.get(product, 0) + 1
        self.pause_observe(4)
        later = self.hospital("actual-no-second-production-after-close")
        assert all(later["saved"]["items"].get(product, 0) == new.get(product, 0)
                   for product in ["77101", "77102"])
        self.open("Hospital")
        self.call("EquipmentReviewObserver", "ApplySafeArea", True)
        self.recipe("Hospital", 77102)
        self.wait_page("UIHospitalMaterialBubble")
        applied = json.loads(self.call("EquipmentReviewObserver", "ApplySafeArea", True))
        self.pause_observe()
        bubble = json.loads(self.call("HospitalReviewObserver", "MaterialBubble"))
        self.save("actual-centered-material-bubble", {"appliedAfterOpen": applied, "bubble": bubble})
        assert bubble["materialId"] == 77002 and not bubble["SourceInteractable"]
        bounds = bubble["safeRect"]
        assert abs(bounds[3] - bounds[1] - (1920 - 160)) < 1
        assert all(bounds[0] - 1 <= x <= bounds[2] + 1 and bounds[1] - 1 <= y <= bounds[3] + 1
                   for x, y in bubble["panelCornersInSafe"])
        self.capture(self.stamp("actual-centered-source-material-shortage-bubble"))
        self.growth_pointer("UIHospitalMaterialBubble", "CloseClick", .02, .95)
        self.wait(lambda: not any(row["active"] for row in self.page("UIHospitalMaterialBubble")["pages"]),
                  "actual bubble closes via original outside mask", 20)
        self.close_page("UIHospital")
        self.end_recording()
        self.console("alignment-presentation-current-console")
        self.save("alignment-presentation-result", {"passed": True, "geometryBefore": before,
            "pairEvidence": str(record_path), "noSecondProductionAfterClose": True,
            "bubble": bubble, "declaredFutureMaterial": {"77002": 1},
            "naturalFutureMaterialAcquisitionClaimed": False, "mediaReviewPending": True})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + name, type=Path, required=True)
    for name in ["manifest-sha", "input-sha", "input-origin", "unity-lease"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--count", type=int, choices=[1, 2, 6], required=True)
    parser.add_argument("--execute", action="store_true")
    parser.add_argument("--presentation", action="store_true")
    args = parser.parse_args()
    assert digest(args.manifest) == args.manifest_sha and digest(args.input) == args.input_sha
    candidate = purchase_module.module.check_manifest(args.manifest)
    if not args.execute:
        print(json.dumps({"offlineOnly": True, "candidate": candidate}))
        return
    assert args.unity_lease == "R-exclusive-consumable-alignment"
    target = json.loads((args.protection.parent / "full-native-namespace-stopped.json").read_text(encoding="utf-8"))
    assert purchase_module.module.namespace() == target, "Protect the actual latest user archive before replay."
    args.purchase_observer = args.growth_observer = args.inspector_observer = args.observer
    args.fresh = False
    args.resume_run = None
    args.mode = "consumable-alignment-" + str(args.count) + ("-presentation" if args.presentation else "")
    args.stage = 201002
    args.speed = 2
    args.expected_win = "observe"
    args.input_kind = "declared-building-levels-only-lawful-seven-owned-source"
    args.height = 1920
    args.safe_area = args.record_video = False
    args.skip_restart = True
    args.hero = 139
    args.declared_fields = ["buildings[60017]", "buildings[60018]"]
    if args.presentation:
        args.declared_fields.append("items[77002]=1")
    review = AlignmentReview(args)
    review.staging_started = review.injury_installed = False
    review.observed_visits = {}
    print(review.output, flush=True)
    archive = review.output / "alignment-independent-source-at-start"
    archive.mkdir()
    for source in HERE.iterdir():
        if source.suffix in [".py", ".cs", ".md"]:
            (archive / source.name).write_bytes(source.read_bytes())
    review.save("alignment-execution-contract", {"candidate": candidate, "input": str(args.input),
        "inputSha256": args.input_sha, "inputOrigin": args.input_origin, "restorationSource": str(args.protection),
        "declaredFields": args.declared_fields, "scope": "list alignment only"})
    try:
        review.start()
        review.load_observer()
        review.chain()
    except BaseException:
        review.save("original-alignment-run-failure", {"traceback": traceback.format_exc()})
        try:
            review.save("original-console-before-restoration", review.cli("console", "--type", "error", "--count", "100"))
            review.checkpoint("alignment-failure-state-preserved")
        except BaseException:
            review.save("failure-observation-tool-error", {"traceback": traceback.format_exc()})
        raise
    finally:
        if review.staging_started:
            try:
                review.load_observer()
                review.call("HospitalReviewObserver", "EndTrace")
                review.purchase("Stop")
            finally:
                review.end_recording()
                review.restore_latest()
        review.save("candidate-after", purchase_module.module.check_manifest(args.manifest))
        review.save("full-native-after", purchase_module.module.namespace())
        review.save("final-editor-status", review.cli("run", "status"))
        result = audit(review.output, args.protection)
        review.save("alignment-independent-restoration-audit", result)
        assert result["passed"], result


if __name__ == "__main__":
    main()
