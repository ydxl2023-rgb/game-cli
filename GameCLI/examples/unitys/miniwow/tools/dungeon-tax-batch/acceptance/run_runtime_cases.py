"""Actual final-candidate runtime checks from declared fixtures, never natural acquisition evidence."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import time
import traceback

HERE = Path(__file__).resolve().parent
specification = importlib.util.spec_from_file_location("runtime_dungeon_review", HERE / "run_natural.py")
module = importlib.util.module_from_spec(specification)
specification.loader.exec_module(module)


class RuntimeCases(module.DungeonReview):
    def install(self, fixture):
        if self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() != "true":
            self.return_login("next explicitly isolated runtime fixture")
        self.arguments.input = Path(fixture["path"])
        self.arguments.input_sha = fixture["fixtureSha256"]
        self.arguments.input_origin = fixture["kind"] + "; original source " + fixture["sourceSha256"]
        assert hashlib.sha256(self.arguments.input.read_bytes()).hexdigest() == self.arguments.input_sha
        self.save(self.stamp("fixture-exact-input-provenance"), fixture)
        self.install_exact_input()

    def preview(self):
        self.close_pages()
        before = self.state(self.stamp("fixture-before-original-entry"))
        self.click("MapClick")
        self.native_click("BattleRandomMapCellView")
        self.wait(lambda: any(page["type"] == "BattleRandomEntranceView" for page in self.dungeon()["pages"]),
            "actual random popup", 30)
        time.sleep(2.25)
        page = self.dungeon(self.stamp("stable-original-entry"))
        assert page["saved"]["items"] == before["save"]["items"]
        self.capture(self.stamp("stable-original-entry"))
        owner = next(row for row in page["pages"] if row["type"] == "BattleRandomEntranceView")
        gather = next(row for row in owner["buttons"] if "Gather" in row["name"] or row["name"] == "BattleBtn")
        return before, gather["name"]

    def gather(self):
        before, name = self.preview()
        self.native_click("BattleRandomEntranceView", name)
        ready = self.wait(lambda: value if (value := self.parsed("Gathering")) and value["ready"]
            and value["depart"]["hitOwnsCenter"] else None, "actual paid random assembly", 80)
        paid = self.state(self.stamp("paid-assembly"))
        assert paid["save"]["items"].get("83008", 0) == before["save"]["items"].get("83008", 0) - 1
        self.save(self.stamp("frozen-independent-audit"), module.audit(ready["report"]))
        return before, paid, ready

    @staticmethod
    def frozen_enemies(report):
        return [[lane["id"], [[room["waveId"], room["enemies"]] for room in lane["encounters"]]]
            for lane in report["formation"]]

    def actual_play(self, expected_win=None, swap=False, expected_winning_lanes=None):
        self.begin_recording(self.stamp("declared-runtime-entry-through-tax"))
        before, paid, ready = self.gather()
        report = ready["report"]
        if swap:
            self.save(self.stamp("actual-swap-member-pointer"), self.parsed("ClickGatheringMember", 125))
            pointer = self.parsed("ClickGatheringSwap")
            self.save(self.stamp("actual-swap-pointer"), pointer)
            assert pointer["pointer"]["accepted"]
            swapped = self.wait(lambda: value if (value := self.parsed("Gathering"))
                and value["partyActions"] == ready["partyActions"] - 1 else None, "actual native swap", 25)
            assert swapped["report"]["attemptId"] == report["attemptId"]
            assert swapped["report"]["taxRate"] == report["taxRate"]
            assert self.frozen_enemies(swapped["report"]) == self.frozen_enemies(report)
            assert self.state()["save"]["items"] == paid["save"]["items"]
            self.save(self.stamp("after-swap-independent-audit"), module.audit(swapped["report"]))
            report = swapped["report"]
            paid = self.state(self.stamp("actual-post-swap-paid-before-income"))
        self.save(self.stamp("actual-departure-pointer"), self.parsed("ClickDeparture"))
        self.wait(lambda: (value := self.state())["runtime"] and value["runtime"]["ready"], "actual room readiness", 80)
        frozen = self.parsed("Report")
        self.click("ContinueClick")
        assert self.state()["runtime"]["speed"] == 2
        assert self.parsed("Report") == frozen
        self.wait(lambda: (value := self.state())["runtime"] and value["runtime"]["finished"], "actual resolved terminal", 600)
        terminal = self.state(self.stamp("actual-runtime-terminal"))
        settled = terminal["save"]["lastFight"]
        self.save(self.stamp("actual-committed-random-report"), settled)
        assert settled["attemptId"] == report["attemptId"]
        if expected_win is not None:
            assert settled["won"] == expected_win
        if expected_winning_lanes is not None:
            self.save(self.stamp("declared-outcome-parameter-reached"), {
                "expectedWinningLanes": expected_winning_lanes,
                "actualWinningLanes": sum(bool(lane["won"]) for lane in settled["formation"]),
                "outcomeChosenOrRetried": False})
            assert sum(bool(lane["won"]) for lane in settled["formation"]) == expected_winning_lanes
        self.save(self.stamp("actual-independent-conserved-terminal"), module.audit(settled, paid["save"], terminal["save"]))
        time.sleep(3.5)
        self.capture(self.stamp("actual-terminal-visible"))
        self.click("ContinueClick")
        self.wait(lambda: self.state()["runtime"] is None and self.state()["input"], "actual Home return", 45)
        if terminal["save"]["tax"]["entries"]:
            self.wait(lambda: not [row for row in self.dungeon()["saved"]["tax"]["entries"].values()
                if row["tax"] > 0 and not row["submitted"]], "all actual hero tax-point submissions", 180)
            self.click("TaskClick")
            self.native_click("UIHomeTax", "ReportClick")
            self.wait(lambda: any(page["type"] == "UIHomeTaxReport" for page in self.dungeon()["pages"]), "actual report", 30)
            self.dungeon(self.stamp("actual-report"))
            self.capture(self.stamp("actual-report"))
            self.native_click("UIHomeTaxReport", "CloseClick")
            pointer = self.native_click("UIHomeTax", "ReceiveButton")
            self.save(self.stamp("actual-independent-tax-collection"), module.tax_collection(
                pointer["economicBefore"], pointer["economicAfter"], pointer["collectionAmount"]))
            self.close_pages()
        self.claim_event()
        baseline = json.loads(self.call("TaskRewardFlowReviewObserver", "Snapshot"))
        self.reward_idle(self.stamp("actual-natural-reward-cleanup"), set(), baseline["rootPermanentChildren"])
        self.console(self.stamp("actual-original-play-console"))
        self.checkpoint(self.stamp("actual-runtime-final"))
        self.end_recording()
        return settled

    def finish_settled_tax(self):
        self.begin_recording(self.stamp("actual-retained-terminal-tax-and-event-continuation"))
        before = self.state(self.stamp("retained-terminal-loaded-without-new-battle"))
        assert before["runtime"] is None and before["save"]["lastFight"]["mode"] == 1
        self.wait(lambda: not [row for row in self.dungeon()["saved"]["tax"]["entries"].values()
            if row["tax"] > 0 and not row["submitted"]], "retained actual winning heroes reach original tax points", 180)
        self.click("TaskClick")
        self.native_click("UIHomeTax", "ReportClick")
        self.wait(lambda: any(page["type"] == "UIHomeTaxReport" for page in self.dungeon()["pages"]), "actual retained report", 30)
        self.capture(self.stamp("retained-terminal-actual-tax-report"))
        self.native_click("UIHomeTaxReport", "CloseClick")
        pointer = self.native_click("UIHomeTax", "ReceiveButton")
        self.save(self.stamp("retained-terminal-independent-tax-collection"), module.tax_collection(
            pointer["economicBefore"], pointer["economicAfter"], pointer["collectionAmount"]))
        self.close_pages()
        self.claim_event()
        baseline = json.loads(self.call("TaskRewardFlowReviewObserver", "Snapshot"))
        self.reward_idle(self.stamp("retained-terminal-natural-reward-cleanup"), set(), baseline["rootPermanentChildren"])
        self.console(self.stamp("retained-terminal-original-play-console"))
        self.checkpoint(self.stamp("retained-terminal-actual-claimed"))
        self.end_recording()

    def cancellation(self):
        self.begin_recording(self.stamp("actual-paid-cancel-no-refund"))
        before, paid, ready = self.gather()
        retained = self.call("PartyReviewObserver", "RetainCurrentRuntimeBoundary")
        assert retained == ready["report"]["attemptId"]
        returned = self.cancel_gather(self.stamp("actual-random-cancel"))
        event = returned["save"]["explore"]["randomEvents"][ready["report"]["eventId"]]
        assert event["status"] in [0, "Available"]
        for name in ["items", "heroGold", "heroGoldById", "tax", "fightReceipts", "lastFight"]:
            assert returned["save"].get(name) == paid["save"].get(name), name
        _, paid_b, ready_b = self.gather()
        assert ready_b["report"]["attemptId"] != retained
        late = self.parsed("DeliverRetiredCallbacksBoundary")
        self.save(self.stamp("actual-retired-A-against-current-random-B"), late)
        assert late["beforeRuntime"] == late["afterRuntime"] != 0
        assert late["currentAttempt"] == ready_b["report"]["attemptId"]
        assert late["before"] == late["after"]
        returned = self.cancel_gather(self.stamp("actual-random-B-after-stale-A"))
        for name in ["items", "heroGold", "heroGoldById", "tax", "fightReceipts", "lastFight"]:
            assert returned["save"].get(name) == paid_b["save"].get(name), name
        self.console(self.stamp("cancel-original-play-console"))
        self.end_recording()
        self.return_login("paid cancellation before complete restart")
        self.full_restart()
        self.load_observer()
        restarted = self.state(self.stamp("paid-cancel-full-restart"))
        for name in ["items", "heroGold", "heroGoldById", "tax", "fightReceipts", "lastFight"]:
            assert restarted["save"].get(name) == returned["save"].get(name), name
        self.save(self.stamp("paid-cancel-scoped-result"), {"passed": True, "noRefund": True,
            "actualCancellationAndRestart": True, "naturalSourceEvidence": False})

    def insufficient(self):
        self.begin_recording(self.stamp("actual-no-horn"))
        before, name = self.preview()
        assert before["save"]["items"].get("83008", 0) == 0
        self.native_click("BattleRandomEntranceView", name)
        time.sleep(1)
        after = self.state(self.stamp("actual-no-horn-rejected"))
        assert after["runtime"] is None
        for name in ["items", "heroGold", "heroGoldById", "tax", "fightReceipts", "lastFight", "assemblies"]:
            assert after["save"].get(name) == before["save"].get(name), name
        self.close_pages()
        self.console(self.stamp("no-horn-original-play-console"))
        self.end_recording()

    def paid_model_failure(self):
        self.begin_recording(self.stamp("actual-paid-model-failure-no-refund"))
        before, paid, ready = self.gather()
        injection = json.loads(self.call("DungeonTaxReviewObserver", "FaultPaidMemberModel"))
        self.save(self.stamp("declared-paid-render-model-fault"), injection)
        self.save(self.stamp("actual-departure-with-declared-model-fault"), self.parsed("ClickDeparture"))
        returned = self.wait(lambda: value if (value := self.state())["runtime"] is None and value["input"]
            else None, "actual paid rendering failure cleans its runtime and native rooms", 45)
        for key in ["items", "tax", "heroGold", "heroGoldById", "fightReceipts", "lastFight"]:
            assert returned["save"].get(key) == paid["save"].get(key), key
        event = returned["save"]["explore"]["randomEvents"][ready["report"]["eventId"]]
        assert event["status"] in [0, "Available"]
        errors = self.cli("console", "--type", "error", "--count", "100")
        self.save(self.stamp("declared-model-fault-original-console"), errors)
        assert errors["totalCount"] > 0 and errors["returnedCount"] == errors["totalCount"]
        assert all("2147483647" in row["message"] or "model" in row["message"].lower()
            or "key was not present" in row["message"].lower() for row in errors["entries"]), errors
        self.call("MiniwowUiAdaptationProbe", "ClearConsole")
        self.save(self.stamp("expected-fault-console-preserved-before-recovery"), {
            "onlyExpectedDeclaredFaultCleared": True, "normalBusinessErrorsSwallowed": False})
        _, _, recovered = self.gather()
        assert recovered["report"]["attemptId"] != injection["attemptId"]
        self.cancel_gather(self.stamp("actual-immediate-new-attempt-after-model-failure"))
        self.console(self.stamp("model-failure-recovery-original-play-console"))
        self.end_recording()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "inputs"]:
        parser.add_argument("--" + name, required=True, type=Path)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--execute", action="store_true")
    parser.add_argument("--skip-seven-tax22", action="store_true",
        help="Reuse actual same-candidate natural seven-member tax22 wins instead of repeating that parameter.")
    parser.add_argument("--skip-no-horn", action="store_true",
        help="Continue remaining declared parameters after separately retained actual no-horn evidence.")
    parser.add_argument("--only-failures", action="store_true")
    parser.add_argument("--settled-continuation", type=Path)
    parser.add_argument("--settled-sha")
    args = parser.parse_args()
    assert hashlib.sha256(args.manifest.read_bytes()).hexdigest() == args.manifest_sha
    inputs = {row["name"]: row for row in json.loads(args.inputs.read_text(encoding="utf-8"))}
    for value in inputs.values():
        assert hashlib.sha256(Path(value["path"]).read_bytes()).hexdigest() == value["fixtureSha256"]
    if not args.execute:
        print(json.dumps({"offlineOnly": True, "unityOperated": False, "naturalSourceEvidence": False}))
        return
    args.fresh = False
    args.mode = "dungeon-runtime-declared-boundaries"
    args.input_kind = "declared-boundary-fixture"
    args.stage = 201001
    args.speed = 2
    args.expected_win = "observe"
    args.height = 1920
    args.safe_area = False
    args.record_video = False
    args.skip_restart = True
    review = RuntimeCases(args)
    print(review.output, flush=True)
    try:
        review.save("candidate-before", module.check_manifest(args.manifest))
        review.start()
        review.load_observer()
        if args.settled_continuation:
            assert hashlib.sha256(args.settled_continuation.read_bytes()).hexdigest() == args.settled_sha
            review.install({"path": str(args.settled_continuation), "fixtureSha256": args.settled_sha,
                "kind": "exact retained real terminal continuation, never replays the committed fight",
                "sourceSha256": args.settled_sha})
            review.finish_settled_tax()
        operations = [
            ("six-no-horn", lambda: review.insufficient()),
            ("six-tax21", lambda: review.cancellation()),
            ("six-tax21", lambda: review.paid_model_failure()),
            ("six-tax21", lambda: review.actual_play(swap=True)),
            ("three-low-health-real-failure", lambda: review.actual_play(expected_win=False)),
            ("one-strong-lane-real-failure", lambda: review.actual_play(expected_win=False, expected_winning_lanes=1)),
        ]
        if not args.skip_seven_tax22:
            operations.append(("seven-tax22", lambda: review.actual_play()))
        if args.skip_no_horn:
            operations = operations[1:]
        if args.only_failures:
            operations = [operation for operation in operations if operation[0] in [
                "three-low-health-real-failure", "one-strong-lane-real-failure"]]
        installed = None
        for name, operation in operations:
            if installed != name:
                review.install(inputs[name])
                installed = name
            else:
                owners = json.loads(review.call("DungeonTaxReviewObserver", "FightLifecycle"))
                assert not owners["registered"] and not owners["instances"]
                review.save(review.stamp("continue-actual-prior-case-without-refill"), review.state())
            operation()
        archive_root = module.ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance"
        for index, path in enumerate([
            archive_root / "candidate02-boundary-inputs/actual-legacy3-report.json",
            archive_root / "candidate02-boundary-inputs/actual-legacy4-report.json",
            archive_root / "20261206-110334-party-natural-fixed-battle/actual-committed-report.json",
            archive_root / "20261206-111052-party-natural-fixed-battle/actual-committed-report.json",
        ]):
            value = json.loads(review.call("FixedBattleReviewObserver", "ArchiveRoundTrip", str(path.resolve())))
            value["sourceSha256"] = hashlib.sha256(path.read_bytes()).hexdigest()
            review.save("actual-archive-roundtrip-" + str(index), value)
            assert all(value[key] for key in ["oldFieldsPreserved", "canonicalCaptureEqual",
                "playbackDefinitionsPresent", "liveAggregateUnchanged"])
        review.console("legacy-current-play-console")
        review.save("runtime-scoped-result", {"passed": True, "naturalSourceEvidence": False,
            "actualRuntimeCases": ["real-three-low-health-failure", "real-one-winning-lane-overall-failure"] if args.only_failures else
                ([] if args.skip_no_horn else ["no-horn"]) + ["paid-cancel-full-restart", "paid-model-failure-and-recovery",
                "six-tax21-swap-speed", "real-three-low-health-failure", "real-one-winning-lane-overall-failure"],
            "continuedExistingSettlementWithoutReplay": bool(args.settled_continuation),
            "sevenTax22RepeatedHere": not args.skip_seven_tax22})
    except BaseException:
        review.save("failure", {"traceback": traceback.format_exc()})
        try:
            review.console("failure-original-play-console")
            review.state("failure-original-business-state")
        except BaseException:
            review.save("failure-diagnostic", {"traceback": traceback.format_exc()})
        raise
    finally:
        review.end_recording()
        review.restore_latest()
        review.save("candidate-after", module.check_manifest(args.manifest))
        review.save("full-native-after", module.namespace())
        review.save("final-editor-status", review.cli("run", "status"))


if __name__ == "__main__":
    main()
