"""One protected current-user-copy starter repair; default offline and requires R's explicit Unity lease."""
import argparse
import hashlib
import json
from pathlib import Path
import sys
import traceback

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT / "tools/equipment-purchase/acceptance"))
from run_current_chain import PurchaseReview, module


class StarterReview(PurchaseReview):
    def click(self, name):
        self.wait(lambda: self.call("MiniwowIncomeRecruitProbe", "IsButtonReady", name).lower() == "true",
            "actual top-raycast-ready control before one pointer " + name, 30)
        accepted = self.call("MiniwowChapterProbe", "ClickButton", name).lower() == "true"
        self.save(self.stamp("single-native-pointer-" + name), {"button": name, "accepted": accepted})
        assert accepted, "Real pointer was rejected; preserve state instead of repeating its intention."

    def load_observer(self):
        # Reuse the established base observer and protected-session lifecycle, not the purchase observer.
        super(PurchaseReview, self).load_observer()
        self.call("System.Reflection.Assembly", "LoadFrom", str(self.arguments.starter_observer.resolve()))

    def starter(self, label=None):
        result = json.loads(self.call("StarterRecruitReviewObserver", "Observe"))
        if label:
            self.save(label, result)
        return result

    def check_native_probabilities(self, label, expected):
        state = self.starter(label)
        assert state["pageOpen"]
        values = {row["heroId"]: row["fraction"] for row in state["probabilities"]}
        assert set(values) == {143, 127, 139}
        assert all(abs(values[hero] - fraction) < .000001 for hero, fraction in expected.items())
        labels = {row["name"]: row for row in state["probabilityTexts"]}
        # The source first pool orders cards143,127,139; metadata preserves this identity mapping.
        for alias, hero in zip(("FirstProbability", "SecondProbability", "ThirdProbability"), (143, 127, 139)):
            assert alias in labels
            probability = expected[hero]
            text = labels[alias]["text"]
            if probability == 0:
                assert text == "", "Zero probability must preserve original hidden text and source check markers."
            else:
                assert text == ("%.2f%%" % (round(probability * 10000) / 100)) and labels[alias]["active"]
            marker_root = alias.replace("Probability", "UnavailableVisible")
            images = [row for row in state["images"] if row["parent"] == marker_root
                and row["name"] in ("SourceCallBackground", "SourceCallCheck")]
            assert len(images) == 2
            assert all(row["active"] == (probability == 0) for row in images)
            assert {Path(row["spritePath"]).name for row in images} == {"common_bg_4.png", "common_icon_4_0.png"}
        return state

    def exercise(self):
        self.install_exact_input()
        original = self.state("actual-current-input-before-recruitment")
        saved = original["save"]
        assert saved["heroId"] == 125
        assert set(saved["recruit"]["heroes"]) == {129, 133, 139, 143}
        assert saved["recruit"]["regularCount"] >= 3 and saved["recruit"]["pendingCall"] == 0
        assert saved["items"].get("81001", 0) >= 2
        if self.arguments.reuse_detached_run:
            prior = self.arguments.reuse_detached_run
            candidate = json.loads((prior / "candidate-after.json").read_text(encoding="utf-8"))
            assert candidate["sha256"] == self.arguments.manifest_sha and not candidate["changed"]
            path = prior / "actual-detached-starter-boundaries.json"
            detached = json.loads(path.read_text(encoding="utf-8"))
            self.save("exact-candidate-detached-boundaries-reused", {"path": str(path),
                "sha256": hashlib.sha256(path.read_bytes()).hexdigest(), "candidate": candidate,
                "sameCompiledExternalObserver": True, "runtimeNotRepeated": True})
        else:
            detached = json.loads(self.call("StarterRecruitReviewObserver", "CheckDetached"))
            self.save("actual-detached-starter-boundaries", detached)
        assert detached["assertionsPassed"] and detached["liveArchiveUnchanged"]
        self.walk_to(60004)
        self.save("actual-horn-raycast-after-real-walking", json.loads(self.call("MiniwowFacilityProbe", "InspectButton", "HornClick")))
        module.open_recruit(self, ["HornClick"])
        before = self.state("old-save-before-first-real-call")
        self.check_native_probabilities("native-missing127-probabilities-and-zero-markers", {143: 0, 127: 1, 139: 0})
        self.begin_recording("real-current-old-save-missing127-original-reveal")
        self.click("DrawClick")
        first = self.state("first-real-call-committed-before-original-reveal")
        result = module.assert_draw(before, first)
        assert result["resultHero"] == 127 and result["newHero"] and result["fragments"] == 0
        assert first["save"]["recruit"]["pendingCallRuleVersion"] == 2
        assert set(first["save"]["recruit"]["heroes"]) | {125} == {125, 129, 133, 139, 143, 127}
        self.wait(lambda: self.call("MiniwowIncomeRecruitProbe", "IsButtonReady", "ResultCloseClick").lower() == "true",
            "original reveal naturally reaches actual127 result", 40)
        self.capture("actual127-result-before-acknowledgement")
        self.save("actual127-result-native-projection", self.starter())
        self.end_recording()
        self.console("same-play-after-original127-reveal")

        # Keep the paid result unacknowledged across a genuine full Stop/Play, never draw it again.
        self.full_restart()
        self.load_observer()
        restarted = self.state("pending127-after-full-stop-play")
        assert restarted["save"]["recruit"] == first["save"]["recruit"]
        assert restarted["save"]["items"] == first["save"]["items"]
        self.begin_recording("real-pending127-acknowledgement-and-complete-pool")
        module.reveal_and_acknowledge(self, "restored127")
        acknowledged = self.state("first-real-call-acknowledged-once")
        self.check_native_probabilities("native-complete-roster-probabilities", {143: 1/3, 127: 1/3, 139: 1/3})
        self.capture("actual-complete-starter-pool")
        self.end_recording()

        self.begin_recording("real-complete-roster-original-repeat-to-fragments")
        self.click("DrawClick")
        second = self.state("second-real-call-complete-roster-committed")
        duplicate = module.assert_draw(acknowledged, second)
        assert not duplicate["newHero"] and duplicate["fragments"] == 10
        assert duplicate["token"] != result["token"]
        module.reveal_and_acknowledge(self, "complete-roster-repeat")
        final = self.state("two-real-calls-original-results-acknowledged")
        assert final["save"]["recruit"]["regularCount"] == before["save"]["recruit"]["regularCount"] + 2
        assert final["save"]["items"]["81001"] == before["save"]["items"]["81001"] - 2
        self.check_native_probabilities("native-complete-pool-after-repeat-ack", {143: 1/3, 127: 1/3, 139: 1/3})
        self.end_recording()
        self.click("CloseClick")
        self.wait(lambda: not self.starter()["pageOpen"], "original recruitment page naturally closes", 15)
        self.console("same-play-after-recruitment-page-natural-cleanup")
        self.save("scoped-result", {"assertionsPassed": True, "productAcceptancePassed": False,
            "scope": "current old-save copy repairs missing127, real original UI, pending full restart, complete-pool duplicate",
            "first": result, "second": duplicate, "noSyntheticGameplayFields": True,
            "newFreshSixChapterRunClaimed": False, "zeroMarkerNativeAuditRequired": True})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest", "protection", "observer", "starter-observer", "input"):
        parser.add_argument("--" + name, type=Path, required=True)
    for name in ("manifest-sha", "input-sha", "input-origin"):
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--execute", action="store_true")
    parser.add_argument("--reuse-detached-run", type=Path)
    args = parser.parse_args()
    assert hashlib.sha256(args.manifest.read_bytes()).hexdigest() == args.manifest_sha
    assert hashlib.sha256(args.input.read_bytes()).hexdigest() == args.input_sha
    if not args.execute:
        print(json.dumps({"offlineOnly": True, "unityOperated": False}))
        return
    target = json.loads((args.protection.parent / "full-native-namespace-stopped.json").read_text(encoding="utf-8-sig"))
    assert module.namespace() == target
    args.fresh = False
    args.resume_run = None
    args.mode = "recruit-starter-current-old-save"
    args.stage = 201001
    args.input_kind = "latest-stopped-native-derived-user-copy"
    args.speed = 2
    args.expected_win = "observe"
    args.height = 1920
    args.safe_area = False
    args.record_video = False
    args.skip_restart = True
    review = StarterReview(args)
    review.staging_started = False
    print(review.output, flush=True)
    archive = review.output / "starter-runner-sources-at-start"
    archive.mkdir()
    for source in [*HERE.glob("*.py"), *HERE.glob("*.cs")]:
        (archive / source.name).write_bytes(source.read_bytes())
    try:
        review.save("candidate-before", module.check_manifest(args.manifest))
        review.start()
        review.load_observer()
        review.exercise()
    except BaseException:
        review.save("failure", {"traceback": traceback.format_exc()})
        review.save("original-play-console-before-teardown", review.cli("console", "--type", "error", "--count", "100"))
        raise
    finally:
        if review.staging_started:
            review.restore_latest()
        review.save("candidate-after", module.check_manifest(args.manifest))
        review.save("full-native-after", module.namespace())
        review.save("final-editor-status", review.cli("run", "status"))


if __name__ == "__main__":
    main()
