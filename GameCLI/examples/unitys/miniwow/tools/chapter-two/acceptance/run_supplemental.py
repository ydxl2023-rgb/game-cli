"""Independent fault, cancellation and duplicate cases from retained natural checkpoints."""
from pathlib import Path
import argparse
import json
import time
from run_boundaries import BoundaryReview


class SupplementalReview(BoundaryReview):
    def driver(self, method, *arguments):
        return json.loads(self.call("ChapterTwoBoundaryDriver", method, *arguments))

    def income(self):
        def change(village):
            if self.args.case == "income-service":
                # Isolated patient setup only: service payment and collection remain production actions.
                village["recovery"] = 0
                village["healthPercent"] = 25
                village["healingEndTicks"] = 0
                village["innRestEndTicks"] = 0
                village["heroGold"] = max(village["heroGold"], 1000)
                goods = json.loads((Path(__file__).resolve().parents[3] /
                                   "client/Assets/Data/Jsons/Excels/HomeBuildingGoodsConfig.bytes").read_text(encoding="utf-8-sig"))
                product = goods["data"]["600180011"]["ProductID"]
                village["items"][str(product)] = max(1, village["items"].get(str(product), 0))
                patient_dispatch = village["explore"]["dispatches"].get(str(village["heroId"]))
                if patient_dispatch:
                    patient_dispatch["phase"] = 0
                    patient_dispatch["stamina"] = 0
                    patient_dispatch["pendingStamina"] = 0
                    patient_dispatch["endTicks"] = 0
        initial = self.launch(self.args.fixture, change if self.args.case == "income-service" else None)
        mode = {"income-service": "ServiceDuringIncome", "income-cancel": "ExitDuringIncome",
                "income-wrong": "WrongIncomeRequest"}[self.args.case]
        self.call("ChapterTwoBoundaryDriver", "Arm", mode)
        self.click("TaskClick")
        event = self.wait(lambda: (value if (value := self.driver("Read"))["events"] else None),
                          "real captured income boundary", timeout=90)
        self.save("captured-income-boundary", event)
        assert not any("error" in item for item in event["events"]), event
        captured = event["events"][0]["amount"]
        assert captured == initial["save"]["hospitalRevenue"] > 0
        if self.args.case == "income-cancel":
            self.wait(lambda: self.reliability("LoginReady").lower() == "true", "normal cancellation returned Login")
            self.call("MiniwowSessionProbe", "ClickStart")
            self.wait(lambda: self.reliability("HomeReady").lower() == "true", "Home after cancelled income")
            after = self.state("cancelled-income-before-retry")
            assert after["save"]["items"] == initial["save"]["items"]
            assert after["save"]["hospitalRevenue"] == captured
            assert after["save"]["hospitalCollections"] == initial["save"]["hospitalCollections"]
            assert after["status"] == "Active"
            self.restart("income-cancelled-before-submit")
            self.click("TaskClick")
            after = self.completed(60212)
            assert after["save"]["items"]["70001"] == initial["save"]["items"]["70001"] + captured
            assert after["save"]["hospitalRevenue"] == 0
        else:
            after = self.completed(60212)
            self.save("actual-income-after-submit", after)
            assert after["save"]["items"]["70001"] == initial["save"]["items"]["70001"] + captured
            assert after["save"]["hospitalCollections"] == initial["save"]["hospitalCollections"] + 1
            if self.args.case == "income-wrong":
                observed = event["events"][0]
                assert observed["before"] == observed["after"], observed
                assert after["save"]["hospitalRevenue"] == 0
            else:
                self.wait(lambda: self.state()["save"]["hospitalRevenue"] > 0,
                          "actual new paid service income survives old collection", timeout=30)
                after = self.state("new-paid-service-preserved")
                paid = initial["save"]["heroGold"] - after["save"]["heroGold"]
                assert paid == after["save"]["hospitalRevenue"] > 0
                assert after["save"]["recovery"] in (2, 3)
                self.restart("new-income-after-old-collection")
                self.save("normal-hospital-visit-after-completed-task", self.driver("VisitHospital"))
                self.wait(lambda: self.state()["save"]["hospitalCollections"] == initial["save"]["hospitalCollections"] + 2,
                          "hospital continues collecting after task already complete")
                again = self.state("actual-second-independent-collection")
                assert again["save"]["items"]["70001"] == after["save"]["items"]["70001"] + paid
                assert again["save"]["hospitalRevenue"] == 0
        self.visual("income-boundary-result")
        self.call("ChapterTwoBoundaryDriver", "Stop")

    def duplicate_call(self):
        self.launch(self.args.fixture)
        self.first_call()
        self.click("DrawClick")
        before = self.completed(60219)
        duplicate = self.driver("DuplicateCall")
        assert duplicate["before"] == duplicate["after"], duplicate
        self.save("actual-duplicate-call-intention", duplicate)
        self.click("ResultCloseClick")
        repeated = self.driver("DuplicateCall")
        assert repeated["before"] == repeated["after"], repeated
        self.save("after-result-duplicate-call-intention", repeated)
        after = self.state("repeat-call-unchanged")
        assert after["save"]["items"] == before["save"]["items"]
        assert after["save"]["recruit"]["heroes"] == before["save"]["recruit"]["heroes"]
        assert after["save"]["recruit"]["regularCount"] == 1
        self.visual("repeat-call-feedback")

    def stage(self):
        initial = self.launch(self.args.fixture)
        for name in ("MapClick", "StageClick", "SelectClick" if self.args.case == "stage-wrong-stage" else "OldRoadClick"):
            self.click(name)
        if self.args.case == "stage-wrong-stage":
            self.click("GatherClick")
            self.wait(lambda: self.call("MiniwowIncomeRecruitProbe", "IsButtonReady", "DepartClick").lower() == "true",
                      "actual first-stage deployment controls ready")
            source = json.loads(self.call("MiniwowIncomeRecruitProbe", "ObserveAssembly"))
            self.save("actual-wrong-stage-gathering", source)
            assert source["stageId"] == 101001
            before_close = self.state("first-stage-does-not-complete-old-road")
            assert before_close["tracked"] == 60220 and before_close["status"] == "Active"
            assert "101002" not in before_close["save"]["assemblies"]
            assert before_close["save"]["items"] == initial["save"]["items"]
            assert before_close["save"]["passedStages"] == initial["save"]["passedStages"]
            self.click("GatherBack")
            self.wait(lambda: not self.observe()["active"], "closed first-stage assembly without fighting")
            self.visual("wrong-stage-remains-active")
            return
        if self.args.case == "stage-cancel":
            cancelled = self.driver("CancelGatherBeforeReady")
            self.save("actual-cancel-before-ready", cancelled)
            assert json.loads(cancelled["remembered"])["wasLoading"], cancelled
        elif self.args.case == "stage-load-fail":
            self.reliability("ArmFightLoadFailure")
            clicked = self.call("MiniwowChapterProbe", "ClickButton", "GatherClick").lower() == "true"
            self.save("actual-gather-with-explicit-load-fault", {"pointerAccepted": clicked, "expectedInjectedError": True})
            assert clicked
            self.wait(lambda: not self.observe()["active"], "actual failed gathering load retired", timeout=45)
            self.reliability("DisarmFightLoadFailure")
        elif self.args.case == "stage-model-fail":
            self.save("invalid-model-real-attempt", self.call("MiniwowBattleSessionProbe", "InvalidEntranceModel"))
            self.wait(lambda: not self.observe()["active"], "actual failed model retired", timeout=45)
        time.sleep(.8)
        failed = self.state("failed-or-cancelled-gather")
        for name in ("assemblies", "passedStages", "items", "lastFight"):
            assert failed["save"][name] == initial["save"][name], name
        assert failed["status"] == "Active" and failed["tracked"] == 60220
        injected = self.cli("console", "--type", "error", "--count", "100")
        self.save("injected-failure-console", injected)
        if self.args.case != "stage-cancel":
            assert injected["totalCount"] > 0, "The explicit injected fault produced no diagnostic."
            self.call("MiniwowUiAdaptationProbe", "ClearConsole")
        for name in ("MapClick", "StageClick", "OldRoadClick"):
            self.click(name)
        self.click("GatherClick")
        valid = self.completed(60220)
        assert len(valid["save"]["assemblies"]["101002"]) == 1
        if self.args.case == "stage-cancel":
            late = json.loads(self.call("MiniwowBattleSessionProbe", "LateEntrance"))
            self.save("old-callbacks-after-new-gather", late)
            assert late["retained"] and late["contextBound"], late
            assert self.state()["save"]["assemblies"] == valid["save"]["assemblies"]
        assert 101002 not in valid["save"]["passedStages"]
        assert valid["save"]["lastFight"] == initial["save"]["lastFight"]
        self.visual("retry-valid-assembly")

    def dialogue_cancel(self):
        self.launch(self.args.fixture)
        self.click("TaskClick")
        self.completed(60212)
        self.second_claim(60212)
        self.task(60217)
        self.click("TaskClick")
        self.wait(lambda: "ContinueClick" in self.names(), "actual brother conversation before acknowledgement")
        before = self.state("unacknowledged-brother-dialogue")
        self.visual("unacknowledged-original-3032")
        assert before["tracked"] == 60217 and before["status"] == "Active"
        self.call("MiniwowSessionProbe", "Return")
        self.wait(lambda: self.reliability("LoginReady").lower() == "true", "cancelled dialogue closes with Home")
        closed = json.loads(self.call("ChapterTwoObserver", "Snapshot"))
        self.save("dialogue-cancelled-clean-login", closed)
        assert all(widget["count"] == 0 for widget in closed["widgets"])
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait(lambda: self.reliability("HomeReady").lower() == "true", "Home restored after dialogue cancellation")
        after = self.state("brother-cancel-relogin")
        assert after["tracked"] == 60217 and after["status"] == "Active"
        for key in ("recruit", "items", "receipts", "hospitalCollections"):
            assert before["save"][key] == after["save"][key], key
        self.second_conversation(60217)
        self.second_claim(60217)
        self.task(60218)
        self.click("TaskClick")
        self.wait(lambda: "ContinueClick" in self.names(), "actual source3029 before acknowledgement")
        before = self.state("unacknowledged-3029")
        self.call("MiniwowSessionProbe", "Return")
        self.wait(lambda: self.reliability("LoginReady").lower() == "true", "cancelled whistle dialogue")
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait(lambda: self.reliability("HomeReady").lower() == "true", "Home after whistle dialogue cancellation")
        after = self.state("whistle-dialogue-cancel-relogin")
        assert after["tracked"] == 60218 and after["status"] == "Active"
        assert after["save"]["recruit"] == before["save"]["recruit"]
        assert after["save"]["items"] == before["save"]["items"]
        self.visual("cancelled-dialogue-no-completion")

    def other_building(self):
        initial = self.launch(self.args.fixture)
        assert initial["save"]["hospitalRevenue"] > 0
        self.save("normal-inn-visit-intent", self.driver("VisitResident", 60017))
        self.wait(lambda: any(widget["type"] == "UIInn" and widget["count"] == 1
                  for widget in json.loads(self.call("ChapterTwoObserver", "Snapshot"))["widgets"]),
                  "real inn opened by its normal resident route", timeout=90)
        after = self.state("wrong-building-with-real-hospital-income")
        assert after["tracked"] == 60212 and after["status"] == "Active"
        for key in ("hospitalRevenue", "hospitalCollections", "items", "receipts"):
            assert after["save"][key] == initial["save"][key], key
        self.visual("actual-inn-does-not-collect-hospital-income")

    def reward_duplicates(self):
        before = self.launch(self.args.fixture)
        assert before["chapter"] == 3 and before["tracked"] == 60321
        for attempt in range(2):
            result = self.driver("DuplicateSecondClaims")
            assert result["before"] == result["after"], result
            self.save("actual-five-duplicate-reward-requests-" + str(attempt), result)
        after = self.state("all-rewards-remain-once-at-third-chapter-entry")
        for key in ("items", "receipts", "assemblies", "passedStages", "recruit"):
            assert before["save"][key] == after["save"][key], key
        assert after["tracked"] == 60321 and after["chapter"] == 3
        self.visual("duplicate-rewards-no-third-chapter-execution")

    def lifecycle(self):
        initial = self.launch(self.args.fixture)
        self.click("TaskClick")
        self.wait(lambda: "ContinueClick" in self.names(), "source call conversation before modal loading")
        raced = self.driver("SkipDialogueAndReturn")
        self.save("real-call-loading-then-return", raced)
        assert raced["accepted"] and raced["callInstances"] == 0 and raced["callLoading"], raced
        self.wait(lambda: self.reliability("LoginReady").lower() == "true", "Login after call load cancellation")
        time.sleep(1)
        closed = json.loads(self.call("ChapterTwoObserver", "Snapshot"))
        self.save("cancelled-call-load-no-late-modal", closed)
        assert all(widget["count"] == 0 for widget in closed["widgets"])
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait(lambda: self.reliability("HomeReady").lower() == "true", "Home after call load cancellation")
        after = self.state("call-load-cancelled-unchanged")
        assert after["save"]["items"] == initial["save"]["items"]
        assert after["save"]["recruit"] == initial["save"]["recruit"]
        for attempt in range(2):
            self.first_call()
            self.visual("call-reopened-" + str(attempt))
            snapshot = json.loads(self.call("ChapterTwoObserver", "Snapshot"))
            assert next(widget for widget in snapshot["widgets"] if widget["type"] == "UIRecruitCall")["count"] == 1
            self.click("CloseClick")
            self.wait(lambda: not any(widget["type"] == "UIRecruitCall" and widget["count"]
                      for widget in json.loads(self.call("ChapterTwoObserver", "Snapshot"))["widgets"]),
                      "explicit call close releases its modal")
        self.first_call()
        unpaid = self.state("unpaid-call-before-full-interruption")
        restored = self.restart("unpaid-call-full-interruption")
        assert restored["save"]["items"] == unpaid["save"]["items"]
        assert restored["save"]["recruit"] == unpaid["save"]["recruit"]
        self.first_call()
        self.click("DrawClick")
        committed = self.completed(60219)
        self.call("MiniwowSessionProbe", "Return")
        self.wait(lambda: self.reliability("LoginReady").lower() == "true", "Login with durable result pending")
        closed_result = json.loads(self.call("ChapterTwoObserver", "Snapshot"))
        self.save("result-login-has-no-residual-modal", closed_result)
        assert all(widget["count"] == 0 for widget in closed_result["widgets"])
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait(lambda: self.reliability("HomeReady").lower() == "true", "Home and result reconstructed")
        self.wait(lambda: "ResultCloseClick" in self.names(), "one reconstructed pending result")
        after = self.state("call-result-return-login-restored")
        assert after["save"]["items"] == committed["save"]["items"]
        assert after["save"]["recruit"] == committed["save"]["recruit"]
        actual_result = json.loads(self.call("ChapterTwoObserver", "Snapshot"))
        assert next(widget for widget in actual_result["widgets"] if widget["type"] == "UIRecruitCall")["count"] == 1
        self.visual("single-durable-result-after-relogin")

    def run(self):
        with self.protected_case(self.args.case):
            if self.args.case == "income-other-building":
                self.other_building()
            elif self.args.case.startswith("income-"):
                self.income()
            elif self.args.case == "call-duplicate":
                self.duplicate_call()
            elif self.args.case == "dialogue-cancel":
                self.dialogue_cancel()
            elif self.args.case == "reward-duplicate":
                self.reward_duplicates()
            elif self.args.case == "lifecycle":
                self.lifecycle()
            else:
                self.stage()
            self.console_zero("supplement-before-stop")
        self.console_zero("supplement-after-stop")
        self.save("scoped-result", {"passed": True, "case": self.args.case,
                  "naturalMainRoute": False, "wholeAcceptanceComplete": False})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest", "protection", "output", "observer", "fixture"):
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--opening-observer", type=Path)
    parser.add_argument("--case", choices=("income-service", "income-cancel", "income-wrong", "call-duplicate",
                                         "stage-cancel", "stage-load-fail", "stage-model-fail", "dialogue-cancel",
                                         "stage-wrong-stage", "income-other-building", "reward-duplicate", "lifecycle"), required=True)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    if not args.execute:
        raise SystemExit("Execute only after a frozen independent reviewer handoff.")
    SupplementalReview(args).run()


if __name__ == "__main__":
    main()
