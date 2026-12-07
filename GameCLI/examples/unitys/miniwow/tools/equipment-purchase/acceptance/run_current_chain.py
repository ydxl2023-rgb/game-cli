"""Current protected 4-4/4-5 purchase chain only. Default is offline; R lease is required.

The existing unmodified wand instance is reused. The gun is forged through its
actual page only if absent. No six-chapter loop, synthetic money, or actor clocks.
"""
import argparse
import hashlib
import importlib.util
import json
import os
from pathlib import Path
import subprocess
import sys
import time
import traceback
from audit_trace import audit

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT / "tools/dungeon-tax-batch/acceptance"))
specification = importlib.util.spec_from_file_location("purchase_existing_protected_review",
    ROOT / "tools/dungeon-tax-batch/acceptance/run_natural.py")
module = importlib.util.module_from_spec(specification)
specification.loader.exec_module(module)


class PurchaseReview(module.DungeonReview):
    def call(self, owner, member, *values):
        if owner == "EquipmentPurchaseBoundaryFixture" and member == "BeginAttributeGeometry":
            # The installed CLI call parser accepts literal UTF-8 and standard newline escapes, not \\u.
            return self.cli("call", "--invoke-type", owner, "--invoke-member", member,
                "--args-json", json.dumps(values, ensure_ascii=False))["returnSummary"]
        if owner == "MiniwowSessionProbe" and member == "ClickStart":
            self.wait_read(lambda: super(PurchaseReview, self).call("MiniwowIncomeRecruitProbe",
                "IsButtonReady", "EnterClick").lower() == "true",
                "actual top-raycast-ready Login enter control before one entry intention", 45)
        return super().call(owner, member, *values)

    def click(self, name):
        if name == "TaskClick":
            self.wait(lambda: self.call("MiniwowIncomeRecruitProbe", "IsButtonReady", name).lower() == "true",
                "read-only actual task pointer readiness", 15)
            accepted = self.call("MiniwowChapterProbe", "ClickButton", name).lower() == "true"
            self.save(self.stamp("single-task-pointer-delivery"), {"accepted": accepted, "button": name})
            assert accepted, "Task pointer rejected; preserve actual UI instead of repeating the intention."
            return
        return super().click(name)

    def cli(self, *args):
        # Preserve a user-started Play if startup guards fail before this runner's first mutation.
        if args[:2] == ("run", "play"):
            self.staging_started = True
        return super().cli(*args)

    def load_observer(self):
        super().load_observer()
        self.call("System.Reflection.Assembly", "LoadFrom", str(self.arguments.purchase_observer.resolve()))
        self.purchase("ConfigureOwner", "runtime.village.purchase")

    def purchase(self, member, *values):
        return self.call("EquipmentPurchaseReviewObserver", member, *values)

    def purchase_state(self, label=None):
        value = json.loads(self.purchase("Snapshot"))
        if label:
            self.save(self.stamp(label), value)
        return value

    def pointer(self, method, *values):
        value = json.loads(self.purchase(method, *values))
        self.save(self.stamp("actual-pointer-" + method), value)
        assert value["accepted"], "Rejected real pointer; inspect current UI instead of repeating an intent."
        return value

    def dismiss_completion(self):
        if self.call("MiniwowIncomeRecruitProbe", "IsButtonReady", "CloseFeedbackClick").lower() == "true":
            self.pointer("Click", "UIHome", "CloseFeedbackClick")

    def ensure_shelf_instance(self, recipe_id):
        current = self.state()["save"]
        matches = [item for item in current["blacksmith"]["shelf"] if item["recipeId"] == recipe_id]
        if matches:
            self.save(self.stamp("reuse-original-shelf-instance"), matches)
            return matches[0]["id"]
        self.pointer("Click", "UIBlacksmith", "RecipesClick")
        self.pointer("ClickRecipe", recipe_id)
        before = self.equipment_state(self.stamp("actual-forge-before"))
        self.pointer("Click", "UIBlacksmithConfirm", "ConfirmClick")
        after = self.equipment_state(self.stamp("actual-forge-after"))
        module.verify(before["save"], after["save"], "forge", recipe_id, 133, 1)
        ids = {item["id"] for item in after["save"]["blacksmith"]["shelf"]} - {
            item["id"] for item in before["save"]["blacksmith"]["shelf"]}
        assert len(ids) == 1
        return next(iter(ids))

    def trade(self, hero, recipe_id, expected_task):
        recipe = module.configuration("BlacksmithRecipe")[str(recipe_id)]
        before = self.state(self.stamp("hero" + str(hero) + "-true-source"))
        assert self.task(expected_task, before)["status"] == "Active"
        assert hero == before["save"]["heroId"] or hero in before["save"]["recruit"]["heroes"]
        assert before["save"]["heroGoldById"][str(hero)] >= recipe["Price"]
        self.begin_recording(self.stamp("hero" + str(hero) + "-original-counter-chain"))
        self.walk_to(60002)
        self.click("ForgeClick")
        self.wait(lambda: self.equipment_state()["pages"] == 1, "actual forge page", 30)
        identity = self.ensure_shelf_instance(recipe_id)
        self.pointer("Click", "UIBlacksmith", "HeroClick")
        for attempt in range(8):
            row = next(row for row in self.equipment_state()["rows"] if row["heroId"] == hero)
            if any(button["hitOwnsCenter"] for button in row["buttons"]):
                break
            assert self.call("EquipmentReviewObserver", "ScrollBuyers").lower() == "true"
            self.wait(lambda: json.loads(self.call("EquipmentReviewObserver", "BuyerDragResult")),
                "actual buyer scroll completed", 15)
        else:
            raise RuntimeError("Actual buyer row is unreachable; preserve evidence, do not select its VM.")
        self.pointer("ClickHero", hero)
        self.pointer("ClickEquipment", identity)
        self.purchase_state("hero" + str(hero) + "-before-accepted-reservation")
        trace = self.output / ("hero" + str(hero) + "-real-frames.jsonl")
        self.purchase("Start", str(trace.resolve()))
        try:
            pointers = json.loads(self.purchase("ConfirmAndClose"))
            self.save(self.stamp("hero" + str(hero) + "-confirm-and-close-pointers"), pointers)
            assert pointers["confirm"]["accepted"] and pointers["close"]["accepted"]
            accepted = pointers["confirm"]["after"]["purchases"]
            reservation = next(row for row in accepted if row["heroId"] == hero)
            assert not reservation["committed"] and reservation["equipmentId"] == identity
            self.save(self.stamp("hero" + str(hero) + "-frozen-reservation"), reservation)

            def settled():
                value = self.purchase_state()
                equipped = value["economy"]["blacksmith"]["equipped"].get(str(hero))
                if not equipped or equipped["id"] != identity:
                    return None
                if any(row["purchaseId"] == reservation["purchaseId"] for row in value["purchases"]):
                    return None
                views = value["purchaseViews"]
                return value if views and all(str(hero) not in row["fields"]["visuals"]
                    and str(hero) not in row["fields"]["results"] for row in views) else None

            self.save(self.stamp("hero" + str(hero) + "-naturally-settled-and-cleaned"),
                self.wait(settled, "actual buyer route, half-second commit, 2s wait and complete 6s feedback", 90))
        finally:
            self.purchase("Stop")
        self.console(self.stamp("hero" + str(hero) + "-same-play-after-natural-cleanup"))
        self.end_recording()
        verdict = audit(trace, hero, identity, recipe_id, recipe["Price"], "success", cleanup=True)
        self.save(self.stamp("hero" + str(hero) + "-real-frame-timing-and-ledger-audit"), verdict)
        assert self.task(expected_task)["status"] == "Completed"
        self.capture(self.stamp("hero" + str(hero) + "-actual-equipment-task-complete"))
        self.dismiss_completion()
        self.checkpoint("hero" + str(hero) + "-actual-counter-purchase-complete")
        return verdict

    def chain(self):
        self.install_exact_input()
        initial = self.state("current-user-derived-actual4-4-input")
        source = json.loads(self.arguments.input.read_text(encoding="utf-8-sig"))
        original = json.loads(source["home.homeentity.village"])
        assert initial["save"]["blacksmith"] == original["blacksmith"]
        assert self.plain()["chapter"] == 4
        if self.arguments.resume_run:
            prior = self.arguments.resume_run.resolve()
            origin = json.loads((prior / "failure-real-operations-preserved-checkpoint-origin.json").read_text(encoding="utf-8"))
            assert origin["sha256"] == self.arguments.input_sha and Path(origin["sourceRun"]).resolve() == prior
            assert self.arguments.input.resolve() == prior / "failure-real-operations-preserved-natural-preferences.json"
            candidate = json.loads((prior / "candidate-before.json").read_text(encoding="utf-8"))
            assert candidate["sha256"] == self.arguments.manifest_sha
            first = json.loads(next(prior.glob("*-hero139-real-frame-timing-and-ledger-audit.json")).read_text(encoding="utf-8"))
            assert first["assertionsPassed"] and first["equipmentId"] == 1 and first["hero"] == 139
            assert original["blacksmith"]["equipped"]["139"] == {"id": 1, "recipeId": 110004}
            self.save("exact-same-candidate-post139-tool-continuation", {"sourceRun": str(prior),
                "sourceSha256": origin["sha256"], "sameCandidate": candidate["sha256"],
                "repeated139Purchase": False, "syntheticGameplayFields": []})
        else:
            assert self.task(60434)["status"] == "Active"
            assert any(row["id"] == 1 and row["recipeId"] == 110004 for row in original["blacksmith"]["shelf"])
            first = self.trade(139, 110004, 60434)
        self.dismiss_completion()
        if self.task(60434)["status"] == "Completed":
            self.claim(60434)
        second = self.trade(133, 110003, 60435)
        self.claim(60435)
        self.checkpoint("two-current-original-counter-purchases-final")
        self.save("scoped-current-chain-result", {"realChains": [first, second],
            "chapter": self.plain()["chapter"], "tracked": self.plain()["tracked"],
            "syntheticGameplayFields": [], "sixChaptersRerun": False,
            "source": str(self.arguments.input), "sourceSha256": self.arguments.input_sha,
            "scope": "current 4-4 and 4-5 original counter purchase success; cancellation, competition, media and full acceptance remain separate",
            "productAcceptancePassed": False})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest", "protection", "observer", "purchase-observer", "input"):
        parser.add_argument("--" + name, type=Path, required=True)
    for name in ("manifest-sha", "input-sha", "input-origin"):
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--execute", action="store_true")
    parser.add_argument("--resume-run", type=Path,
        help="Exact retained same-candidate post139 checkpoint only; never repeat an accepted purchase.")
    args = parser.parse_args()
    assert hashlib.sha256(args.manifest.read_bytes()).hexdigest() == args.manifest_sha
    assert hashlib.sha256(args.input.read_bytes()).hexdigest() == args.input_sha
    if not args.execute:
        print(json.dumps({"offlineOnly": True, "unityOperated": False,
            "scope": "current4-4/4-5 only; requires explicit R-exclusive lease before --execute"}))
        return
    environment = dict(os.environ)
    environment["UNITYCLI_REQUEST_TIMEOUT_SECONDS"] = "180"
    status_process = subprocess.run([str(ROOT / "client/Library/UnityCLI/UnityCLI.exe"), "--project",
        str(ROOT / "client"), "--format", "json", "run", "status"], capture_output=True,
        text=True, encoding="utf-8", timeout=240, env=environment)
    raw_status = json.loads(status_process.stdout)
    assert raw_status["ok"], raw_status
    current_status = raw_status["data"]
    assert not current_status["isPlaying"] and not current_status["isPlayingOrWillChangePlaymode"], (
        "User has started Play since protection; capture latest live/typed/full-native with dual backups first.")
    target = json.loads((args.protection.parent / "full-native-namespace-stopped.json").read_text(encoding="utf-8"))
    assert module.namespace() == target, "User changed since protection; capture newest state before any test."
    args.fresh = False
    args.mode = "equipment-purchase-current-chain"
    args.stage = 201001
    args.speed = 2
    args.expected_win = "observe"
    args.input_kind = "current-user-protected-copy"
    args.height = 1920
    args.safe_area = False
    args.record_video = False
    args.skip_restart = True
    review = PurchaseReview(args)
    review.staging_started = False
    print(review.output, flush=True)
    review.save("pre-session-status-read", raw_status)
    for path in HERE.glob("*.py"):
        (review.output / ("purchase-runner-" + path.name)).write_bytes(path.read_bytes())
    try:
        review.save("candidate-before", module.check_manifest(args.manifest))
        review.save("fresh-native-before-test", module.namespace())
        review.start()
        review.load_observer()
        review.chain()
    except BaseException:
        review.save("failure", {"traceback": traceback.format_exc()})
        try:
            review.save("original-play-console-before-teardown", review.cli("console", "--type", "error", "--count", "100"))
            review.purchase_state("failure-actual-purchase")
            review.checkpoint("failure-real-operations-preserved")
        except BaseException:
            review.save("failure-observation-error", {"traceback": traceback.format_exc()})
        raise
    finally:
        if review.staging_started:
            try:
                review.purchase("Stop")
            except BaseException:
                review.save("sampler-stop-error", {"traceback": traceback.format_exc()})
            review.end_recording()
            review.restore_latest()
        else:
            review.save("no-staging-no-restoration", {"runnerNeverStartedPlay": True,
                "userStateUntouched": True, "reason": "Startup failed before first runner mutation."})
        review.save("candidate-after", module.check_manifest(args.manifest))
        review.save("full-native-after", module.namespace())
        review.save("final-editor-status", review.cli("run", "status"))


if __name__ == "__main__":
    main()
