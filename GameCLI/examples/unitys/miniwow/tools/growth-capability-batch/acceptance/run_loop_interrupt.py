"""Actual precommit Return with separate detached deadline/recall checks; no battle or material grant."""
import json
import hashlib
from run_growth import GrowthReview, main, ROOT
from audit_loop import audit


class InterruptReview(GrowthReview):
    def chain(self):
        self.arguments.input_kind = "actual-service-result-after-declared-patient-no-exploration-fields-granted"
        self.install_exact_input()
        archive_root = ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance"
        for index, name in enumerate(["candidate02-boundary-inputs/actual-legacy3-report.json",
                "candidate02-boundary-inputs/actual-legacy4-report.json",
                "20261206-110334-party-natural-fixed-battle/actual-committed-report.json",
                "20261206-111052-party-natural-fixed-battle/actual-committed-report.json"]):
            path = archive_root / name
            compatibility = json.loads(self.call("FixedBattleReviewObserver", "ArchiveRoundTrip", str(path)))
            compatibility["sourceSha256"] = hashlib.sha256(path.read_bytes()).hexdigest()
            self.save("current-legacy-report-compatibility-" + str(index), compatibility)
            assert compatibility["oldFieldsPreserved"] and compatibility["canonicalCaptureEqual"]
            assert compatibility["playbackDefinitionsPresent"] and compatibility["liveAggregateUnchanged"]
        recorded = ROOT / ("client/Library/GameCLI/MultiPartyBattle/acceptance/"
            "20261207-190742-party-growth-hospital-level2-service-hero139/retained-actual-executing-observation.json")
        facts = json.loads(self.call("GrowthBoundaryObserver", "DispatchRules", str(recorded.resolve())))
        self.save("declared-recorded-dispatch-deadline-replay-and-recall-boundaries", facts)
        assert facts["originalProductionAggregateAndPreferencesUnchanged"]
        assert all(row["passed"] for row in facts["checks"])
        self.begin_recording(self.stamp("actual-paid-cycle-executing-precommit-normal-Return"))
        self.restore_primary_energy()
        self.growth_pointer("UIHome", "MapClick")
        self.wait_page("UIBattleEntry")

        def return_if_executing():
            value = json.loads(self.call("GrowthReviewObserver", "ReturnWhileExecuting"))
            return value if value["accepted"] else None

        returned = self.wait(return_if_executing, "one actual pending execution normal Return", 90)
        self.save("actual-same-frame-executing-Return", returned)
        before = returned["before"]
        self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true",
            "normal Login after actual executing Return", 60)
        self.wait(lambda: not json.loads(self.call("MiniwowRuntimeProbe", "Snapshot"))["instances"],
            "actual retired Home runtime fully destroyed", 45)
        preferences = json.loads(self.call("MiniwowChapterProbe", "CapturePreferences"))
        self.save("actual-precommit-Return-stopped-writes-preferences", preferences)
        persisted = json.loads(preferences["home.homeentity.village"])
        assert persisted["items"] == before["items"]
        assert persisted["explore"]["counts"] == before["explore"]["counts"]
        assert persisted["energyPercent"] == before["energyPercent"]
        self.end_recording()
        self.full_restart()
        self.load_observer()
        after = self.wait(lambda: value if sum((value := self.growth())["explore"]["counts"].values())
            > sum(before["explore"]["counts"].values()) else None,
            "actual resumed execution commits after full Stop and Play", 120)
        self.save("actual-execution-resumed-after-full-Stop-Play", after)
        trace = self.output / "actual-cross-restart-execution-observations.jsonl"
        trace.write_text("\n".join(json.dumps(value, ensure_ascii=False) for value in [before, after]) + "\n",
            encoding="utf-8")
        verdict = audit(trace, cross_restart=True)
        self.save("actual-restarted-execution-count-yield-and-energy-audit", verdict)
        primary = str(before["heroId"])
        dispatch = before["explore"]["dispatches"][primary]
        replay = json.loads(self.call("GrowthReviewObserver", "RejectRecordedDeparture",
            before["heroId"], dispatch["dispatchId"]))
        self.save("actual-retired-world-arrival-rejected-after-restart", replay)
        assert not replay["accepted"] and replay["liveUnchanged"] and replay["preferencesUnchanged"]
        self.console("current-exploration-interruption-original-play-console")
        self.checkpoint("actual-current-exploration-precommit-Return-and-restart")
        self.save("current-exploration-interruption-scoped-result", {"actualPendingExecutionReturn": True,
            "noEarlyDebitCountOrYieldBeforeReturnCompleted": True, "actualRestartCorrelation": verdict,
            "declaredDetachedRecallAndTimestampReplaySeparate": True, "productAcceptancePassed": False})


if __name__ == "__main__":
    main(InterruptReview, "current-exploration-interruption")
