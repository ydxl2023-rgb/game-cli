"""Independent scoped formation and isolation cases; requires frozen exclusive Unity lease.

Every input has explicit provenance. Boundary cases do not certify final natural
I01, all33 items, parent chapters, or skills that were not actually observed.
"""
import argparse
import json
from pathlib import Path
import time
import traceback
from run_party_review import PartySession
from s2_runner import check_manifest
from check_party_report import audit
from check_s2_transactions import rows


class CaseSession(PartySession):
    def prepare_gather(self):
        before = self.state("before-scoped-real-entry")
        self.save("scope-opening-inputs", self.parsed("OpeningInputs"))
        self.click("MapClick")
        self.click("StageClick")
        self.click("OldRoadClick")
        self.click("GatherClick")
        ready = self.wait(lambda: value if (value := self.parsed("Gathering")) and value["ready"]
                          and value["depart"]["hitOwnsCenter"] else None, "actual ready gathering", 70)
        self.save("scoped-real-ready-gathering", ready)
        current = self.state("scoped-ready-state")
        for field in ["passedStages", "fightReceipts", "items", "lastFight"]:
            assert current["save"].get(field) == before["save"].get(field), field
        return before, ready

    def cancel_gather(self, label):
        result = self.parsed("ClickGatheringBack")
        self.save(label + "-real-back-pointer", result)
        assert result["accepted"]
        town = self.wait(lambda: value if (value := self.state())["runtime"] is None and value["input"]
                         else None, "actual cancelled gather town return", 30)
        self.save(label + "-actual-town-return", town)
        assert not town["rooms"]
        return town

    @staticmethod
    def frozen_people(report):
        return {member["ownedHeroId"]: {key: value for key, value in member.items() if key != "slot"}
                for lane in report["formation"] for member in lane["members"]}

    @staticmethod
    def positions(report):
        return {member["ownedHeroId"]: (lane["number"], member["slot"])
                for lane in report["formation"] for member in lane["members"]}

    def formation_swaps(self):
        before, ready = self.prepare_gather()
        initial = ready["report"]
        frozen = self.frozen_people(initial)
        assert frozen[125]["equipmentIds"] != frozen[139]["equipmentIds"]
        assert frozen[125]["health"] != frozen[139]["health"]
        first = self.positions(initial)
        assert first[125][0] == first[139][0] and first[125][1] + 1 == first[139][1]
        for index, cross_lane in [(0, False), (1, True)]:
            current = self.parsed("Gathering")
            previous = self.positions(current["report"])
            pointer = self.parsed("ClickGatheringMember", 125)
            self.save("swap-" + str(index) + "-real-member-pointer", pointer)
            assert pointer["pointer"]["accepted"]
            pointer = self.parsed("ClickGatheringSwap")
            self.save("swap-" + str(index) + "-real-swap-pointer", pointer)
            assert pointer["pointer"]["accepted"] and pointer["selectedHero"] == 125
            next_ = self.wait(lambda: value if (value := self.parsed("Gathering"))
                and value["partyActions"] == ready["partyActions"] - index - 1 else None,
                "actual frozen-member swap", 20)
            self.save("swap-" + str(index) + "-actual-gathering", next_)
            assert next_["report"]["attemptId"] == initial["attemptId"]
            assert self.frozen_people(next_["report"]) == frozen
            current_positions = self.positions(next_["report"])
            assert (current_positions[125][0] != previous[125][0]) == cross_lane
            self.save("swap-" + str(index) + "-independent-report-ledger",
                      audit(next_["report"], self.parsed("OpeningInputs")))
            self.capture("swap-" + str(index) + "-actual-frame")
        swapped = self.state("after-two-real-swaps")
        for field in ["passedStages", "fightReceipts", "items", "blacksmith", "heroGold", "heroGoldById"]:
            assert swapped["save"].get(field) == before["save"].get(field), field
        town = self.cancel_gather("after-swaps")
        self.full_restart()
        self.load_observer()
        restarted = self.state("swaps-after-full-restart")
        assert restarted["save"]["deployment"] == swapped["save"]["deployment"]
        for field in ["passedStages", "fightReceipts", "items", "blacksmith", "heroGold", "heroGoldById"]:
            assert restarted["save"].get(field) == town["save"].get(field), field
        self.save("formation-swap-scoped-result", {"passed": True,
            "scope": "real same-lane and cross-lane swaps preserve frozen identity/HP/gear; actual cancel and persistent positions/restart only"})

    def frozen_external(self):
        before, ready = self.prepare_gather()
        initial = ready["report"]
        assert any(member["ownedHeroId"] == 139 for lane in initial["formation"] for member in lane["members"])
        ordinary = self.parsed("RequestDeploymentBoundary", 139, False)
        self.save("frozen-ordinary-request-rejected-busy", ordinary)
        assert self.state()["save"]["deployment"] == before["save"]["deployment"]
        external = self.parsed("ExternalDeploymentBoundary", 139, False)
        self.save("frozen-explicit-external-aggregate-change", external)
        assert external["result"] == "Applied"
        assert not any(row["ownedHeroId"] == 139 for row in external["after"]["deployment"]["slots"])
        assert external["report"] == initial
        assert self.parsed("Gathering")["report"] == initial
        for kind in ["duplicate", "nonowned", "lane", "slot"]:
            invalid = self.parsed("RejectMalformedFormationBoundary", kind)
            self.save("declared-malformed-formation-" + kind, invalid)
            assert invalid["accepted"] is False and invalid["before"] == invalid["after"]
        self.capture("frozen-report-unaffected-by-outside-membership")
        self.cancel_gather("external-freeze")
        self.save("frozen-external-scoped-result", {"passed": True,
            "scope": "ordinary busy request rejected; explicitly declared outside aggregate removal does not mutate the current frozen report; no fake player action or I01 claim"})

    def choose_real_card(self, hero):
        trade = next(row["Trade"] for row in rows("BlacksmithHero") if row["ID"] == hero)
        self.click(["TankClick", "CaptainClick", "RangerClick", "MageClick", "HealerClick"][trade])
        self.wait(lambda: any(row["heroId"] == hero and row["indexOwnsIdentity"]
            and row["button"]["hitOwnsCenter"] for row in self.deployment()["visibleCards"]),
            "actual filtered card identity/raycast", 20)
        result = self.parsed("ClickDeploymentHero", hero)
        self.save("real-card-" + str(hero) + "-" + str(time.monotonic_ns()), result)
        assert result["pointer"]["accepted"]

    def deployment_boundaries(self):
        self.open_deployment()
        baseline = self.state("deployment-boundaries-before")
        view = self.deployment("deployment-boundaries-actual-view")
        deployed = {row["ownedHeroId"] for row in view["savedDeployment"]["slots"]}
        assert len(deployed) == view["capacity"] == 4
        extras = [row["heroId"] for row in view["owned"] if row["eligible"] and row["heroId"] not in deployed]
        assert extras, "A genuine fifth owned hero is required; do not manufacture ownership."
        self.choose_real_card(extras[0])
        after = self.state("fifth-member-real-ui-rejected")
        self.assert_page_ledger_unchanged(baseline["save"], after["save"], "real-fifth-capacity-rejection")
        assert after["save"]["deployment"] == baseline["save"]["deployment"]
        self.capture("actual-capacity-four-and-next-locked")
        repeated = self.parsed("RequestDeploymentBoundary", 139, True)
        self.save("declared-duplicate-membership-request", repeated)
        self.assert_page_ledger_unchanged(after["save"], self.state()["save"], "duplicate-membership-rejected")
        missing = self.parsed("RequestDeploymentBoundary", 999999, True)
        self.save("declared-nonowned-membership-request", missing)
        self.assert_page_ledger_unchanged(after["save"], self.state()["save"], "nonowned-membership-rejected")
        pointer = self.parsed("ClickDeploymentRemove", 139)
        self.save("real-remove139-pointer", pointer)
        assert pointer["pointer"]["accepted"]
        removed = self.deployment("real139-immediate-removal")
        assert len(removed["savedDeployment"]["slots"]) == 3
        assert 139 not in {row["ownedHeroId"] for row in removed["savedDeployment"]["slots"]}
        self.choose_real_card(139)
        restored = self.deployment("real139-immediate-readmission")
        assert restored["savedDeployment"] == view["savedDeployment"]
        # Leaving an entire lane is allowed membership; the actual Gather must
        # then reject the incomplete battle instead of inventing a default hero.
        pointer = self.parsed("ClickDeploymentRemove", 129)
        self.save("real-remove-last-lane129-pointer", pointer)
        assert pointer["pointer"]["accepted"]
        incomplete = self.state("actual-missing-lane-before-gather")
        assert all(row["lane"] != 2 for row in incomplete["save"]["deployment"]["slots"])
        self.click("CloseClick")
        self.click("MapClick")
        time.sleep(.3)
        rejected = self.state("actual-incomplete-party-entry-rejected")
        if not rejected["input"]:
            self.click("StageClick")
            self.click("OldRoadClick")
            self.click("GatherClick")
            time.sleep(.3)
            rejected = self.state("actual-incomplete-party-gather-rejected")
        assert rejected["runtime"] is None
        for field in ["deployment", "items", "blacksmith", "passedStages", "fightReceipts", "assemblies"]:
            assert rejected["save"].get(field) == incomplete["save"].get(field), field
        self.capture("actual-incomplete-party-feedback")
        if not rejected["input"]:
            self.click("CloseClick")
        self.open_deployment()
        self.click("FastClick")
        fast = self.deployment("actual-fast-repair-of-incomplete-party")
        assert len(fast["savedDeployment"]["slots"]) == 4
        assert {row["lane"] for row in fast["savedDeployment"]["slots"]} == {1, 2, 3}
        self.click("CloseClick")
        self.end_recording()
        self.full_restart()
        self.load_observer()
        assert self.state()["save"]["deployment"] == fast["savedDeployment"]
        self.save("deployment-boundaries-scoped-result", {"passed": True,
            "scope": "actual fifth capacity rejection, duplicate/nonowned explicit request rejection, real leave/rejoin, actual missing-lane Gather rejection, real Fast and restart; other qualification fixtures remain separate"})

    def deployment_batch(self):
        self.begin_recording("real-deployment-capacity-and-return")
        self.deployment_boundaries()
        self.begin_recording("real-frozen-gathering-and-cancel")
        self.frozen_external()
        self.end_recording()
        self.save("deployment-merged-result", {"passed": True,
            "scope": "P04 full boundary/cancel/leave; P05 restart plus actual external roster freeze; P03 duplicate/nonowned/lane/slot/missing-party, qualification health/recovery cases remain"})

    def missing_and_freeze(self):
        self.begin_recording("real-missing-party-fast-and-return")
        before = self.state("actual-retained-missing-lane-input")
        assert all(row["lane"] != 2 for row in before["save"]["deployment"]["slots"])
        self.click("MapClick")
        self.click("StageClick")
        self.click("OldRoadClick")
        self.click("GatherClick")
        rejected = self.state("actual-missing-party-gather-rejected")
        assert rejected["runtime"] is None
        for field in ["deployment", "items", "blacksmith", "passedStages", "fightReceipts", "assemblies"]:
            assert rejected["save"].get(field) == before["save"].get(field), field
        self.capture("actual-missing-party-feedback")
        self.click("CloseClick")
        self.open_deployment()
        self.click("FastClick")
        fast = self.deployment("real-fast-restores-three-occupied-lanes")
        assert len(fast["savedDeployment"]["slots"]) == 4 and {row["lane"] for row in fast["savedDeployment"]["slots"]} == {1, 2, 3}
        self.click("CloseClick")
        self.end_recording()
        self.full_restart()
        self.load_observer()
        assert self.state()["save"]["deployment"] == fast["savedDeployment"]
        self.begin_recording("real-frozen-gathering-and-cancel")
        self.frozen_external()
        self.end_recording()
        self.save("missing-and-freeze-result", {"passed": True,
            "scope": "continues exact unchanged-candidate actual missing-party checkpoint after tool's early rejection assumption; actual Gather rejects, Fast/restart/cancel and outside roster freeze; prior capacity/leave steps are not repeated"})

    def fast_and_freeze(self):
        self.begin_recording("real-fast-deployment-and-return")
        self.open_deployment()
        self.click("FastClick")
        fast = self.deployment("real-fast-deployment")
        assert len(fast["savedDeployment"]["slots"]) == 4 and {row["lane"] for row in fast["savedDeployment"]["slots"]} == {1, 2, 3}
        self.click("CloseClick")
        self.end_recording()
        self.full_restart()
        self.load_observer()
        assert self.state()["save"]["deployment"] == fast["savedDeployment"]
        self.begin_recording("real-frozen-gathering-and-cancel")
        self.frozen_external()
        self.end_recording()
        self.save("fast-and-freeze-result", {"passed": True,
            "scope": "remaining actual Fast/restart/frozen external and malformed cases only; prior capacity/leave and actual missing-lane Gather rejection kept without replay"})

    def late_results(self):
        self.arguments.stage, self.arguments.speed, self.arguments.expected_win = 101002, 2, "yes"
        self.arguments.skip_restart = True
        self.battle()
        a = self.state("actual-A101002-returned")
        self.save("actual-A101002-preserved-report", a["save"]["lastFight"])
        attempt_a = self.call("PartyReviewObserver", "RetainCommittedAttempt")
        assert attempt_a == a["save"]["lastFight"]["attemptId"]
        self.arguments.stage = 101001
        self.battle()
        b = self.state("actual-B101001-returned")
        self.save("actual-B101001-preserved-report", b["save"]["lastFight"])
        assert b["save"]["lastFight"]["stageId"] == 101001
        assert b["save"]["lastFight"]["attemptId"] != attempt_a
        late = self.parsed("DeliverRetainedAttemptBoundary")
        self.save("actual-A-after-B-explicit-late-delivery", late)
        assert late["accepted"] is False and late["before"] == late["after"]
        assert late["after"]["lastFight"] == b["save"]["lastFight"]
        self.full_restart()
        self.load_observer()
        restarted = self.state("late-A-after-B-full-restart")
        for field in ["items", "passedStages", "fightReceipts", "lastFight", "deployment", "blacksmith"]:
            assert restarted["save"].get(field) == b["save"].get(field), field
        self.save("late-results-scoped-result", {"passed": True,
            "scope": "actual A101002 then B101001 complete/return, explicit actual staleA event+aggregate rejection, B retained through restart; actual stage1 current regression and A/B isolation"})

    def interruption(self):
        self.begin_recording("real-midbattle-exit-and-new-attempt")
        before, ready = self.prepare_gather()
        attempt_a = self.call("PartyReviewObserver", "RetainCurrentRuntimeBoundary")
        pointer = self.parsed("ClickDeparture")
        self.save("interruption-actual-departure-pointer", pointer)
        assert pointer["accepted"]
        started = self.wait(lambda: value if (value := self.state())["runtime"] and value["runtime"]["ready"]
                            else None, "actual rooms before mid-battle session exit", 80)
        self.save("actual-midbattle-before-session-exit", started)
        assert started["runtime"]["finished"] is False
        self.capture("actual-midbattle-before-session-exit")
        assert self.call("MiniwowSessionProbe", "Return").lower() == "true"
        self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true",
                       "actual normal ReturnToLogin teardown", 35)
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true",
                       "actual login reentry after interrupted fight", 35)
        returned = self.state("actual-midbattle-exit-reopened-home")
        assert returned["runtime"] is None and not returned["rooms"]
        for field in ["items", "passedStages", "fightReceipts", "lastFight", "blacksmith"]:
            assert returned["save"].get(field) == before["save"].get(field), field
        _, next_ready = self.prepare_gather()
        assert next_ready["report"]["attemptId"] != attempt_a
        late = self.parsed("DeliverRetiredCallbacksBoundary")
        self.save("real-retired-A-callbacks-against-current-B", late)
        assert late["beforeRuntime"] == late["afterRuntime"] != 0
        assert late["currentAttempt"] == next_ready["report"]["attemptId"]
        assert late["before"] == late["after"]
        self.cancel_gather("new-B-after-old-callbacks")
        self.end_recording()
        self.save("interruption-scoped-result", {"passed": True,
            "scope": "actual entered battle interrupted via normal session ReturnToLogin, no settlement; real new B owns gathering, retired A close/finish/load callbacks rejected; real B Back clears"})

    def load_fault(self):
        before = self.state("before-declared-model-load-fault")
        self.begin_recording("real-gather-declared-model-fault-and-recovery")
        self.click("MapClick")
        self.click("StageClick")
        self.click("OldRoadClick")
        injection = self.parsed("GatherWithModelFaultBoundary", 1, 1)
        self.save("declared-one-model-fault-after-real-gather", injection)
        recovered = self.wait(lambda: value if (value := self.state())["runtime"] is None and value["input"]
                              else None, "normal load-failure owner teardown and town input", 30)
        self.save("actual-invalid-model-fault-return", recovered)
        for field in ["items", "passedStages", "fightReceipts", "lastFight", "deployment", "blacksmith"]:
            assert recovered["save"].get(field) == before["save"].get(field), field
        errors = self.cli("console", "--type", "error", "--count", "80")
        self.save("expected-declared-model-fault-console", errors)
        assert errors["totalCount"] == errors["returnedCount"] and errors["totalCount"] > 0
        assert all("2147483647" in row["message"] or "model" in row["message"].lower() or "key was not present" in row["message"].lower()
            or ("IndexOutOfRangeException" in row["message"] and "BattlePassageView.BindPartyCards" in row["message"]
                and "FightRuntime.OnLoadUpdate" in row["message"]) for row in errors["entries"]), errors
        self.call("MiniwowUiAdaptationProbe", "ClearConsole")
        self.save("expected-injection-console-scope", {"reason": "Only preserved expected original invalid-model failure from explicitly authorized boundary is removed to establish new-attempt business baseline; normal errors never swallowed", "original": "expected-declared-model-fault-console.json"})
        _, ready = self.prepare_gather()
        assert ready["report"]["attemptId"] != injection["attemptId"]
        self.cancel_gather("new-attempt-after-model-fault")
        self.end_recording()
        self.save("load-fault-scoped-result", {"passed": True,
            "scope": "real Gather followed by one declared nonexistent model causes normal ownership-checked failure cleanup; no settlement; immediate real new gather succeeds and actual Back cancels; expected error preserved separately"})


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "observer", "protection", "input"]:
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--input-kind", choices=["natural-checkpoint", "declared-boundary-fixture"], required=True)
    parser.add_argument("--input-origin", required=True)
    parser.add_argument("--mode", choices=["formation-swaps", "frozen-external", "deployment-boundaries", "deployment-batch", "missing-and-freeze", "fast-and-freeze", "late-results", "interruption", "load-fault"], required=True)
    parser.add_argument("--run", action="store_true")
    args = parser.parse_args()
    if not args.run:
        print(json.dumps({"prepared": True, "unityOperated": False, "casesPassed": 0}))
        raise SystemExit(0)
    candidate = check_manifest(args.manifest)
    session = CaseSession(args)
    print(session.output, flush=True)
    try:
        session.save("candidate-before", candidate)
        session.save("console-prior-session", session.cli("console", "--type", "error", "--count", "80"))
        session.start()
        if args.mode == "load-fault":
            previous = session.cli("console", "--type", "error", "--count", "80")
            session.save("prior-declared-fault-console-before-new-run", previous)
            if previous["totalCount"]:
                assert previous["totalCount"] == previous["returnedCount"]
                assert all("IndexOutOfRangeException" in row["message"] and "BattlePassageView.BindPartyCards" in row["message"]
                    and "FightRuntime.OnLoadUpdate" in row["message"] for row in previous["entries"])
                session.call("MiniwowUiAdaptationProbe", "ClearConsole")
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
