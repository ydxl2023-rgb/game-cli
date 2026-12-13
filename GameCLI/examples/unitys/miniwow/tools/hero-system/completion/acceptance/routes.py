"""Concrete frozen-candidate routes over existing protected Session and real UI pointers."""
from contextlib import contextmanager
from copy import deepcopy
import hashlib
import json
from pathlib import Path
import time

from runtime_helpers import Detached, actual_link
import ledger

ROOT = next(path for path in Path(__file__).resolve().parents if (path / "client/Assets").is_dir() and (path / "tools").is_dir())
LIB = ROOT / "client/Library/GameCLI"
VILLAGE = "home.homeentity.village"
TASKS = "task.taskcollectionentity.chapterid"
LEGAL = LIB / "RecruitStarterFix/acceptance/current-native-derived-input-135844.json"
LEGAL_SHA = "10f409aefde2df54f94918a77538315bac224f043cc507e42caf4007076746fe"
PENDING = LIB / "MultiPartyBattle/acceptance/20261207-142515-party-recruit-starter-current-old-save/pending127-after-full-stop-play.json"


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def milliseconds():
    return time.time_ns() // 1000000


def ticks():
    return time.time_ns() // 100 + 621355968000000000


class EvidenceIncomplete(Exception):
    """An unavailable independent prerequisite; never a fabricated product pass."""


class Routes:
    def __init__(self, review):
        self.r = review
        self.files = []
        self.kept = {}
        self.serial = 0

    def require_kept(self, *keys):
        missing = [key for key in keys if key not in self.kept or
                   (isinstance(self.kept[key], Path) and not self.kept[key].is_file())]
        if missing:
            raise EvidenceIncomplete("Blocked: required retained evidence is absent: " + ", ".join(missing))
        return [self.kept[key] for key in keys]

    def note(self, name, value):
        self.serial += 1
        name = f"{self.serial:04}-{self.r.current_case}-{name}"
        self.r.save(name, value)
        self.files.append(name + ".json")
        return value

    def state(self, label="state"):
        return self.note(label, self.r.observe())["save"]

    def call(self, member, *args):
        return json.loads(self.r.call("CompletionReviewObserver", member, *args))

    def page(self, owner):
        return self.note("page-" + owner, self.call("Page", owner))

    def ready(self, owner, name):
        return any(button["name"].split("__", 1)[0] == name and button["active"] and button["interactable"] and button["ownsRaycast"]
                   for page in self.call("Page", owner)["pages"] for button in page["buttons"])

    def click(self, owner, name, index=0):
        self.r.wait(lambda: self.ready(owner, name), "actual authored raycast " + owner + "/" + name, 25)
        value = self.note("pointer-" + owner + "-" + name, self.call("Click", owner, name, index))
        assert value["pointer"]["accepted"]
        return value

    def wait_page(self, owner):
        return self.r.wait(lambda: value if (value := self.call("Page", owner))["pages"] else None,
                           "actual source page " + owner, 30)

    def close(self, owner):
        if self.call("Page", owner)["pages"]:
            self.click(owner, "CloseClick")
            self.r.wait(lambda: not self.call("Page", owner)["pages"], "closed " + owner, 20)

    @contextmanager
    def video(self, label, resize=False):
        label = self.r.current_case + "-" + label
        with self.r.video(label, resize=resize):
            yield
        self.files.append(label + "-manifest.json")

    def checkpoint(self, key, natural=False):
        value = json.loads(self.r.call("MiniwowChapterProbe", "CapturePreferences"))
        name = key + "-preferences"
        self.r.save(name, value)
        path = self.r.output / (name + ".json")
        self.kept[key] = path
        self.note(key + "-provenance", {"path": str(path), "sha256": sha(path), "natural": natural,
            "source": str(LEGAL), "sourceSha256": LEGAL_SHA, "seedSelection": False,
            "syntheticGameplayFields": [] if natural else "See separately declared fixture provenance"})
        return path

    def normal_restart_check(self, label):
        self.r.return_login("normal persistent boundary before " + label)
        before = json.loads(self.r.call("MiniwowChapterProbe", "CapturePreferences"))
        self.r.cli("run", "stop")
        self.r.wait_read(lambda: not (status := self.r.cli("run", "status"))["isPlaying"]
            and not status["isPlayingOrWillChangePlaymode"], "full stopped boundary", 35)
        self.r.cli("run", "play")
        self.r.wait_read(lambda: self.r.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true",
                         "actual Login after complete Stop/Play", 60)
        after = json.loads(self.r.call("MiniwowChapterProbe", "CapturePreferences"))
        assert before == after, "Durable typed state changed at Login before any business runtime resumed"
        self.note(label + "-exact-stopped-restarted-login-state", {"before": before, "after": after,
            "noBusinessClockAdvancedAtComparison": True, "normalReturnPrecededStop": True})
        self.r.call("MiniwowHomeProbe", "SetResolution", 1080, 1920)
        self.r.call("MiniwowSessionProbe", "ClickStart")
        self.r.wait_read(lambda: self.r.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true",
                         "actual Home resumes after verified restart", 45)
        self.r.load_observer()
        return self.state(label + "-actual-resumed-Home")

    def install(self, path, natural=False, changes=()):
        path = Path(path).resolve(strict=True)
        if self.r.call("MiniwowPrebattleProbe", "IsLoginReady").lower() != "true":
            self.r.return_login("before declared MW070 input")
        self.note("input-provenance", {"path": str(path), "sha256": sha(path), "natural": natural,
            "declaredChanges": list(changes), "seedSelection": False, "transactionRollbackToReroll": False})
        self.r.call("MiniwowPrebattleProbe", "RestoreUser", str(path))
        self.r.full_restart()
        self.r.load_observer()
        self.r.wait(lambda: self.r.observe()["input"] or self.call("Page", "UIRecruitCall")["pages"]
            or self.call("Page", "UIHeroReward")["pages"], "real Home or durable pending presentation", 35)
        return self.state("actual-installed")

    def original(self):
        assert sha(LEGAL) == LEGAL_SHA
        return self.install(LEGAL, natural=True)

    def fixture(self, name, change, fields, source="natural"):
        path = self.kept.get(source, self.kept.get("migrated", LEGAL))
        typed = json.loads(path.read_bytes())
        saved = json.loads(typed[VILLAGE])
        tasks = json.loads(typed[TASKS])
        before = deepcopy(saved)
        change(saved, tasks)
        typed[VILLAGE] = json.dumps(saved, ensure_ascii=False)
        typed[TASKS] = json.dumps(tasks, ensure_ascii=False)
        target = self.r.output / (self.r.current_case + "-" + name + "-fixture.json")
        target.write_text(json.dumps(typed, ensure_ascii=False, indent=2), encoding="utf-8")
        self.note(name + "-declared-fixture", {"source": str(path), "sourceSha256": sha(path),
            "path": str(target), "sha256": sha(target), "declaredFields": fields,
            "natural": False, "randomStateBefore": before["recruit"].get("randomState"),
            "randomStateAfter": saved["recruit"].get("randomState"),
            "seedSelected": False, "changesSystemClock": False})
        assert before["recruit"].get("randomState") == saved["recruit"].get("randomState"), "Never pick a seed"
        return target

    def dynamic_fixture(self, name, candidates=(125, 129, 133), multiplier=1, owned=True, extra=None):
        def change(saved, tasks):
            saved["recruit"]["heroes"] = sorted(set(saved["recruit"]["heroes"]) | {129, 133, 139, 143, 127})
            if owned:
                saved["recruit"]["heroes"] = sorted(set(saved["recruit"]["heroes"]) | (set(candidates) - {saved["heroId"]}))
            else:
                saved["recruit"]["heroes"] = [identity for identity in saved["recruit"]["heroes"] if identity not in candidates]
                for identity in candidates:
                    saved.get("growth", {}).pop(str(identity), None)
            saved["items"].update({"81001": 100, "70008": 10000})
            value = saved["recruit"]
            value.update(callLevel=1, callExp=0, callMultiplier=multiplier, callCandidates=list(candidates),
                callDrawn=[], callExpiresAt=milliseconds() + 1800000, callDay=(milliseconds() + 28800000) // 86400000,
                callFreeRefreshes=3, callAutomaticRefreshes=0, callPoolSequence=max(1, value.get("callPoolSequence", 0)),
                pendingCall=0, pendingCallReceipt="", pendingCallFragments=0, pendingCallNewHero=False,
                pendingCallCandidates=[], pendingCallMultiplier=0, pendingCallRuleVersion=0)
            value.setdefault("callResults", {})
            value.setdefault("refreshReceipts", {})
            if extra:
                extra(saved, tasks)
        return self.fixture(name, change, ["recruit dynamic candidate/value boundary", "items 81001/70008",
            "declared ownership when unowned/owned branches require it", "growth only removed for explicitly unowned fixture"])

    def detached(self, path, name):
        return Detached(self.r, path, self.r.current_case + "-" + name,
                        declared_fields=["See corresponding frozen fixture JSON/provenance"])

    def op(self, chain, operation, now=0, receipt="", value=1, diamond=False, accepted=True):
        result, evidence = chain.recruit(operation, now, receipt, value, diamond)
        self.files.append(evidence)
        assert result["accepted"] == accepted, result
        if not accepted:
            ledger.exact_rejection(result["before"], result["after"], result["accepted"])
        return result

    def open_call(self):
        if self.call("Page", "UIRecruitCall")["pages"]:
            return
        self.r.wait(lambda: self.r.observe()["input"], "Home before recruit walk", 35)
        self.r.walk_to(60004)
        self.r.click("HornClick")
        self.wait_page("UIRecruitCall")

    def acknowledge(self, skip=False):
        if skip and self.ready("UIRecruitCall", "CallingSkipClick"):
            self.click("UIRecruitCall", "CallingSkipClick")
        saved = self.r.observe()["save"]
        token = saved["recruit"]["pendingCallReceipt"]
        if any(row.get("callReceipt") == token and token for row in saved["recruit"]["pendingRewards"]):
            self.r.wait(lambda: self.ready("UIHeroReward", "CloseClick"), "original obtained page before v3 result ACK", 45)
            self.page("UIHeroReward")
            pointer = self.click("UIHeroReward", "CloseClick")
            assert pointer["after"]["recruit"]["pendingCallReceipt"] == token
            assert pointer["after"]["recruit"]["pendingCall"] == pointer["before"]["recruit"]["pendingCall"]
        self.r.wait(lambda: self.ready("UIRecruitCall", "ResultCloseClick"), "original result reveal", 40)
        self.page("UIRecruitCall")
        self.click("UIRecruitCall", "ResultCloseClick")
        self.r.wait(lambda: self.r.observe()["save"]["recruit"]["pendingCall"] == 0, "one result ACK", 15)
        if self.ready("UIRecruitCall", "PopupCloseClick"):
            self.click("UIRecruitCall", "PopupCloseClick")

    def draw(self, diamond=False, acknowledge=True, skip=False):
        self.open_call()
        before = self.state("before-draw")
        pointer = self.click("UIRecruitCall", "AgainClick" if diamond else "DrawClick")
        # The same-frame pointer evidence excludes unrelated passive work between separate CLI observations.
        old, after = pointer["before"], pointer["after"]
        token = after["recruit"]["pendingCallReceipt"]
        assert after["recruit"]["regularCount"] == old["recruit"]["regularCount"] + 1
        if after["recruit"]["pendingCallRuleVersion"] == 3:
            self.note("independent-call-ledger", ledger.recruit_call(old, after, token))
        else:
            assert after["items"]["81001"] == old["items"]["81001"] - 1
            assert after["recruit"]["pendingCall"] == 127
            assert after["recruit"]["pendingCallNewHero"]
        self.note("frozen-paid-result", after)
        if acknowledge:
            self.acknowledge(skip=skip)
        return old, after, token

    def actual_deployment(self, target=None, fast=False):
        self.r.open()
        self.r.click("DeployClick")
        self.r.wait(lambda: self.r.ready("FastClick"), "real deployment page", 25)
        if fast:
            self.r.click("FastClick")
        if target is not None:
            current = self.r.deployment()
            for slot in list(current["projectedDeployment"]["slots"]):
                if slot["ownedHeroId"] == target:
                    continue
                pointer = self.note("actual-remove", self.r.parsed("ClickDeploymentRemove", slot["ownedHeroId"]))
                assert pointer["pointer"]["accepted"]
            current = self.r.deployment()
            if not any(slot["ownedHeroId"] == target for slot in current["projectedDeployment"]["slots"]):
                pointer = self.note("actual-add", self.r.parsed("ClickDeploymentHero", target))
                assert pointer["pointer"]["accepted"]
        actual = self.note("actual-deployment", self.r.deployment())
        self.r.click("CloseClick")
        self.r.wait(lambda: self.r.observe()["input"], "deployment close to actual Home", 25)
        return actual

    def craft(self, owner, batches):
        building, entry, product, material = (60017, "HotelClick", 77111, 77011) if owner == "Inn" \
            else (60018, "EnterClick", 77101, 77001)
        self.close("UIBattleEntry")
        self.r.walk_to(building)
        self.click("UIHomeBuildingEntries", entry)
        self.wait_page("UI" + owner)
        for _ in range(batches):
            samples = []
            def ready():
                current = self.call("CraftReady", owner, product)
                samples.append(current)
                if not current["pagePresent"]:
                    return None
                if not current["recipeUnlocked"] or not current["buildingAvailable"] or current["buildingLevel"] <= 0:
                    raise EvidenceIncomplete("Actual recipe/building unavailable; no synthetic unlock or craft input delivered")
                if current["materialStock"] < current["materialCount"]:
                    raise EvidenceIncomplete("Actual material shortage for " + owner + "; lawful collection required, no stock injected")
                button = current["button"]
                return current if current["vmSelectInteractable"] and not current["hasCooldown"] \
                    and not current["productionPresent"] and all(button[key] for key in ("active", "interactable", "ownsRaycast")) else None
            try:
                self.note("actual-craft-ready-" + owner,
                          self.r.wait(ready, "actual product cooldown and raycast " + owner, 30))
            except EvidenceIncomplete:
                raise
            except (AssertionError, TimeoutError) as error:
                raise EvidenceIncomplete("Craft readiness did not settle within30s; inspect actual VM/cooldown/native frame samples, no repeated pointer delivered: " + str(error)) from error
            finally:
                self.note("actual-craft-readiness-samples-" + owner, samples)
            value = self.note("actual-craft-" + owner, self.call("Craft", owner, product))
            assert value["pointer"]["accepted"]
            before, after = value["before"], value["after"]
            assert after["items"].get(str(material), 0) == before["items"].get(str(material), 0) - samples[-1]["materialCount"]
            assert after["items"].get(str(product), 0) == before["items"].get(str(product), 0) + samples[-1]["outputCount"]
        self.close("UI" + owner)

    def show_map(self):
        if not self.call("Page", "UIBattleEntry")["pages"]:
            self.click("UIHome", "MapClick")
        self.wait_page("UIBattleEntry")

    def growth_fixture(self, name, hero=125, level=1, exp=0, health=None, settlement=2):
        def change(saved, tasks):
            saved["settlementLevel"] = settlement
            saved["recruit"]["heroes"] = sorted(set(saved["recruit"]["heroes"]) | ({hero} - {saved["heroId"]}))
            definition = {row["ID"]: row for row in ledger.source("hero")}[hero]
            saved["growth"][str(hero)] = {"star": definition["InitStar"], "level": level, "exp": exp}
            if health is not None:
                saved["healthPoints"][str(hero)] = health
        return self.fixture(name, change, ["settlementLevel", f"growth.{hero}", f"healthPoints.{hero} when supplied"])

    def growth_op(self, path, operation, hero=125, argument=""):
        value = self.note(operation, self.call("GrowthOperation", str(path), operation, hero, argument))
        assert value["liveUnchanged"] and value["detached"]
        return value

    def combat(self, path, name, ids, stage=101005):
        value = self.note(name, self.call("Combat", str(path), stage, json.dumps(ids)))
        from run_early import audit_fixed_report
        self.note(name + "-identity-hp-ledger", audit_fixed_report(value["report"])) if stage in (101003, 101004) else None
        target = self.r.output / (name + "-report.json")
        target.write_text(json.dumps(value["report"], ensure_ascii=False, indent=2), encoding="utf-8")
        self.kept[name] = target
        return value["report"]

    def isolated_playback(self, report_path, label, speeds=(1,), interrupt=False, boundary=None, terminal=False,
                          readiness_only=False):
        assert not readiness_only or terminal and tuple(speeds) == (1,)
        if self.kept.get("native-blocked"):
            raise EvidenceIncomplete("Native playback blocked by the earlier actual shared consumer failure: "
                                     + json.dumps(self.kept["native-blocked"], ensure_ascii=False))
        self.r.return_login("before explicitly isolated mechanism playback")
        # The retained declared-stage guard requires a cold Login; HomeEntity intentionally caches its data.
        self.r.cli("run", "stop")
        self.r.wait_read(lambda: not (value := self.r.cli("run", "status"))["isPlaying"]
            and not value["isPlayingOrWillChangePlaymode"], "cold stopped isolation boundary", 35)
        self.r.cli("run", "play")
        self.r.wait_read(lambda: self.r.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true",
            "cold Login without initialized Home data", 60)
        self.r.call("MiniwowHomeProbe", "SetResolution", 1080, 1920)
        self.r.load_observer()
        before = json.loads(self.r.call("MiniwowChapterProbe", "CapturePreferences"))
        self.note(label + "-native-baseline", self.call("NativeObjects"))
        for speed in speeds:
            closing_trace = self.r.output / (label + "-speed" + str(speed) + "-closing-native.jsonl")
            trace = self.r.output / (label + "-speed" + str(speed) + "-native.jsonl")
            cleanup_started = False
            def cleanup():
                nonlocal cleanup_started
                if cleanup_started:
                    return
                cleanup_started = True
                try:
                    self.r.call("CompletionPlaybackDriver", "End")
                    self.r.wait(lambda: not self.call("NativeObjects")["rooms"],
                        "isolated rooms and audio owners released", 20)
                    self.note(label + "-native-released", self.call("NativeObjects"))
                finally:
                    self.r.call("CompletionReviewObserver", "EndTrace")
            try:
                preparation = json.loads(self.r.call("CompletionPlaybackDriver", "Prepare", str(report_path)))
                self.note(label + "-scope", preparation)
                if boundary or terminal:
                    self.r.call("CompletionPlaybackDriver", "ConfigureClosing",
                        (boundary or {}).get("mode", "observe"), (boundary or {}).get("hero", 0), str(closing_trace))
                    self.note(label + "-closing-scope", {"boundary": boundary, "terminalOnly": terminal,
                        "reusesPriorFullReportPlayback": terminal, "reportSha256": sha(report_path)})
                self.r.call("CompletionReviewObserver", "BeginTrace", str(trace))
                with self.video(label + "-speed" + str(speed)):
                    try:
                        if self.r.arguments.round == 6:
                            self.r.check_control()
                        self.r.call("CompletionPlaybackDriver", "BeginResultBoundary" if terminal else "Begin", speed)
                        self._await_isolated_playback(label, terminal, boundary, interrupt, readiness_only)
                    finally:
                        cleanup()
            finally:
                cleanup()
            self.files.append(trace.name)
            if closing_trace.exists():
                self.files.append(closing_trace.name)
                self.note(label + "-closing-native-identity", {"path": str(closing_trace), "sha256": sha(closing_trace)})
                boundary_file = Path(str(closing_trace) + ".boundary.json")
                if boundary_file.exists():
                    self.files.append(boundary_file.name)
                    self.note(label + "-close-renderer-and-audio", json.loads(boundary_file.read_bytes()))
            after = json.loads(self.r.call("MiniwowChapterProbe", "CapturePreferences"))
            assert before == after, "Isolated playback wrote user progress"
            self.note(label + "-no-commit", {"typedBeforeEqualsAfter": True,
                "state": json.loads(self.r.call("CompletionPlaybackDriver", "State"))})
            if self.r.arguments.round == 6 and not readiness_only:
                clip = self.r.current_case + '-' + label + '-speed' + str(speed)
                status = self.r.await_native_media(clip)
                if status in ('pending', 'invalid') or status == 'failed' and self.r.shared_native_block(clip):
                    self.kept['native-blocked'] = {'case': self.r.current_case, 'clip': clip,
                        'reason': 'Independent original media ' + status, 'notProductFailureEstablished': True}
                    raise EvidenceIncomplete('No further same-dependency native playback: independent media is ' + status)
                if status == 'failed':
                    self.note('ordinary-media-defect-retained', {'clip': clip, 'status': 'failed',
                        'sharedNativeBlock': False, 'otherIndependentCasesContinue': True})
        if not readiness_only:
            self.r.call("MiniwowSessionProbe", "ClickStart")
            self.r.wait_read(lambda: self.r.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true",
                "Home after isolated playback", 45)
            self.r.load_observer()

    def _await_isolated_playback(self, label, terminal, boundary, interrupt, readiness_only):
        def state():
            value = json.loads(self.r.call("CompletionPlaybackDriver", "State"))
            if value.get("failure") and any(name in value["failure"] for name in
                    ("BattleFightHud", "BattleGatheringView", "BattleOutcomeView", "BattleMapRosterView")):
                self.kept["native-blocked"] = {"case": self.r.current_case, "failure": value["failure"],
                    "source": "Actual production stack, not outer reflection type"}
            assert not value.get("failure"), value
            return value
        viewport_samples = []
        def visible():
            value = state()
            viewport_samples.append(value)
            if terminal:
                result = self.call("ResultReturn", False)
                return result if result["ready"] else None
            return value if value["ready"] and (value.get("viewport") or {}).get("visible", False) else None
        try:
            self.note(label + "-opened-and-actually-visible", self.r.wait(visible,
                "actual UIFight top widget, canvas alpha and visible lane textures", 20 if readiness_only else 40))
        except AssertionError as error:
            if viewport_samples and not viewport_samples[-1].get("failure"):
                self.kept["native-blocked"] = {"case": self.r.current_case,
                    "reason": "Native viewport not actually visible", "lastState": viewport_samples[-1]}
                raise EvidenceIncomplete("Rooms existed but actual UIFight visibility prerequisite failed; original viewport states retained, no playback retry") from error
            raise
        finally:
            self.note(label + "-actual-viewport-samples", viewport_samples)
        if readiness_only:
            self.note(label + "-technical-readiness-only", {"caseAcceptance": False,
                "resultReturnClicked": False, "originalTransitionsRetained": True})
            time.sleep(.25)
        elif terminal:
            pointer = self.note(label + "-actual-original-return-pointer", self.call("ResultReturn", True))
            assert pointer["ready"] and pointer["pointer"]["accepted"]
            navigation = pointer["originalNavigation"]["navigation"]
            assert navigation and navigation["destination"] == "ReturnTown"
        elif boundary and boundary.get("mode") != "observe":
            self.note(label + "-actual-state-triggered-close", self.r.wait(
                lambda: value if (value := state()).get("closingEvidence", {}).get("boundary") else None,
                "actual visible boundary retained for required frames before owner End", 100))
        elif interrupt:
            raise EvidenceIncomplete("Closing followup requires an explicit state-triggered boundary")
        else:
            self.note(label + "-completed", self.r.wait(lambda: value if (value := state())["finished"] else None,
                "original isolated report actually finishes", 180))
        if not readiness_only:
            time.sleep(.7)

    def result(self, start):
        evidence = self.files[start:]
        assert evidence
        return {"evidence": evidence, "functionAssertions": True, "uiDynamicSigned": False, "conventionsSigned": False}
