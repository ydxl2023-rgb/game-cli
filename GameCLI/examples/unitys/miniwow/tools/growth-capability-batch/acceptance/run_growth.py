"""Scoped independent growth runs using the existing protected review and real pointer tools.

Default is offline. Execution requires the frozen UI contract, explicit R-exclusive
lease and this run's current user protection.
No input fields, task dispatch, random state, inventory or actor clocks are written.
"""
import importlib.util
import argparse
import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys
import traceback

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "tools/equipment-purchase/acceptance"))
spec = importlib.util.spec_from_file_location("growth_existing_purchase_review",
    ROOT / "tools/equipment-purchase/acceptance/run_current_chain.py")
purchase_module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(purchase_module)


class GrowthReview(purchase_module.PurchaseReview):
    def parsed(self, member, *values):
        if member == "Navigation":
            return json.loads(self.call("GrowthReviewObserver", "Navigation", *values))
        return super().parsed(member, *values)

    def restore_primary_energy(self):
        super().restore_primary_energy()
        if any(page["active"] for page in self.page("UIInn")["pages"]):
            self.growth_pointer("UIInn", "CloseClick")
            self.wait(lambda: not any(page["active"] for page in self.page("UIInn")["pages"]),
                "actual inn close finishes after its presentation", 30)

    def call(self, owner, member, *values):
        if owner == "MiniwowSessionProbe" and member == "ClickStart":
            # The legacy probe converts with a null camera; use the current observer's actual canvas camera.
            # It validates the top raycast and delivers one pointer in the same native frame.
            pointer = self.growth_pointer("UILogin", "EnterClick")
            return json.dumps(pointer)
        return super().call(owner, member, *values)

    def load_observer(self):
        super().load_observer()
        self.call("System.Reflection.Assembly", "LoadFrom", str(self.arguments.growth_observer.resolve()))

    def growth(self, label=None):
        value = json.loads(self.call("GrowthReviewObserver", "Snapshot"))
        if label:
            self.save(self.stamp(label), value)
        return value

    def page(self, type_name, label=None):
        value = json.loads(self.call("GrowthReviewObserver", "Page", type_name))
        if label:
            self.save(self.stamp(label), value)
        return value

    def growth_pointer(self, type_name, name, x=.5, y=.5):
        if x == .5 and y == .5:
            def ready():
                value = self.page(type_name)
                return next((button for page in value["pages"] if page["active"] for button in page["buttons"]
                    if button["name"] == name and button["active"] and button["interactable"]
                    and button["ownsTopRaycast"]), None)
            self.wait(ready, "read-only actual pointer readiness " + type_name + "/" + name, 30)
        value = json.loads(self.call("GrowthReviewObserver", "Click", type_name, name, x, y))
        self.save(self.stamp("actual-pointer-" + type_name + "-" + name), value)
        assert value["accepted"], "Actual top raycast rejected this one intent; inspect without blind retry."
        return value

    def wait_page(self, type_name):
        def active():
            value = self.page(type_name)
            return value if any(row["active"] for row in value["pages"]) else None
        return self.wait(active, "actual active page " + type_name, 30)

    def upgrade_exploration(self):
        self.begin_recording(self.stamp("natural-exploration-manual-upgrade"))
        self.click("MapClick")
        self.growth_pointer("UIBattleEntry", "ExploreLevelClick")
        self.wait_page("UIExploreLevel")
        self.page("UIExploreLevel", "original-current-next-cost-and-probabilities")
        before = self.growth("manual-level-upgrade-before")
        assert before["items"].get("83003", 0) >= 1
        pointer = self.growth_pointer("UIExploreLevel", "UpgradeClick")
        after = self.growth("manual-level-upgrade-after")
        assert after["items"].get("83003", 0) == before["items"]["83003"] - 1
        assert after["items"].get("70008", 0) == before["items"].get("70008", 0) + 50
        assert after["explore"]["areaLevels"]["1"] == 2
        self.wait_page("UIExploreLevelTips")
        self.page("UIExploreLevelTips", "actual-upgrade-success-level-quality-and-rewards")
        self.capture(self.stamp("actual-upgrade-success-page"))
        self.growth_pointer("UIExploreLevelTips", "CloseClick", .02, .85)
        self.page("UIExploreLevel", "reopened-level2-next3-information")
        self.growth_pointer("UIExploreLevel", "CloseClick")
        self.close_pages()
        self.checkpoint(self.stamp("actual-manual-exploration-upgrade"))
        self.end_recording()
        assert (pointer["before"]["explore"].get("areaLevels") or {}).get("1", 0) != 2

    def claim(self, task_id, amounts=None):
        owns_recording = not getattr(self, "recording", None)
        if owns_recording:
            self.begin_recording(self.stamp("actual-task" + str(task_id) + "-hand-claim"))
        rewards = amounts if amounts is not None else {str(row["Id"]): row["Num"] for row in
            purchase_module.module.configuration("Task")[str(task_id)]["Rewards"]}
        self.close_pages()
        self.wait(lambda: self.plain()["tracked"] == task_id, "actual tracked claim " + str(task_id), 30)
        assert self.task(task_id)["status"] == "Completed"
        baseline = json.loads(self.call("TaskRewardFlowReviewObserver", "Snapshot"))
        pointer = self.growth_pointer("UIHome", "TaskClick")
        before, after = pointer["before"], pointer["after"]
        # Both snapshots surround the synchronous real pointer in one native frame,
        # so normal background exploration does not become a spurious claim failure.
        assert before["frame"] == after["frame"]
        assert set(after["receipts"]) - set(before["receipts"]) == {task_id}
        for item in set(before["items"]) | set(after["items"]):
            assert after["items"].get(item, 0) == before["items"].get(item, 0) + rewards.get(item, 0), item
        assert self.task(task_id)["status"] == "Claimed"
        permanent = baseline.get("rootPermanentChildren", baseline["rootChildren"] - baseline["tracked"])
        self.reward_idle(self.stamp(str(task_id)), {int(item) for item in rewards}, permanent)
        self.checkpoint(self.stamp(str(task_id) + "-actual-hand-claimed"))
        if owns_recording:
            self.end_recording()
        return after

    def upgrade_blacksmith(self):
        self.begin_recording(self.stamp("natural-blacksmith-generic-upgrade"))
        self.walk_to(60002)
        self.click("ForgeClick")
        self.wait_page("UIBlacksmith")
        self.page("UIBlacksmith", "actual-blacksmith-before-upgrade")
        pointer = self.growth_pointer("UIBlacksmith", "UpgradeClick")
        before, after = pointer["before"], pointer["after"]
        assert before["buildings"]["60002"] == 1 and after["buildings"]["60002"] == 2
        assert 101004 in before["passedStages"]
        assert after["items"]["70001"] == before["items"]["70001"] - 1100
        self.wait_page("UIBlacksmithUpgrade")
        self.page("UIBlacksmithUpgrade", "actual-upgrade-level-and-new-recipes")
        self.capture(self.stamp("actual-blacksmith-upgrade-feedback"))
        self.growth_pointer("UIBlacksmithUpgrade", "CloseClick", .02, .85)
        self.page("UIBlacksmith", "actual-level2-reopened")
        self.close_pages()
        self.checkpoint(self.stamp("actual-blacksmith-upgrade"))
        self.end_recording()

    def buy_missing_copper(self, required=18):
        before = self.growth("actual-copper-input")
        amount = max(0, required - before["items"].get("76001", 0))
        if not amount:
            return
        self.walk_to(60019)
        self.click("MerchantClick")
        self.wait(lambda: self.call("MiniwowIncomeRecruitProbe", "IsButtonReady", "MaterialClick").lower()
            == "true", "actual merchant entry", 25)
        before = self.growth("before-actual-shop6011")
        assert self.call("MiniwowShopProbe", "ClickOffer", 6011).lower() == "true"
        for _ in range(amount - 1):
            self.click("PlusClick")
        pending = json.loads(self.call("MiniwowShopProbe", "Snapshot"))
        self.save(self.stamp("actual6011-quantity-and-price"), pending)
        assert pending["selected"] == 6011 and pending["quantity"] == amount
        pointer = self.growth_pointer("UIShopPurchase", "ConfirmClick")
        before, after = pointer["before"], pointer["after"]
        assert after["items"].get("76001", 0) == before["items"].get("76001", 0) + amount
        assert after["items"]["70001"] == before["items"]["70001"] - amount * 10
        self.close_pages()

    def ensure_shelf_instance(self, recipe_id):
        current = self.state()["save"]
        matches = [row for row in current["blacksmith"]["shelf"] if row["recipeId"] == recipe_id]
        if matches:
            self.save(self.stamp("reuse-real-shelf-instance"), matches)
            return matches[0]["id"]
        self.pointer("Click", "UIBlacksmith", "RecipesClick")
        for _ in range(8):
            rows = self.equipment_state()["entries"]
            if any(row.get("identity") == recipe_id and any(button.get("hitOwnsCenter")
                for button in row.get("buttons", [])) for row in rows):
                break
            assert self.call("EquipmentReviewObserver", "ScrollCatalog").lower() == "true"
            self.wait(lambda: json.loads(self.call("EquipmentReviewObserver", "BuyerDragResult")),
                "actual recipe scroll gesture completed", 15)
        self.pointer("ClickRecipe", recipe_id)
        before = self.state(self.stamp("actual-green-forge-before"))
        pointer = self.growth_pointer("UIBlacksmithConfirm", "ConfirmClick")
        after = self.state(self.stamp("actual-green-forge-after"))
        purchase_module.module.verify(pointer["before"], pointer["after"], "forge", recipe_id,
            self.arguments.hero, 1)
        identities = {row["id"] for row in after["save"]["blacksmith"]["shelf"]} - {
            row["id"] for row in before["save"]["blacksmith"]["shelf"]}
        assert len(identities) == 1
        return next(iter(identities))

    def trade_growth(self, hero, recipe_id):
        recipe = purchase_module.module.configuration("BlacksmithRecipe")[str(recipe_id)]
        saved = self.state(self.stamp("actual-green-trade-input"))["save"]
        wallet = saved["heroGold"] if hero == saved["heroId"] else saved["heroGoldById"][str(hero)]
        assert wallet >= recipe["Price"] and self.task(60862)["status"] == "Active"
        self.begin_recording(self.stamp("green-original-counter-route"))
        self.walk_to(60002)
        self.click("ForgeClick")
        self.wait_page("UIBlacksmith")
        identity = self.ensure_shelf_instance(recipe_id)
        self.pointer("Click", "UIBlacksmith", "HeroClick")
        for _ in range(8):
            row = next(row for row in self.equipment_state()["rows"] if row["heroId"] == hero)
            if any(button["hitOwnsCenter"] for button in row["buttons"]):
                break
            assert self.call("EquipmentReviewObserver", "ScrollBuyers").lower() == "true"
            self.wait(lambda: json.loads(self.call("EquipmentReviewObserver", "BuyerDragResult")),
                "actual green buyer scroll", 15)
        self.pointer("ClickHero", hero)
        self.pointer("ClickEquipment", identity)
        trace = self.output / ("green-hero" + str(hero) + "-real-frames.jsonl")
        self.purchase("Start", str(trace.resolve()))
        try:
            pointers = json.loads(self.purchase("ConfirmAndClose"))
            self.save(self.stamp("actual-green-confirm-close"), pointers)
            assert pointers["confirm"]["accepted"] and pointers["close"]["accepted"]
            reservation = next(row for row in pointers["confirm"]["after"]["purchases"] if row["heroId"] == hero)
            assert reservation["equipmentId"] == identity and not reservation["committed"]

            def finished():
                value = self.purchase_state()
                equipment = value["economy"]["blacksmith"]["equipped"].get(str(hero))
                if not equipment or equipment["id"] != identity:
                    return None
                if any(row["purchaseId"] == reservation["purchaseId"] for row in value["purchases"]):
                    return None
                return value if value["purchaseViews"] and all(str(hero) not in row["fields"]["visuals"]
                    and str(hero) not in row["fields"]["results"] for row in value["purchaseViews"]) else None

            self.save(self.stamp("actual-green-fully-settled-and-feedback-cleaned"), self.wait(finished,
                "actual green buyer arrival, half-second commit and natural feedback cleanup", 120))
        finally:
            self.purchase("Stop")
            self.end_recording()
        verdict = purchase_module.audit(trace, hero, identity, recipe_id, recipe["Price"], "success", cleanup=True)
        self.save(self.stamp("green-counter-independent-frame-audit"), verdict)
        assert self.task(60862)["status"] == "Completed"
        return verdict

    def chain(self):
        self.install_exact_input()
        initial = self.growth("exact-legitimate-six-chapter-input")
        assert {101001, 101002, 101003, 101004}.issubset(initial["passedStages"])
        assert 60756 in initial["receipts"]
        assert not initial["items"].get("76005", 0)
        assert initial["buildings"]["60002"] == 1
        if self.arguments.resume_after_exploration:
            assert initial["items"].get("83003", 0) == 0
            assert initial["explore"]["areaLevels"]["1"] == 2
            assert 60757 in initial["receipts"]
            self.save("retained-natural-exploration-checkpoint", {
                "input": str(self.arguments.input), "sha256": self.arguments.input_sha,
                "origin": self.arguments.input_origin,
                "explorationEconomyRepeated": False,
                "sourceCandidateBusinessEvidenceRetained": True})
        else:
            assert initial["items"].get("83003", 0) == 1
            self.upgrade_exploration()
            self.claim(60757)
        self.upgrade_blacksmith()
        self.claim(60860)
        self.begin_recording(self.stamp("legitimate-copper-and-first-green-forge"))
        self.buy_missing_copper()
        self.walk_to(60002)
        self.click("ForgeClick")
        self.wait_page("UIBlacksmith")
        identity = self.ensure_shelf_instance(self.arguments.recipe)
        self.close_pages()
        self.end_recording()
        self.claim(60861)
        verdict = self.trade_growth(self.arguments.hero, self.arguments.recipe)
        self.claim(60862)
        if self.arguments.hero == 139:
            boundaries = json.loads(self.call("GrowthBoundaryObserver", "ExploreRules"))
            self.save("declared-detached-exploration-and-horn-boundaries", boundaries)
            assert boundaries["originalProductionAggregateAndPreferencesUnchanged"]
            assert all(row["passed"] for row in boundaries["checks"])
        before = self.growth("actual-new-capabilities-before-full-restart")
        self.full_restart()
        self.load_observer()
        after = self.growth("actual-new-capabilities-after-full-restart")
        for field in ["buildings", "blacksmith", "receipts"]:
            assert before[field] == after[field], field
        for item in ["83003", "70008"]:
            assert before["items"].get(item, 0) == after["items"].get(item, 0), item
        assert after["explore"]["areaLevels"]["1"] == 2
        assert not self.purchase_state()["purchases"]
        self.console("growth-natural-chain-original-play-console")
        self.checkpoint("growth-legitimate-first-weapon-complete")
        self.save("growth-first-weapon-scoped-result", {"hero": self.arguments.hero,
            "recipe": self.arguments.recipe, "equipmentId": identity, "trade": verdict,
            "normalFirstWeaponPerIndependentRun": True, "sameInputTwoWeaponsClaimed": False,
            "syntheticGameplayFields": [], "productAcceptancePassed": False,
            "remaining": "hospital second parameter, green dungeon, scoped boundaries, UI/media and code review"})


def main(review_class=GrowthReview, scope="first-weapon"):
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "purchase-observer", "growth-observer", "inspector-observer", "input"]:
        parser.add_argument("--" + name, type=Path)
    for name in ["manifest-sha", "input-sha", "input-origin"]:
        parser.add_argument("--" + name)
    parser.add_argument("--hero", type=int, choices=[125, 139], default=139)
    parser.add_argument("--recipe", type=int, choices=[110101, 110104], default=110104)
    parser.add_argument("--execute", action="store_true")
    parser.add_argument("--resume-after-exploration", action="store_true")
    parser.add_argument("--resume-after-battle", action="store_true")
    parser.add_argument("--resume-ui-after-level-horn", action="store_true")
    parser.add_argument("--unity-lease")
    args = parser.parse_args()
    if not args.execute:
        print(json.dumps({"offlineOnly": True, "unityOperated": False,
            "pendingFrozenContract": ["map owner actual hierarchy", "growth observer compiled against final candidate"],
            "reuses": "PurchaseReview native pointers, real walk, actual frame recording and protected restoration",
            "casesPassed": 0, "productAcceptancePassed": False}))
        return
    assert args.unity_lease == "R-exclusive-frozen", "M must transfer the frozen Unity lease before execution."
    assert (args.hero, args.recipe) in [(125, 110101), (139, 110104)]
    assert hashlib.sha256(args.manifest.read_bytes()).hexdigest() == args.manifest_sha
    assert hashlib.sha256(args.input.read_bytes()).hexdigest() == args.input_sha
    environment = dict(os.environ)
    environment["UNITYCLI_REQUEST_TIMEOUT_SECONDS"] = "180"
    process = subprocess.run([str(ROOT / "client/Library/UnityCLI/UnityCLI.exe"), "--project", str(ROOT / "client"),
        "--format", "json", "run", "status"], capture_output=True, text=True, encoding="utf-8", timeout=240,
        env=environment)
    status = json.loads(process.stdout)
    assert status["ok"] and not status["data"]["isPlaying"] and not status["data"]["isPlayingOrWillChangePlaymode"]
    target = json.loads((args.protection.parent / "full-native-namespace-stopped.json").read_text(encoding="utf-8"))
    assert purchase_module.module.namespace() == target, "Capture newer user protection; do not restore historical input over it."
    args.fresh = False
    args.resume_run = None
    args.mode = "growth-" + scope + "-hero" + str(args.hero)
    args.stage = 201002
    args.speed = 2
    args.expected_win = "observe"
    args.input_kind = "unmodified-natural-checkpoint-with-recorded-origin"
    args.height = 1920
    args.safe_area = False
    args.record_video = False
    args.skip_restart = True
    review = review_class(args)
    review.staging_started = False
    print(review.output, flush=True)
    archive = review.output / "growth-runner-source-at-start"
    archive.mkdir()
    for source in Path(__file__).parent.iterdir():
        if source.suffix in [".py", ".cs"]:
            (archive / source.name).write_bytes(source.read_bytes())
    try:
        review.save("pre-session-status-read", status)
        review.save("candidate-before", purchase_module.module.check_manifest(args.manifest))
        review.save("fresh-native-before-test", purchase_module.module.namespace())
        review.start()
        review.load_observer()
        review.chain()
    except BaseException:
        review.save("failure", {"traceback": traceback.format_exc()})
        try:
            review.save("original-play-console-before-teardown", review.cli("console", "--type", "error", "--count", "100"))
            review.checkpoint("failure-real-operations-preserved")
        except BaseException:
            review.save("failure-observation-error", {"traceback": traceback.format_exc()})
        raise
    finally:
        if review.staging_started:
            try:
                review.load_observer()
                review.purchase("ResumeEditor")
                review.purchase("Stop")
            except BaseException:
                review.save("sampler-cleanup-tool-error", {"traceback": traceback.format_exc()})
            finally:
                review.end_recording()
                review.restore_latest()
        review.save("candidate-after", purchase_module.module.check_manifest(args.manifest))
        review.save("full-native-after", purchase_module.module.namespace())
        review.save("final-editor-status", review.cli("run", "status"))


if __name__ == "__main__":
    main()
