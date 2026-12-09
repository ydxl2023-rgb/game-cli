"""Scoped independent main-API runs; execute only after frozen exclusive Unity handoff.

Does not manufacture ownership, progress, equipment, deployment, or outcomes.
Input is an exact supplied checkpoint with explicit provenance. These scoped runs
never by themselves certify the final natural I01 or the complete33 cases.
"""
import argparse
import hashlib
import json
from pathlib import Path
import time
import traceback
import sys
from s2_runner import AcceptanceSession, check_manifest, read_json
from check_party_report import audit
from check_v3_effects import audit_effects
from check_s2_transactions import rows
sys.path.insert(0, str(__import__("s2_runner").ROOT / "tools/chapter-one-closeout/acceptance"))
from run_battle import Review as ExistingRecordingReview


class PartySession(AcceptanceSession):
    def __init__(self, arguments):
        super().__init__("party-" + arguments.mode, arguments.protection)
        self.arguments = arguments

    def parsed(self, member, *values):
        return json.loads(self.call("PartyReviewObserver", member, *values))

    def begin_recording(self, label):
        return ExistingRecordingReview.begin_recording(self, label)

    def end_recording(self):
        return ExistingRecordingReview.end_recording(self)

    def state(self, label=None):
        value = self.parsed("Snapshot")
        with (self.output / "party-observations.jsonl").open("a", encoding="utf8") as output:
            output.write(json.dumps(value, ensure_ascii=False) + "\n")
        if label:
            self.save(label, value)
        return value

    def deployment(self, label=None):
        value = self.parsed("Deployment")
        if label:
            self.save(label, value)
        return value

    def load_observer(self):
        self.call("System.Reflection.Assembly", "LoadFrom", str(self.arguments.observer.resolve()))

    def assert_page_ledger_unchanged(self, before, after, label):
        # The real passive dispatch runtime continues routing/clock advancement
        # while a display page is closed/reopened. Preserve and classify that
        # delta rather than treating it as an invented deployment mutation.
        delta = {key: {"before": before.get(key), "after": after.get(key)}
            for key in set(before) | set(after) if before.get(key) != after.get(key)}
        self.save(label + "-durable-delta", delta)
        for key in set(before) | set(after):
            if key not in ["explore", "energyPercent"]:
                assert before.get(key) == after.get(key), (label, key)
        for key in set(before["explore"]) | set(after["explore"]):
            if key not in ["dispatches", "counts"]:
                assert before["explore"].get(key) == after["explore"].get(key), (label, "explore", key)
        assert set(before["explore"]["dispatches"]) == set(after["explore"]["dispatches"])
        spent = 0
        primary_spent = 0
        for key, previous in before["explore"]["dispatches"].items():
            current = after["explore"]["dispatches"][key]
            assert previous["heroId"] == current["heroId"]
            assert current["stamina"] <= previous["stamina"]
            consumed = previous["stamina"] - current["stamina"]
            spent += consumed
            if current["heroId"] == before["heroId"]:
                primary_spent = consumed * 100 // current["staminaCapacity"]
        assert after["energyPercent"] == max(0, before["energyPercent"] - primary_spent)
        old_counts = before["explore"]["counts"]
        new_counts = after["explore"]["counts"]
        assert all(new_counts.get(key, 0) >= value for key, value in old_counts.items())
        cost = rows("ExploreDispatchSetting")[0]["EventPowerCost"]
        assert sum(new_counts.values()) - sum(old_counts.values()) == spent // cost
        if delta:
            self.save(label + "-passive-delta-scope", {
                "scope": "Only passive dispatch route/phase/time and exactly correlated stamina/event counts/primary energy may change; every other field including deployment, ownership, currencies, gear, receipts and journey equals input.",
                "actualProducer": "HomeExploreDispatchRuntime.Tick actual route waiting -> ExploreDispatchArrived -> ExploreSystem.OnDispatchArrived -> HomeVillage.ArriveDispatch/ExploreDispatchRules.BeginMapMove; independent UpdateExplore advances configured timed event and consumes stamina",
                "staminaConsumed": spent, "primaryEnergyConsumed": primary_spent,
                "doesNotWaiveBusinessMutation": True})

    def install_exact_input(self):
        source = self.arguments.input.resolve(strict=True)
        self.save("input-provenance", {"path": str(source),
            "sha256": hashlib.sha256(source.read_bytes()).hexdigest(),
            "kind": self.arguments.input_kind, "origin": self.arguments.input_origin,
            "modifiedByThisRunner": False, "finalNaturalI01Claimed": False})
        self.call("MiniwowPrebattleProbe", "RestoreUser", str(source))
        self.full_restart()
        self.load_observer()
        self.state("exact-input-actually-loaded")
        self.save("input-opening-attributes", self.parsed("OpeningInputs"))
        setup = self.cli("console", "--type", "error", "--count", "80")
        self.save("setup-console-before-business", setup)
        if setup["totalCount"]:
            known = "Release of invalid GC handle. The handle is from a previous domain. The release operation is skipped."
            assert setup["totalCount"] == setup["returnedCount"]
            assert all(row["message"].strip() == known and not row.get("stackTrace")
                       for row in setup["entries"]), "Unexpected setup errors require independent review."
            self.save("setup-baseline-explanation", {"causeProven": False,
                "scope": "Only exact preserved previous-domain native entries before any scoped business; no business error cleared."})
            self.call("MiniwowUiAdaptationProbe", "ClearConsole")
        baseline = self.cli("console", "--type", "error", "--count", "80")
        self.save("business-console-baseline", baseline)
        assert baseline["totalCount"] == 0

    def open_deployment(self):
        # Existing production Home button validates the actual top graphic raycast.
        self.save("actual-home402-pointer", json.loads(self.call("MiniwowHomeProbe", "ClickEntry", 402)))
        return self.wait(lambda: value if len((value := self.deployment())["pages"]) == 1 else None,
                         "actual Home402 deployment page", 30)

    def deployment_ui(self):
        original = self.state("before-actual-deployment-entry")["save"]
        self.open_deployment()
        first = self.deployment("initial-source-deployment-page")
        assert first["savedDeployment"] == original.get("deployment")
        assert len(first["pages"][0]["projectedSlots"]) == 15
        definitions = {row["ID"]: row for row in rows("BlacksmithHero")}
        source_owned = {row["heroId"] for row in first["owned"]}
        baseline = self.state()["save"]
        for button, trade in [("AllClick", None), ("TankClick", 0), ("CaptainClick", 1),
                              ("RangerClick", 2), ("MageClick", 3), ("HealerClick", 4), ("AllClick", None)]:
            self.click(button)
            current = self.deployment("filter-" + button + "-" + str(time.monotonic_ns()))
            expected = {key for key in source_owned if trade is None or definitions[key]["Trade"] == trade}
            assert {row["heroId"] for row in current["pages"][0]["projectedCards"]} == expected
            self.assert_page_ledger_unchanged(baseline, self.state()["save"], "filter-" + button)
        checks = []
        for height, safe in [(1920, False), (1920, True), (2160, False), (2340, False), (2400, False), (2400, True)]:
            self.call("MiniwowHomeProbe", "SetResolution", 1080, height)
            self.call("EquipmentReviewObserver", "ApplySafeArea", safe)
            label = str(height) + ("-safe" if safe else "-full")
            self.wait(lambda: self.state()["height"] == height, "actual target dimensions", 15)
            value = self.deployment(label + "-deployment")
            assert value["visibleCards"] and all(row["indexOwnsIdentity"] for row in value["visibleCards"])
            for row in value["visibleCards"]:
                bounds = row["button"]
                assert bounds["minimum"][0] >= -1 and bounds["maximum"][0] <= 1081
            if height in [1920, 2400]:
                self.capture(label + "-deployment")
                self.click("CloseClick")
                assert self.state()["input"]
                self.open_deployment()
            self.assert_page_ledger_unchanged(baseline, self.state()["save"], label)
            checks.append({"height": height, "safe": safe, "geometryRecorded": True,
                           "actualReturnAndReopen": height in [1920, 2400]})
        self.call("EquipmentReviewObserver", "ApplySafeArea", False)
        self.call("MiniwowHomeProbe", "SetResolution", 1080, 1920)
        before = self.deployment("before-real-addition")
        deployed = {row["ownedHeroId"] for row in before["projectedDeployment"]["slots"]}
        available = [row["heroId"] for row in before["owned"] if row["eligible"] and row["heroId"] not in deployed]
        assert available and len(deployed) < before["capacity"], "A legal actual undeployed hero is required; do not fabricate one."
        chosen = self.arguments.deploy_hero or available[0]
        assert chosen in available
        delivered = self.parsed("ClickDeploymentHero", chosen)
        self.save("real-addition-pointer", delivered)
        assert delivered["pointer"]["accepted"]
        changed = self.deployment("after-real-addition")
        assert {row["ownedHeroId"] for row in changed["projectedDeployment"]["slots"]} == deployed | {chosen}
        assert changed["savedDeployment"] == changed["projectedDeployment"]
        assert self.state()["save"]["items"] == baseline["items"]
        self.capture("actual-second-member-committed")
        self.click("CloseClick")
        self.full_restart()
        self.load_observer()
        restored = self.deployment("post-deployment-full-restart")
        assert restored["savedDeployment"] == changed["savedDeployment"]
        self.save("deployment-ui-scoped-result", {"passed": True, "hero": chosen, "sizes": checks,
            "scope": "actual filter/entry/immediate-addition/Back/restart only; all P/UI gates require independent full review"})

    def battle(self):
        requested_height = getattr(self.arguments, "height", 1920)
        if self.state()["height"] != requested_height:
            self.call("MiniwowHomeProbe", "SetResolution", 1080, requested_height)
            self.wait(lambda: self.state()["height"] == requested_height, "actual battle test dimensions", 15)
        safe_area = getattr(self.arguments, "safe_area", False)
        self.call("EquipmentReviewObserver", "ApplySafeArea", safe_area)
        if getattr(self.arguments, "record_video", False):
            self.begin_recording("actual-battle-and-return")
        initial = self.state("before-real-map-entry")
        opening = self.parsed("OpeningInputs")
        self.save("actual-pre-entry-attributes", opening)
        self.click("MapClick")
        self.click("StageClick")
        self.click("OldRoadClick" if self.arguments.stage == 101002 else "SelectClick")
        self.capture("actual-selected-stage")
        archived = getattr(self.arguments, "archived_report", None)
        playback_sample = bool(getattr(self.arguments, "playback_sample", False))
        if archived:
            assert self.arguments.input_kind == "declared-boundary-fixture"
            self.save("archived-report-provenance", {"path": str(archived.resolve()),
                "sha256": hashlib.sha256(archived.read_bytes()).hexdigest(),
                "scope": "same captured report actual playback only; not a naturally calculated attempt or final I01"})
            replay = self.parsed("GatherArchivedReportBoundary", str(archived.resolve()))
            self.save("actual-gather-archived-replay-boundary", replay)
        else:
            self.click("GatherClick")
        self.wait(lambda: self.state()["runtime"] is not None, "real attempt owner", 20)
        resolved = self.parsed("Report")
        self.save("actual-created-report", resolved)
        frozen = self.parsed("FrozenInputs")
        self.save("actual-frozen-inputs", frozen)
        assert resolved["stageId"] == self.arguments.stage
        ledger = {"declaredPlaybackSample": True, "notCalculatedRulesProof": True} if playback_sample else audit(resolved, opening if resolved["ruleVersion"] >= 3 else None)
        self.save("independent-created-report-ledger", ledger)
        if not playback_sample and resolved["ruleVersion"] == 3 and frozen is not None:
            self.save("independent-created-report-v3-effects", audit_effects(resolved, frozen))
        gathering = self.wait(lambda: value if (value := self.parsed("Gathering"))
            and value["ready"] and value["depart"]["hitOwnsCenter"] else None,
            "all actual members arrived and departure owns its raycast", 70)
        self.save("actual-ready-gathering", gathering)
        self.call("EquipmentReviewObserver", "ApplySafeArea", safe_area)
        ready = self.state("actual-ready-pre-departure")
        assert ready["save"]["passedStages"] == initial["save"]["passedStages"]
        assert ready["save"]["fightReceipts"] == initial["save"]["fightReceipts"]
        self.capture("actual-gathered-party")
        self.save("actual-departure-pointer", self.parsed("ClickDeparture"))
        self.wait(lambda: value if (value := self.state())["runtime"] and value["runtime"]["ready"] else None,
                  "actual3 rooms ready after native departure", 80)
        self.call("EquipmentReviewObserver", "ApplySafeArea", safe_area)
        observe_hud = getattr(self.arguments, "observe_hud", False)
        if observe_hud:
            hud = self.wait(lambda: value if (value := self.parsed("MemberHud"))
                and value["toggle"]["hitOwnsCenter"] else None,
                "natural battle loading fade releases actual details pointer", 15)
            self.save("actual-initial-member-hud", hud)
            if hud["details"][0]["active"]:
                pointer = self.parsed("ClickMemberDetails")
                self.save("actual-member-hud-close-pointer", pointer)
                assert pointer["accepted"]
            pointer = self.parsed("ClickMemberDetails")
            self.save("actual-member-hud-open-pointer", pointer)
            assert pointer["accepted"]
            self.wait(lambda: value if (value := self.parsed("MemberHud"))["detailManual"]
                and all(row["active"] for row in value["details"])
                and all(row["alpha"] == 1 and row["entranceTime"] >= .6
                        for row in value["cards"] if row["occupied"]) else None,
                "original staggered actual member HUD entrance", 15)
            self.capture("actual-original-multiple-member-hud")
            if getattr(self.arguments, "geometry_cycle", False):
                for height, inset in [(1920, False), (1920, True), (2160, False), (2340, False), (2400, False), (2400, True)]:
                    self.call("MiniwowHomeProbe", "SetResolution", 1080, height)
                    self.wait(lambda: self.state()["height"] == height, "actual live HUD dimensions", 15)
                    self.call("EquipmentReviewObserver", "ApplySafeArea", inset)
                    label = "live-hud-" + str(height) + ("-safe" if inset else "-full")
                    self.save(label, self.parsed("MemberHud"))
                    if height in [1920, 2400]:
                        self.capture(label)
                self.call("MiniwowHomeProbe", "SetResolution", 1080, requested_height)
                self.call("EquipmentReviewObserver", "ApplySafeArea", safe_area)
        if self.arguments.speed == 2:
            self.click("ContinueClick")
            assert self.state()["runtime"]["speed"] == 2
        self.capture("actual-multiple-member-battle")
        began = time.monotonic()
        while time.monotonic() - began < 600:
            current = self.state()
            if observe_hud:
                hud = self.parsed("MemberHud")
                with (self.output / "member-hud-observations.jsonl").open("a", encoding="utf8") as output:
                    output.write(json.dumps(hud, ensure_ascii=False) + "\n")
            assert current["runtime"], "Runtime ended before actual final settlement."
            if current["runtime"]["finished"]:
                break
            assert current["save"]["passedStages"] == initial["save"]["passedStages"]
            assert current["save"]["fightReceipts"] == initial["save"]["fightReceipts"]
            time.sleep(.15)
        else:
            raise RuntimeError("Real battle did not finish within the declared observation bound.")
        settled = self.state("actual-final-settlement")
        report = settled["save"]["lastFight"]
        assert report["attemptId"] == resolved["attemptId"] and report["stageId"] == self.arguments.stage
        if self.arguments.expected_win != "observe":
            assert report["won"] == (self.arguments.expected_win == "yes")
        self.save("actual-committed-report", report)
        if not playback_sample:
            self.save("independent-final-report-ledger", audit(report, opening if report["ruleVersion"] >= 3 else None))
        # Read the actual page only after its natural task-completion ribbon has
        # finished. ShowOutcome/TickOutcome runs that existing animation through
        # 2.5s; no visibility, animation time or reward value is forced here.
        time.sleep(3.5)
        if archived:
            runtime_report = self.parsed("Report")
            reward_ui = self.parsed("ResultCards")
            self.save("actual-archived-runtime-final-report", runtime_report)
            assert reward_ui["outcome"] and all(row["owned"] for row in reward_ui["cards"])
            granted = runtime_report["grantedRewards"]
            assert granted == [], "Archived duplicate receipts must not issue another reward."
            assert all(not row["active"] and not row["iconActive"] and not row["quantityActive"] for row in reward_ui["cards"])
            reward_ui["ok"] = True
            reward_ui["scope"] = "R directly read actual native cards versus the actual runtime empty grant; developer AuditRewards assumes a newly committed lastFight and is unsuitable for deliberate archived duplicate receipts."
        else:
            reward_ui = json.loads(self.call("MiniwowBattlePartyAudit", "AuditRewards"))
        self.save("actual-visible-result-reward-audit", reward_ui)
        assert reward_ui["ok"], reward_ui
        self.capture("actual-result")
        self.click("ContinueClick")
        returned = self.wait(lambda: value if (value := self.state())["runtime"] is None and value["input"] else None,
                             "actual return with town input", 35)
        self.save("actual-returned-town", returned)
        assert not returned["rooms"]
        self.end_recording()
        if not getattr(self.arguments, "skip_restart", False):
            self.full_restart()
            self.load_observer()
            restarted = self.state("actual-post-battle-full-restart")
            for field in ["passedStages", "fightReceipts", "assemblies", "items", "deployment", "lastFight"]:
                assert restarted["save"].get(field) == settled["save"].get(field), field
        self.save("battle-scoped-result", {"passed": True, "stage": report["stageId"], "won": report["won"],
            "attempt": report["attemptId"], "speed": self.arguments.speed,
            "scope": "one actual selected battle; does not certify all B/P cases, same-report speed equivalence, or final natural I01"})


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "observer", "protection", "input"]:
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--input-kind", choices=["natural-checkpoint", "declared-boundary-fixture"], required=True)
    parser.add_argument("--input-origin", required=True)
    parser.add_argument("--mode", choices=["deployment-ui", "battle"], required=True)
    parser.add_argument("--stage", type=int, choices=[101001, 101002], default=101002)
    parser.add_argument("--speed", type=int, choices=[1, 2], default=1)
    parser.add_argument("--expected-win", choices=["yes", "no", "observe"], default="observe")
    parser.add_argument("--deploy-hero", type=int)
    parser.add_argument("--archived-report", type=Path)
    parser.add_argument("--observe-hud", action="store_true")
    parser.add_argument("--height", type=int, choices=[1920, 2160, 2340, 2400], default=1920)
    parser.add_argument("--safe-area", action="store_true")
    parser.add_argument("--geometry-cycle", action="store_true")
    parser.add_argument("--record-video", action="store_true")
    parser.add_argument("--playback-sample", action="store_true")
    parser.add_argument("--run", action="store_true")
    args = parser.parse_args()
    assert args.input_origin.strip()
    if not args.run:
        print(json.dumps({"prepared": True, "unityOperated": False, "casesPassed": 0}))
        raise SystemExit(0)
    candidate = check_manifest(args.manifest)
    session = PartySession(args)
    print(session.output, flush=True)
    try:
        session.save("candidate-before", candidate)
        session.save("console-prior-session", session.cli("console", "--type", "error", "--count", "80"))
        session.start()
        session.install_exact_input()
        getattr(session, args.mode.replace("-", "_"))()
        errors = session.cli("console", "--type", "error", "--count", "80")
        session.save("console-after-scoped-business", errors)
        assert errors["totalCount"] == 0
    except Exception:
        session.save("failure", {"traceback": traceback.format_exc()})
        try:
            session.state("failure-state")
            session.capture("failure")
        except Exception as error:
            session.save("failure-observer", {"error": str(error)})
        raise
    finally:
        session.end_recording()
        session.finish()
        session.save("console-after-stop", session.cli("console", "--type", "error", "--count", "80"))
        session.save("candidate-after", check_manifest(args.manifest))
        session.save("s0-user-restored", __import__("protect").verify(session.original_protection))
    session.save("scoped-result", {"passed": True, "candidate": candidate, "mode": args.mode,
        "finalNaturalI01Passed": False, "whole33Passed": False})
