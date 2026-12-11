"""One protected same-candidate route. Default is offline; execute only under R's Unity lease.

Fresh starts once per candidate. Continuations require exact provenance and input hash.
No random seed, outcome, ownership, inventory or task state is manufactured by this runner.
"""
import argparse
import datetime
import hashlib
import importlib.util
import json
import os
from pathlib import Path
import subprocess
import sys
import time
import traceback

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT / "tools/next-capability-batch/acceptance"))
from run_early import EarlyReview, namespace, audit_fixed_report, run_party_review
from s2_runner import check_manifest, open_recruit, reveal_and_acknowledge, assert_draw
from run_party_cases import CaseSession
from check_s2_transactions import verify
from audit_random import audit, tax_collection


class NaturalDependencyBlocked(RuntimeError):
    """Actual finite legal input cannot meet the next natural requirement."""


def configuration(name):
    return json.loads((ROOT / "client/Assets/Data/Jsons/Excels" / (name + "Config.bytes"))
        .read_text(encoding="utf-8-sig"))["data"]


class DungeonReview(EarlyReview):
    def cli(self, *args):
        environment = dict(os.environ)
        environment["UNITYCLI_REQUEST_TIMEOUT_SECONDS"] = "180"
        for attempt in range(2):
            process = subprocess.run([str(ROOT / "client/Library/UnityCLI/UnityCLI.exe"), "--project",
                str(ROOT / "client"), "--format", "json", *args], capture_output=True,
                text=True, encoding="utf-8", timeout=240, env=environment)
            with (self.output / "unity.jsonl").open("a", encoding="utf-8") as stream:
                stream.write(json.dumps({"utc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
                    "args": args, "stdout": process.stdout, "stderr": process.stderr,
                    "requestTimeoutSeconds": 180}, ensure_ascii=False) + "\n")
            value = json.loads(process.stdout) if process.stdout.strip() else None
            if value and value.get("error", {}).get("code") == "unauthorized" and not attempt:
                time.sleep(.2)
                continue
            if not value or not value.get("ok"):
                raise RuntimeError(value or process.stderr)
            return value["data"]

    def __init__(self, args):
        super().__init__(args)
        self.args = args
        self.arguments = args
        self.serial = 0
        self.fresh_route = False
        self.save("execution-contract", {"candidate": str(args.manifest), "manifestSha256": args.manifest_sha,
            "currentProtection": str(args.protection), "fresh": args.fresh,
            "mutatedGameplayFields": [],
            "implementationIndependent": getattr(args, "implementation_independent", True),
            "independentAcceptance": getattr(args, "implementation_independent", True)})
        for source in HERE.glob("*.py"):
            (self.output / ("runner-" + source.name)).write_bytes(source.read_bytes())

    def stamp(self, label):
        self.serial += 1
        return str(self.serial).zfill(3) + "-" + label

    def wait_read(self, predicate, description, timeout=60):
        if description in ["Play Mode entered", "normal Login readiness"]:
            timeout = max(timeout, 180)
        return super().wait_read(predicate, description, timeout)

    def dungeon(self, label=None):
        value = json.loads(self.call("DungeonTaxReviewObserver", "Snapshot"))
        with (self.output / "dungeon-observations.jsonl").open("a", encoding="utf-8") as stream:
            stream.write(json.dumps(value, ensure_ascii=False) + "\n")
        if label:
            self.save(self.stamp(label), value)
        return value

    def state(self, label=None):
        value = super().state()
        if value["runtime"] is None and value["input"] and (value["rooms"] or any(
            scene["name"].startswith("GroupBattle_") for scene in value["scenes"])):
            self.save(self.stamp("native-return-before-asynchronous-unload-finishes"), value)
            self.save(self.stamp("actual-retiring-fight-owner"),
                json.loads(self.call("DungeonTaxReviewObserver", "FightLifecycle")))
            value = self.wait(lambda: current if (current := super(DungeonReview, self).state())["runtime"] is None
                and not current["rooms"] and not any(scene["name"].startswith("GroupBattle_")
                    for scene in current["scenes"]) else None, "native battle scene and rooms naturally finish unloading", 30)
            self.save(self.stamp("native-asynchronous-unload-finished"), value)
            lifecycle = json.loads(self.call("DungeonTaxReviewObserver", "FightLifecycle"))
            self.save(self.stamp("actual-fight-owner-after-natural-unload"), lifecycle)
            assert not lifecycle["registered"] and not lifecycle["instances"]
        if label:
            self.save(label, value)
        return value

    def restore_latest(self):
        if self.backup is not None:
            stable = self.wait_read(lambda: value if (value := self.cli("run", "status"))["isPlaying"]
                == value["isPlayingOrWillChangePlaymode"] else None,
                "stable Editor before mandatory restoration of an interrupted staged run", 180)
            if stable["isPlaying"]:
                self.wait_read(lambda: self.cli("screenshot", "--dst", str((self.output /
                    "mandatory-restoration-native-window.png").resolve())), "native window before staged restoration", 180)
                self.wait_read(lambda: self.call("System.Reflection.Assembly", "LoadFrom", str(self.arguments.observer.resolve())),
                    "external bridge before staged restoration", 180)
                self.call("DungeonTaxReviewObserver", "Environment")
                return super().restore_latest()
            self.backup = None
        self.end_recording()
        target_path = self.arguments.protection.parent / "full-native-namespace-stopped.json"
        target = json.loads(target_path.read_text(encoding="utf-8"))
        status = self.wait_read(lambda: self.cli("run", "status"), "actual state after an unstaged startup failure", 180)
        self.save("unstaged-start-cleanup-before", {"status": status, "native": namespace(),
            "gameplayInputWasNeverInstalled": True, "restorationSource": str(target_path)})
        if status["isPlaying"]:
            self.wait_read(lambda: self.call("System.Reflection.Assembly", "LoadFrom", str(self.arguments.observer.resolve())),
                "external environment bridge during startup cleanup", 180)
            self.call("DungeonTaxReviewObserver", "Environment")
            if self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() != "true":
                self.return_login("unstaged startup failure cleanup")
            self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true",
                "normal Login before source-cache restoration", 90)
            self.save("unstaged-start-actual-typed-before-restore",
                json.loads(self.call("MiniwowChapterProbe", "CapturePreferences")))
        backup_path = ROOT / "client/Library/MW024-player-backup.json"
        if backup_path.exists():
            self.call("MiniwowFirstBattleProbe", "Restore")
        import base64
        gameplay = {}
        gameplay_keys = {"home.homeentity.village", "home.homeentity.opening", "task.taskcollectionentity.chapterid"}
        for name, row in target.items():
            key = name.rsplit("_h", 1)[0]
            if key in gameplay_keys:
                gameplay[key] = base64.b64decode(row["value"]).rstrip(b"\0").decode("utf-8") if row["type"] == 3 else row["value"]
        typed_path = self.output / "unstaged-original-gameplay-from-this-native-source.json"
        typed_path.write_text(json.dumps(gameplay, ensure_ascii=False, indent=2), encoding="utf-8")
        self.call("MiniwowPrebattleProbe", "RestoreUser", str(typed_path.resolve()))
        for name, row in target.items():
            key = name.rsplit("_h", 1)[0]
            if key in gameplay_keys:
                continue
            if row["type"] == 3:
                value = base64.b64decode(row["value"]).rstrip(b"\0").decode("utf-8")
                self.call("UnityEngine.PlayerPrefs", "SetString", key, value)
            elif row["type"] == 4:
                self.call("UnityEngine.PlayerPrefs", "SetInt", key, row["value"])
            else:
                raise RuntimeError("Preserve unsupported native preference type: " + str(row["type"]))
        self.call("UnityEngine.PlayerPrefs", "Save")
        if status["isPlaying"] or status["isPlayingOrWillChangePlaymode"]:
            self.cli("run", "stop")
        stopped = self.wait_read(lambda: value if not (value := self.cli("run", "status"))["isPlaying"]
            and not value["isPlayingOrWillChangePlaymode"] else None, "unstaged startup fully stopped", 60)
        actual = namespace()
        self.save("full-native-namespace-restored", actual)
        self.save("restoration-summary", {"exactNamespaceRestored": actual == target,
            "nativeValues": len(actual), "soleRestorationSource": str(self.arguments.protection),
            "activeBackup": backup_path.exists(), "stopped": stopped,
            "preTypedBackupStartupFailure": True})
        assert actual == target and not backup_path.exists()

    def parsed(self, member, *values):
        if member == "TaskRewardPresentation":
            return json.loads(self.call("DungeonTaxReviewObserver", member, *values))
        return super().parsed(member, *values)

    def call(self, owner, member, *values):
        if owner == "MiniwowPrebattleProbe" and member == "PrepareReplay" and getattr(self.arguments, "fresh_continuation", False):
            marker = ROOT / "client/Library/GameCLI/DungeonTaxBatch" / ("fresh-start-" + self.arguments.manifest_sha + ".json")
            source_run = Path(json.loads(marker.read_text(encoding="utf-8"))["run"])
            assert self.arguments.input.resolve().parent == source_run.resolve()
            origin = json.loads((source_run / "phase-Movie.json").read_text(encoding="utf-8"))
            assert origin["phase"] == "Movie" and origin["save"]["heroId"] == 0
            assert not origin["save"]["receipts"] and not origin["save"]["buildings"]
            preferences = json.loads(self.arguments.input.read_text(encoding="utf-8"))
            saved = json.loads(preferences["home.homeentity.village"])
            assert saved["heroId"] == 0 and not saved["receipts"] and not saved["buildings"]
            assert not saved["recruit"]["randomInitialized"] and not saved["recruit"]["regularCount"]
            absent = [key for key in ["home.homeentity.village", "home.homeentity.opening", "task.taskcollectionentity.chapterid"]
                if key not in preferences]
            for key in absent:
                super().call("UnityEngine.PlayerPrefs", "DeleteKey", key)
            super().call("MiniwowPrebattleProbe", "RestoreUser", str(self.arguments.input.resolve()))
            assert json.loads(super().call("MiniwowChapterProbe", "CapturePreferences")) == preferences
            self.save("same-fresh-archive-continuation", {"sourceRun": str(source_run),
                "source": str(self.arguments.input.resolve()), "sha256": self.arguments.input_sha,
                "candidate": self.arguments.manifest_sha, "originalFreshMarker": str(marker),
                "resetOrRandomizationInvoked": False, "exactSourceAbsentKeysRestored": absent,
                "syntheticGameplayFields": []})
            return ""
        if owner == "MiniwowChapterProbe" and member == "ObserveMovies" and not hasattr(self, "video_startup_guard"):
            specification = importlib.util.spec_from_file_location("dungeon_editor_video_startup", ROOT / "tools/editor-background/video_startup.py")
            module = importlib.util.module_from_spec(specification)
            specification.loader.exec_module(module)
            self.video_startup_guard = module.VideoStartupGuard(names=("UIRecruit", "UIHomeOpening"))
        if owner == "TaskRewardFlowReviewObserver" and member == "Snapshot":
            return super().call("DungeonTaxReviewObserver", "RewardFlowSnapshot")
        if owner == "MiniwowHomeProbe" and member == "SetResolution":
            self.wait_read(lambda: self.cli("screenshot", "--dst", str((self.output /
                ("domain-window-restored-" + str(time.monotonic_ns()) + ".png")).resolve())),
                "read-only native Editor window restoration after domain update", 180)
            def environment_ready():
                super(DungeonReview, self).call("System.Reflection.Assembly", "LoadFrom", str(self.arguments.observer.resolve()))
                return json.loads(super(DungeonReview, self).call("DungeonTaxReviewObserver", "Environment"))
            result = self.wait_read(environment_ready,
                "idempotent external assembly and background-frame environment after actual domain update", 180)
            self.save("pre-login-environment-" + str(time.monotonic_ns()), result)
            self.wait_read(lambda: super(DungeonReview, self).call("MiniwowPrebattleProbe", "IsLoginReady").lower()
                == "true", "Login bridge before existing viewport observation", 90)
            result = json.loads(super().call("DungeonTaxReviewObserver", "Environment"))
            if [result["width"], result["height"]] != list(values):
                self.save("actual-wrong-viewport-before-one-native-size-change-" + str(time.monotonic_ns()), result)
                self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
                    "--args-json", json.dumps(values))
                result = self.wait(lambda: current if [
                    (current := json.loads(super(DungeonReview, self).call("DungeonTaxReviewObserver", "Environment")))["width"],
                    current["height"]] == list(values) else None, "one actual viewport correction becomes ready", 30)
            self.save("viewport-" + str(time.monotonic_ns()), result)
            assert [result["width"], result["height"]] == list(values)
            return ""
        result = super().call(owner, member, *values)
        if owner == "MiniwowChapterProbe" and member == "ObserveMovies":
            state = json.loads(result)
            stalled = next((movie for movie in state.get("movies", []) if movie.get("name") == "UIHomeOpening"
                and movie.get("isPrepared") and not movie.get("isPlaying") and movie.get("isPaused")
                and movie.get("time", 0) <= 1 and movie.get("frame", -1) <= 0), None)
            recovered = getattr(self, "opening_movie_recoveries", set())
            if stalled and stalled["gameObjectId"] not in recovered:
                recovered.add(stalled["gameObjectId"])
                self.opening_movie_recoveries = recovered
                self.save(self.stamp("native-opening-decoder-resume-without-task-event"), json.loads(
                    super().call("DungeonTaxReviewObserver", "ResumePreparedOpeningMovie")))
                return super().call(owner, member, *values)
        return result

    def press(self, name):
        if self.call("MiniwowIncomeRecruitProbe", "IsButtonReady", name).lower() != "true":
            return False
        result = self.call("MiniwowChapterProbe", "ClickButton", name).lower() == "true"
        if result:
            time.sleep(.2)
        return result

    def native_click(self, owner, name=None):
        def ready():
            pages = [page for page in self.dungeon()["pages"] if page["type"] == owner]
            buttons = [button for page in pages for button in page["buttons"]
                if button["active"] and button["interactable"] and button["hitOwnsCenter"]
                and (name is None or button["name"] == name)]
            if name is None and len(buttons) != 1:
                raise RuntimeError("Choose the actual named control from snapshot: " + owner)
            return buttons[0] if buttons else None
        try:
            button = self.wait(ready, "real component-owned control " + owner + "/" + str(name),
                getattr(self.arguments, "tax_timeout", 30) if owner.startswith("UIHomeTax") else 30)
        except RuntimeError:
            self.dungeon(self.stamp("unready-" + owner + "-player-route-and-tax-selections"))
            self.save(self.stamp("unready-" + owner + "-actual-task-guide"),
                json.loads(self.call("MiniwowTaskGuideProbe", "InspectLive")))
            try:
                self.save(self.stamp("unready-" + owner + "-actual-native-tax-route"), self.parsed("Navigation", 60020))
            except RuntimeError as error:
                self.save(self.stamp("unready-" + owner + "-native-tax-route-diagnostic"), {"error": str(error)})
            raise
        pointer = json.loads(self.call("DungeonTaxReviewObserver", "Click", owner, button["name"]))
        self.save(self.stamp("pointer-" + owner), pointer)
        assert pointer["accepted"]
        return pointer

    def claim(self, task_id, amounts=None):
        owns_recording = not getattr(self, "recording", None)
        if owns_recording:
            self.begin_recording(self.stamp("actual-task" + str(task_id) + "-hand-claim"))
        if amounts is None:
            amounts = {str(item["Id"]): item["Num"] for item in configuration("Task")[str(task_id)]["Rewards"]}
        activations = {str(row["AutoUseItemID"]): row["ID"] for row in configuration("RecruitResult").values()
            if row.get("AutoUseItemID", 0)}
        items = {key: value for key, value in amounts.items() if key not in activations}
        before = self.state(self.stamp(str(task_id) + "-before-hand-claim"))
        assert self.task(task_id, before)["status"] == "Completed"
        self.checkpoint(self.stamp(str(task_id) + "-before-real-receipt"))
        if task_id in [60330, 60753]:
            self.reenter_natural(self.stamp(str(task_id) + "-unclaimed-exit-and-reenter"))
            assert self.task(task_id)["status"] == "Completed"
        baseline = json.loads(self.call("TaskRewardFlowReviewObserver", "Snapshot"))
        self.close_pages()
        self.wait(lambda: self.plain()["tracked"] == task_id, "actual tracked hand claim " + str(task_id), 20)
        self.click("TaskClick")
        after = self.wait(lambda: value if self.task(task_id, value := self.state())["status"] == "Claimed"
            else None, "actual task receipt " + str(task_id), 20)
        for item in set(before["save"]["items"]) | set(after["save"]["items"]):
            assert after["save"]["items"].get(item, 0) == before["save"]["items"].get(item, 0) + items.get(item, 0), item
        assert set(after["save"]["receipts"]) - set(before["save"]["receipts"]) == {task_id}
        self.save(self.stamp(str(task_id) + "-actual-hand-claim"), after)
        if any(key in activations for key in amounts):
            self.wait(lambda: self.press("CloseClick"), "actual activated-hero presentation acknowledgement", 45)
        permanent = baseline.get("rootPermanentChildren", baseline["rootChildren"] - baseline["tracked"])
        self.reward_idle(self.stamp(str(task_id)), {int(item) for item in items}, permanent)
        self.checkpoint(self.stamp(str(task_id) + "-claimed"))
        if task_id in [60431, 60753]:
            self.reenter_natural(self.stamp(str(task_id) + "-claimed-exit-and-reenter"), full=task_id == 60753)
            assert self.task(task_id)["status"] == "Claimed"
        if owns_recording:
            self.end_recording()
        return after

    def reenter_natural(self, label, full=False):
        before = self.state(self.stamp(label + "-before"))
        had_recording = bool(getattr(self, "recording", None))
        if full and had_recording:
            self.end_recording()
        self.return_login(label)
        self.save(self.stamp(label + "-exact-persisted-typed"),
            json.loads(self.call("MiniwowChapterProbe", "CapturePreferences")))
        if full:
            self.full_restart()
        else:
            self.call("MiniwowSessionProbe", "ClickStart")
            self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true",
                "same actual archive reopens after " + label, 45)
        self.load_observer()
        if full and had_recording:
            self.begin_recording(self.stamp(label + "-after-complete-restart"))
        after = self.state(self.stamp(label + "-after"))
        for key in ["items", "heroGold", "heroGoldById", "blacksmith", "recruit", "receipts", "passedStages",
            "fightReceipts", "lastFight", "settlementLevel", "deployment"]:
            assert before["save"].get(key) == after["save"].get(key), key
        self.save(self.stamp(label + "-task-identity-comparison"), {
            "beforeOrder": [row["id"] for row in before["tasks"]],
            "afterOrder": [row["id"] for row in after["tasks"]],
            "taskFieldsEqualByIdentity": {row["id"]: row for row in before["tasks"]}
                == {row["id"]: row for row in after["tasks"]}})
        assert {row["id"]: row for row in before["tasks"]} == {row["id"]: row for row in after["tasks"]}
        self.console(self.stamp(label + "-same-play-console"))

    def close_pages(self):
        for _ in range(5):
            if any(page["type"] == "BattleRandomEntranceView" for page in self.dungeon()["pages"]):
                self.native_click("BattleRandomEntranceView", "RandomEntranceClose")
                continue
            if not self.press("CloseClick"):
                break
            time.sleep(.3)

    def conversation(self, task_id):
        self.click("TaskClick")
        until = time.monotonic() + 120
        controls = ["ContinueClick", "BrotherClick"] if task_id == 60217 else ["ContinueClick"]
        while time.monotonic() < until:
            current = self.state()
            if self.task(task_id, current)["status"] in ["Completed", "Claimed"]:
                return current
            for name in controls:
                if self.press(name):
                    break
            time.sleep(.25)
        raise RuntimeError("Actual original dialogue did not finish: " + str(task_id))

    def deploy_owned(self):
        owns_recording = not getattr(self, "recording", None)
        if owns_recording:
            self.begin_recording(self.stamp("actual-deployment"))
        self.close_pages()
        self.open_deployment()
        before = self.deployment(self.stamp("actual-owned-before-deployment"))
        self.click("FastClick")
        after = self.deployment(self.stamp("actual-fast-deployment"))
        self.click("CloseClick")
        self.save(self.stamp("deployment-counts"), {"before": before["savedDeployment"],
            "after": after["savedDeployment"], "owned": after["owned"], "capacity": after["capacity"]})
        if owns_recording:
            self.end_recording()
        return after

    def fixed(self, stage):
        self.close_pages()
        self.arguments.stage = stage
        self.arguments.mode = "fixed-battle"
        self.arguments.speed = 2
        self.arguments.expected_win = "yes"
        self.arguments.skip_restart = True
        self.arguments.record_video = False
        self.end_recording()
        parent_output = self.output
        self.output = parent_output / self.stamp("fixed-stage-" + str(stage))
        self.output.mkdir(parents=True, exist_ok=False)
        previous_audit = run_party_review.audit
        try:
            self.begin_recording(self.stamp("actual-fixed-" + str(stage)))
            if stage in [101003, 101004]:
                run_party_review.audit = audit_fixed_report
            self.battle()
            self.console(self.stamp("fixed-original-play-console"))
        finally:
            run_party_review.audit = previous_audit
            self.end_recording()
            self.output = parent_output

    def second_chapter(self):
        self.begin_recording(self.stamp("chapter2-natural"))
        self.wait(lambda: self.plain()["chapter"] == 2, "same-candidate chapter2", 20)
        if self.task(60212)["status"] != "Claimed":
            if self.task(60212)["status"] != "Completed":
                self.click("TaskClick")
            self.wait(lambda: self.task(60212)["status"] == "Completed", "actual hospital income", 60)
            self.claim(60212)
        if self.task(60217)["status"] != "Claimed":
            if self.task(60217)["status"] == "Active":
                self.conversation(60217)
            self.claim(60217)
        if self.task(60218)["status"] != "Claimed":
            self.advance_to_control(60218, "FractureClick")
            self.click("FractureClick")
            self.wait(lambda: self.task(60218)["status"] == "Claimed", "original whistle naturally completes", 90)
        if self.task(60219)["status"] != "Claimed":
            if self.task(60219)["status"] == "Active":
                self.advance_to_control(60219, "DrawClick")
                before = self.state(self.stamp("first-call-before"))
                self.click("DrawClick")
                after = self.state(self.stamp("first-call-paid"))
                self.save(self.stamp("first-call-ledger"), assert_draw(before, after))
                reveal_and_acknowledge(self, "fresh-first-call")
            self.close_pages()
            self.claim(60219)
        self.click("MapClick")
        self.click("StageClick")
        self.select_stage(101002)
        self.click("GatherClick")
        self.wait(lambda: (value := self.parsed("Gathering")) and value["ready"], "real101002 assembly", 75)
        self.cancel_gather(self.stamp("chapter2-real-assembly-only"))
        self.claim(60220)
        assert self.plain()["chapter"] == 3
        self.end_recording()

    def advance_to_control(self, task_id, control):
        self.click("TaskClick")
        deadline = time.monotonic() + 100
        while time.monotonic() < deadline:
            if self.call("MiniwowIncomeRecruitProbe", "IsButtonReady", control).lower() == "true":
                return
            for name in ["ContinueClick", "BrotherClick", "HornClick", "RecruitClick", "RecruitCloseClick"]:
                if self.press(name):
                    break
            time.sleep(.25)
        raise RuntimeError("Actual original conversation did not reach " + str(task_id) + "/" + control)

    def upgrade(self, level):
        before = self.state(self.stamp("level" + str(level) + "-before-real-pay"))
        definition = configuration("HomeSettlement")[str(level)]
        assert before["save"]["settlementLevel"] == level - 1
        if definition["RequiredBossID"]:
            assert definition["RequiredBossID"] in before["save"]["passedStages"]
        self.click("LeaderPlate")
        self.click("UpgradeClick")
        self.wait(lambda: self.state()["save"]["settlementLevel"] == level, "real village upgrade", 25)
        after = self.state(self.stamp("level" + str(level) + "-actual-paid"))
        assert after["save"]["items"][str(definition["CostItemID"])] == before["save"]["items"][str(definition["CostItemID"])] - definition["Cost"]
        self.wait_result_entry(self.stamp("level" + str(level)))
        self.click("ResultCloseClick")
        self.close_pages()

    def draw(self, count=None):
        self.walk_to(60004)
        open_recruit(self, ["HornClick"])
        taken = 0
        while count is None or taken < count:
            before = self.state()
            owned = {before["save"]["heroId"]} | set(before["save"]["recruit"]["heroes"])
            if count is None and len(owned) >= 6:
                break
            if before["save"]["items"].get("81001", 0) <= 0:
                self.save(self.stamp("actual-finite-whistle-dependency"), before)
                raise NaturalDependencyBlocked("Actual whistles exhausted before sixth hero; no seed/reset/pity or unverified shop supply.")
            self.click("DrawClick")
            after = self.state(self.stamp("actual-regular-draw"))
            self.save(self.stamp("draw-independent-ledger"), assert_draw(before, after))
            reveal_and_acknowledge(self, self.stamp("regular"))
            taken += 1
        self.click("CloseClick")

    def third_chapter(self):
        self.begin_recording(self.stamp("chapter3-natural"))
        if self.task(60321)["status"] == "Active":
            self.conversation(60321)
        if self.task(60321)["status"] == "Completed":
            self.claim(60321)
        if self.state()["save"]["settlementLevel"] < 2:
            self.upgrade(2)
        if self.task(60325)["status"] == "Completed":
            self.claim(60325)
        if self.task(60327)["status"] == "Active":
            self.draw(3 - self.state()["save"]["recruit"]["regularCount"])
        if self.task(60327)["status"] == "Completed":
            self.claim(60327)
        if self.task(60329)["status"] == "Active":
            self.deploy_owned()
        self.end_recording()
        if 101002 not in self.state()["save"]["passedStages"]:
            self.fixed(101002)
        self.begin_recording(self.stamp("chapter3-last-real-claim"))
        if self.task(60329)["status"] == "Completed":
            self.claim(60329)
        assert self.plain()["chapter"] == 4
        self.end_recording()

    def ensure_discovery(self):
        initial = self.dungeon()
        events = initial["saved"]["explore"]["randomEvents"].values()
        has_available = any(event["status"] in [0, "Available"] for event in events)
        if not has_available and initial["saved"]["energyPercent"] == 0:
            primary = str(initial["saved"]["heroId"])
            dispatch = initial["saved"]["explore"].get("dispatches", {}).get(primary)
            if dispatch and dispatch["phase"] not in [0, "Home"]:
                def finished_or_home():
                    value = self.dungeon()
                    available = any(event["status"] in [0, "Available"] for event in
                        value["saved"]["explore"]["randomEvents"].values())
                    return available or value["saved"]["explore"]["dispatches"][primary]["phase"] in [0, "Home"]
                self.wait(finished_or_home, "actual last zero-energy trip completes or returns Home before a meal", 180)
                initial = self.dungeon()
                has_available = any(event["status"] in [0, "Available"] for event in
                    initial["saved"]["explore"]["randomEvents"].values())
            if not has_available and initial["saved"]["energyPercent"] == 0:
                self.restore_primary_energy()
        def current():
            events = self.dungeon()["saved"]["explore"]["randomEvents"].values()
            return next((event for event in events if event["status"] in [0, "Available"]), None)
        return self.wait(current, "next actual explorer event completes and discovers201001", 180)

    def restore_primary_energy(self):
        owns_recording = not getattr(self, "recording", None)
        if owns_recording:
            self.begin_recording(self.stamp("actual-inn-food-and-primary-energy"))
        self.close_pages()
        self.walk_to(60017)
        self.click("HotelClick")
        current = self.dungeon(self.stamp("inn-real-service-before"))
        service = current["innService"]
        material = str(service["materialId"])
        product = str(service["productId"])
        setting = configuration("HomeInnSetting")["60017"]
        if current["saved"]["items"].get(product, 0) <= 0:
            if current["saved"]["items"].get(material, 0) < setting["MaterialCount"]:
                raise NaturalDependencyBlocked("Actual inn food/material is unavailable; buy only through an already verified legal source.")
            before = self.state(self.stamp("inn-before-real-craft"))
            self.click("CraftClick")
            after = self.wait(lambda: value if (value := self.state())["save"]["items"].get(product, 0)
                > before["save"]["items"].get(product, 0) else None, "actual inn material becomes food", 15)
            assert after["save"]["items"][material] == before["save"]["items"].get(material, 0) - setting["MaterialCount"]
            assert after["save"]["items"][product] == before["save"]["items"].get(product, 0) + setting["OutputCount"]
            assert after["save"]["innCrafts"] == before["save"]["innCrafts"] + 1
            self.wait(lambda: self.call("MiniwowIncomeRecruitProbe", "IsButtonReady", "CraftClick").lower() == "true",
                "original inn production animation naturally releases its material control", setting["CraftSeconds"] + 15)
        before = self.state(self.stamp("inn-before-real-meal"))
        if before["save"]["heroGold"] < service["price"]:
            raise NaturalDependencyBlocked("Primary hero cannot afford its actual inn meal; player gold cannot replace its wallet.")
        self.click("RestClick")
        paid = self.state(self.stamp("inn-actual-paid-meal"))
        assert paid["save"]["heroGold"] == before["save"]["heroGold"] - service["price"]
        assert paid["save"]["innRevenue"] == before["save"]["innRevenue"] + service["price"]
        assert paid["save"]["items"][product] == before["save"]["items"][product] - 1
        assert paid["save"]["innRestEndTicks"] > 0
        self.wait(lambda: (value := self.state())["save"]["innRestEndTicks"] == 0
            and value["save"]["energyPercent"] > 0 and value["save"]["innMeals"] == before["save"]["innMeals"] + 1,
            "actual paid meal deadline restores primary energy", service["seconds"] + 30)
        self.dungeon(self.stamp("inn-real-recovered-before-exploration"))
        self.close_pages()
        if owns_recording:
            self.end_recording()

    def random_battle(self):
        self.close_pages()
        current = self.ensure_discovery()
        self.arguments.mode = "random-natural"
        self.end_recording()
        self.begin_recording(self.stamp("random-map-entry-assembly-and-battle"))
        before = self.state(self.stamp("random-before-entry"))
        if before["save"]["items"].get("83008", 0) <= 0:
            raise NaturalDependencyBlocked("Actual83008 exhausted; no unauthorized horn recovery or purchase.")
        self.click("MapClick")
        self.native_click("BattleRandomMapCellView")
        self.wait(lambda: any(page["type"] == "BattleRandomEntranceView"
            for page in self.dungeon()["pages"]), "actual authored random preview page", 30)
        # Preserve a stable visible preview interval for independent media review before gathering.
        time.sleep(2.25)
        self.capture(self.stamp("random-stable-native-preview"))
        preview = self.dungeon(self.stamp("random-actual-preview"))
        assert preview["saved"]["items"] == before["save"]["items"]
        # The exact native name is supplied by the authored original popup, never by a VM invocation.
        page = next(page for page in preview["pages"] if page["type"] == "BattleRandomEntranceView")
        gather = next(button for button in page["buttons"] if "Gather" in button["name"] or button["name"] == "BattleBtn")
        self.native_click("BattleRandomEntranceView", gather["name"])
        ready = self.wait(lambda: value if (value := self.parsed("Gathering")) and value["ready"]
            and value["depart"]["hitOwnsCenter"] else None, "actual paid random gathering", 80)
        report = ready["report"]
        assert report["eventId"] == current["eventId"] and report["stageId"] == 201001
        paid = self.state(self.stamp("random-paid-and-frozen"))
        assert paid["save"]["items"].get("83008", 0) == before["save"]["items"].get("83008", 0) - 1
        self.save(self.stamp("random-report-independent-preplay-audit"), audit(report))
        self.save(self.stamp("random-frozen-inputs"), self.parsed("FrozenInputs"))
        self.save(self.stamp("random-departure-pointer"), self.parsed("ClickDeparture"))
        self.wait(lambda: (value := self.state())["runtime"] and value["runtime"]["ready"], "actual random room assets", 80)
        self.click("ContinueClick")
        self.wait(lambda: (value := self.state())["runtime"] and value["runtime"]["finished"], "actual random terminal", 600)
        terminal = self.state(self.stamp("random-terminal-original-play"))
        completed = terminal["save"]["lastFight"]
        assert completed["attemptId"] == report["attemptId"]
        self.save(self.stamp("random-independent-conserved-ledger"), audit(completed, paid["save"], terminal["save"]))
        time.sleep(3.5)
        self.capture(self.stamp("random-actual-result"))
        self.click("ContinueClick")
        self.wait(lambda: self.state()["runtime"] is None and self.state()["input"], "actual random return Home", 45)
        self.dungeon(self.stamp("actual-return-before-tax-route-finishes"))
        self.console(self.stamp("random-original-play-console"))
        self.end_recording()
        return completed

    def claim_event(self):
        rewards = [event for event in self.dungeon()["saved"]["explore"]["randomEvents"].values()
            if event["status"] in [2, "Reward"]]
        if not rewards:
            return
        owns_recording = not getattr(self, "recording", None)
        if owns_recording:
            self.begin_recording(self.stamp("actual-event-reward-manual-claim"))
        event = rewards[0]
        before = self.state(self.stamp("event-reward-before-manual-click"))
        baseline = json.loads(self.call("TaskRewardFlowReviewObserver", "Snapshot"))
        self.click("MapClick")
        self.native_click("BattleRandomMapCellView")
        after = self.wait(lambda: value if (value := self.state())["save"]["explore"]["randomEvents"][event["eventId"]]["status"] in [3, "Claimed"]
            else None, "actual independent event hand claim", 20)
        for item, amount in [("70008", 20), ("70001", 500)]:
            assert after["save"]["items"].get(item, 0) == before["save"]["items"].get(item, 0) + amount
        previous_tax = before["save"]["tax"]
        current_tax = after["save"]["tax"]
        assert set(previous_tax["entries"]) == set(current_tax["entries"])
        delivered = 0
        for key, old in previous_tax["entries"].items():
            new = current_tax["entries"][key]
            assert all(old[field] == new[field] for field in old if field != "submitted")
            assert not old["submitted"] or new["submitted"]
            if not old["submitted"] and new["submitted"]:
                delivered += old["tax"]
        assert current_tax["balance"] == previous_tax["balance"] + delivered
        assert current_tax["collections"] == previous_tax["collections"]
        assert current_tax["collectionReceipts"] == previous_tax["collectionReceipts"]
        self.close_pages()
        self.reward_idle(self.stamp("event-hand-claim"), {70001, 70008}, baseline["rootPermanentChildren"])
        self.checkpoint(self.stamp("event-actual-hand-claim"))
        if owns_recording:
            self.end_recording()

    def trade_weapon(self, hero):
        source = configuration("BlacksmithHero")[str(hero)]
        recipe = next(row for row in configuration("BlacksmithRecipe").values() if row["Trade"] == source["Trade"] and row["Level"] == 1)
        before = self.state()["save"]
        wallet = before["heroGold"] if hero == before["heroId"] else before["heroGoldById"].get(str(hero), 0)
        if wallet < recipe["Price"]:
            raise NaturalDependencyBlocked("Hero" + str(hero) + " actual wallet" + str(wallet) + " is below real weapon" + str(recipe["Price"]))
        self.walk_to(60002)
        self.click("ForgeClick")
        self.click("RecipesClick")
        assert self.call("MiniwowBlacksmithProbe", "ClickEntry", recipe["ID"], False).lower() == "true"
        before_craft = self.equipment_state(self.stamp("actual-forge-before"))
        self.click("ConfirmClick")
        after_craft = self.equipment_state(self.stamp("actual-forge-after"))
        verify(before_craft["save"], after_craft["save"], "forge", recipe["ID"], hero, 1)
        new_ids = {row["id"] for row in after_craft["save"]["blacksmith"]["shelf"]} - {row["id"] for row in before_craft["save"]["blacksmith"]["shelf"]}
        assert len(new_ids) == 1
        identity = next(iter(new_ids))
        self.click("HeroClick")
        for _ in range(8):
            row = next(row for row in self.equipment_state()["rows"] if row["heroId"] == hero)
            if any(button["hitOwnsCenter"] for button in row["buttons"]):
                break
            assert self.call("EquipmentReviewObserver", "ScrollBuyers").lower() == "true"
            self.wait(lambda: json.loads(self.call("EquipmentReviewObserver", "BuyerDragResult")), "actual buyer list drag", 15)
        assert self.call("MiniwowEquipmentProbe", "ClickHeroEntry", hero).lower() == "true"
        assert self.call("MiniwowBlacksmithProbe", "ClickEntry", identity, True).lower() == "true"
        before_trade = self.equipment_state(self.stamp("actual-trade-before"))
        self.click("ConfirmClick")
        after_trade = self.equipment_state(self.stamp("actual-trade-after"))
        verify(before_trade["save"], after_trade["save"], "trade", recipe["ID"], hero, 1)
        self.close_pages()
        self.checkpoint(self.stamp("hero" + str(hero) + "-actual-equipment"))

    def fourth_to_sixth(self):
        current = self.plain()
        if current["tracked"] == 60432:
            self.begin_recording(self.stamp("chapter4-natural-repair-dialogue-and-materials"))
            self.walk_to(60002)
            self.click("ForgeClick")
            if self.state()["save"]["buildings"].get("60002", 0) == 0:
                self.click("RepairClick")
            self.close_pages()
            if self.task(10010)["status"] == "Completed":
                self.claim(10010)
            self.conversation(60432)
            self.claim(60432)
            self.end_recording()
        if self.task(60330)["status"] == "Active":
            self.deploy_owned()
            self.random_battle()
        if self.task(60330)["status"] == "Completed":
            self.claim(60330)
        self.begin_recording(self.stamp("actual-tax-point-and-manual-tax"))
        if self.task(60431)["status"] == "Active":
            self.wait(lambda: self.dungeon()["saved"]["tax"]["balance"] > 0, "real hero reaches original tax point", 180)
            self.click("TaskClick")
            self.native_click("UIHomeTax", "ReportClick")
            self.wait(lambda: any(page["type"] == "UIHomeTaxReport" for page in self.dungeon()["pages"]),
                "actual original tax report page", 30)
            self.dungeon(self.stamp("tax-report-actual-committed-rows"))
            self.capture(self.stamp("tax-report-actual-visible-rows"))
            self.native_click("UIHomeTaxReport", "CloseClick")
            before_tax = self.state(self.stamp("tax-before-real-receive"))
            pointer = self.native_click("UIHomeTax", "ReceiveButton")
            after_tax = self.state(self.stamp("tax-after-real-receive"))
            self.save(self.stamp("tax-independent-collection-ledger"),
                tax_collection(pointer["economicBefore"], pointer["economicAfter"], pointer["collectionAmount"]))
            self.close_pages()
        if self.task(60431)["status"] == "Completed":
            self.claim(60431)
        self.claim_event()
        if self.task(60434)["status"] == "Active":
            self.trade_weapon(139)
        if self.task(60434)["status"] == "Completed":
            self.claim(60434)
        if self.task(60435)["status"] == "Active":
            self.trade_weapon(133)
        if self.task(60435)["status"] == "Completed":
            self.claim(60435)
        self.end_recording()
        # Actual sixth ownership is a real dependency; consuming finite whistles never selects a seed.
        self.begin_recording(self.stamp("sixth-hero-real-source"))
        if len({self.state()["save"]["heroId"]} | set(self.state()["save"]["recruit"]["heroes"])) < 6:
            self.draw()
            self.deploy_owned()
        self.end_recording()
        if self.task(60437)["status"] == "Active":
            self.random_battle()
        if self.task(60437)["status"] == "Completed":
            self.claim(60437)
        self.claim_event()
        self.begin_recording(self.stamp("six-real-equipment-with-legal-materials"))
        if self.task(60540)["status"] == "Active":
            self.buy_copper_naturally()
            for hero in sorted({self.state()["save"]["heroId"]} | set(self.state()["save"]["recruit"]["heroes"])):
                if str(hero) not in self.state()["save"]["blacksmith"]["equipped"]:
                    self.trade_weapon(hero)
        if self.task(60540)["status"] == "Completed":
            self.claim(60540)
        self.end_recording()
        if 101003 not in self.state()["save"]["passedStages"]:
            self.fixed(101003)
        self.begin_recording(self.stamp("natural-village3-and-sixth-chapter"))
        if self.task(60543)["status"] == "Completed":
            self.claim(60543)
        if self.state()["save"]["settlementLevel"] < 3:
            self.upgrade(3)
        if self.task(60651)["status"] == "Completed":
            self.claim(60651)
        if self.task(60644)["status"] == "Active":
            self.conversation(60644)
        if self.task(60644)["status"] == "Completed":
            self.claim(60644)
        if self.task(60753)["status"] == "Active":
            self.draw(6 - self.state()["save"]["recruit"]["regularCount"])
        if self.task(60753)["status"] == "Completed":
            self.claim(60753)
        if self.task(60754)["status"] == "Active":
            self.deploy_owned()
        if self.task(60754)["status"] == "Completed":
            self.claim(60754)
        self.end_recording()
        while self.task(60755)["status"] == "Active" and self.state()["save"]["heroGoldById"].get("138", 0) < configuration("BlacksmithRecipe")["110004"]["Price"]:
            completed = self.random_battle()
            self.claim_event()
            if not any(entry["heroId"] == 138 and entry["net"] > 0 for entry in self.dungeon()["saved"]["tax"]["entries"].values()
                if entry["attemptId"] == completed["attemptId"]):
                raise NaturalDependencyBlocked("Actual138 failed to obtain net from this finite paid attempt; retain outcome and reevaluate legal formation.")
        self.begin_recording(self.stamp("hero138-real-funded-weapon"))
        if self.task(60755)["status"] == "Active":
            self.trade_weapon(138)
        if self.task(60755)["status"] == "Completed":
            self.claim(60755)
        self.end_recording()
        if 101004 not in self.state()["save"]["passedStages"]:
            self.fixed(101004)
        self.begin_recording(self.stamp("sixth-chapter-final-real-hand-claim"))
        if self.task(60756)["status"] == "Completed":
            self.claim(60756)
        self.end_recording()

    def route(self):
        if self.arguments.fresh or getattr(self.arguments, "fresh_continuation", False):
            marker = ROOT / "client/Library/GameCLI/DungeonTaxBatch" / ("fresh-start-" + self.arguments.manifest_sha + ".json")
            marker.parent.mkdir(parents=True, exist_ok=True)
            if self.arguments.fresh:
                with marker.open("x", encoding="utf-8") as stream:
                    json.dump({"candidate": self.arguments.manifest_sha, "run": str(self.output),
                        "purpose": "One actual new archive; reuse only its exact retained continuation after a tool failure."}, stream)
            self.begin_recording(self.stamp("true-new-first-chapter"))
            specification = importlib.util.spec_from_file_location("actual_first_chapter_route", ROOT / "tools/chapter-one-closeout/run_natural.py")
            module = importlib.util.module_from_spec(specification)
            specification.loader.exec_module(module)
            module.run(self)
            self.end_recording()
            self.fresh_route = True
            self.second_chapter()
            self.third_chapter()
        else:
            self.install_exact_input()
            if getattr(self.arguments, "natural_continuation", False):
                marker = ROOT / "client/Library/GameCLI/DungeonTaxBatch" / ("fresh-start-" + self.arguments.manifest_sha + ".json")
                origin = json.loads(marker.read_text(encoding="utf-8"))
                source_run = self.arguments.input.resolve().parent
                prior = source_run / "same-fresh-archive-continuation.json"
                assert prior.exists() or source_run == Path(origin["run"]).resolve()
                if prior.exists():
                    lineage = json.loads(prior.read_text(encoding="utf-8"))
                    assert lineage["candidate"] == self.arguments.manifest_sha
                    assert Path(lineage["sourceRun"]).resolve() == Path(origin["run"]).resolve()
                self.save("same-fresh-archive-continuation", {"sourceRun": origin["run"],
                    "exactContinuationRun": str(source_run), "source": str(self.arguments.input.resolve()),
                    "sha256": self.arguments.input_sha, "candidate": self.arguments.manifest_sha,
                    "resetOrRandomizationInvoked": False, "syntheticGameplayFields": []})
                self.fresh_route = True
                chapter = self.plain()["chapter"]
                if chapter == 2:
                    self.second_chapter()
                    chapter = self.plain()["chapter"]
                if chapter == 3:
                    self.third_chapter()
                assert self.plain()["chapter"] >= 4
        self.fourth_to_sixth()
        saved = self.state(self.stamp("same-candidate-natural-six-chapters-final"))
        expected = [task for chapter in configuration("TaskChapter").values() if chapter["ID"] <= 6 for task in chapter["TaskIDs"]]
        assert all(self.task(task, saved)["status"] == "Claimed" for task in expected)
        self.console(self.stamp("final-same-play-console"))
        self.checkpoint("same-final-candidate-six-chapters")
        open_defect = getattr(self.arguments, "candidate_has_open_defect", False)
        self.save("natural-result", {"passed": not open_defect, "naturalFlowCompleted": True,
            "sameFrozenCandidate": self.arguments.manifest_sha,
            "sameFinalCandidate": None if open_defect else self.arguments.manifest_sha,
            "candidateHasOpenDefect": open_defect,
            "genuineFreshArchive": self.fresh_route, "continuousChapters": [1, 2, 3, 4, 5, 6] if self.fresh_route else [4, 5, 6],
            "MW031NewArchiveConditionSatisfied": self.fresh_route and not open_defect, "completedOriginalTasks": expected,
            "syntheticGameplayFields": []})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for key in ["manifest", "protection", "observer"]:
        parser.add_argument("--" + key, type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--fresh", action="store_true")
    parser.add_argument("--fresh-continuation", action="store_true",
        help="Continue the exact retained initial Movie archive from this candidate's sole fresh marker; never reset.")
    parser.add_argument("--natural-continuation", action="store_true",
        help="Continue exact existing chapter2+ bytes with a verified lineage to this candidate sole new archive.")
    parser.add_argument("--input", type=Path)
    parser.add_argument("--input-sha")
    parser.add_argument("--input-origin")
    parser.add_argument("--execute", action="store_true")
    parser.add_argument("--candidate-has-open-defect", action="store_true",
        help="Preserve a complete natural-flow result while explicitly withholding final-candidate/MW031 acceptance.")
    args = parser.parse_args()
    assert sum([args.fresh, args.fresh_continuation, args.natural_continuation]) <= 1
    assert hashlib.sha256(args.manifest.read_bytes()).hexdigest() == args.manifest_sha
    if not args.fresh:
        assert args.input and args.input_sha and args.input_origin
        assert hashlib.sha256(args.input.read_bytes()).hexdigest() == args.input_sha
    if not args.execute:
        print(json.dumps({"offlineOnly": True, "unityOperated": False, "fresh": args.fresh,
            "candidate": args.manifest_sha, "protection": str(args.protection),
            "scope": "Prepared runner only; compile observer and inspect final authored names before independent lease."}))
        return
    args.mode = "dungeon-natural"
    args.stage = 101002
    args.speed = 2
    args.expected_win = "yes"
    args.input_kind = "natural-checkpoint"
    args.height = 1920
    args.safe_area = False
    args.record_video = False
    args.skip_restart = True
    review = DungeonReview(args)
    print(review.output, flush=True)
    try:
        review.save("candidate-before", check_manifest(args.manifest))
        review.save("full-native-before", namespace())
        review.start()
        review.load_observer()
        review.route()
    except BaseException:
        review.save("failure", {"traceback": traceback.format_exc()})
        try:
            review.save("original-play-console-before-teardown", review.cli("console", "--type", "error", "--count", "100"))
            review.state("failure-original-business-state")
        except BaseException:
            review.save("failure-observation-error", {"traceback": traceback.format_exc()})
        raise
    finally:
        review.end_recording()
        review.restore_latest()
        review.save("candidate-after", check_manifest(args.manifest))
        review.save("full-native-after", namespace())
        review.save("final-editor-status", review.cli("run", "status"))


if __name__ == "__main__":
    main()
