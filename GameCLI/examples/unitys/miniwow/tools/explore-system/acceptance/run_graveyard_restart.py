"""Actual natural fatal hunt, world bubble and sanctuary Stop/Play observation.

Uses one observed original running revival and full typed capture, never a
reconstructed trace save. Waiting-capacity, acceleration and a future deadline
after restart remain separate scopes if this real ten-second window expires.
"""
import argparse
import hashlib
import json
from pathlib import Path
import time

import run_explore as existing
from run_recovery import RecoveryReview
from run_restart import RestartReview


class GraveyardRestartReview(RestartReview, RecoveryReview):
    def unverified(self, reason, **facts):
        self.save("graveyard-restart-scope-result", {"status": "unverified", "reason": reason,
            "wholeSystemAccepted": False, **facts})
        raise RuntimeError("UNVERIFIED actual sanctuary restart: " + reason)

    def native_bubbles(self, label):
        rows = json.loads(self.call("ExploreReviewObserver", "SanctuaryBubbleVisuals"))
        self.save(self.stamp(label), rows)
        return rows

    def chain(self):
        self.install_exact_input()
        self.business_guards_started = True
        self.check_live_guards()
        trace = self.output / "actual-fatal-hunt-and-world-revival-trace.jsonl"
        self.call("HospitalReviewObserver", "BeginTrace", str(trace.resolve()))
        self.construct()
        self.begin_recording(self.stamp("actually-selected-natural-fatal-hunting-body"))
        self.growth_pointer("UIHome", "MapClick")
        self.wait_page("UIBattleEntry")
        self.select_area(2)
        hero = str(self.arguments.hero)

        def accepted_fatal():
            row = self.observe()
            target = row["saved"]["explore"]["dispatches"].get(hero)
            hunting = target.get("hunting") if target else None
            if target and target["phase"] in [2, 3] and hunting and hunting["healthAfter"] == 0 \
                    and hunting["receiptId"] not in row["saved"]["explore"]["eventReceipts"] \
                    and (target["endTicks"] - row["utcTicks"]) / 10_000_000 >= self.arguments.min_remaining_seconds:
                return row
            return None

        accepted = self.wait(accepted_fatal, "the actual hero's naturally accepted fatal hunt before commitment",
            self.arguments.seconds)
        frozen = accepted["saved"]["explore"]["dispatches"][hero]["hunting"]
        self.save("actual-selected-fatal-report-before-commit", accepted)
        self.bound("hero", self.arguments.hero, 5)

        def selected_execution():
            row = self.observe()
            details = row["explorationReview"]["detailViews"]
            if any(detail["active"] and detail["current"]
                    and detail["current"]["heroId"] == self.arguments.hero
                    and detail["current"]["state"] == "Battle"
                    and detail["current"]["phase"] == "Executing" for detail in details):
                return row
            if frozen["receiptId"] in row["saved"]["explore"]["eventReceipts"]:
                self.unverified("The short selected fatal execution window elapsed before a real detail observation.",
                    receipt=frozen["receiptId"], observed=row)
            return None

        self.save("actual-correct-hero-selected-fatal-execution", self.wait(selected_execution,
            "actually selected correct hero executes the frozen fatal hunt", 30))
        self.save("actual-selected-fatal-detail-geometry", json.loads(self.call(
            "ExploreReviewObserver", "DetailGeometry")))
        dead = self.wait(lambda: row if (row := self.observe())
            and frozen["receiptId"] in row["saved"]["explore"]["eventReceipts"]
            and row["saved"]["healthPoints"][hero] == 0 else None,
            "original frozen hunt really commits zero HP", 30)
        self.save("actual-selected-fatal-hunt-committed", dead)
        self.close_page("UIBattleEntry")
        self.end_recording()
        self.begin_recording(self.stamp("actual-world-ghost-bubble-and-original-revival-deadline"))

        def running():
            row = self.observe()
            visit = row["saved"]["graveyard"]["visits"].get(hero)
            return row if visit and visit["phase"] == 2 and visit["endTicks"] > row["utcTicks"] else None

        first = self.wait(running, "true world arrival and original running sanctuary deadline", 90)
        original = first["saved"]["graveyard"]["visits"][hero]
        self.save("actual-running-revival-before-any-restart", first)
        self.native_bubbles("actual-reviving-native-bubble-not-template")
        self.capture(self.stamp("actual-reviving-bubble-existing-native-gpu"))
        typed = json.loads(self.call("MiniwowChapterProbe", "CapturePreferences"))
        raw = json.dumps(typed, ensure_ascii=False, indent=2) + "\n"
        captured = json.loads(typed["home.homeentity.village"])
        visit = captured["graveyard"]["visits"].get(hero)
        archive = self.output / "actual-running-graveyard-checkpoint"
        archive.mkdir()
        (archive / "preferences.json").write_text(raw, encoding="utf-8")
        (archive / "origin.json").write_text(json.dumps({
            "inputSha256": hashlib.sha256(raw.encode("utf-8")).hexdigest(),
            "sourceInput": str(self.arguments.input.resolve()), "sourceInputSha256": self.arguments.input_sha,
            "sourceRun": str(self.output), "visit": visit,
            "syntheticGameplayFields": self.arguments.declared_fields,
            "kind": "whole actual CapturePreferences after real fatal hunting and physical sanctuary arrival",
            "traceReconstruction": False, "wholeSystemAccepted": False}, ensure_ascii=False, indent=2) + "\n",
            encoding="utf-8")
        if not visit or visit["visitId"] != original["visitId"] or visit["phase"] != 2:
            self.unverified("Revival finished before full pending typed capture; raw checkpoint retained.", visit=visit)
        assert captured["healthPoints"][hero] == 0 and original["paidGold"] == 0
        self.end_recording()
        self.call("HospitalReviewObserver", "EndTrace")
        earliest = self.output / "actual-graveyard-restart-earliest-Home.jsonl"
        self.startup_trace_pending = earliest
        self.capture_stopped_restart = True
        restarted = False
        try:
            self.full_restart()
            restarted = True
        finally:
            self.capture_stopped_restart = False
            if not restarted:
                self.startup_trace_pending = None
        self.load_observer()
        assert self.startup_trace_pending is None
        stopped = json.loads(self.stopped_restart_preferences["home.homeentity.village"])
        pending = stopped["graveyard"]["visits"].get(hero)
        if not pending or pending["visitId"] != original["visitId"] or pending["phase"] != 2 \
                or original["visitId"] in stopped["graveyard"]["receipts"]:
            self.unverified("Original revival naturally completed before actual Stop; pending resume not proved.",
                stoppedVisit=pending, checkpoint=str(archive))
        rows = [json.loads(line) for line in earliest.read_text(encoding="utf-8-sig").splitlines() if line.strip()]
        birth = next((row for row in rows if row.get("present") and row.get("saved")), None)
        if birth is None:
            self.unverified("The earliest real Home trace is absent.")
        identity = original["visitId"]
        first_visit = birth["saved"]["graveyard"]["visits"].get(hero)
        if not first_visit or first_visit["visitId"] != identity:
            self.unverified("Earliest Home has replaced the original revival.", earliestHome=birth)
        for field in ["heroId", "visitId", "order", "startTicks", "endTicks", "recoveryPercent", "paidGold"]:
            assert original[field] == pending[field] == first_visit[field], field
        pending_receipt = identity not in birth["saved"]["graveyard"]["receipts"]
        if pending_receipt:
            assert first_visit["phase"] == 2 and birth["saved"]["healthPoints"][hero] == 0
        self.begin_recording(self.stamp("actual-sanctuary-after-full-Stop-Play"))
        self.native_bubbles("actual-after-restart-native-bubble")

        def completed():
            row = self.observe()
            return row if identity in row["saved"]["graveyard"]["receipts"] else None

        terminal = self.wait(completed, "original free revival receipt after restart", 45) if pending_receipt else birth
        completed_visit = terminal["saved"]["graveyard"]["visits"].get(hero)
        if not completed_visit or completed_visit["visitId"] != identity:
            self.unverified("A later natural revival replaced the completion before it was isolated.", terminal=terminal)
        for field in ["order", "startTicks", "endTicks", "recoveryPercent"]:
            assert completed_visit[field] == original[field], field
        assert completed_visit["paidGold"] == 0 and completed_visit["completedTicks"] >= original["endTicks"]
        maximum = next(row["maximum"] for row in terminal["explorationReview"]["heroes"]
            if row["heroId"] == self.arguments.hero)
        assert completed_visit["restoredHealth"] == maximum
        self.save("actual-original-free-revival-completion-after-restart", terminal)
        self.native_bubbles("actual-completed-original-bubble-release")
        self.capture(self.stamp("actual-completed-free-revival-world-native"))
        previous_dispatch = dead["saved"]["explore"]["dispatches"][hero]["dispatchId"]

        def departed():
            row = self.observe()
            dispatch = row["saved"]["explore"]["dispatches"].get(hero)
            return row if dispatch and dispatch["dispatchId"] != previous_dispatch \
                and dispatch["phase"] in [1, 2, 3] and row["saved"]["healthPoints"][hero] > 0 else None

        redeparted = self.wait(departed, "actual original recovered hero receives a new departure", self.arguments.seconds)
        self.save("actual-revived-hero-redeparted-after-restart", redeparted)
        self.save("graveyard-restart-scope-result", {"status": "functional-subscope-passed",
            "heroId": self.arguments.hero, "originalVisit": original, "completedVisit": completed_visit,
            "pendingAtEarliestHome": pending_receipt,
            "futureDeadlineAtEarliestHome": pending_receipt and birth["utcTicks"] < original["endTicks"],
            "waitingQueueRestartVerified": False, "visibleDeathAndBubbleAccepted": False,
            "wholeSystemAccepted": False})
        self.checkpoint("actual-graveyard-restart-end")
        self.end_recording()
        self.call("HospitalReviewObserver", "EndTrace")
        self.console("actual-graveyard-restart-console")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + name, required=True, type=Path)
    for name in ["manifest-sha", "input-sha", "input-origin", "unity-lease"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--purpose", choices=["development-observation", "independent-acceptance"], default="independent-acceptance")
    parser.add_argument("--hero", type=int, choices=[125, 143], required=True)
    parser.add_argument("--seconds", type=int, default=420)
    parser.add_argument("--min-remaining-seconds", type=float, default=2)
    parser.add_argument("--recording-backend", choices=["window", "jpg"], default="window")
    parser.add_argument("--declared-fields", nargs="*", default=[])
    parser.add_argument("--stop-request", type=Path)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    args.case, args.phase, args.select_area = "graveyard-restart", "Executing", 2
    args.medicine_batches = args.food_batches = 0
    args.require_main_and_secondary = args.require_hospital_loop = False
    args.rules = []
    existing.ExploreReview = GraveyardRestartReview
    existing.execute(args)


if __name__ == "__main__":
    main()
